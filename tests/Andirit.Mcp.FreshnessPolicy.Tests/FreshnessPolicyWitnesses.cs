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

namespace Andirit.Mcp.FreshnessPolicyQualification.Tests;

/// <summary>
/// Phase C: public freshness-policy qualification (G-PQ09/G-PQ10/G-PQ11).
///
/// These witnesses pin the ACTUAL implemented policy semantics (recorded in the
/// D-PQ10 decision matrix). Where observed behavior diverges from the tool
/// schema description (DEV-01: require_current does not fail on stale data),
/// the witness pins the implemented behavior so the divergence stays visible
/// and any silent change fails a test.
/// </summary>
public sealed class FreshnessPolicyWitnesses : IAsyncDisposable
{
    private const string Fixture = """
        Arena<public> := module:
            Counter := class:
                var Total:int = 0
                Tick<public>(Count:int):void =
                    Route.Ping(Next(1))

            ScoreView := interface:
                Read<public>(Value:int):int
        """;

    private readonly IServiceProvider _sp;
    private readonly ToolRegistry _tools;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;
    private string _dir = null!;
    private string _id = null!;

    public FreshnessPolicyWitnesses()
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

    private async Task RegisterAsync(string id)
    {
        _id = id;
        _dir = Path.Combine(Path.GetTempPath(), "andirit-fp-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "arena.verse"), Fixture);
        await _semantic.RegisterRepositoryAsync(
            new CodeRepositoryDescriptor(new CodeRepositoryId(id), _dir, null), CancellationToken.None);
        await _semantic.RefreshAsync(id, "full", true, 120, CancellationToken.None);
    }

    private async Task MakeStaleAsync()
    {
        await Task.Delay(100);
        var text = await File.ReadAllTextAsync(Path.Combine(_dir, "arena.verse"));
        File.WriteAllText(Path.Combine(_dir, "arena.verse"),
            text.Replace("var Total:int = 0", "var TotalV2:int = 0"));
        await Task.Delay(600);
    }

    private static JsonElement Invoke(ToolRegistry tools, string name, object args, out bool isError)
    {
        var r = tools.InvokeAsync(name, JsonSerializer.SerializeToElement(args), CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();
        isError = r.IsError;
        return JsonSerializer.Deserialize<JsonElement>(r.Content![0].Text!);
    }

    // FP-01: AllowStale serves a stale index with the state reported.
    [Fact]
    public async Task FP_01_AllowStale_ServesWithReportedState()
    {
        await RegisterAsync("test:fp-01");
        try
        {
            await MakeStaleAsync();
            Assert.NotEqual(RepositoryRefreshState.Current, _semantic.GetSnapshot(_id)!.State);

            var explore = await _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.AllowStale, null, CancellationToken.None);
            Assert.Equal("/::Arena.Counter", explore.Symbol.QualifiedName);
            Assert.Equal(FreshnessState.Stale, explore.Freshness.State);
        }
        finally { await CleanupAsync(); }
    }

    // FP-02 (DEV-01 pin): RequireCurrent serves the stale index with the state
    // reported â€” it does NOT fail. The schema text says otherwise; the behavior
    // is pinned here so the divergence cannot change silently.
    [Fact]
    public async Task FP_02_RequireCurrent_ServesStaleWithReportedState_DeviationPinned()
    {
        await RegisterAsync("test:fp-02");
        try
        {
            await MakeStaleAsync();
            var explore = await _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            // implemented behavior: success + stale state reported
            Assert.Equal(FreshnessState.Stale, explore.Freshness.State);
            Assert.False(string.IsNullOrWhiteSpace(explore.Symbol.QualifiedName));
        }
        finally { await CleanupAsync(); }
    }

    // FP-03: Reconcile triggers a refresh cycle and queries the reconciled
    // generation: after Reconcile the state is Current and the edit is indexed.
    [Fact]
    public async Task FP_03_Reconcile_RefreshesAndQueriesReconciledGeneration()
    {
        await RegisterAsync("test:fp-03");
        try
        {
            await MakeStaleAsync();
            var explore = await _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.Reconcile, null, CancellationToken.None);
            Assert.Equal(FreshnessState.Current, explore.Freshness.State);

            var search = await _semantic.SearchAsync(_id, "TotalV2", "symbol", null, 10,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Contains(search.Results, r => r.Name == "TotalV2");
        }
        finally { await CleanupAsync(); }
    }

    // FP-04..06: the same three policies apply to the other query tools.
    [Theory]
    [InlineData("navigate")]
    [InlineData("search")]
    [InlineData("inspect")]
    public async Task FP_04_PoliciesApplyToAllQueryTools(string tool)
    {
        await RegisterAsync($"test:fp-04-{tool}");
        try
        {
            await MakeStaleAsync();
            object args = tool switch
            {
                "navigate" => new { from = "Arena.Counter", freshnessPolicy = "allow_stale" },
                "search" => new { query = "Counter", freshnessPolicy = "allow_stale" },
                _ => new { target = "Arena.Counter", freshnessPolicy = "allow_stale" },
            };
            var stale = Invoke(_tools, tool, args, out var e1);
            Assert.False(e1);
            Assert.Equal("Stale", stale.GetProperty("freshness").GetProperty("state").GetString());

            object reconcileArgs = tool switch
            {
                "navigate" => new { from = "Arena.Counter", freshnessPolicy = "reconcile" },
                "search" => new { query = "Counter", freshnessPolicy = "reconcile" },
                _ => new { target = "Arena.Counter", freshnessPolicy = "reconcile" },
            };
            var fresh = Invoke(_tools, tool, reconcileArgs, out var e2);
            Assert.False(e2);
            Assert.Equal("Current", fresh.GetProperty("freshness").GetProperty("state").GetString());
        }
        finally { await CleanupAsync(); }
    }

    // FP-07: impact honors the policy identically.
    [Fact]
    public async Task FP_07_ImpactPolicyHonored()
    {
        await RegisterAsync("test:fp-07");
        try
        {
            await MakeStaleAsync();
            var stale = await _semantic.AnalyzeImpactAsync(_id, "Arena.Counter", "modify", "direct", true,
                FreshnessPolicy.AllowStale, null, CancellationToken.None);
            Assert.Equal(FreshnessState.Stale, stale.Freshness.State);

            var fresh = await _semantic.AnalyzeImpactAsync(_id, "Arena.Counter", "modify", "direct", true,
                FreshnessPolicy.Reconcile, null, CancellationToken.None);
            Assert.Equal(FreshnessState.Current, fresh.Freshness.State);
        }
        finally { await CleanupAsync(); }
    }

    // FP-08: status reports the verified snapshot state (no policy parameter).
    [Fact]
    public async Task FP_08_StatusReportsVerifiedState()
    {
        await RegisterAsync("test:fp-08");
        try
        {
            await MakeStaleAsync();
            var body = Invoke(_tools, "status", new { repositoryId = _id }, out var err);
            Assert.False(err);
            Assert.Equal("Stale", body.GetProperty("repositories")[0].GetProperty("freshness").GetProperty("state").GetString());
        }
        finally { await CleanupAsync(); }
    }

    // FP-09: refresh tool modes both reconcile.
    [Fact]
    public async Task FP_09_RefreshModesReconcile()
    {
        await RegisterAsync("test:fp-09");
        try
        {
            await MakeStaleAsync();
            foreach (var mode in new[] { "incremental", "full" })
            {
                var body = Invoke(_tools, "refresh", new { repositoryId = _id, mode, waitForCompletion = true, timeout = 120 }, out var err);
                Assert.False(err);
                Assert.StartsWith("run:", body.GetProperty("publicationId").GetString()!);
            }
            Assert.Equal(RepositoryRefreshState.Current, _semantic.GetSnapshot(_id)!.State);
        }
        finally { await CleanupAsync(); }
    }

    // FP-10: cross-tool freshness consistency â€” status, explore, search and
    // navigate queried back-to-back against the same snapshot agree.
    [Fact]
    public async Task FP_10_CrossToolFreshnessConsistency()
    {
        await RegisterAsync("test:fp-10");
        try
        {
            await MakeStaleAsync();
            var status = Invoke(_tools, "status", new { repositoryId = _id }, out var e1);
            var explore = await _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.AllowStale, null, CancellationToken.None);
            var search = await _semantic.SearchAsync(_id, "Counter", "symbol", null, 10,
                FreshnessPolicy.AllowStale, null, CancellationToken.None);
            var navigate = await _semantic.NavigateAsync(_id, "Arena.Counter", "callees", 1, null, null,
                FreshnessPolicy.AllowStale, null, CancellationToken.None);

            Assert.False(e1);
            var statusState = status.GetProperty("repositories")[0].GetProperty("freshness").GetProperty("state").GetString();
            Assert.Equal(statusState, explore.Freshness.State.ToString());
            Assert.Equal(statusState, search.Freshness.State.ToString());
            Assert.Equal(statusState, navigate.Freshness.State.ToString());
        }
        finally { await CleanupAsync(); }
    }

    // FP-11: a cancelled Reconcile fails closed and does not corrupt state.
    [Fact]
    public async Task FP_11_CancelledReconcile_FailsClosed()
    {
        await RegisterAsync("test:fp-11");
        try
        {
            await MakeStaleAsync();
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                    FreshnessPolicy.Reconcile, null, cts.Token).AsTask());

            var after = await _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.AllowStale, null, CancellationToken.None);
            Assert.NotNull(after.Symbol);
        }
        finally { await CleanupAsync(); }
    }

    // FP-12: a repository that cannot be established as current (never indexed /
    // uninitialized, or degraded after a failed refresh) must fail closed in
    // every query tool — the freshness_not_met truncation, never served data.
    [Theory]
    [InlineData("explore", "symbol", "Arena.Counter")]
    [InlineData("impact", "target", "Arena.Counter")]
    [InlineData("navigate", "from", "Arena.Counter")]
    [InlineData("search", "query", "Counter")]
    [InlineData("inspect", "target", "Arena.Counter")]
    public async Task FP_12_UninitializedRepository_FailsClosedInEveryQueryTool(string tool, string key, string value)
    {
        // Register a repository whose root does not exist: the state stays
        // Uninitialized, so every query must fail closed.
        var dir = Path.Combine(Path.GetTempPath(), "andirit-fp12-" + Guid.NewGuid().ToString("N")[..8], "missing");
        await _semantic.RegisterRepositoryAsync(
            new CodeRepositoryDescriptor(new CodeRepositoryId("test:fp-12"), dir, null), CancellationToken.None);
        try
        {
            object args = tool == "search" ? new { query = value } : (object)new Dictionary<string, object> { [key] = value };
            var r = await _tools.InvokeAsync(tool, JsonSerializer.SerializeToElement(args), CancellationToken.None);
            var text = r.Content![0].Text!;
            using var doc = JsonDocument.Parse(text);
            // fail closed: either an error envelope or a freshness_not_met truncation
            var failClosed = r.IsError ||
                (doc.RootElement.TryGetProperty("truncation", out var t) &&
                 t.GetProperty("truncationReason").GetString() == "freshness_not_met");
            Assert.True(failClosed, $"{tool} must fail closed for an uninitialized repository: {text}");
        }
        finally
        {
            await _semantic.UnregisterRepositoryAsync("test:fp-12", CancellationToken.None);
            var parent = Path.GetDirectoryName(dir)!;
            if (Directory.Exists(parent)) Directory.Delete(parent, true);
        }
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

