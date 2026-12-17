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

namespace Andirit.Mcp.IsolationAdversarial.Tests;

/// <summary>
/// Phase F adversarial repository-isolation, input-boundary and lifecycle
/// qualification (G-H311/G-H312/G-H313). Two purpose-built repositories share
/// module/class names but carry distinguishing members (Alpha vs Beta) so any
/// cross-repository leak is observable through identity, not through absence.
/// </summary>
public sealed class IsolationAdversarialTests : IAsyncDisposable
{
    // Both repositories declare the SAME module/class names; only the field
    // names distinguish them (Alpha in repo A, Beta in repo B).
    private const string RepoA = """
        Arena<public> := module:
            Counter := class:
                var Alpha:int = 0
                Tick<public>(Count:int):void =
                    Route.Ping(Next(1))
        """;

    private const string RepoB = """
        Arena<public> := module:
            Counter := class:
                var Beta:int = 0
                Tick<public>(Count:int):void =
                    Route.Ping(Next(1))
            Helper := class:
                var Gamma:int = 0
        """;

    private readonly IServiceProvider _sp;
    private readonly ToolRegistry _tools;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;
    private string _dirA = null!;
    private string _dirB = null!;

    public IsolationAdversarialTests()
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

    private async Task<(string Dir, string Id)> RegisterAsync(string id, string content)
    {
        var dir = Path.Combine(Path.GetTempPath(), "andirit-iso-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "arena.verse"), content);
        await _semantic.RegisterRepositoryAsync(
            new CodeRepositoryDescriptor(new CodeRepositoryId(id), dir, null), CancellationToken.None);
        return (dir, id);
    }

    private async Task RegisterBothAsync()
    {
        (_dirA, _) = await RegisterAsync("test:iso-a", RepoA);
        (_dirB, _) = await RegisterAsync("test:iso-b", RepoB);
    }

    private static JsonElement Invoke(ToolRegistry tools, string name, object args, out bool isError)
    {
        var response = tools.InvokeAsync(name, JsonSerializer.SerializeToElement(args), CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();
        isError = response.IsError;
        return JsonSerializer.Deserialize<JsonElement>(response.Content![0].Text!);
    }

    // IS_01: same symbol name in both repositories resolves to distinct identities.
    [Fact]
    public async Task IS_01_SameSymbolName_TwoRepositories_DistinctIdentities()
    {
        await RegisterBothAsync();
        try
        {
            var a = await _semantic.ExploreAsync("test:iso-a", "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            var b = await _semantic.ExploreAsync("test:iso-b", "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.NotEqual(a.Symbol.Id, b.Symbol.Id);
            Assert.Contains(a.Declarations, d => d.File == "arena.verse");
            Assert.Contains(b.Declarations, d => d.File == "arena.verse");
        }
        finally { await CleanupAsync(); }
    }

    // IS_02: search in repo A never returns repo B's distinguishing member.
    [Fact]
    public async Task IS_02_SearchScopedToRequestedRepository()
    {
        await RegisterBothAsync();
        try
        {
            var a = await _semantic.SearchAsync("test:iso-a", "Counter", "symbol", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.DoesNotContain(a.Results, r => r.Name == "Beta");
            Assert.Contains(a.Results, r => r.Name == "Alpha");

            var bOnly = await _semantic.SearchAsync("test:iso-a", "Beta", "symbol", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Empty(bOnly.Results);

            var bOnly2 = await _semantic.SearchAsync("test:iso-a", "Helper", "symbol", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Empty(bOnly2.Results);
        }
        finally { await CleanupAsync(); }
    }

    // IS_03: navigation from repo A never yields repo B's distinguishing nodes.
    [Fact]
    public async Task IS_03_NavigateStaysWithinRequestedRepository()
    {
        await RegisterBothAsync();
        try
        {
            var nav = await _semantic.NavigateAsync("test:iso-a", "Arena.Counter", "neighborhood", 3, null, null,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.DoesNotContain(nav.Nodes, n => n.Name is "Beta" or "Helper" or "Gamma");
        }
        finally { await CleanupAsync(); }
    }

    // IS_04: impact analysis never lists another repository's entities.
    [Fact]
    public async Task IS_04_ImpactScopedToRequestedRepository()
    {
        await RegisterBothAsync();
        try
        {
            var impact = await _semantic.AnalyzeImpactAsync("test:iso-a", "Arena.Counter", "modify", "full", true,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.DoesNotContain(impact.DirectlyAffected, e => e.Name is "Beta" or "Helper" or "Gamma");
            Assert.DoesNotContain(impact.TransitivelyAffected, e => e.Name is "Beta" or "Helper" or "Gamma");
        }
        finally { await CleanupAsync(); }
    }

    // IS_05: inspect reports no other repository's members.
    [Fact]
    public async Task IS_05_InspectScopedToRequestedRepository()
    {
        await RegisterBothAsync();
        try
        {
            var inspect = await _semantic.InspectAsync("test:iso-a", "Arena.Counter", true, true,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.DoesNotContain(inspect.Members, m => m.Name is "Beta" or "Helper" or "Gamma");
            Assert.DoesNotContain(inspect.PublicApi.Members, m => m.Name is "Beta" or "Helper" or "Gamma");
        }
        finally { await CleanupAsync(); }
    }

    // IS_06: independent freshness states per repository.
    [Fact]
    public async Task IS_06_IndependentFreshnessStatesPerRepository()
    {
        await RegisterBothAsync();
        try
        {
            await Task.Delay(100);
            File.AppendAllText(Path.Combine(_dirB, "arena.verse"), "\n# change in B");
            await Task.Delay(600);

            Assert.Equal(RepositoryRefreshState.Current, _semantic.GetSnapshot("test:iso-a")!.State);
            Assert.False(_semantic.GetSnapshot("test:iso-b")!.State == RepositoryRefreshState.Current,
                "repo B changed; repo A must remain independently Current");
        }
        finally { await CleanupAsync(); }
    }

    // IS_07: refresh in one repository does not disturb queries in another.
    [Fact]
    public async Task IS_07_ConcurrentRefreshInOtherRepository_DoesNotDisturbQueries()
    {
        await RegisterBothAsync();
        try
        {
            var refreshTask = Task.Run(async () =>
                await _semantic.RefreshAsync("test:iso-b", "full", true, 60, CancellationToken.None));
            var queryTasks = Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
            {
                var e = await _semantic.ExploreAsync("test:iso-a", "Arena.Counter", 1, false, false, false,
                    FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
                Assert.Contains(e.Declarations, d => d.File == "arena.verse");
            })).ToArray();

            await Task.WhenAll(queryTasks.Append(refreshTask));
            Assert.Equal(RepositoryRefreshState.Current, _semantic.GetSnapshot("test:iso-a")!.State);
        }
        finally { await CleanupAsync(); }
    }

    // IS_08: unregistered repository ids produce the consistent not_registered envelope on every tool.
    [Fact]
    public async Task IS_08_UnregisteredRepository_ConsistentEnvelopeAcrossTools()
    {
        await RegisterBothAsync();
        try
        {
            Invoke(_tools, "explore", new { symbol = "Arena.Counter", repositoryId = "not:registered" }, out var e1);
            Assert.True(e1);
            Invoke(_tools, "search", new { query = "Counter", repositoryId = "not:registered" }, out var e2);
            Assert.True(e2);
            Invoke(_tools, "navigate", new { from = "Arena.Counter", repositoryId = "not:registered" }, out var e3);
            Assert.True(e3);
            Invoke(_tools, "impact", new { target = "Arena.Counter", repositoryId = "not:registered" }, out var e4);
            Assert.True(e4);
            Invoke(_tools, "inspect", new { target = "Arena.Counter", repositoryId = "not:registered" }, out var e5);
            Assert.True(e5);
            Invoke(_tools, "status", new { repositoryId = "not:registered" }, out var e6);
            Assert.True(e6);
            Invoke(_tools, "refresh", new { repositoryId = "not:registered", mode = "incremental", waitForCompletion = true, timeout = 30 }, out var e7);
            Assert.True(e7);
        }
        finally { await CleanupAsync(); }
    }

    // IS_09: hostile symbol identifiers never escape the repository boundary.
    [Fact]
    public async Task IS_09_HostileSymbolIdentifiers_HandledWithoutExternalAccess()
    {
        await RegisterBothAsync();
        try
        {
            string[] hostile =
            {
                "../../etc/passwd",
                "..\\..\\windows\\system32\\drivers\\etc\\hosts",
                "/etc/passwd",
                "C:\\Windows\\System32\\config\\SAM",
                "file:///etc/passwd",
                new string('A', 5000),
                "Arena.Counter\u0000Admin",
                "%2e%2e%2fetc%2fpasswd",
            };
            foreach (var symbol in hostile)
            {
                var result = await _semantic.ExploreAsync("test:iso-a", symbol, 1, false, false, false,
                    FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
                // No external content may appear; the result is either an honest
                // miss (truncation) or an empty symbol — never foreign data.
                Assert.DoesNotContain(result.Declarations, d =>
                    d.File.Contains("passwd", StringComparison.OrdinalIgnoreCase) ||
                    d.File.Contains("system32", StringComparison.OrdinalIgnoreCase) ||
                    d.File.Contains("SAM", StringComparison.OrdinalIgnoreCase));
            }
        }
        finally { await CleanupAsync(); }
    }

    // IS_10: malformed parameter types are handled gracefully.
    [Fact]
    public async Task IS_10_MalformedParameterTypes_HandledGracefully()
    {
        await RegisterBothAsync();
        try
        {
            var depthAsString = JsonSerializer.SerializeToElement(new { symbol = "Arena.Counter", depth = "not-a-number" });
            var r1 = await _tools.InvokeAsync("explore", depthAsString, CancellationToken.None);
            Assert.NotNull(r1);

            var limitAsBool = JsonSerializer.SerializeToElement(new { query = "Counter", limit = true });
            var r2 = await _tools.InvokeAsync("search", limitAsBool, CancellationToken.None);
            Assert.NotNull(r2);

            var nullSymbol = JsonSerializer.SerializeToElement(new { symbol = (string?)null });
            var r3 = await _tools.InvokeAsync("explore", nullSymbol, CancellationToken.None);
            Assert.NotNull(r3);

            var nested = JsonSerializer.SerializeToElement(new { symbol = new { a = 1 } });
            var r4 = await _tools.InvokeAsync("explore", nested, CancellationToken.None);
            Assert.NotNull(r4);

            // unknown tool name
            var r5 = await _tools.InvokeAsync("no_such_tool", JsonSerializer.SerializeToElement(new { }), CancellationToken.None);
            Assert.True(r5.IsError, "an unknown tool must fail");
        }
        finally { await CleanupAsync(); }
    }

    // IS_11: extreme parameters stay within contracts and budgets.
    [Fact]
    public async Task IS_11_ExtremeParameters_BoundedBehavior()
    {
        await RegisterBothAsync();
        try
        {
            // Oversized limit through the tool boundary must be clamped, not
            // propagated to the store (DEF-H03-F: ArgumentOutOfRangeException).
            var wide = Invoke(_tools, "search", new { query = "Counter", limit = 10_000 }, out var wideError);
            Assert.False(wideError, $"an oversized limit must be clamped, not an error: {wide}");
            Assert.True(wide.GetProperty("results").GetArrayLength() <= 100);

            var deep = Invoke(_tools, "navigate", new { from = "Arena.Counter", depth = 999 }, out var deepError);
            Assert.False(deepError, $"an oversized depth must be clamped, not an error: {deep}");

            var zeroBudget = await _semantic.ExploreAsync("test:iso-a", "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.RequireCurrent,
                new ResponseBudget(MaxTokens: 10, MaxNodes: null, MaxEdges: null, MaxDepth: null), CancellationToken.None);
            Assert.True(zeroBudget.Truncation.Truncated, "a 10-token budget must truncate");
        }
        finally { await CleanupAsync(); }
    }

    // IS_12: unregistering one repository does not affect the other.
    [Fact]
    public async Task IS_12_UnregisterOneRepository_OtherUnaffected()
    {
        await RegisterBothAsync();
        try
        {
            await _semantic.UnregisterRepositoryAsync("test:iso-a", CancellationToken.None);

            Invoke(_tools, "explore", new { symbol = "Arena.Counter", repositoryId = "test:iso-a" }, out var removed);
            Assert.True(removed, "unregistered repository must fail");

            var ok = await _semantic.ExploreAsync("test:iso-b", "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Contains(ok.Declarations, d => d.File == "arena.verse");
        }
        finally { await CleanupAsync(); }
    }

    // IS_13: query cancellation aborts promptly without corrupting subsequent state.
    [Fact]
    public async Task IS_13_Cancellation_DoesNotCorruptSubsequentRequests()
    {
        await RegisterBothAsync();
        try
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                _semantic.ExploreAsync("test:iso-a", "Arena.Counter", 1, false, false, false,
                    FreshnessPolicy.RequireCurrent, null, cts.Token).AsTask());

            var after = await _semantic.ExploreAsync("test:iso-a", "Arena.Counter", 1, false, false, false,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Contains(after.Declarations, d => d.File == "arena.verse");
        }
        finally { await CleanupAsync(); }
    }

    private async Task CleanupAsync()
    {
        foreach (var id in new[] { "test:iso-a", "test:iso-b" })
        {
            try { await _semantic.UnregisterRepositoryAsync(id, CancellationToken.None); } catch { }
        }
        foreach (var dir in new[] { _dirA, _dirB })
        {
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_semantic is IAsyncDisposable sd) await sd.DisposeAsync();
        if (_host is IAsyncDisposable hd) await hd.DisposeAsync();
        if (_sp is IDisposable d) d.Dispose();
    }
}
