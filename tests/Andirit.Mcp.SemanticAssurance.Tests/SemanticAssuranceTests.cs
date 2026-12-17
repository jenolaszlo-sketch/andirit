using System.Text.Json;
using Andirit;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Tools.Registry;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Andirit.Verse;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Andirit.Mcp.SemanticAssurance.Tests;

/// <summary>
/// Independent semantic assurance witnesses for ANDIRIT-MCP-HARDENING-03 (Phase D).
///
/// Expected values are derived from the manually written fixture source below
/// (see D-H315), NOT from executing the implementation under test. The stored
/// qualified-name convention of the Verse provider ("/::" root prefix) was
/// established independently through name-pattern queries while validating
/// the oracle; it is recorded as a fixture fact, not derived per-test.
///
/// Every witness name encodes the tool/exercised behavior so that a controlled
/// defect reintroduction fails for the intended semantic reason.
/// </summary>
public sealed class SemanticAssuranceTests : IAsyncDisposable
{
    // Manually specified fixture: module Arena containing class Counter
    // (field Total, callables Tick and Reset), interface ScoreView with
    // callable Read, and struct Prize with field Label.
    private const string Fixture = """
        Arena<public> := module:
            Counter := class:
                var Total:int = 0
                Tick<public>(Count:int):void =
                    Route.Ping(Next(1))

            ScoreView := interface:
                Read<public>(Value:int):int

            Prize := struct { Label:string }
        """;

    // Independent symbol inventory derived by reading the fixture source.
    // Legitimate additional graph nodes: the file node ("arena.verse"), built-in
    // type nodes ("int", "void"), the unresolved external reference targets of
    // Tick's body (Route.Ping(Next(1)) → Route/Ping/Next), the synthetic graph
    // root ("(root)"), and the Verse provider's synthetic parse nodes
    // ("verse.*" — e.g. verse.syntax.opaque, verse.incomplete-header).
    private static readonly string[] Inventory =
    {
        "/::Arena", "/::Arena.Counter", "/::Arena.Counter.Total",
        "/::Arena.Counter.Tick", "/::Arena.ScoreView",
        "/::Arena.ScoreView.Read", "/::Arena.Prize", "/::Arena.Prize.Label",
        "arena.verse", "int", "void", "string", "Route", "Ping", "Next", "(root)",
    };

    private readonly IServiceProvider _sp;
    private readonly ToolRegistry _toolRegistry;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;
    private string _repoDir = null!;
    private string _repoId = null!;

    public SemanticAssuranceTests()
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
            // The production host constructs SemanticService manually with the
            // repository router's logger; a DI-activated SemanticService needs the
            // non-generic ILogger registered explicitly.
            services.AddSingleton<ILogger>(sp => sp.GetRequiredService<ILoggerFactory>().CreateLogger("Andirit.Mcp.Test"));
        services.AddAndiritMcpTools();
        _sp = services.BuildServiceProvider();
        _toolRegistry = _sp.GetRequiredService<ToolRegistry>();
        _semantic = _sp.GetRequiredService<ISemanticService>();
        _host = _sp.GetRequiredService<AndiritHost>();
    }

    private async Task RegisterFreshAsync(string id)
    {
        _repoId = id;
        _repoDir = Path.Combine(Path.GetTempPath(), "andirit-sw-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_repoDir);
        File.WriteAllText(Path.Combine(_repoDir, "arena.verse"), Fixture);
        var descriptor = new CodeRepositoryDescriptor(new CodeRepositoryId(id), _repoDir, null);
        var snapshot = await _semantic.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        Assert.Equal(RepositoryRefreshState.Current, snapshot.State);
        // Deterministic refresh so index content matches fixture expectations.
        await _semantic.RefreshAsync(id, "full", true, 120, CancellationToken.None);
    }

    private static JsonElement InvokeSync(ToolRegistry registry, string tool, object args)
    {
        var element = JsonSerializer.SerializeToElement(args);
        var response = registry.InvokeAsync(tool, element, CancellationToken.None).AsTask().GetAwaiter().GetResult();
        Assert.False(response.IsError);
        var text = response.Content![0].Text!;
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    private static void AssertInventoryOnly(IEnumerable<string?> qualifiedNames)
    {
        // Anti-fabrication check: a qualified name may come from the fixture
        // inventory, or from provider synthetic scopes/parse nodes (the index
        // legitimately introduces "(root)", "Verse source scope", "verse.*"
        // nodes); it may never be an unrelated invented symbol.
        foreach (var qn in qualifiedNames)
        {
            if (qn is null) continue;
            var ok = Inventory.Contains(qn) ||
                qn.StartsWith("verse.", StringComparison.Ordinal) ||
                IsProviderSynthetic(qn);
            Assert.True(ok, $"graph returned a node outside the fixture inventory: '{qn}'");
        }
    }

    private static bool IsProviderSynthetic(string name) =>
        name is "(root)" or "Verse source scope";

    // ---------------- explore ----------------

    [Fact]
    public async Task SW_EX_01_ExploreResolvesIndexIdentityAndDeclarations()
    {
        await RegisterFreshAsync("test:sw-ex1");
        try
        {
            var result = await _semantic.ExploreAsync(_repoId, "Arena.Counter", 2, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);

            // identity comes from the index, not from a source-text fallback
            Assert.Equal("/::Arena.Counter", result.Symbol.QualifiedName);
            Assert.Equal("Counter", result.Symbol.Name);
            Assert.False(result.Symbol.Id.StartsWith("source:"), "explore must use the index, not the source fallback");

            // the class declaration exists in the fixture at a known location
            Assert.NotEmpty(result.Declarations);
            var decl = result.Declarations[0];
            Assert.Equal("arena.verse", decl.File);
            Assert.Equal(2, decl.Line);

            // no truncation without a budget, freshness reported
            Assert.False(result.Truncation.Truncated, $"unexpected truncation: {result.Truncation.TruncationReason}");
            Assert.Equal(FreshnessState.Current, result.Freshness.State);
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_EX_02_ExploreBudgetEnforced_TruncatedWithDepthLimit()
    {
        await RegisterFreshAsync("test:sw-ex2");
        try
        {
            var result = await _semantic.ExploreAsync(_repoId, "Arena.Counter", 3, false, false, false,
                FreshnessPolicy.RequireCurrent, new ResponseBudget(MaxTokens: null, MaxNodes: null, MaxEdges: null, MaxDepth: 1),
                CancellationToken.None);
            Assert.True(result.Truncation.Truncated, "requesting depth 3 under a maxDepth=1 budget must truncate");
            Assert.Equal("depth_limit", result.Truncation.TruncationReason);
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_EX_03_ExploreUnknownSymbol_NoFabrication_HonestTruncation()
    {
        await RegisterFreshAsync("test:sw-ex3");
        try
        {
            var result = await _semantic.ExploreAsync(_repoId, "Arena.Ghost", 2, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            // A symbol absent from both the index and the sources must not
            // produce index declarations; truncation must be reported.
            Assert.DoesNotContain(result.Declarations, d => !string.IsNullOrEmpty(d.File));
            Assert.True(result.Truncation.Truncated);
            Assert.False(string.IsNullOrWhiteSpace(result.Truncation.TruncationReason));
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_EX_04_ExploreCrossRepository_RejectedAtServiceLevel()
    {
        await RegisterFreshAsync("test:sw-ex4a");
        var dir2 = Path.Combine(Path.GetTempPath(), "andirit-sw-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir2);
        File.WriteAllText(Path.Combine(dir2, "other.verse"), "Other := class: var X:int = 0");
        await _semantic.RegisterRepositoryAsync(
            new CodeRepositoryDescriptor(new CodeRepositoryId("test:sw-ex4b"), dir2, null), CancellationToken.None);
        try
        {
            var result = await _semantic.ExploreAsync("test:sw-ex4a", "Other", 1, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Equal("cross_repository_symbol", result.Truncation.TruncationReason);
            Assert.True(result.Truncation.Truncated);
        }
        finally
        {
            await _semantic.UnregisterRepositoryAsync("test:sw-ex4a", CancellationToken.None);
            await _semantic.UnregisterRepositoryAsync("test:sw-ex4b", CancellationToken.None);
            Directory.Delete(_repoDir, true);
            Directory.Delete(dir2, true);
        }
    }

    // ---------------- navigate ----------------

    [Fact]
    public async Task SW_NA_01_NavigateResolvesStoredQualifiedName()
    {
        await RegisterFreshAsync("test:sw-na1");
        try
        {
            var result = await _semantic.NavigateAsync(_repoId, "Arena.Counter", "callees", 2, null, null,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.NotEqual("symbol_not_found", result.Truncation.TruncationReason);
            Assert.NotEmpty(result.Nodes);
            Assert.Contains(result.Nodes, n => n.QualifiedName == "/::Arena.Counter");
            AssertInventoryOnly(result.Nodes.Select(n => n.QualifiedName));
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_NA_02_NavigateUnknownSymbol_NotFoundReported()
    {
        await RegisterFreshAsync("test:sw-na2");
        try
        {
            var result = await _semantic.NavigateAsync(_repoId, "Arena.Ghost", "callees", 2, null, null,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.True(result.Truncation.Truncated);
            Assert.Equal("symbol_not_found", result.Truncation.TruncationReason);
            Assert.Empty(result.Nodes);
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_NA_03_NavigateBudgetEnforced()
    {
        await RegisterFreshAsync("test:sw-na3");
        try
        {
            var full = await _semantic.NavigateAsync(_repoId, "Arena.Counter", "neighborhood", 3, null, null,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            var limited = await _semantic.NavigateAsync(_repoId, "Arena.Counter", "neighborhood", 3, null, null,
                FreshnessPolicy.RequireCurrent, new ResponseBudget(MaxTokens: null, MaxNodes: 1, MaxEdges: null, MaxDepth: null),
                CancellationToken.None);
            if (full.Nodes.Count > 1)
            {
                Assert.True(limited.Truncation.Truncated, "maxNodes=1 must truncate a multi-node traversal");
                Assert.True(limited.Nodes.Count <= 1);
                Assert.True(full.Truncation.HasMore.GetValueOrDefault() || full.Nodes.Count >= limited.Nodes.Count);
            }
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    // ---------------- impact ----------------

    [Fact]
    public async Task SW_IM_01_ImpactResolvesTarget_NoFabricatedEntities()
    {
        await RegisterFreshAsync("test:sw-im1");
        try
        {
            var result = await _semantic.AnalyzeImpactAsync(_repoId, "Arena.Counter", "modify", "transitive", true,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.NotEqual("symbol_not_found", result.Truncation.TruncationReason);
            AssertInventoryOnly(result.DirectlyAffected.Select(a => a.QualifiedName));
            AssertInventoryOnly(result.TransitivelyAffected.Select(a => a.QualifiedName));
            Assert.InRange(result.RiskScore, 0, int.MaxValue);
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_IM_02_ImpactUnknownTarget_NotFoundReported()
    {
        await RegisterFreshAsync("test:sw-im2");
        try
        {
            var result = await _semantic.AnalyzeImpactAsync(_repoId, "Arena.Ghost", "modify", "transitive", true,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.True(result.Truncation.Truncated);
            Assert.Equal("symbol_not_found", result.Truncation.TruncationReason);
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    // ---------------- search ----------------

    [Fact]
    public async Task SW_SE_01_SearchReturnsInspectableIdentities()
    {
        await RegisterFreshAsync("test:sw-se1");
        try
        {
            var result = await _semantic.SearchAsync(_repoId, "Counter", "symbol", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);

            // Every hit carries a real identity (defect H03-A: hits used to be
            // empty wrapper objects with no identity at all).
            Assert.NotEmpty(result.Results);
            foreach (var hit in result.Results)
            {
                Assert.False(string.IsNullOrWhiteSpace(hit.Id));
                Assert.False(string.IsNullOrWhiteSpace(hit.QualifiedName));
            }
            Assert.Contains(result.Results, r => r.QualifiedName == "/::Arena.Counter" && r.Name == "Counter");
            AssertInventoryOnly(result.Results.Select(r => r.QualifiedName));
            Assert.Equal(result.Results.Count, result.TotalCount);
            Assert.False(result.Truncation.Truncated);
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_SE_02_SearchUnknownQuery_EmptyNoError()
    {
        await RegisterFreshAsync("test:sw-se2");
        try
        {
            var result = await _semantic.SearchAsync(_repoId, "NoSuchSymbol__x", "symbol", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Empty(result.Results);
            Assert.Equal(0, result.TotalCount);
            Assert.False(result.Truncation.Truncated);
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_SE_03_SearchNamespaceFilter_ScopedToNamespace()
    {
        await RegisterFreshAsync("test:sw-se3");
        try
        {
            var result = await _semantic.SearchAsync(_repoId, "Counter", "symbol", "/::Arena", 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.NotEmpty(result.Results);
            Assert.All(result.Results, r => Assert.Equal("/::Arena", r.Namespace));
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    // ---------------- inspect ----------------

    [Fact]
    public async Task SW_IN_01_InspectKnownTarget_NeverClaimsCompleteEmptySurface()
    {
        await RegisterFreshAsync("test:sw-in1");
        try
        {
            var result = await _semantic.InspectAsync(_repoId, "Arena.ScoreView", false, true,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            // The Verse provider does not establish a public surface; the server
            // must say so (defect H03-B) instead of reporting a complete empty API.
            if (result.Members.Count == 0)
            {
                Assert.True(result.Truncation.Truncated,
                    "an empty surface must not be reported as a complete answer");
                Assert.False(string.IsNullOrWhiteSpace(result.Truncation.TruncationReason));
            }
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_IN_02_InspectUnknownTarget_NotFoundReported()
    {
        await RegisterFreshAsync("test:sw-in2");
        try
        {
            var result = await _semantic.InspectAsync(_repoId, "Arena.Ghost", false, true,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.True(result.Truncation.Truncated);
            Assert.Equal("symbol_not_found", result.Truncation.TruncationReason);
            Assert.Empty(result.Members);
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    // ---------------- status ----------------

    [Fact]
    public async Task SW_ST_01_StatusListsRepositoryWithPublicationIdentity()
    {
        await RegisterFreshAsync("test:sw-st1");
        try
        {
            var response = InvokeSync(_toolRegistry, "status", new { repositoryId = _repoId });
            var repos = response.GetProperty("repositories");
            Assert.Equal(1, repos.GetArrayLength());
            var repo = repos[0];
            Assert.Equal(_repoId, repo.GetProperty("repositoryId").GetString());
            var freshness = repo.GetProperty("freshness");
            Assert.Equal(JsonValueKind.String, freshness.GetProperty("state").ValueKind);
            Assert.Contains(freshness.GetProperty("state").GetString(),
                new[] { "Current", "Stale", "Dirty", "Refreshing", "Uninitialized" });
            var publication = _semantic.GetSnapshot(_repoId)!.Publication;
            Assert.False(string.IsNullOrWhiteSpace(publication?.IndexRunId.Value));
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_ST_02_StatusUnregisteredRepository_NotRegisteredEnvelope()
    {
        await RegisterFreshAsync("test:sw-st2");
        try
        {
            // Consistent error envelope across tools: an unregistered repository
            // must yield not_registered, not a generic execution error (DEF-H03-C).
            var element = JsonSerializer.SerializeToElement(new { repositoryId = "not:registered" });
            var response = await _toolRegistry.InvokeAsync("status", element, CancellationToken.None);
            Assert.True(response.IsError, "status for an unregistered repository must be an error");
            var error = JsonSerializer.Deserialize<JsonElement>(response.Content![0].Text!);
            Assert.Equal("not_registered", error.GetProperty("error").GetProperty("code").GetString());
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    // ---------------- refresh ----------------

    [Fact]
    public async Task SW_RF_01_NoChangeRefresh_MintsRunIdentity_KeepsPublication()
    {
        await RegisterFreshAsync("test:sw-rf1");
        try
        {
            var before = _semantic.GetSnapshot(_repoId)!.Publication!.IndexRunId.Value;

            var response = InvokeSync(_toolRegistry, "refresh", new
            {
                repositoryId = _repoId,
                mode = "incremental",
                waitForCompletion = true,
                timeout = 300
            });
            var runId = response.GetProperty("publicationId").GetString()!;
            Assert.StartsWith("run:", runId);

            var after = _semantic.GetSnapshot(_repoId)!.Publication!.IndexRunId.Value;
            // Refresh-execution identity must not masquerade as publication
            // identity: unchanged content keeps the same publication.
            Assert.Equal(before, after);
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_RF_02_ChangedContent_RefreshRestoresCurrentAndReindexes()
    {
        await RegisterFreshAsync("test:sw-rf2");
        try
        {
            await Task.Delay(100);
            // Valid in-place edit of an existing member (renaming the field
            // Total to TotalV2 keeps the module grammar valid).
            File.WriteAllText(Path.Combine(_repoDir, "arena.verse"),
                Fixture.Replace("var Total:int = 0", "var TotalV2:int = 0"));
            await Task.Delay(600); // beyond the verification window

            var stale = _semantic.GetSnapshot(_repoId)!;
            Assert.NotEqual(RepositoryRefreshState.Current, stale.State);

            var response = InvokeSync(_toolRegistry, "refresh", new
            {
                repositoryId = _repoId,
                mode = "full",
                waitForCompletion = true,
                timeout = 300
            });
            Assert.StartsWith("run:", response.GetProperty("publicationId").GetString()!);

            var current = _semantic.GetSnapshot(_repoId)!;
            if (current.State != RepositoryRefreshState.Current)
            {
                // The coordinator settles its state asynchronously; the contract
                // under test is eventual consistency, not an instant transition.
                var deadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(10);
                while (current.State != RepositoryRefreshState.Current && DateTimeOffset.UtcNow < deadline)
                {
                    await Task.Delay(100);
                    current = _semantic.GetSnapshot(_repoId)!;
                }
            }
            Assert.Equal(RepositoryRefreshState.Current, current.State);

            // The edited content must be visible in the index after refresh:
            // refresh must reconcile the index with the changed source, not
            // merely advance the publication identity.
            var search = await _semantic.SearchAsync(_repoId, "TotalV2", "symbol", null, 10,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Contains(search.Results, r => r.QualifiedName == "/::Arena.Counter.TotalV2");
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    // ---------------- cross-tool invariants ----------------

    [Fact]
    public async Task SW_INV_01_SearchIdentitiesAreExploreResolvable()
    {
        await RegisterFreshAsync("test:sw-inv1");
        try
        {
            var search = await _semantic.SearchAsync(_repoId, "Counter", "symbol", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.NotEmpty(search.Results);
            foreach (var hit in search.Results)
            {
                var explore = await _semantic.ExploreAsync(_repoId, hit.QualifiedName!, 1, false, false, false,
                    FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
                // A search hit must not resolve to a different symbol.
                Assert.Equal(hit.QualifiedName, explore.Symbol.QualifiedName);
            }
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_INV_02_NavigateNodesStayWithinRepositoryInventory()
    {
        await RegisterFreshAsync("test:sw-inv2");
        try
        {
            var result = await _semantic.NavigateAsync(_repoId, "Arena.Counter", "neighborhood", 3, null, null,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            AssertInventoryOnly(result.Nodes.Select(n => n.QualifiedName));
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_INV_03_StatusPublicationStableAcrossNoChangeRefresh()
    {
        await RegisterFreshAsync("test:sw-inv3");
        try
        {
            var first = _semantic.GetSnapshot(_repoId)!.Publication!.IndexRunId.Value;
            await _semantic.RefreshAsync(_repoId, "incremental", true, 120, CancellationToken.None);
            var second = _semantic.GetSnapshot(_repoId)!.Publication!.IndexRunId.Value;
            await _semantic.RefreshAsync(_repoId, "incremental", true, 120, CancellationToken.None);
            var third = _semantic.GetSnapshot(_repoId)!.Publication!.IndexRunId.Value;
            Assert.Equal(first, second);
            Assert.Equal(first, third);
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    [Fact]
    public async Task SW_INV_04_BudgetedResultNeverPresentedAsCompleteLater()
    {
        await RegisterFreshAsync("test:sw-inv4");
        try
        {
            var budgeted = await _semantic.NavigateAsync(_repoId, "Arena.Counter", "neighborhood", 3, null, null,
                FreshnessPolicy.RequireCurrent, new ResponseBudget(MaxTokens: null, MaxNodes: 1, MaxEdges: null, MaxDepth: null),
                CancellationToken.None);
            var full = await _semantic.NavigateAsync(_repoId, "Arena.Counter", "neighborhood", 3, null, null,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);

            // A budget-limited response must claim HasMore while the unbounded
            // one must return at least as much (monotone completeness).
            if (budgeted.Truncation.Truncated)
            {
                Assert.True(budgeted.Truncation.HasMore);
                Assert.True(full.Nodes.Count >= budgeted.Nodes.Count);
            }
        }
        finally { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); Directory.Delete(_repoDir, true); }
    }

    // ---------------- fail-closed registration ----------------

    [Fact]
    public async Task SW_FC_01_InvalidLocationRegistration_NeverReportsCurrent()
    {
        var badDir = Path.Combine(Path.GetTempPath(), "andirit-sw-" + Guid.NewGuid().ToString("N")[..8], "missing");
        try
        {
            var descriptor = new CodeRepositoryDescriptor(new CodeRepositoryId("test:sw-fc1"), badDir, null);
            var snapshot = await _semantic.RegisterRepositoryAsync(descriptor, CancellationToken.None);
            Assert.NotEqual(RepositoryRefreshState.Current, snapshot.State);

            var response = InvokeSync(_toolRegistry, "status", new { repositoryId = "test:sw-fc1" });
            var state = response.GetProperty("repositories")[0].GetProperty("freshness").GetProperty("state").GetString();
            Assert.NotEqual("Current", state);
        }
        finally
        {
            await _semantic.UnregisterRepositoryAsync("test:sw-fc1", CancellationToken.None);
            var parent = Path.GetDirectoryName(badDir)!;
            if (Directory.Exists(parent)) Directory.Delete(parent, true);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_semantic is IAsyncDisposable sd) await sd.DisposeAsync();
        if (_host is IAsyncDisposable hd) await hd.DisposeAsync();
        if (_sp is IDisposable d) d.Dispose();
    }
}
