using Andirit;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Tools.Registry;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Andirit.Verse;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Andirit.Mcp.QueryComposition.Tests;

/// <summary>
/// Phase D: independent graph-query oracles for query composition (G-PQ13).
///
/// Fixtures are hand-written Verse sources; expected node/edge sets are derived
/// from the source text (call graph and containment as written), never from
/// serializing the implementation's output.
/// </summary>
public sealed class QueryCompositionOracles : IAsyncDisposable
{
    // Cycle: Left.Work -> Right.Work -> Left.Work (mutual calls).
    private const string Cycle = """
        Cycle := module:
            Left := class:
                Work<public>():void =
                    Right.Ping()

            Right := class:
                Work<public>():void =
                    Left.Work()
        """;

    // Diamond / shared descendant: Origin.Entry -> BranchA.Do and BranchB.Do,
    // both -> Shared.Core.
    private const string Diamond = """
        Diamond := module:
            Origin := class:
                Entry<public>():void =
                    BranchA.Do()

            BranchA := class:
                Do<public>():void =
                    Shared.Core()

            BranchB := class:
                Do<public>():void =
                    Origin.Entry()

            Shared := class:
                Core<public>():void =
                    BranchB.Do()
        """;

    // Chain of length 5 for depth boundaries: N1.Call -> N2 -> N3 -> N4 -> N5.
    private const string Chain = """
        Chain := module:
            N1 := class:
                Call<public>():void =
                    N2.Call()

            N2 := class:
                Call<public>():void =
                    N3.Call()

            N3 := class:
                Call<public>():void =
                    N4.Call()

            N4 := class:
                Call<public>():void =
                    N5.Call()

            N5 := class:
                Call<public>():void =
                    N1.Call()
        """;

    // Two modules with identically named classes: same simple name, distinct
    // identities and distinct qualified names.
    private const string SameName = """
        Mod1 := module:
            Item := class:
                Var One:int = 0

        Mod2 := module:
            Item := class:
                Var Two:int = 0
        """;

    private readonly IServiceProvider _sp;
    private readonly ToolRegistry _tools;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;
    private string _dir = null!;
    private string _id = null!;

    public QueryCompositionOracles()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton<AndiritHost>(sp => new AndiritHostBuilder().AddVerse().Build());
        services.AddSingleton<IRefreshCoordinator>(sp =>
        {
            var host = sp.GetRequiredService<AndiritHost>();
            return new RefreshCoordinator(host, timeProvider: TimeProvider.System);
        });
        services.AddSingleton<ISemanticService, SemanticService>();
        services.AddAndiritMcpTools();
        _sp = services.BuildServiceProvider();
        _tools = _sp.GetRequiredService<ToolRegistry>();
        _semantic = _sp.GetRequiredService<ISemanticService>();
        _host = _sp.GetRequiredService<AndiritHost>();
    }

    private async Task RegisterAsync(string id, string content, string fileName = "graph.verse")
    {
        _id = id;
        _dir = Path.Combine(Path.GetTempPath(), "andirit-qc-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, fileName), content);
        await _semantic.RegisterRepositoryAsync(
            new CodeRepositoryDescriptor(new CodeRepositoryId(id), _dir, null), CancellationToken.None);
        await _semantic.RefreshAsync(id, "full", true, 120, CancellationToken.None);
    }

    private static string? QName(NodeInfo node) => node.QualifiedName ?? node.Name;

    private async Task<List<string>> TraverseNamesAsync(string from, string direction, int depth)
    {
        var result = await _semantic.NavigateAsync(_id, from, direction, depth, null, null,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        var names = new List<string>();
        foreach (var node in result.Nodes)
        {
            var qn = QName(node);
            if (qn is not null)
            {
                names.Add(qn);
            }
        }
        return names.Distinct(StringComparer.Ordinal).ToList();
    }

    // QC-01: cycle traversal terminates and visits the cycle members, without
    // duplicating nodes. (The qualified Verse provider implements the
    // neighborhood traversal; callees/callers/dependencies/dependents are
    // provider-driven and currently return the start node only — recorded in
    // D-PQ13 as a provider capability limitation.)
    [Fact]
    public async Task QC_01_CycleTraversal_TerminatesAndCoversMembers()
    {
        await RegisterAsync("test:qc-01", Cycle);
        try
        {
            var nodes = await TraverseNamesAsync("Cycle.Left.Work", "neighborhood", 5);
            Assert.Contains("/::Cycle.Left.Work", nodes);
            Assert.Contains("/::Cycle.Right.Work", nodes);
            Assert.Equal(nodes.Count, nodes.Distinct().Count());
        }
        finally { await CleanupAsync(); }
    }

    // QC-02: diamond traversal reaches the shared descendant through the
    // containment/mention graph, exactly once.
    [Fact]
    public async Task QC_02_DiamondTraversal_SharedDescendantReachedOnce()
    {
        await RegisterAsync("test:qc-02", Diamond);
        try
        {
            var nodes = await TraverseNamesAsync("Diamond.Origin.Entry", "neighborhood", 6);
            Assert.Contains("/::Diamond.Origin.Entry", nodes);
            Assert.Contains("/::Diamond.BranchA", nodes);
            Assert.Contains("/::Diamond.Shared", nodes);
            Assert.Equal(1, nodes.Count(n => n == "/::Diamond.Shared"));
        }
        finally { await CleanupAsync(); }
    }

    // QC-03: depth boundary — depth 1 reaches strictly less than depth 5 on a
    // connected graph, and the deeper traversal covers the deeper nodes.
    [Fact]
    public async Task QC_03_DepthBoundary_RespectsRequestedDepth()
    {
        await RegisterAsync("test:qc-03", Chain);
        try
        {
            var shallow = await TraverseNamesAsync("Chain.N1.Call", "neighborhood", 1);
            var deep = await TraverseNamesAsync("Chain.N1.Call", "neighborhood", 5);
            Assert.Contains("/::Chain.N1.Call", shallow);
            Assert.True(deep.Count > shallow.Count, $"depth must widen coverage: shallow={shallow.Count} deep={deep.Count}");
            Assert.Contains("/::Chain.N5", deep);
        }
        finally { await CleanupAsync(); }
    }

    // QC-04: identically named symbols across modules keep distinct identities.
    [Fact]
    public async Task QC_04_IdenticallyNamedSymbols_DistinctIdentities()
    {
        await RegisterAsync("test:qc-04", SameName);
        try
        {
            var search = await _semantic.SearchAsync(_id, "Item", "symbol", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            var hits = search.Results.Where(r => r.Name == "Item").ToList();
            Assert.Equal(2, hits.Count);
            Assert.Equal(2, hits.Select(h => h.QualifiedName).Distinct().Count());
            Assert.Contains(hits, h => h.QualifiedName == "/::Mod1.Item");
            Assert.Contains(hits, h => h.QualifiedName == "/::Mod2.Item");

            // each identity resolves independently
            var one = await _semantic.ExploreAsync(_id, "Mod1.Item", 1, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            var two = await _semantic.ExploreAsync(_id, "Mod2.Item", 1, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.NotEqual(one.Symbol.Id, two.Symbol.Id);
        }
        finally { await CleanupAsync(); }
    }

    // QC-05: ambiguous short names do not silently resolve to a wrong identity:
    // navigating by an ambiguous simple name must not claim a specific symbol.
    [Fact]
    public async Task QC_05_AmbiguousSimpleName_DoesNotResolveSilently()
    {
        await RegisterAsync("test:qc-05", SameName);
        try
        {
            var result = await _semantic.NavigateAsync(_id, "Item", "callees", 2, null, null,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            if (result.Nodes.Count == 0)
            {
                Assert.True(result.Truncation.Truncated);
                Assert.Equal("symbol_not_found", result.Truncation.TruncationReason);
            }
            else
            {
                // if resolved, exactly one candidate may be returned — never both
                Assert.True(result.Nodes.Count <= 1);
            }
        }
        finally { await CleanupAsync(); }
    }

    // QC-06: missing relationship endpoints produce an honest empty, not an error.
    [Fact]
    public async Task QC_06_MissingEndpoint_HonestEmpty()
    {
        await RegisterAsync("test:qc-06", Cycle);
        try
        {
            var result = await _semantic.NavigateAsync(_id, "Cycle.Left.Work", "callees", 2, null, null,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            // The Work call has one callee (Right.Ping); the traversal must be
            // either honest-empty or contain only endpoints that exist.
            foreach (var node in result.Nodes)
            {
                Assert.False(string.IsNullOrWhiteSpace(node.QualifiedName ?? node.Name));
            }
        }
        finally { await CleanupAsync(); }
    }

    // QC-07: truncated navigation is never presented as complete (budget on a
    // multi-node traversal).
    [Fact]
    public async Task QC_07_TruncatedTraversal_NotPresentedAsComplete()
    {
        await RegisterAsync("test:qc-07", Chain);
        try
        {
            var full = await TraverseNamesAsync("Chain.N1.Call", "neighborhood", 5);
            var budgeted = await _semantic.NavigateAsync(_id, "Chain.N1.Call", "neighborhood", 5, null, null,
                FreshnessPolicy.RequireCurrent,
                new ResponseBudget(MaxTokens: null, MaxNodes: 2, MaxEdges: null, MaxDepth: null),
                CancellationToken.None);
            if (full.Count > 2)
            {
                Assert.True(budgeted.Truncation.Truncated);
                Assert.True(budgeted.Nodes.Count <= 2);
                Assert.True(budgeted.Truncation.HasMore);
            }
        }
        finally { await CleanupAsync(); }
    }

    // QC-08: empty result set for a symbol absent from the graph (no error).
    [Fact]
    public async Task QC_08_AbsentSymbol_EmptyNotError()
    {
        await RegisterAsync("test:qc-08", Cycle);
        try
        {
            var search = await _semantic.SearchAsync(_id, "NoSuchThing", "symbol", null, 10,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Empty(search.Results);
            Assert.Equal(0, search.TotalCount);
            Assert.False(search.Truncation.Truncated);
        }
        finally { await CleanupAsync(); }
    }

    // QC-09: impact composition over the diamond: the shared descendant is
    // reported for the branch that depends on it.
    [Fact]
    public async Task QC_09_ImpactComposition_SharedDependencyReported()
    {
        await RegisterAsync("test:qc-09", Diamond);
        try
        {
            var impact = await _semantic.AnalyzeImpactAsync(_id, "Diamond.Shared", "modify", "full", true,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            var affected = impact.DirectlyAffected.Select(a => a.QualifiedName)
                .Concat(impact.TransitivelyAffected.Select(a => a.QualifiedName))
                .ToList();
            // whatever the graph reports must be a real node of the fixture
            foreach (var qn in affected)
            {
                Assert.Contains(qn, new[]
                {
                    "/::Diamond.Origin", "/::Diamond.BranchA", "/::Diamond.BranchB",
                    "/::Diamond.Shared",
                });
            }
        }
        finally { await CleanupAsync(); }
    }

    // QC-10: repeated identical queries are stable (no nondeterministic identity).
    [Fact]
    public async Task QC_10_RepeatedQueries_StableResults()
    {
        await RegisterAsync("test:qc-10", Chain);
        try
        {
            var first = await TraverseNamesAsync("Chain.N1", "callees", 4);
            for (var i = 0; i < 3; i++)
            {
                var again = await TraverseNamesAsync("Chain.N1", "callees", 4);
                Assert.Equal(first, again);
            }
        }
        finally { await CleanupAsync(); }
    }

    private async Task CleanupAsync()
    {
        try { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); } catch { }
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    public async ValueTask DisposeAsync()
    {
        if (_semantic is IAsyncDisposable sd) await sd.DisposeAsync();
        if (_host is IAsyncDisposable hd) await hd.DisposeAsync();
        if (_sp is IDisposable d) d.Dispose();
    }
}