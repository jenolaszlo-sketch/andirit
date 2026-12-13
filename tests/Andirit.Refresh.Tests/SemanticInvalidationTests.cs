using System.Diagnostics;
using Andirit.CSharp;
using Andirit.Verse;

namespace Andirit.Refresh.Tests;

/// <summary>
/// Semantic invalidation corpus. Every scenario compares the refreshed
/// publication with an independently generated clean rebuild of the same
/// stable source state. This qualifies coordinator correctness, not language
/// extraction depth: if a construct is outside the plugin's capability, the
/// clean rebuild is limited in exactly the same way.
/// </summary>
public sealed class SemanticInvalidationTests
{
    [Fact]
    public Task DeclarationAddition_MatchesCleanRebuild() =>
        RunScenarioAsync(
            "decl-add",
            repository => repository.CreateSimpleProject(),
            repository => repository.Write("Fixture.App/Service.cs", """
                namespace Fixture.App;

                public sealed class Service
                {
                    public int Value() => 1;
                    public string Added(string name) => name.ToUpperInvariant();
                }
                """));

    [Fact]
    public Task DeclarationModification_MatchesCleanRebuild() =>
        RunScenarioAsync(
            "decl-modify",
            repository => repository.CreateSimpleProject(),
            repository => repository.Write("Fixture.App/Service.cs", """
                namespace Fixture.App;

                public sealed class Service
                {
                    public int Value(int left, int right) => left + right;
                }
                """));

    [Fact]
    public Task DeclarationDeletion_MatchesCleanRebuild() =>
        RunScenarioAsync(
            "decl-delete",
            repository => repository.CreateSimpleProject(body: """
                public int Value() => 1;
                public int Removed() => 2;
                """),
            repository => repository.Write("Fixture.App/Service.cs", """
                namespace Fixture.App;

                public sealed class Service
                {
                    public int Value() => 1;
                }
                """));

    [Fact]
    public Task FileRenameAndRelocation_MatchesCleanRebuild() =>
        RunScenarioAsync(
            "rename-relocate",
            repository => repository.CreateSimpleProject(),
            repository => repository.Move(
                "Fixture.App/Service.cs",
                "Fixture.App/Nested/Relocated.cs"));

    [Fact]
    public Task CrossFileReferenceChange_MatchesCleanRebuild() =>
        RunScenarioAsync(
            "cross-file",
            repository =>
            {
                repository.CreateSimpleProject();
                repository.Write("Fixture.App/Consumer.cs", """
                    namespace Fixture.App;

                    public sealed class Consumer
                    {
                        public int Use() => new Service().Value();
                    }
                    """);
            },
            repository => repository.Write("Fixture.App/Service.cs", """
                namespace Fixture.App;

                public sealed class Service
                {
                    public int Value() => 42;
                }
                """));

    [Fact]
    public Task SharedSignatureChange_MatchesCleanRebuild() =>
        RunScenarioAsync(
            "signature",
            repository =>
            {
                repository.CreateSimpleProject();
                repository.Write("Fixture.App/Consumer.cs", """
                    namespace Fixture.App;

                    public sealed class Consumer
                    {
                        public int Use() => new Service().Value();
                    }
                    """);
            },
            repository => repository.Write("Fixture.App/Service.cs", """
                namespace Fixture.App;

                public sealed class Service
                {
                    public int Value(int factor) => factor * 2;
                }
                """));

    [Fact]
    public Task InheritanceAndInterfaceChange_MatchesCleanRebuild() =>
        RunScenarioAsync(
            "inheritance",
            repository => repository.CreateSimpleProject(body: "public int Value() => 1;"),
            repository => repository.Write("Fixture.App/Service.cs", """
                namespace Fixture.App;

                public interface IService
                {
                    int Value();
                }

                public class Base
                {
                    public virtual int Value() => 1;
                }

                public sealed class Service : Base, IService
                {
                    public override int Value() => 2;
                }
                """));

    [Fact]
    public Task CrossProjectReferenceChange_MatchesCleanRebuild() =>
        RunScenarioAsync(
            "cross-project",
            repository =>
            {
                repository.CreateSimpleProject();
                repository.Write("Fixture.App/Fixture.App.csproj", """
                    <Project Sdk="Microsoft.NET.Sdk">
                      <PropertyGroup>
                        <TargetFramework>net10.0</TargetFramework>
                        <EnableDefaultCompileItems>true</EnableDefaultCompileItems>
                      </PropertyGroup>
                      <ItemGroup>
                        <ProjectReference Include="..\Fixture.Lib\Fixture.Lib.csproj" />
                      </ItemGroup>
                    </Project>
                    """);
                repository.Write("Fixture.Lib/Fixture.Lib.csproj", """
                    <Project Sdk="Microsoft.NET.Sdk">
                      <PropertyGroup>
                        <TargetFramework>net10.0</TargetFramework>
                      </PropertyGroup>
                    </Project>
                    """);
                repository.Write("Fixture.Lib/Widget.cs", """
                    namespace Fixture.Lib;

                    public sealed class Widget
                    {
                        public int Size() => 1;
                    }
                    """);
            },
            repository => repository.Write("Fixture.Lib/Widget.cs", """
                namespace Fixture.Lib;

                public sealed class Widget
                {
                    public int Size() => 10;
                    public int Weight() => 2;
                }
                """));

    [Fact]
    public Task ProjectCreationAndDeletion_MatchesCleanRebuild() =>
        RunScenarioAsync(
            "project-create-delete",
            repository => repository.CreateSimpleProject(),
            repository =>
            {
                repository.Write("Fixture.New/Fixture.New.csproj", """
                    <Project Sdk="Microsoft.NET.Sdk">
                      <PropertyGroup>
                        <TargetFramework>net10.0</TargetFramework>
                      </PropertyGroup>
                    </Project>
                    """);
                repository.Write("Fixture.New/Fresh.cs", """
                    namespace Fixture.New;

                    public sealed class Fresh
                    {
                        public int Id() => 1;
                    }
                    """);
                repository.Delete("Fixture.New");
            });

    [Fact]
    public Task ProjectConfigurationChange_MatchesCleanRebuild() =>
        RunScenarioAsync(
            "project-config",
            repository => repository.CreateSimpleProject(),
            repository => repository.Write("Fixture.App/Fixture.App.csproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net8.0</TargetFramework>
                    <EnableDefaultCompileItems>true</EnableDefaultCompileItems>
                    <Nullable>enable</Nullable>
                  </PropertyGroup>
                </Project>
                """));

    [Fact]
    public Task SourceInclusionExclusionChange_MatchesCleanRebuild() =>
        RunScenarioAsync(
            "include-exclude",
            repository =>
            {
                repository.CreateSimpleProject();
                repository.Write("Fixture.App/Extra.cs", """
                    namespace Fixture.App;

                    public sealed class Extra
                    {
                        public int Value() => 1;
                    }
                    """);
            },
            repository => repository.Write("Fixture.App/Fixture.App.csproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                    <EnableDefaultCompileItems>true</EnableDefaultCompileItems>
                  </PropertyGroup>
                  <ItemGroup>
                    <Compile Remove="Extra.cs" />
                  </ItemGroup>
                </Project>
                """));

    [Fact]
    public Task SharedBuildConfigurationChange_MatchesCleanRebuild() =>
        RunScenarioAsync(
            "shared-build-config",
            repository =>
            {
                repository.CreateSimpleProject();
                repository.Write("Directory.Build.props", """
                    <Project>
                      <PropertyGroup>
                        <LangVersion>latest</LangVersion>
                      </PropertyGroup>
                    </Project>
                    """);
            },
            repository => repository.Write("Directory.Build.props", """
                <Project>
                  <PropertyGroup>
                    <LangVersion>preview</LangVersion>
                    <Nullable>enable</Nullable>
                  </PropertyGroup>
                </Project>
                """));

    [Fact]
    public async Task MixedLanguageRepository_MatchesCleanRebuild()
    {
        using var repository = new TemporaryRepository("mixed-language");
        repository.CreateSimpleProject();
        // DEF-H03-E: the previous fixture content ("func main() -> int { return 1; }")
        // is outside the Verse provider's supported syntax; after the freshness
        // correction such a publication is reported as incomplete and is never
        // certified as current (qualified by CC-W01..CC-W10). This scenario's
        // purpose is mixed-language currency, so it uses a module the provider
        // fully supports.
        repository.Write("Fixture.App/script.verse", """
            Main<public> := module:
                Counter := class:
                    var Total:int = 0
            """);
        await using var host = new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .AddPlugin(new VerseCodeGraphPlugin())
            .UseStore(new InMemoryCodeGraphStore())
            .Build();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 7;
            }
            """);
        repository.Write("Fixture.App/script.verse", """
            Main<public> := module:
                Counter := class:
                    var Total:int = 2
            """);

        var refreshed = await coordinator.RefreshNowAsync(descriptor.Id);
        Assert.True(refreshed.IsCurrent);

        await using var cleanHost = new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .AddPlugin(new VerseCodeGraphPlugin())
            .UseStore(new InMemoryCodeGraphStore())
            .Build();
        await cleanHost.IndexRepositoryAsync(descriptor, new CodeIndexRunId($"clean:{Guid.NewGuid():N}"));
        var actual = await GraphCanonical.CaptureAsync(host, descriptor.Id);
        var expected = await GraphCanonical.CaptureAsync(cleanHost, descriptor.Id);
        Assert.Equal(expected.IndexIdentity, actual.IndexIdentity);
        Assert.Equal(expected.Sources, actual.Sources);
        Assert.Equal(expected.Units, actual.Units);
    }

    [Fact]
    public async Task BranchSwitch_MatchesCleanRebuild()
    {
        using var repository = new TemporaryRepository("branch-switch");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        Git(repository.Root, "init -b main");
        Git(repository.Root, "config user.email test@example.invalid");
        Git(repository.Root, "config user.name Test");
        Git(repository.Root, "add .");
        Git(repository.Root, "commit -m initial");
        Git(repository.Root, "checkout -b feature");
        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 5;
            }
            """);
        Git(repository.Root, "commit -am change");
        Git(repository.Root, "checkout main");

        var refreshed = await coordinator.RefreshNowAsync(descriptor.Id);
        Assert.True(refreshed.IsCurrent);
        await AssertMatchesCleanRebuildAsync(descriptor, host);

        Git(repository.Root, "checkout feature");
        var switched = await coordinator.RefreshNowAsync(descriptor.Id);
        Assert.True(switched.IsCurrent);
        await AssertMatchesCleanRebuildAsync(descriptor, host);
    }

    private static async Task RunScenarioAsync(
        string name,
        Action<TemporaryRepository> arrange,
        Action<TemporaryRepository> mutate)
    {
        using var repository = new TemporaryRepository(name);
        arrange(repository);
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        mutate(repository);

        var refreshed = await coordinator.RefreshNowAsync(descriptor.Id);
        Assert.True(refreshed.IsCurrent);
        await AssertMatchesCleanRebuildAsync(descriptor, host);
    }

    private static async Task AssertMatchesCleanRebuildAsync(
        CodeRepositoryDescriptor descriptor,
        AndiritHost refreshedHost)
    {
        await using var cleanHost = TestHosts.InMemory();
        await cleanHost.IndexRepositoryAsync(
            descriptor,
            new CodeIndexRunId($"clean:{Guid.NewGuid():N}"));
        var actual = await GraphCanonical.CaptureAsync(refreshedHost, descriptor.Id);
        var expected = await GraphCanonical.CaptureAsync(cleanHost, descriptor.Id);
        Assert.Equal(expected.IndexIdentity, actual.IndexIdentity);
        Assert.Equal(expected.Sources, actual.Sources);
        Assert.Equal(expected.Units, actual.Units);
    }

    private static void Git(string workingDirectory, string arguments)
    {
        var startInfo = new ProcessStartInfo("git", arguments)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        using var process = Process.Start(startInfo) ??
            throw new InvalidOperationException("git could not be started.");
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(
            process.ExitCode == 0,
            $"git {arguments} failed with {process.ExitCode}: {stdout} {stderr}");
    }
}
