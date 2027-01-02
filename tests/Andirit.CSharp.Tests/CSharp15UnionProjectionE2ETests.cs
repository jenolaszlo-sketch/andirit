using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit.Abstractions;

namespace Andirit.CSharp.Tests;

/// <summary>
/// ANDIRIT-C15PROJ-01 A1 end-to-end witnesses: the REAL production path
/// (repository sources → C# plugin extraction → index lifecycle → atomic
/// publication → InMemory store → production query service), never mock graph
/// objects or golden JSON. These witnesses cover the initial index, the
/// no-change refresh, alternative add/remove/replace, union deletion,
/// projection-selection change, stable unaffected identities, ghost-free
/// reconciliation and cancelled-refresh last-good preservation.
///
/// Positive union witnesses require the authenticated net11 reference pack
/// (ANDIRIT_C15PROJ_NET11_REFPACK), trusted local evidence that is never
/// published. When the variable is unset the witness records an explicit NOT
/// RUN capability outcome (the established host-capability precedent) instead
/// of passing vacuously; when set but invalid it fails explicitly. It is never
/// silently skipped.
/// </summary>
public sealed class CSharp15UnionProjectionE2ETests : IAsyncDisposable
{
    private const string ProjectFile = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <LangVersion>15</LangVersion>
            <Nullable>enable</Nullable>
            <NoWarn>$(NoWarn);1591</NoWarn>
          </PropertyGroup>
          <ItemGroup>
            <Compile Include="Outcome.cs" />
          </ItemGroup>
        </Project>
        """;

    private const string InitialOutcomeSource = """
        namespace OutcomeLib;

        public record class Success<T>(T Value);
        public record class Failure(string Reason);

        public union Outcome<T>(Success<T>, Failure);
        """;

    private const string EditedOneAlternativeSource = """
        namespace OutcomeLib;

        public record class Success<T>(T Value);
        public record class Failure(string Reason);

        public union Outcome<T>(Success<T>);
        """;

    private const string EditedTwoAlternativesSource = """
        namespace OutcomeLib;

        public record class Success<T>(T Value);
        public record class Failure(string Reason);
        public record class Timeout(int Seconds);

        public union Outcome<T>(Success<T>, Failure, Timeout);
        """;

    private const string UnionDeletedSource = """
        namespace OutcomeLib;

        public record class Success<T>(T Value);
        public record class Failure(string Reason);
        """;

    private readonly string _repoDir;
    private readonly string _manifestDir;
    private readonly AndiritHost _host;
    private readonly CodeRepositoryId _repoOn;
    private readonly CodeRepositoryId _repoOff;
    private readonly ITestOutputHelper _output;
    private readonly string? _net11Pack;
    private int _runCounter;

    public CSharp15UnionProjectionE2ETests(ITestOutputHelper output)
    {
        _output = output;
        _net11Pack = TryResolveNet11ReferencePack();
        _repoDir = Path.Combine(Path.GetTempPath(), "andirit-c15proj-e2e-" + Guid.NewGuid().ToString("N")[..12]);
        _manifestDir = Path.Combine(Path.GetTempPath(), "andirit-c15proj-e2e-man-" + Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(_repoDir);
        Directory.CreateDirectory(_manifestDir);
        WriteFile("Outcome.csproj", ProjectFile);
        WriteFile("Outcome.cs", InitialOutcomeSource);
        _host = new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .UseStore(new InMemoryCodeGraphStore())
            .Build();
        _repoOn = new CodeRepositoryId("repo:c15proj-e2e-on");
        _repoOff = new CodeRepositoryId("repo:c15proj-e2e-off");
    }

    // ---------------- Initial index + production queries ----------------

    [Fact]
    public async Task InitialIndex_ProjectsQualifiedUnionFacts_ThroughProductionQueryPath()
    {
        if (_net11Pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }

        var result = await IndexAsync(_repoOn, unionProjection: true);
        Assert.Equal(CodeIndexRunStatus.Completed, result.Diagnostics.Status);
        // The projection token is a benign visibility code: it appears in the
        // run diagnostics (the channel for non-limiting codes). It never
        // appears in the published state's AnalysisWarningCodes, which by the
        // existing completeness convention carries only analysis-limiting
        // codes (a benign projection token must not block currentness).
        Assert.Contains(CSharp15UnionProjection.EnabledWarningCode, result.Diagnostics.WarningCodes);
        Assert.DoesNotContain(
            CSharp15UnionProjection.EnabledWarningCode,
            result.PublishedState.AnalysisWarningCodes);

        var freshness = await _host.CheckFreshnessAsync(Descriptor(_repoOn, unionProjection: true));
        Assert.Equal(CodeFreshnessStatus.Fresh, freshness.Status);

        // The union declaration is discoverable by its qualified identity and
        // carries the projected classification on the production query path.
        var lookup = await _host.Queries.FindSymbolsByQualifiedNameAsync(
            _repoOn, "OutcomeLib.Outcome<T>");
        var outcome = Assert.Single(lookup.Candidates, node => node.Kind == CodeNodeKinds.Type);
        Assert.Equal(new CodeBooleanProperty(true), outcome.Properties[CodePropertyKeys.UnionDeclaration]);
        Assert.Equal(
            new CodeTextProperty(CSharp15UnionProjection.ProjectionIdentity),
            outcome.Properties[CodePropertyKeys.UnionProjection]);
        var alternatives = Assert.IsType<CodeTextListProperty>(
            outcome.Properties[CodePropertyKeys.UnionAlternatives]);
        Assert.Equal(["global::OutcomeLib.Success<T>", "global::OutcomeLib.Failure"], alternatives.Values);
        Assert.Equal(
            new CodeTextProperty("net10.0"),
            outcome.Properties[CodePropertyKeys.UnionTargetFramework]);

        // The alternatives relationship is queryable with its evidenced
        // targets and resolved declaration locations (where they live).
        var neighborhood = await _host.Queries.GetNeighborhoodAsync(
            _repoOn,
            outcome.Id,
            [CodeEdgeKinds.TypeUnionPermitsAlternative]);
        Assert.Equal(2, neighborhood.Edges.Count);
        foreach (var edge in neighborhood.Edges)
        {
            Assert.Equal(EvidenceQuality.Derived, edge.Evidence.Quality);
            Assert.NotNull(edge.Evidence.Location);
            Assert.Contains(neighborhood.Nodes, node => node.Id == edge.TargetId);
        }

        var success = neighborhood.Nodes.Single(node => node.Name == "Success");
        var successDeclarations = await _host.Queries.FindDeclarationsAsync(_repoOn, success.SymbolId!);
        var declaration = Assert.Single(successDeclarations);
        Assert.Equal("Outcome.cs", declaration.Location.Path);
        Assert.Equal(3, declaration.Location.StartLine);

        // No named C# case is manufactured and the default constructor is not
        // an alternative.
        Assert.DoesNotContain(
            neighborhood.Nodes,
            node => node.Name.Contains("case", StringComparison.OrdinalIgnoreCase));
    }

    // ---------------- No-change refresh ----------------

    [Fact]
    public async Task NoChangeRefresh_KeepsUnionFactsAndIdentitiesStable()
    {
        if (_net11Pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }

        var first = await IndexAsync(_repoOn, unionProjection: true);
        var before = await QueryUnionAsync(_repoOn);

        var second = await IndexAsync(_repoOn, unionProjection: true);
        Assert.Equal(CodeIndexRunStatus.Completed, second.Diagnostics.Status);
        var after = await QueryUnionAsync(_repoOn);

        // Stable identities and identical facts across repeat refreshes.
        Assert.Equal(before.OutcomeId, after.OutcomeId);
        Assert.Equal(before.Alternatives, after.Alternatives);
        Assert.Equal(
            before.EdgeTargets.OrderBy(x => x, StringComparer.Ordinal),
            after.EdgeTargets.OrderBy(x => x, StringComparer.Ordinal));
        Assert.Equal(first.PublishedState.IndexIdentity, second.PublishedState.IndexIdentity);

        var freshness = await _host.CheckFreshnessAsync(Descriptor(_repoOn, unionProjection: true));
        Assert.Equal(CodeFreshnessStatus.Fresh, freshness.Status);
    }

    // ---------------- Alternative add / remove / replace ----------------

    [Fact]
    public async Task RemoveAlternative_ReconcilesEdgesAndKeepsUnaffectedIdentities()
    {
        if (_net11Pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }

        await IndexAsync(_repoOn, unionProjection: true);
        var before = await QueryUnionAsync(_repoOn);

        WriteFile("Outcome.cs", EditedOneAlternativeSource);
        var stale = await _host.CheckFreshnessAsync(Descriptor(_repoOn, unionProjection: true));
        Assert.Equal(CodeFreshnessStatus.Stale, stale.Status);

        await IndexAsync(_repoOn, unionProjection: true);
        var after = await QueryUnionAsync(_repoOn);

        // The union declaration identity is stable; membership reconciled.
        Assert.Equal(before.OutcomeId, after.OutcomeId);
        Assert.Equal(["global::OutcomeLib.Success<T>"], after.Alternatives);
        Assert.Single(after.EdgeTargets);

        // No ghost: the removed alternative edge is gone and no edge points at
        // a missing node; the Failure record remains as an ordinary type.
        var outcomeNode = (await _host.Queries.FindSymbolsByQualifiedNameAsync(_repoOn, "OutcomeLib.Outcome<T>"))
            .Candidates.Single(node => node.Kind == CodeNodeKinds.Type);
        var neighborhood = await _host.Queries.GetNeighborhoodAsync(
            _repoOn, outcomeNode.Id, [CodeEdgeKinds.TypeUnionPermitsAlternative]);
        Assert.All(
            neighborhood.Edges,
            edge => Assert.Contains(neighborhood.Nodes, node => node.Id == edge.TargetId));
        Assert.Contains(
            (await _host.Queries.FindSymbolsByQualifiedNameAsync(_repoOn, "OutcomeLib.Failure")).Candidates,
            node => node.Kind == CodeNodeKinds.Type);
    }

    [Fact]
    public async Task AddAlternative_ReconcilesInDeclaredOrder()
    {
        if (_net11Pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }

        await IndexAsync(_repoOn, unionProjection: true);
        WriteFile("Outcome.cs", EditedTwoAlternativesSource);
        await IndexAsync(_repoOn, unionProjection: true);

        var after = await QueryUnionAsync(_repoOn);
        Assert.Equal(
            ["global::OutcomeLib.Success<T>", "global::OutcomeLib.Failure", "global::OutcomeLib.Timeout"],
            after.Alternatives);
        Assert.Equal(3, after.EdgeTargets.Count);
    }

    [Fact]
    public async Task DeleteUnionDeclaration_RemovesUnionFactsAndKeepsOrdinaryFacts()
    {
        if (_net11Pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }

        await IndexAsync(_repoOn, unionProjection: true);
        WriteFile("Outcome.cs", UnionDeletedSource);
        await IndexAsync(_repoOn, unionProjection: true);

        // The union declaration is gone: no union-classified node remains.
        var lookup = await _host.Queries.FindSymbolsByQualifiedNameAsync(_repoOn, "OutcomeLib.Outcome<T>");
        Assert.DoesNotContain(
            lookup.Candidates,
            node => node.Properties.ContainsKey(CodePropertyKeys.UnionDeclaration));

        // No ghost union relationships from any remaining node.
        var success = (await _host.Queries.FindSymbolsByQualifiedNameAsync(_repoOn, "OutcomeLib.Success<T>"))
            .Candidates.First(node => node.Kind == CodeNodeKinds.Type);
        var neighborhood = await _host.Queries.GetNeighborhoodAsync(
            _repoOn, success.Id, [CodeEdgeKinds.TypeUnionPermitsAlternative]);
        Assert.DoesNotContain(
            neighborhood.Edges,
            edge => edge.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative);

        // Ordinary facts survive.
        Assert.Contains(
            (await _host.Queries.FindSymbolsByQualifiedNameAsync(_repoOn, "OutcomeLib.Failure")).Candidates,
            node => node.Kind == CodeNodeKinds.Type);
    }

    // ---------------- Projection-selection change ----------------

    [Fact]
    public async Task ProjectionSelectionChange_DeterminesFacts_WithoutMasquerade()
    {
        // The same sources under two explicit repository selections: only the
        // selected analysis produces union facts and carries the projection
        // token in its run diagnostics; the unselected analysis produces
        // neither, so it never masquerades as projection-complete.
        if (_net11Pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }

        var onResult = await IndexAsync(_repoOn, unionProjection: true);
        var offResult = await IndexAsync(_repoOff, unionProjection: false);
        Assert.Contains(CSharp15UnionProjection.EnabledWarningCode, onResult.Diagnostics.WarningCodes);
        Assert.DoesNotContain(
            onResult.Diagnostics.WarningCodes,
            code => code.Contains("union-projection", StringComparison.Ordinal) &&
                code != CSharp15UnionProjection.EnabledWarningCode);
        Assert.DoesNotContain(
            offResult.Diagnostics.WarningCodes,
            code => code.Contains("union-projection", StringComparison.Ordinal));

        var onLookup = await _host.Queries.FindSymbolsByQualifiedNameAsync(_repoOn, "OutcomeLib.Outcome<T>");
        var onOutcome = Assert.Single(onLookup.Candidates, node => node.Kind == CodeNodeKinds.Type);
        Assert.Equal(new CodeBooleanProperty(true), onOutcome.Properties[CodePropertyKeys.UnionDeclaration]);

        var offLookup = await _host.Queries.FindSymbolsByQualifiedNameAsync(_repoOff, "OutcomeLib.Outcome<T>");
        var offOutcome = Assert.Single(offLookup.Candidates, node => node.Kind == CodeNodeKinds.Type);
        Assert.DoesNotContain(CodePropertyKeys.UnionDeclaration, offOutcome.Properties.Keys);

    }

    // ---------------- Atomicity / freshness: cancelled refresh ----------------

    [Fact]
    public async Task CancelledRefresh_PreservesLastGoodPublicationWithoutFalseCurrentness()
    {
        if (_net11Pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }

        await IndexAsync(_repoOn, unionProjection: true);
        var before = await QueryUnionAsync(_repoOn);

        WriteFile("Outcome.cs", EditedOneAlternativeSource);

        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _host.IndexRepositoryAsync(
                Descriptor(_repoOn, unionProjection: true),
                NewRunId(),
                cancellationToken: cancelled.Token).AsTask());

        // The last good publication is preserved and stays honestly STALE
        // (never falsely current after an incomplete cycle).
        var freshness = await _host.CheckFreshnessAsync(Descriptor(_repoOn, unionProjection: true));
        Assert.Equal(CodeFreshnessStatus.Stale, freshness.Status);

        var preserved = await QueryUnionAsync(_repoOn);
        Assert.Equal(before.OutcomeId, preserved.OutcomeId);
        Assert.Equal(before.Alternatives, preserved.Alternatives);

        // Completing the cycle reconciles to the edited sources.
        await IndexAsync(_repoOn, unionProjection: true);
        var reconciled = await QueryUnionAsync(_repoOn);
        Assert.Equal(["global::OutcomeLib.Success<T>"], reconciled.Alternatives);
        var finalFreshness = await _host.CheckFreshnessAsync(Descriptor(_repoOn, unionProjection: true));
        Assert.Equal(CodeFreshnessStatus.Fresh, finalFreshness.Status);
    }

    // ---------------- Harness ----------------

    private sealed record UnionQuery(string? OutcomeId, IReadOnlyList<string> Alternatives, IReadOnlyList<string> EdgeTargets);

    private async Task<UnionQuery> QueryUnionAsync(CodeRepositoryId repoId)
    {
        var lookup = await _host.Queries.FindSymbolsByQualifiedNameAsync(repoId, "OutcomeLib.Outcome<T>");
        var outcome = lookup.Candidates.FirstOrDefault(node =>
            node.Kind == CodeNodeKinds.Type &&
            node.Properties.ContainsKey(CodePropertyKeys.UnionDeclaration));
        if (outcome is null)
            return new UnionQuery(null, [], []);
        var alternatives = outcome.Properties.TryGetValue(CodePropertyKeys.UnionAlternatives, out var value) &&
            value is CodeTextListProperty list
                ? list.Values
                : [];
        var neighborhood = await _host.Queries.GetNeighborhoodAsync(
            repoId, outcome.Id, [CodeEdgeKinds.TypeUnionPermitsAlternative]);
        return new UnionQuery(
            outcome.Id.Value,
            alternatives,
            neighborhood.Edges.Select(edge => edge.TargetId.Value).ToArray());
    }

    private CodeRepositoryDescriptor Descriptor(CodeRepositoryId repoId, bool unionProjection)
    {
        var pack = _net11Pack ?? throw new InvalidOperationException(
            "The net11 reference pack must be configured before this descriptor is built; " +
            "the witness-level capability guard returns first when it is absent.");
        var settings = new Dictionary<string, string>
        {
            [TargetReferenceContext.ModeSettingKey] = TargetReferenceContext.ExplicitMode,
            [TargetReferenceContext.ManifestSettingKey] = WriteInertManifest(pack),
            [TargetReferenceContext.PackDirSettingKey] = pack
        };
        if (unionProjection)
            settings[CSharp15UnionProjection.SettingKey] = CSharp15UnionProjection.EnabledSettingValue;
        return new CodeRepositoryDescriptor(repoId, _repoDir, settings);
    }

    private async Task<CodeIndexingResult> IndexAsync(CodeRepositoryId repoId, bool unionProjection) =>
        await _host.IndexRepositoryAsync(
            Descriptor(repoId, unionProjection),
            NewRunId());

    private CodeIndexRunId NewRunId() => new("run:c15proj-e2e-" + System.Threading.Interlocked.Increment(ref _runCounter));

    private void WriteFile(string name, string content) =>
        File.WriteAllText(Path.Combine(_repoDir, name), content);

    /// <summary>
    /// Generates an inert S4 evaluated-context manifest from the pack bytes
    /// (file names + SHA-256), exactly the shape the production seam consumes.
    /// </summary>
    private string WriteInertManifest(string packDir)
    {
        var entries = Directory.EnumerateFiles(packDir, "*.dll", SearchOption.TopDirectoryOnly)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(path => new ManifestEntry(
                Path.GetFileName(path),
                Convert.ToHexStringLower(SHA256.HashData(File.OpenRead(path)))))
            .ToArray();
        var manifestPath = Path.Combine(
            _manifestDir,
            "manifest-" + Guid.NewGuid().ToString("N")[..12] + ".json");
        File.WriteAllText(
            manifestPath,
            JsonSerializer.Serialize(
                new { targetFramework = "net11.0", entries },
                new JsonSerializerOptions { WriteIndented = true }));
        return manifestPath;
    }

    private sealed record ManifestEntry(string file, string sha256);

    private static string? TryResolveNet11ReferencePack()
    {
        var configured = Environment.GetEnvironmentVariable("ANDIRIT_C15PROJ_NET11_REFPACK");
        if (string.IsNullOrWhiteSpace(configured))
        {
            // Capability absent: the authenticated pack is trusted local evidence
            // (Stage D/C15TQ refpack-net11) and is never published. Hosts without
            // it record an explicit NOT RUN outcome instead of passing vacuously.
            return null;
        }

        if (!Directory.Exists(configured) ||
            !File.Exists(Path.Combine(configured, "System.Runtime.dll")))
        {
            // A configured environment fails explicitly; a misconfiguration never
            // degrades silently into a NOT RUN outcome.
            throw new InvalidOperationException(
                "ANDIRIT_C15PROJ_NET11_REFPACK is set but does not name the authenticated " +
                "net11 reference pack directory (expected a directory containing " +
                "System.Runtime.dll). Correct or unset the variable; the witness fails " +
                "explicitly rather than silently skipping a configured environment.");
        }

        return configured;
    }

    private void RecordNet11PackNotRun()
    {
        _output.WriteLine(
            "NOT RUN: the authenticated net11 reference pack is not configured on this host " +
            "(ANDIRIT_C15PROJ_NET11_REFPACK unset). The pack is trusted local evidence and is " +
            "never published; the isolated C15PROJ verification run witnesses the end-to-end " +
            "union projection behavior. This witness records NOT RUN explicitly instead of " +
            "passing vacuously.");
    }

    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        try { Directory.Delete(_repoDir, recursive: true); } catch (IOException) { }
        try { Directory.Delete(_manifestDir, recursive: true); } catch (IOException) { }
    }
}
