namespace Andirit.CSharp.Tests;

/// <summary>
/// ACT-01-ORA01 / C15INT ORA-G03 witnesses:
/// - semctx2 compiler-sensitive fingerprint encoding and publication invalidation;
/// - legacy semctx1 invalidation and recovery;
/// - context change failure/cancellation preserves the last successful publication;
/// - C# parse-error recovery does not fabricate blank names or false currentness.
/// </summary>
public sealed class ActOra01Semctx2AndRecoveryWitnesses
{
    private const string UnionProject = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <LangVersion>14</LangVersion>
            <Nullable>enable</Nullable>
          </PropertyGroup>
          <ItemGroup>
            <Compile Include="Outcome.cs" />
          </ItemGroup>
        </Project>
        """;

    private const string UnionSource = """
        namespace OutcomeLib;

        public record class Success<T>(T Value);
        public record class Failure(string Reason);

        public union Outcome<T>(Success<T>, Failure);

        public static class OutcomeOps
        {
            public static Outcome<int> MakeSuccess(int value) => new Success<int>(value);
        }
        """;

    private const string ValidSource = """
        namespace OutcomeLib;

        public record class Success<T>(T Value);
        public record class Failure(string Reason);

        public static class OutcomeOps
        {
            public static Success<int> MakeSuccess(int value) => new Success<int>(value);
        }
        """;

    [Fact]
    public void Semctx2_SchemaAndCompilerIdentity_AreActualLoadedCompilerIdentity()
    {
        var compilerAssembly = typeof(Microsoft.CodeAnalysis.CSharp.CSharpSyntaxNode).Assembly;
        var expectedIdentity =
            compilerAssembly.GetName().Name + "|" +
            compilerAssembly.GetName().Version + "|" +
            compilerAssembly.ManifestModule.ModuleVersionId;

        Assert.Equal("semctx2", SemanticContextFingerprint.SchemaVersion);
        Assert.Equal(expectedIdentity, DefaultNuGetDependencyResolver.BuildCompilerIdentity());

        SemanticContextFingerprint Fingerprint(string compilerIdentity) => new()
        {
            ProjectUnitId = "csharp:project:fixture",
            TargetFramework = "net10.0",
            LanguageVersion = "14",
            Nullable = "enable",
            DefineConstants = ["DEBUG", "TRACE"],
            DirectPackages = [new ResolvedPackage("Package.A", "1.2.3")],
            TransitivePackages = [new ResolvedPackage("Package.B", "4.5.6")],
            CentralPackagePins = [new CentralPackagePin("Package.A", "1.2.3")],
            ProjectReferences = ["csharp:project:lib"],
            CompilerIdentity = compilerIdentity
        };

        var baseline = Fingerprint(expectedIdentity);
        var same = Fingerprint(expectedIdentity);
        var otherCompiler = Fingerprint("Microsoft.CodeAnalysis.CSharp|0.0.0.0|00000000-0000-0000-0000-000000000000");

        Assert.Equal(baseline.ComputeDigest(), same.ComputeDigest());
        Assert.NotEqual(baseline.ComputeDigest(), otherCompiler.ComputeDigest());
        Assert.NotEqual(
            baseline.ComputeDigest(),
            (baseline with { LanguageVersion = "13" }).ComputeDigest());
        Assert.NotEqual(
            baseline.ComputeDigest(),
            (baseline with { Nullable = "disable" }).ComputeDigest());
        Assert.NotEqual(
            baseline.ComputeDigest(),
            (baseline with { DefineConstants = ["TRACE"] }).ComputeDigest());
        Assert.NotEqual(
            baseline.ComputeDigest(),
            (baseline with { DirectPackages = [new ResolvedPackage("Package.A", "9.9.9")] }).ComputeDigest());
        Assert.NotEqual(
            baseline.ComputeDigest(),
            (baseline with { ProjectReferences = ["csharp:project:other"] }).ComputeDigest());
    }

    [Fact]
    public async Task Semctx2_ResolverFingerprint_MatchesCanonicalEncodingWithCompilerIdentity()
    {
        var directory = Directory.CreateTempSubdirectory("andirit-semctx2-");
        try
        {
            var projectRelative = "src/App/App.csproj";
            var projectDir = Path.Combine(directory.FullName, "src", "App");
            Directory.CreateDirectory(Path.Combine(projectDir, "obj"));
            await File.WriteAllTextAsync(Path.Combine(projectDir, "obj", "project.assets.json"), """
                {
                  "version": 4,
                  "targets": {
                    "net10.0": {
                      "MyPackage/1.0.0": {
                        "dependencies": {}
                      }
                    }
                  },
                  "libraries": {
                    "MyPackage/1.0.0": { "type": "package", "path": "mypackage/1.0.0" }
                  }
                }
                """);
            var project = new CSharpProjectModel(
                Path: projectRelative,
                Name: "App",
                AssemblyName: "App",
                SourcePaths: Array.Empty<string>(),
                ProjectReferences: Array.Empty<string>(),
                PackageReferences: [new CSharpPackageReference("MyPackage", "1.0.0", null)],
                TargetFramework: "net10.0",
                TargetFrameworks: null,
                LanguageVersion: "14",
                Nullable: "enable",
                DefineConstants: ["TRACE", "DEBUG"],
                ImplicitUsings: true,
                WarningCodes: Array.Empty<string>());

            var result = await new DefaultNuGetDependencyResolver().ResolvePackageReferencesAsync(
                project,
                directory.FullName);

            Assert.NotNull(result);
            Assert.False(string.IsNullOrEmpty(result!.SemanticContextFingerprint));

            var expected = new SemanticContextFingerprint
            {
                ProjectUnitId = CSharpProjectDiscovery.IndexUnitId(projectRelative),
                TargetFramework = "net10.0",
                LanguageVersion = "14",
                Nullable = "enable",
                DefineConstants = ["DEBUG", "TRACE"],
                DirectPackages = [new ResolvedPackage("MyPackage", "1.0.0")],
                TransitivePackages = [],
                CentralPackagePins = [],
                ProjectReferences = [],
                CompilerIdentity = DefaultNuGetDependencyResolver.BuildCompilerIdentity()
            };
            Assert.Equal(expected.ComputeDigest(), result.SemanticContextFingerprint);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Semctx2_LegacyStoredContext_IsStaleAndReanalyzedToCurrent()
    {
        var directory = Directory.CreateTempSubdirectory("andirit-semctx-legacy-");
        try
        {
            WritePackagedProject(directory.FullName);
            var descriptor = new CodeRepositoryDescriptor(
                new CodeRepositoryId("repo:act-semctx-legacy"),
                directory.FullName);
            var store = new InMemoryCodeGraphStore();

            var legacyHost = new AndiritHostBuilder()
                .AddPlugin(new LegacyFingerprintPlugin(new CSharpCodeGraphPlugin()))
                .UseStore(store)
                .Build();
            var legacyRun = await legacyHost.IndexRepositoryAsync(descriptor, new CodeIndexRunId("run:legacy"));
            Assert.True(legacyRun.Diagnostics.Status == CodeIndexRunStatus.Completed);
            var legacyState = await store.GetLatestIndexStateAsync(descriptor.Id);
            Assert.NotNull(legacyState);
            var legacyProjectManifest = Assert.Single(
                legacyState!.Sources,
                source => source.SourcePath.EndsWith(".csproj", StringComparison.Ordinal));
            Assert.Null(legacyProjectManifest.ContextIdentity);
            Assert.Equal(new string('a', 64), legacyProjectManifest.SemanticContextFingerprint);
            await legacyHost.DisposeAsync();

            var host = new AndiritHostBuilder()
                .AddPlugin(new CSharpCodeGraphPlugin())
                .UseStore(store)
                .Build();
            var stale = await host.CheckFreshnessAsync(descriptor);
            Assert.Equal(CodeFreshnessStatus.Stale, stale.Status);
            Assert.True(stale.ChangedCount > 0);
            Assert.Equal(new CodeIndexRunId("run:legacy"), stale.Publication!.IndexRunId);

            var refreshed = await host.IndexRepositoryAsync(descriptor, new CodeIndexRunId("run:semctx2"));
            Assert.Equal(CodeIndexRunStatus.Completed, refreshed.Diagnostics.Status);
            Assert.True(refreshed.PublishedState.AnalysisComplete);
            var currentProjectManifest = Assert.Single(
                refreshed.PublishedState.Sources,
                source => source.SourcePath.EndsWith(".csproj", StringComparison.Ordinal));
            Assert.Equal(
                SemanticContextFingerprint.SchemaVersion + "|" +
                DefaultNuGetDependencyResolver.BuildCompilerIdentity(),
                currentProjectManifest.ContextIdentity);
            Assert.NotEqual(new string('a', 64), currentProjectManifest.SemanticContextFingerprint);
            Assert.Equal(64, currentProjectManifest.SemanticContextFingerprint!.Length);

            var fresh = await host.CheckFreshnessAsync(descriptor);
            Assert.Equal(CodeFreshnessStatus.Fresh, fresh.Status);
            Assert.True(fresh.AnalysisComplete);
            await host.DisposeAsync();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Semctx2_ContextChange_Reextracts_AndFailureOrCancellationKeepsLastGoodStale()
    {
        var directory = Directory.CreateTempSubdirectory("andirit-semctx-context-");
        try
        {
            Directory.CreateDirectory(Path.Combine(directory.FullName, "App"));
            await File.WriteAllTextAsync(
                Path.Combine(directory.FullName, "App", "App.csproj"),
                """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                  </PropertyGroup>
                </Project>
                """);
            await File.WriteAllTextAsync(
                Path.Combine(directory.FullName, "App", "Example.cs"),
                "namespace App; public sealed class Example { public int Value() => 1; }");

            var descriptor = new CodeRepositoryDescriptor(
                new CodeRepositoryId("repo:act-semctx-context"),
                directory.FullName);
            var store = new InMemoryCodeGraphStore();

            await using (var firstHost = new AndiritHostBuilder()
                .AddPlugin(new ContextPlugin(new CSharpCodeGraphPlugin(), "semctx2|compiler-v1"))
                .UseStore(store)
                .Build())
            {
                var first = await firstHost.IndexRepositoryAsync(descriptor, new CodeIndexRunId("run:v1"));
                Assert.Equal(CodeIndexRunStatus.Completed, first.Diagnostics.Status);
                Assert.Equal(CodeFreshnessStatus.Fresh, (await firstHost.CheckFreshnessAsync(descriptor)).Status);

                // Equivalent unchanged input with the same context is stable.
                var repeat = await firstHost.IndexRepositoryAsync(descriptor, new CodeIndexRunId("run:v1-repeat"));
                Assert.Equal(0, repeat.Diagnostics.PluginsExecuted);
                Assert.Equal(first.Publication, repeat.Publication);
            }

            await using (var secondHost = new AndiritHostBuilder()
                .AddPlugin(new ContextPlugin(new CSharpCodeGraphPlugin(), "semctx2|compiler-v2"))
                .UseStore(store)
                .Build())
            {
                var stale = await secondHost.CheckFreshnessAsync(descriptor);
                Assert.Equal(CodeFreshnessStatus.Stale, stale.Status);
                Assert.True(stale.ChangedCount > 0);
                Assert.Equal(new CodeIndexRunId("run:v1"), stale.Publication!.IndexRunId);

                var second = await secondHost.IndexRepositoryAsync(descriptor, new CodeIndexRunId("run:v2"));
                Assert.Equal(CodeIndexRunStatus.Completed, second.Diagnostics.Status);
                Assert.Equal(1, second.Diagnostics.PluginsExecuted);
                Assert.Equal(new CodeIndexRunId("run:v2"), second.Publication.IndexRunId);
                Assert.True(second.PublishedState.AnalysisComplete);
                Assert.Equal("semctx2|compiler-v2", Assert.Single(
                    second.PublishedState.Sources,
                    source => source.SourcePath.EndsWith(".csproj", StringComparison.Ordinal)).ContextIdentity);
                Assert.Equal(CodeFreshnessStatus.Fresh, (await secondHost.CheckFreshnessAsync(descriptor)).Status);
            }

            // A changed context whose refresh fails or is cancelled must not
            // replace the last successful publication or report currentness.
            foreach (var fail in new[] { true, false })
            {
                await using var failingHost = new AndiritHostBuilder()
                    .AddPlugin(new ContextPlugin(new CSharpCodeGraphPlugin(), "semctx2|compiler-v3")
                    {
                        Fail = fail,
                        Cancel = !fail
                    })
                    .UseStore(store)
                    .Build();
                var before = await store.GetLatestIndexStateAsync(descriptor.Id);
                var stillStale = await failingHost.CheckFreshnessAsync(descriptor);
                Assert.Equal(CodeFreshnessStatus.Stale, stillStale.Status);

                Exception? failure = null;
                try
                {
                    await failingHost.IndexRepositoryAsync(
                        descriptor,
                        new CodeIndexRunId(fail ? "run:v3-failed" : "run:v3-cancelled"));
                }
                catch (Exception exception)
                {
                    failure = exception;
                }

                Assert.NotNull(failure);
                if (fail)
                    Assert.IsType<InvalidOperationException>(failure);
                else
                    Assert.IsType<OperationCanceledException>(failure);
                var after = await store.GetLatestIndexStateAsync(descriptor.Id);
                Assert.Equal(before!.IndexRunId, after!.IndexRunId);
                Assert.Equal(before.IndexIdentity, after.IndexIdentity);
                var afterFailure = await failingHost.CheckFreshnessAsync(descriptor);
                Assert.Equal(CodeFreshnessStatus.Stale, afterFailure.Status);
                Assert.Equal(new CodeIndexRunId("run:v2"), afterFailure.Publication!.IndexRunId);
            }

            await using (var recoveredHost = new AndiritHostBuilder()
                .AddPlugin(new ContextPlugin(new CSharpCodeGraphPlugin(), "semctx2|compiler-v3"))
                .UseStore(store)
                .Build())
            {
                var recovered = await recoveredHost.IndexRepositoryAsync(descriptor, new CodeIndexRunId("run:v3-recovered"));
                Assert.Equal(CodeIndexRunStatus.Completed, recovered.Diagnostics.Status);
                Assert.True(recovered.PublishedState.AnalysisComplete);
                Assert.Equal(CodeFreshnessStatus.Fresh, (await recoveredHost.CheckFreshnessAsync(descriptor)).Status);
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ParseErrorRecovery_CompletesIncomplete_RepeatsWithoutCurrent_ThenRecoversOnFix()
    {
        var directory = Directory.CreateTempSubdirectory("andirit-act-parse-");
        try
        {
            Directory.CreateDirectory(Path.Combine(directory.FullName, "Outcome"));
            await File.WriteAllTextAsync(
                Path.Combine(directory.FullName, "Outcome", "Outcome.csproj"),
                UnionProject);
            await File.WriteAllTextAsync(
                Path.Combine(directory.FullName, "Outcome", "Outcome.cs"),
                UnionSource);

            var descriptor = new CodeRepositoryDescriptor(
                new CodeRepositoryId("repo:act-parse"),
                directory.FullName);
            var store = new InMemoryCodeGraphStore();
            await using var host = new AndiritHostBuilder()
                .AddPlugin(new CSharpCodeGraphPlugin())
                .UseStore(store)
                .Build();

            var first = await host.IndexRepositoryAsync(descriptor, new CodeIndexRunId("run:broken"));
            Assert.Equal(CodeIndexRunStatus.Completed, first.Diagnostics.Status);
            var diagnostics = Assert.Single(first.Diagnostics.Plugins);
            Assert.Contains("csharp.roslyn.cs1001", diagnostics.WarningCodes);
            Assert.Contains("csharp.roslyn.parse-error", diagnostics.WarningCodes);
            Assert.Contains("csharp.roslyn.parse-error", first.PublishedState.AnalysisWarningCodes);
            Assert.False(first.PublishedState.AnalysisComplete);
            Assert.All(first.PublishedState.Sources, source =>
            {
                Assert.False(string.IsNullOrWhiteSpace(source.SourcePath));
                Assert.NotEqual(new string('x', 64), source.SemanticContextFingerprint);
            });
            var check = await host.CheckFreshnessAsync(descriptor);
            Assert.Equal(CodeFreshnessStatus.IncompleteAnalysis, check.Status);
            Assert.False(check.AnalysisComplete);
            Assert.Contains("csharp.roslyn.parse-error", check.AnalysisWarningCodes!);

            // Repeated reconciliation of unchanged broken source must not turn Current.
            var repeat = await host.IndexRepositoryAsync(descriptor, new CodeIndexRunId("run:broken-repeat"));
            Assert.Equal(new CodeIndexRunId("run:broken"), repeat.Publication.IndexRunId);
            var repeatCheck = await host.CheckFreshnessAsync(descriptor);
            Assert.Equal(CodeFreshnessStatus.IncompleteAnalysis, repeatCheck.Status);

            // Fixing the pinned source recovers to a complete Current publication.
            await File.WriteAllTextAsync(
                Path.Combine(directory.FullName, "Outcome", "Outcome.cs"),
                ValidSource);
            var stale = await host.CheckFreshnessAsync(descriptor);
            Assert.Equal(CodeFreshnessStatus.Stale, stale.Status);
            var fixedRun = await host.IndexRepositoryAsync(descriptor, new CodeIndexRunId("run:fixed"));
            Assert.Equal(CodeIndexRunStatus.Completed, fixedRun.Diagnostics.Status);
            Assert.True(fixedRun.PublishedState.AnalysisComplete);
            var fixedDiagnostics = Assert.Single(fixedRun.Diagnostics.Plugins);
            Assert.DoesNotContain("csharp.roslyn.parse-error", fixedDiagnostics.WarningCodes);
            var fresh = await host.CheckFreshnessAsync(descriptor);
            Assert.Equal(CodeFreshnessStatus.Fresh, fresh.Status);
            Assert.True(fresh.AnalysisComplete);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ParseErrorRecovery_NoBlankNodeNames_AndInvariantStillRejectsBlankNames()
    {
        var directory = Directory.CreateTempSubdirectory("andirit-act-parse-nodes-");
        try
        {
            Directory.CreateDirectory(Path.Combine(directory.FullName, "Outcome"));
            await File.WriteAllTextAsync(
                Path.Combine(directory.FullName, "Outcome", "Outcome.csproj"),
                UnionProject);
            await File.WriteAllTextAsync(
                Path.Combine(directory.FullName, "Outcome", "Outcome.cs"),
                UnionSource);

            var descriptor = new CodeRepositoryDescriptor(
                new CodeRepositoryId("repo:act-parse-nodes"),
                directory.FullName);
            await using var host = new AndiritHostBuilder()
                .AddPlugin(new CSharpCodeGraphPlugin())
                .UseStore(new InMemoryCodeGraphStore())
                .Build();
            var result = await host.IndexRepositoryAsync(descriptor, new CodeIndexRunId("run:nodes"));
            var search = await host.Queries.FindSymbolsAsync(
                descriptor.Id,
                new CodeSymbolDiscoveryQuery("%"),
                cancellationToken: CancellationToken.None);
            Assert.NotEmpty(search.Symbols);
            Assert.All(search.Symbols, symbol =>
            {
                Assert.False(string.IsNullOrWhiteSpace(symbol.Name));
            });
            Assert.Contains(search.Symbols, item => item.Name == "Success");
            Assert.Contains(search.Symbols, item => item.Name == "Failure");
            Assert.Contains(search.Symbols, item => item.Name == "MakeSuccess");
            Assert.False(result.PublishedState.AnalysisComplete);

            // Negative invariant: blank/whitespace names remain rejected at the graph boundary.
            Assert.Throws<ArgumentException>(() =>
                new CodeGraphNode(new CodeNodeId("node:blank"), CodeNodeKinds.Type, " "));
            Assert.Throws<ArgumentException>(() =>
                new CodeGraphNode(new CodeNodeId("node:empty"), CodeNodeKinds.Type, string.Empty));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task SemanticUnresolvedErrors_AreCoveragePartial_NotParseErrorIncomplete()
    {
        var directory = Directory.CreateTempSubdirectory("andirit-act-semantic-");
        try
        {
            Directory.CreateDirectory(Path.Combine(directory.FullName, "App"));
            await File.WriteAllTextAsync(
                Path.Combine(directory.FullName, "App", "App.csproj"),
                """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                    <Nullable>enable</Nullable>
                  </PropertyGroup>
                </Project>
                """);
            await File.WriteAllTextAsync(
                Path.Combine(directory.FullName, "App", "Broken.cs"),
                "namespace App; public sealed class Broken : MissingBase { public MissingType Use() => null!; }");

            var descriptor = new CodeRepositoryDescriptor(
                new CodeRepositoryId("repo:act-semantic-errors"),
                directory.FullName);
            await using var host = new AndiritHostBuilder()
                .AddPlugin(new CSharpCodeGraphPlugin())
                .UseStore(new InMemoryCodeGraphStore())
                .Build();
            var result = await host.IndexRepositoryAsync(descriptor, new CodeIndexRunId("run:semantic"));
            var diagnostics = Assert.Single(result.Diagnostics.Plugins);
            Assert.Contains("csharp.roslyn.cs0246", diagnostics.WarningCodes);
            Assert.DoesNotContain("csharp.roslyn.parse-error", diagnostics.WarningCodes);
            Assert.True(result.PublishedState.AnalysisComplete);
            Assert.DoesNotContain("csharp.roslyn.parse-error", result.PublishedState.AnalysisWarningCodes);
            Assert.True(result.Diagnostics.UnresolvedRelationships > 0);
            var check = await host.CheckFreshnessAsync(descriptor);
            Assert.Equal(CodeFreshnessStatus.Fresh, check.Status);
            Assert.True(check.AnalysisComplete);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static void WritePackagedProject(string root)
    {
        var projectDir = Path.Combine(root, "src", "App");
        Directory.CreateDirectory(Path.Combine(projectDir, "obj"));
        File.WriteAllText(Path.Combine(projectDir, "App.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <LangVersion>14</LangVersion>
                <Nullable>enable</Nullable>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="MyPackage" Version="1.0.0" />
              </ItemGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(projectDir, "Example.cs"), """
            namespace App;
            public sealed class Example
            {
                public int Value() => 1;
            }
            """);
        File.WriteAllText(Path.Combine(projectDir, "obj", "project.assets.json"), """
            {
              "version": 4,
              "targets": {
                "net10.0": {
                  "MyPackage/1.0.0": {
                    "dependencies": {}
                  }
                }
              },
              "libraries": {
                "MyPackage/1.0.0": { "type": "package", "path": "mypackage/1.0.0" }
              }
            }
            """);
    }

    private sealed class LegacyFingerprintPlugin(ICodeGraphPlugin inner) : ICodeGraphPlugin
    {
        public CodePluginId Id => inner.Id;
        public string Version => inner.Version;
        public string Language => inner.Language;
        public IReadOnlyCollection<string> FileExtensions => inner.FileExtensions;
        public CodeGraphCapabilities Capabilities => inner.Capabilities;
        public bool CanHandle(string path) => inner.CanHandle(path);

        public async ValueTask<ICodeGraphExtractionSession> CreateSessionAsync(
            CodeGraphPluginContext context,
            CancellationToken cancellationToken = default) =>
            new Session(await inner.CreateSessionAsync(context, cancellationToken));

        private sealed class Session(ICodeGraphExtractionSession inner) : ICodeGraphExtractionSession
        {
            public async ValueTask<CodeGraphExtractionResult> ExtractAsync(
                ICodeGraphSink sink,
                CancellationToken cancellationToken = default)
            {
                var result = await inner.ExtractAsync(sink, cancellationToken);
                var legacyFingerprints = result.SemanticContextFingerprints.Keys
                    .ToDictionary(key => key, _ => new string('a', 64), StringComparer.Ordinal);
                return new CodeGraphExtractionResult(
                    result.ObsoleteIndexUnits,
                    result.SourcesExamined,
                    result.SourcesContributingFacts,
                    result.UnresolvedRelationships,
                    result.WarningCodes,
                    result.RelationshipCoverage,
                    result.IndexUnitCoverage,
                    legacyFingerprints);
            }

            public ValueTask DisposeAsync() => inner.DisposeAsync();
        }
    }

    private sealed class ContextPlugin(ICodeGraphPlugin inner, string contextIdentity) : ICodeGraphPlugin
    {
        public bool Fail { get; init; }
        public bool Cancel { get; init; }
        public CodePluginId Id => inner.Id;
        public string Version => inner.Version;
        public string Language => inner.Language;
        public IReadOnlyCollection<string> FileExtensions => inner.FileExtensions;
        public CodeGraphCapabilities Capabilities => inner.Capabilities;
        public string? ContextIdentity => contextIdentity;
        public bool CanHandle(string path) => inner.CanHandle(path);

        public async ValueTask<ICodeGraphExtractionSession> CreateSessionAsync(
            CodeGraphPluginContext context,
            CancellationToken cancellationToken = default) =>
            new Session(
                await inner.CreateSessionAsync(context, cancellationToken),
                Fail,
                Cancel);

        private sealed class Session(
            ICodeGraphExtractionSession inner,
            bool fail,
            bool cancel) : ICodeGraphExtractionSession
        {
            public async ValueTask<CodeGraphExtractionResult> ExtractAsync(
                ICodeGraphSink sink,
                CancellationToken cancellationToken = default)
            {
                if (cancel)
                    throw new OperationCanceledException("injected context refresh cancellation");
                if (fail)
                    throw new InvalidOperationException("injected context refresh failure");
                return await inner.ExtractAsync(sink, cancellationToken);
            }

            public ValueTask DisposeAsync() => inner.DisposeAsync();
        }
    }
}
