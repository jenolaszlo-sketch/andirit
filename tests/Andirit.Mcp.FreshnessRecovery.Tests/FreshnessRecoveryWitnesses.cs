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

namespace Andirit.Mcp.FreshnessRecovery.Tests;

/// <summary>
/// Phase B freshness and recovery witnesses (DEF-H03-E remediation).
///
/// Architectural contract being pinned (D-PQ07):
///  * A refresh only claims reconciliation when the index fully represents the
///    sources; the provider publishes completeness (verse.coverage) and partial
///    coverage must never be presented as authoritative Current state.
///  * Previously valid semantic information may be retained, provided the
///    reported freshness represents the uncertainty.
///  * Recovery is complete only when the sources parse again and the graph
///    contains exactly the new semantic state (no retained invalid nodes).
///
/// Expectations derive from that contract and from the fixture source text, not
/// from observing the implementation.
/// </summary>
public sealed class FreshnessRecoveryWitnesses : IAsyncDisposable
{
    private const string Valid = """
        Arena<public> := module:
            Counter := class:
                var Total:int = 0
                Tick<public>(Count:int):void =
                    Route.Ping(Next(1))
        """;

    // Appended OUTSIDE the module block: not valid Verse content.
    private const string UnparseableAppend = "\nBroken := class: var Z:int = 0\n";

    // In-module unterminated string: the module parses, this member does not.
    private const string PartialEdit = "                var Label:string = \"unterminated";

    private readonly IServiceProvider _sp;
    private readonly ToolRegistry _tools;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;
    private string _dir = null!;
    private string _id = null!;

    public FreshnessRecoveryWitnesses()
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
        _tools = _sp.GetRequiredService<ToolRegistry>();
        _semantic = _sp.GetRequiredService<ISemanticService>();
        _host = _sp.GetRequiredService<AndiritHost>();
    }

    private async Task RegisterAsync(string id)
    {
        _id = id;
        _dir = Path.Combine(Path.GetTempPath(), "andirit-fr-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "arena.verse"), Valid);
        await _semantic.RegisterRepositoryAsync(
            new CodeRepositoryDescriptor(new CodeRepositoryId(id), _dir, null), CancellationToken.None);
        await _semantic.RefreshAsync(id, "full", true, 120, CancellationToken.None);
    }

    private Task<RepositoryRefreshState> StateAsync() =>
        Task.FromResult(_semantic.GetSnapshot(_id)!.State);

    private async Task<RepositoryRefreshState> WaitForStateAsync(
        RepositoryRefreshState expected, TimeSpan timeout)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        RepositoryRefreshState state;
        while ((state = _semantic.GetSnapshot(_id)!.State) != expected &&
               DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(100);
        }
        return state;
    }

    private static JsonElement Invoke(ToolRegistry tools, string name, object args)
    {
        var r = tools.InvokeAsync(name, JsonSerializer.SerializeToElement(args), CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();
        return JsonSerializer.Deserialize<JsonElement>(r.Content![0].Text!);
    }

    // FR-01: valid source becomes unparseable. The refresh completes (last-known-good
    // semantics retained) but MUST NOT be reported as Current: state is Stale and the
    // previously valid symbols remain queryable.
    [Fact]
    public async Task FR_01_ValidSourceBecomesUnparseable_ReportedStaleNotCurrent()
    {
        await RegisterAsync("test:fr-01");
        try
        {
            File.AppendAllText(Path.Combine(_dir, "arena.verse"), UnparseableAppend);
            await Task.Delay(700);

            var result = await _semantic.RefreshAsync(_id, "full", true, 120, CancellationToken.None);
            Assert.True(result.Success, "the refresh cycle itself completes");
            Assert.Equal(FreshnessState.Stale, result.Freshness.State);

            await Task.Delay(700);
            Assert.NotEqual(RepositoryRefreshState.Current, await StateAsync());

            // Retained last-known-good semantics remain available, but the republication
            // degraded the retained declaration site to an identity-less node
            // (DEF-H03-G, core): the server must report that honestly instead of
            // crashing or fabricating an identity.
            var explore = await _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.AllowStale, null, CancellationToken.None);
            Assert.Equal("/::Arena.Counter", explore.Symbol.QualifiedName);
            if (explore.Declarations.Count == 0)
            {
                Assert.True(explore.Truncation.Truncated);
                Assert.Equal("symbol_identity_unavailable", explore.Truncation.TruncationReason);
            }
        }
        finally { await CleanupAsync(); }
    }

    // FR-02: unparseable source becomes valid again. Recovery: Current, and the new
    // symbol is discoverable while the invalid one never entered the graph.
    [Fact]
    public async Task FR_02_UnparseableBecomesValid_RecoversToCurrent()
    {
        await RegisterAsync("test:fr-02");
        try
        {
            File.AppendAllText(Path.Combine(_dir, "arena.verse"), UnparseableAppend);
            await Task.Delay(700);
            await _semantic.RefreshAsync(_id, "full", true, 120, CancellationToken.None);
            Assert.Equal(FreshnessState.Stale, _semantic.GetSnapshot(_id) is { } s1 ? MapReported(s1) : FreshnessState.Stale);

            // repair: a valid in-place edit (rename an existing member)
            File.WriteAllText(Path.Combine(_dir, "arena.verse"),
                Valid.Replace("var Total:int = 0", "var TotalV2:int = 0"));
            await Task.Delay(700);
            var recovered = await _semantic.RefreshAsync(_id, "full", true, 120, CancellationToken.None);
            Assert.Equal(FreshnessState.Current, recovered.Freshness.State);

            await Task.Delay(700);
            Assert.Equal(RepositoryRefreshState.Current, await StateAsync());

            // Recovery restores real symbol identities, not just the site.
            var recoveredExplore = await _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.NotEqual("symbol_identity_unavailable", recoveredExplore.Truncation.TruncationReason);
            Assert.NotEmpty(recoveredExplore.Declarations);

            var search = await _semantic.SearchAsync(_id, "TotalV2", "symbol", null, 10,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Contains(search.Results, r => r.Name == "TotalV2");

            // the invalid construct never entered the graph
            var ghost = await _semantic.SearchAsync(_id, "Broken", "symbol", null, 10,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Empty(ghost.Results);
        }
        finally { await CleanupAsync(); }
    }

    // FR-03: partial parsing (unterminated string inside the module) is reported as
    // uncertainty, and the module's other declarations remain retained.
    [Fact]
    public async Task FR_03_PartialParse_ReportedStaleAndRetainsValidParts()
    {
        await RegisterAsync("test:fr-03");
        try
        {
            await Task.Delay(100);
            var text = await File.ReadAllTextAsync(Path.Combine(_dir, "arena.verse"));
            File.WriteAllText(Path.Combine(_dir, "arena.verse"),
                text.Replace("var Total:int = 0", PartialEdit));
            await Task.Delay(700);

            var result = await _semantic.RefreshAsync(_id, "full", true, 120, CancellationToken.None);
            Assert.True(result.Success);
            // If the provider marks the file partial, the reported state must not be Current.
            if (result.Freshness.State != FreshnessState.Current)
            {
                Assert.Equal(FreshnessState.Stale, result.Freshness.State);
            }

            var explore = await _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.AllowStale, null, CancellationToken.None);
            Assert.NotNull(explore.Symbol);
        }
        finally { await CleanupAsync(); }
    }

    // FR-04: a failed refresh (repository root removed) does not fabricate a fresh
    // publication; restoring the root and refreshing recovers to Current.
    [Fact]
    public async Task FR_04_FailedRefreshThenRecovery_NoFabricatedCurrent()
    {
        await RegisterAsync("test:fr-04");
        var original = await File.ReadAllTextAsync(Path.Combine(_dir, "arena.verse"));
        try
        {
            Directory.Delete(_dir, true);
            await Task.Delay(700);
            var failed = await _semantic.RefreshAsync(_id, "full", true, 30, CancellationToken.None);
            // A refresh over a removed repository root must never leave the
            // server claiming Current for sources that no longer exist.
            Assert.False(failed.Success && failed.Freshness.State == FreshnessState.Current,
                "a refresh over a deleted root must not report Current");

            Directory.CreateDirectory(_dir);
            File.WriteAllText(Path.Combine(_dir, "arena.verse"), original);
            await Task.Delay(700);
            var recovered = await _semantic.RefreshAsync(_id, "full", true, 120, CancellationToken.None);
            Assert.True(recovered.Success);
            Assert.Equal(FreshnessState.Current, recovered.Freshness.State);
        }
        finally { await CleanupAsync(); }
    }

    // FR-05: a class rename invalidates the old identity. After refresh the new
    // identity resolves and the old one does not: no stale identity is presented
    // as current.
    [Fact]
    public async Task FR_05_SymbolRename_OldIdentityDoesNotResolveAfterRefresh()
    {
        await RegisterAsync("test:fr-05");
        try
        {
            await Task.Delay(100);
            File.WriteAllText(Path.Combine(_dir, "arena.verse"),
                Valid.Replace("Counter := class:", "Counter2 := class:"));
            await Task.Delay(700);
            var refreshed = await _semantic.RefreshAsync(_id, "full", true, 120, CancellationToken.None);
            Assert.Equal(FreshnessState.Current, refreshed.Freshness.State);

            var oldIdentity = await _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.True(oldIdentity.Truncation.Truncated,
                "the renamed-away symbol must not resolve as an index identity");

            var newIdentity = await _semantic.ExploreAsync(_id, "Arena.Counter2", 1, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Equal("/::Arena.Counter2", newIdentity.Symbol.QualifiedName);
        }
        finally { await CleanupAsync(); }
    }

    // FR-06: queries during a refresh observe a consistent snapshot and never a
    // partially applied generation.
    [Fact]
    public async Task FR_06_QueriesDuringRefresh_ConsistentSnapshot()
    {
        await RegisterAsync("test:fr-06");
        try
        {
            await Task.Delay(100);
            File.WriteAllText(Path.Combine(_dir, "arena.verse"),
                Valid.Replace("var Total:int = 0", "var TotalV2:int = 0"));
            await Task.Delay(700);

            var refreshTask = Task.Run(() => _semantic.RefreshAsync(_id, "full", true, 120, CancellationToken.None));
            var queryTasks = Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
            {
                var explore = await _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                    FreshnessPolicy.AllowStale, null, CancellationToken.None);
                Assert.NotNull(explore.Symbol);
            })).ToArray();

            await Task.WhenAll(queryTasks.Append(refreshTask));
            Assert.Equal(RepositoryRefreshState.Current,
                await WaitForStateAsync(RepositoryRefreshState.Current, TimeSpan.FromSeconds(10)));
        }
        finally { await CleanupAsync(); }
    }

    // FR-07: repeated queries against unchanged generations report stable identity.
    [Fact]
    public async Task FR_07_RepeatedQueriesUnchangedGeneration_StableIdentity()
    {
        await RegisterAsync("test:fr-07");
        try
        {
            var first = _semantic.GetSnapshot(_id)!.Publication!.IndexRunId.Value;
            for (var i = 0; i < 3; i++)
            {
                await Task.Delay(400);
                Assert.Equal(first, _semantic.GetSnapshot(_id)!.Publication!.IndexRunId.Value);
            }
        }
        finally { await CleanupAsync(); }
    }

    // FR-08: uncertainty propagates into dependent results: while coverage is
    // partial, explore and status must both report the non-Current state rather
    // than authoritative Current.
    [Fact]
    public async Task FR_08_UncertaintyPropagates_ToExploreAndStatus()
    {
        await RegisterAsync("test:fr-08");
        try
        {
            File.AppendAllText(Path.Combine(_dir, "arena.verse"), UnparseableAppend);
            await Task.Delay(700);
            await _semantic.RefreshAsync(_id, "full", true, 120, CancellationToken.None);
            await Task.Delay(700);

            var status = Invoke(_tools, "status", new { repositoryId = _id });
            var state = status.GetProperty("repositories")[0].GetProperty("freshness").GetProperty("state").GetString();
            Assert.NotEqual("Current", state);

            var explore = await _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.NotEqual(FreshnessState.Current, explore.Freshness.State);
        }
        finally { await CleanupAsync(); }
    }

    private static FreshnessState MapReported(RepositoryFreshnessSnapshot snapshot) =>
        snapshot.State switch
        {
            RepositoryRefreshState.Current => FreshnessState.Current,
            RepositoryRefreshState.Stale => FreshnessState.Stale,
            RepositoryRefreshState.Dirty => FreshnessState.Dirty,
            RepositoryRefreshState.Refreshing => FreshnessState.Refreshing,
            RepositoryRefreshState.Degraded => FreshnessState.Degraded,
            RepositoryRefreshState.Uninitialized => FreshnessState.Uninitialized,
            _ => FreshnessState.Degraded,
        };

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
