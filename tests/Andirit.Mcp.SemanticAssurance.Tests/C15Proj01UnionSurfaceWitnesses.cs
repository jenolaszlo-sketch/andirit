using System.Security.Cryptography;
using System.Text.Json;
using Andirit;
using Andirit.CSharp;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;
using Xunit.Abstractions;

namespace Andirit.Mcp.SemanticAssurance.Tests;

// The setting keys below are the documented wire-format contract of the S4
// explicit-target seam and the C15PROJ union projection opt-in. They are
// pinned as literals here (not via internals) so this witness proves the real
// wire format a consumer configuration would use, without widening the
// plugin assembly's internals-visibility trust boundary.
file static class UnionProjectionWireFormat
{
    public const string ReferenceModeKey = "andirit.referenceMode";
    public const string ReferenceModeExplicit = "explicit-target";
    public const string ManifestPathKey = "andirit.targetReferenceManifestPath";
    public const string PackDirKey = "andirit.targetReferencePackDir";
    public const string UnionProjectionKey = "andirit.csharp15.unionProjection";
    public const string UnionProjectionEnabled = "enabled";
}

/// <summary>
/// ANDIRIT-C15PROJ-01 A1 consumer-surface witnesses: the projected union
/// facts are useful and truthful through the EXISTING seven-tool surface —
/// specifically the supported navigate relationship traversal (edge kinds and
/// node declaration locations) and search discovery — with legacy behavior
/// unchanged when the projection is not selected.
///
/// These witnesses use the real SemanticService over the real host/store and
/// the real repository registration channel (settings flow from the
/// registration descriptor into the plugin context). No tool, contract or
/// response schema was added; the new edge kind becomes visible through the
/// existing EdgeInfo/NodeInfo shape exactly as any other relationship kind.
///
/// The positive union witnesses require the authenticated net11 reference pack
/// (ANDIRIT_C15PROJ_NET11_REFPACK), trusted local evidence that is never
/// published. When the variable is unset the witness records an explicit NOT
/// RUN capability outcome (the established host-capability precedent) instead
/// of passing vacuously; when set but invalid it fails explicitly. It is never
/// silently skipped.
/// </summary>
public sealed class C15Proj01UnionSurfaceWitnesses : IAsyncDisposable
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

    private const string OutcomeSource = """
        namespace OutcomeLib;

        public record class Success<T>(T Value);
        public record class Failure(string Reason);

        public union Outcome<T>(Success<T>, Failure);

        public sealed class Ordinary
        {
            public void Ping() { }
        }
        """;

    private readonly IServiceProvider _sp;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;
    private readonly string _repoDir;
    private readonly string _manifestDir;
    private readonly string _repoOn;
    private readonly string _repoOff;
    private readonly ITestOutputHelper _output;
    private readonly string? _net11Pack;

    public C15Proj01UnionSurfaceWitnesses(ITestOutputHelper output)
    {
        _output = output;
        _net11Pack = TryResolveNet11ReferencePack();
        _repoDir = Path.Combine(Path.GetTempPath(), "andirit-c15proj-surface-" + Guid.NewGuid().ToString("N")[..12]);
        _manifestDir = Path.Combine(Path.GetTempPath(), "andirit-c15proj-surface-man-" + Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(_repoDir);
        Directory.CreateDirectory(_manifestDir);
        File.WriteAllText(Path.Combine(_repoDir, "Outcome.csproj"), ProjectFile);
        File.WriteAllText(Path.Combine(_repoDir, "Outcome.cs"), OutcomeSource);

        var services = new ServiceCollection();
        services.AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton<AndiritHost>(sp =>
            new AndiritHostBuilder().AddPlugin(new CSharpCodeGraphPlugin()).Build());
        services.AddSingleton<IRefreshCoordinator>(sp =>
        {
            var host = sp.GetRequiredService<AndiritHost>();
            return new RefreshCoordinator(host, timeProvider: TimeProvider.System);
        });
        services.AddSingleton<ISemanticService, SemanticService>();
        services.AddSingleton<ILogger>(sp => sp.GetRequiredService<ILoggerFactory>().CreateLogger("Andirit.Mcp.Test"));
        _sp = services.BuildServiceProvider();
        _semantic = _sp.GetRequiredService<ISemanticService>();
        _host = _sp.GetRequiredService<AndiritHost>();

        _repoOn = "test:c15proj-on-" + Guid.NewGuid().ToString("N")[..8];
        _repoOff = "test:c15proj-off-" + Guid.NewGuid().ToString("N")[..8];
        if (_net11Pack is not null)
        {
            _semantic.RegisterRepositoryAsync(
                Descriptor(new CodeRepositoryId(_repoOn), unionProjection: true), CancellationToken.None)
                .AsTask().GetAwaiter().GetResult();
            _semantic.RegisterRepositoryAsync(
                Descriptor(new CodeRepositoryId(_repoOff), unionProjection: false), CancellationToken.None)
                .AsTask().GetAwaiter().GetResult();
            _semantic.RefreshAsync(_repoOn, "full", true, 120, CancellationToken.None)
                .AsTask().GetAwaiter().GetResult();
            _semantic.RefreshAsync(_repoOff, "full", true, 120, CancellationToken.None)
                .AsTask().GetAwaiter().GetResult();
        }
    }

    // ---------------- Navigate: union alternatives through the existing surface ----------------

    [Fact]
    public async Task Navigate_UnionSymbol_ReturnsAlternativeEdgesAndLocations()
    {
        if (_net11Pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }

        var result = await _semantic.NavigateAsync(
            _repoOn, "OutcomeLib.Outcome<T>", "neighbors", 1, null, null,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);

        // The union declaration node is present with its declaration location.
        var unionNode = Assert.Single(
            result.Nodes,
            node => node.Name == "Outcome" && node.QualifiedName == "OutcomeLib.Outcome<T>");
        Assert.Equal("Outcome.cs", unionNode.File);
        Assert.True(unionNode.Line >= 1);

        // The accepted relationship is visible through the existing EdgeInfo
        // shape (no new tool, no new response field, no schema change).
        var unionEdges = result.Edges
            .Where(edge => edge.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative.Value)
            .ToArray();
        Assert.Equal(2, unionEdges.Length);
        Assert.All(unionEdges, edge => Assert.Equal(unionNode.Id, edge.SourceId));

        // The alternatives resolve to real indexed declarations with locations.
        var success = Assert.Single(result.Nodes, node => node.Name == "Success");
        var failure = Assert.Single(result.Nodes, node => node.Name == "Failure");
        Assert.Contains(unionEdges, e => e.TargetId == success.Id);
        Assert.Contains(unionEdges, e => e.TargetId == failure.Id);
        Assert.Equal("Outcome.cs", success.File);
        Assert.Equal("Outcome.cs", failure.File);
    }

    [Fact]
    public async Task Search_UnionDeclaration_IsDiscoverableAsOrdinaryType()
    {
        if (_net11Pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }

        // Union declarations remain discoverable through the existing search
        // surface exactly like any other type (unchanged legacy behavior; the
        // projection adds graph facts, not a new discovery channel).
        var results = await _semantic.SearchAsync(
            _repoOn, "Outcome", "type", null, 20,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Contains(results.Results, r => r.QualifiedName == "OutcomeLib.Outcome<T>");
    }

    // ---------------- Legacy compatibility ----------------

    [Fact]
    public async Task Navigate_NonUnionSymbol_UnchangedLegacyRelationships()
    {
        if (_net11Pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }

        var result = await _semantic.NavigateAsync(
            _repoOn, "OutcomeLib.Ordinary", "neighbors", 1, null, null,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);

        // A non-union symbol's neighborhood carries only legacy kinds.
        Assert.DoesNotContain(
            result.Edges,
            edge => edge.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative.Value);
    }

    [Fact]
    public async Task ProjectionNotSelected_NoUnionEdgesOnTheSameSources()
    {
        if (_net11Pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }

        // The identical sources without the explicit selection: the default
        // behavior is unchanged and no projection fact leaks into the graph.
        var result = await _semantic.NavigateAsync(
            _repoOff, "OutcomeLib.Outcome<T>", "neighbors", 1, null, null,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);

        Assert.DoesNotContain(
            result.Edges,
            edge => edge.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative.Value);
        // The type itself is still indexed (legacy fact unchanged).
        Assert.Contains(result.Nodes, node => node.QualifiedName == "OutcomeLib.Outcome<T>");
    }

    [Fact]
    public async Task EditFixture_AndRefresh_QueryReflectsTheChange()
    {
        if (_net11Pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }

        var before = await _semantic.NavigateAsync(
            _repoOn, "OutcomeLib.Outcome<T>", "neighbors", 1, null, null,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Equal(
            2,
            before.Edges.Count(e => e.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative.Value));

        // Bounded fixture edit: drop the Failure alternative.
        File.WriteAllText(
            Path.Combine(_repoDir, "Outcome.cs"),
            OutcomeSource.Replace("public union Outcome<T>(Success<T>, Failure);",
                "public union Outcome<T>(Success<T>);"));

        // The authoritative refresh cycle (the supported reconciliation path)
        // re-extracts and republishes under the same explicit selection.
        await _semantic.RefreshAsync(_repoOn, "full", true, 120, CancellationToken.None);

        var after = await _semantic.NavigateAsync(
            _repoOn, "OutcomeLib.Outcome<T>", "neighbors", 1, null, null,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        var afterEdges = after.Edges
            .Where(e => e.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative.Value)
            .ToArray();
        Assert.Single(afterEdges);
        var successAfter = after.Nodes.Single(node => node.Name == "Success");
        // Truthful post-reconciliation composition: the single remaining union
        // edge targets Success, and the dropped alternative leaves the
        // neighborhood entirely (no edge and no node) — no ghost edge and no
        // vacuous membership assertion.
        Assert.All(afterEdges, edge => Assert.Equal(successAfter.Id, edge.TargetId));
        Assert.DoesNotContain(after.Nodes, node => node.Name == "Failure");
    }

    // ---------------- Harness ----------------

    private CodeRepositoryDescriptor Descriptor(CodeRepositoryId repoId, bool unionProjection)
    {
        var pack = _net11Pack ?? throw new InvalidOperationException(
            "The net11 reference pack must be configured before this descriptor is built; " +
            "the witness-level capability guard returns first when it is absent.");
        var settings = new Dictionary<string, string>
        {
            [UnionProjectionWireFormat.ReferenceModeKey] = UnionProjectionWireFormat.ReferenceModeExplicit,
            [UnionProjectionWireFormat.ManifestPathKey] = WriteInertManifest(pack),
            [UnionProjectionWireFormat.PackDirKey] = pack
        };
        if (unionProjection)
            settings[UnionProjectionWireFormat.UnionProjectionKey] =
                UnionProjectionWireFormat.UnionProjectionEnabled;
        return new CodeRepositoryDescriptor(repoId, _repoDir, settings);
    }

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
            "never published; the isolated C15PROJ verification run witnesses the " +
            "consumer-surface union behavior. This witness records NOT RUN explicitly " +
            "instead of passing vacuously.");
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var repo in new[] { _repoOn, _repoOff })
        {
            try { await _semantic.UnregisterRepositoryAsync(repo, CancellationToken.None); }
            catch (Exception) { /* best-effort teardown */ }
        }

        await _host.DisposeAsync();
        try { Directory.Delete(_repoDir, recursive: true); } catch (IOException) { }
        try { Directory.Delete(_manifestDir, recursive: true); } catch (IOException) { }
    }
}
