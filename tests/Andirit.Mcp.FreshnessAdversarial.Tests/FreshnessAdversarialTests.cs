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

namespace Andirit.Mcp.FreshnessAdversarial.Tests;

/// <summary>
/// Phase E adversarial freshness qualification (GW-H308/G-H309/G-H310).
///
/// Scenario numbering follows the commission's matrix (§21). Each witness pins
/// either the fail-closed detection behavior or the explicitly bounded
/// uncertainty behavior of the metadata-only freshness contract. The
/// verification window is the coordinator debounce interval (250 ms default);
/// witnesses wait 600 ms after a change to leave the window before asserting
/// detection, and stay inside it when asserting the cached-outcome rule.
/// </summary>
public sealed class FreshnessAdversarialTests : IAsyncDisposable
{
    private const string Fixture = """
        Arena<public> := module:
            Counter := class:
                var Total:int = 0
                Tick<public>(Count:int):void =
                    Route.Ping(Next(1))
        """;

    private readonly IServiceProvider _sp;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;
    private string _dir = null!;
    private string _id = null!;

    public FreshnessAdversarialTests()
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
        _semantic = _sp.GetRequiredService<ISemanticService>();
        _host = _sp.GetRequiredService<AndiritHost>();
    }

    private async Task RegisterAsync(string id)
    {
        _id = id;
        _dir = Path.Combine(Path.GetTempPath(), "andirit-fw-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "arena.verse"), Fixture);
        await _semantic.RegisterRepositoryAsync(
            new CodeRepositoryDescriptor(new CodeRepositoryId(id), _dir, null), CancellationToken.None);
    }

    private static bool IsCurrent(RepositoryRefreshState state) => state == RepositoryRefreshState.Current;

    // Scenario 1: ordinary content modification.
    [Fact]
    public async Task FW_01_ContentModification_DetectedAsStale()
    {
        await RegisterAsync("test:fw-01");
        try
        {
            await Task.Delay(100);
            File.AppendAllText(Path.Combine(_dir, "arena.verse"), "\n# comment line");
            await Task.Delay(600);
            Assert.False(IsCurrent(_semantic.GetSnapshot(_id)!.State), "modified content must not remain Current");
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    // Scenario 2: same-length modification (length unchanged, mtime changed).
    [Fact]
    public async Task FW_02_SameLengthModification_DetectedViaTimestamp()
    {
        await RegisterAsync("test:fw-02");
        try
        {
            await Task.Delay(100);
            var file = Path.Combine(_dir, "arena.verse");
            var text = await File.ReadAllTextAsync(file);
            var sameLength = text.Replace("Total", "Totol"); // same length, different bytes
            Assert.Equal(text.Length, sameLength.Length);
            File.WriteAllText(file, sameLength);
            await Task.Delay(600);
            Assert.False(IsCurrent(_semantic.GetSnapshot(_id)!.State),
                "same-length modification changes last-write time and must be detected");
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    // Scenario 3: modification with the last-write timestamp restored.
    // Bounded uncertainty: metadata-only verification cannot see this; the
    // behavior is documented (D-H318) and refresh reconciles authoritatively.
    [Fact]
    public async Task FW_03_TimestampRestoredModification_BoundedUncertainty_RefreshReconciles()
    {
        await RegisterAsync("test:fw-03");
        try
        {
            await Task.Delay(100);
            var file = Path.Combine(_dir, "arena.verse");
            var before = File.GetLastWriteTimeUtc(file);
            var text = await File.ReadAllTextAsync(file);
            File.WriteAllText(file, text.Replace("Total", "Totol"));
            File.SetLastWriteTimeUtc(file, before); // content changed, metadata restored

            await Task.Delay(600);
            // Bounded uncertainty: within the documented limitation the fast path
            // may still claim Current; the contract must not guarantee content
            // identity for metadata-identical states.
            var snapshot = _semantic.GetSnapshot(_id)!;

            // An explicit refresh must reconcile the index with the changed bytes.
            await _semantic.RefreshAsync(_id, "full", true, 120, CancellationToken.None);
            var search = await _semantic.SearchAsync(_id, "Totol", "symbol", null, 10,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Contains(search.Results, r => r.Name == "Totol");
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    // Scenario 5: file deletion.
    [Fact]
    public async Task FW_05_FileDeletion_DetectedAsStale()
    {
        await RegisterAsync("test:fw-05");
        try
        {
            await Task.Delay(100);
            File.Delete(Path.Combine(_dir, "arena.verse"));
            await Task.Delay(600);
            Assert.False(IsCurrent(_semantic.GetSnapshot(_id)!.State), "deleting the only file must not remain Current");
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    // Scenario 6: repository root deletion (fail-closed on enumeration failure).
    [Fact]
    public async Task FW_06_RepositoryRootDeletion_FailsClosedToStale()
    {
        await RegisterAsync("test:fw-06");
        try
        {
            await Task.Delay(100);
            Directory.Delete(_dir, true);
            await Task.Delay(600);
            var snapshot = _semantic.GetSnapshot(_id);
            Assert.NotNull(snapshot);
            Assert.False(IsCurrent(snapshot!.State),
                "a repository whose root cannot be enumerated must never claim Current");
        }
        finally
        {
            await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None);
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }
    }

    // Scenario 7: file creation.
    [Fact]
    public async Task FW_07_FileCreation_DetectedAsStale()
    {
        await RegisterAsync("test:fw-07");
        try
        {
            await Task.Delay(100);
            File.WriteAllText(Path.Combine(_dir, "extra.verse"), "Extra := class: var Z:int = 0");
            await Task.Delay(600);
            Assert.False(IsCurrent(_semantic.GetSnapshot(_id)!.State), "adding a file must not remain Current");
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    // Scenario 9: directory rename (repo root moved).
    [Fact]
    public async Task FW_09_RepositoryRootRename_FailsClosedOrDetects()
    {
        await RegisterAsync("test:fw-09");
        var moved = _dir + "-moved";
        try
        {
            await Task.Delay(100);
            Directory.Move(_dir, moved);
            await Task.Delay(600);
            var snapshot = _semantic.GetSnapshot(_id);
            Assert.NotNull(snapshot);
            Assert.False(IsCurrent(snapshot!.State), "a relocated repository root must not remain Current");
        }
        finally
        {
            await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None);
            if (Directory.Exists(moved)) Directory.Delete(moved, true);
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }
    }

    // Scenario 10: changes during filesystem enumeration window.
    // The verification is a single enumeration pass; a change landing after the
    // pass is inside the documented rate-limit window. The fail-closed rule
    // proven here: once Stale is cached, it never flips back to Current inside
    // the window, even if the source is restored.
    [Fact]
    public async Task FW_10_CachedStaleIsFailClosed_NeverConcealsWithinWindow()
    {
        await RegisterAsync("test:fw-10");
        var file = Path.Combine(_dir, "arena.verse");
        var original = await File.ReadAllTextAsync(file);
        try
        {
            await Task.Delay(100);
            File.AppendAllText(file, "\n# change");
            await Task.Delay(600);
            var stale = _semantic.GetSnapshot(_id)!;
            Assert.False(IsCurrent(stale.State));

            // restore the content inside the verification window: the cached
            // Stale outcome must stand (no concealment)
            File.WriteAllText(file, original);
            var stillStale = _semantic.GetSnapshot(_id)!;
            Assert.False(IsCurrent(stillStale.State),
                "a cached Stale outcome must never be replaced by Current inside the window");
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    // Scenario 12: multiple changes within the rate-limit interval.
    [Fact]
    public async Task FW_12_MultipleChangesWithinInterval_StillDetectedAfterWindow()
    {
        await RegisterAsync("test:fw-12");
        var file = Path.Combine(_dir, "arena.verse");
        try
        {
            await Task.Delay(100);
            for (var i = 0; i < 5; i++)
            {
                File.AppendAllText(file, $"\n# change {i}");
                await Task.Delay(30); // several changes inside one debounce interval
            }
            await Task.Delay(600);
            Assert.False(IsCurrent(_semantic.GetSnapshot(_id)!.State),
                "rapid successive changes must be detected after the window");
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    // Scenario 17: file disappearing between enumeration and later queries.
    // Deterministic proxy: delete the file immediately after a verification
    // (inside the window), then query past the window — detection must occur.
    [Fact]
    public async Task FW_17_FileDisappearsAfterVerification_DetectedPastWindow()
    {
        await RegisterAsync("test:fw-17");
        try
        {
            await Task.Delay(100);
            File.Delete(Path.Combine(_dir, "arena.verse"));
            await Task.Delay(600);
            var snapshot = _semantic.GetSnapshot(_id)!;
            Assert.False(IsCurrent(snapshot.State));
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }
    }

    // Scenario 19: repository registration/removal lifecycle.
    [Fact]
    public async Task FW_19_UnregisteredRepository_RefreshFailsClosedNotRegistered()
    {
        await RegisterAsync("test:fw-19");
        try
        {
            await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None);
            var result = await _semantic.RefreshAsync(_id, "incremental", true, 30, CancellationToken.None);
            Assert.False(result.Success, "refresh of an unregistered repository must not report success");
        }
        finally { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }
    }

    // Scenario 21: concurrent status, query and refresh requests.
    [Fact]
    public async Task FW_21_ConcurrentStatusQueryRefresh_ConsistentNoCorruption()
    {
        await RegisterAsync("test:fw-21");
        try
        {
            var tasks = Enumerable.Range(0, 12).Select(i => Task.Run(async () =>
            {
                switch (i % 3)
                {
                    case 0:
                        var s = _semantic.GetSnapshot(_id);
                        Assert.NotNull(s);
                        break;
                    case 1:
                        var e = await _semantic.ExploreAsync(_id, "Arena.Counter", 1, false, false, false,
                            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
                        Assert.NotNull(e.Symbol);
                        break;
                    default:
                        var r = await _semantic.RefreshAsync(_id, "incremental", true, 60, CancellationToken.None);
                        Assert.True(r.Success);
                        break;
                }
            })).ToArray();
            await Task.WhenAll(tasks);
            Assert.Equal(RepositoryRefreshState.Current, _semantic.GetSnapshot(_id)!.State);
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    // Scenario 20: refresh failure after a detected change must not fabricate
    // a fresh publication (repository root removed → refresh must fail closed).
    [Fact]
    public async Task FW_20_RefreshAfterRootRemoval_FailsClosedNoFabricatedPublication()
    {
        await RegisterAsync("test:fw-20");
        try
        {
            await Task.Delay(100);
            Directory.Delete(_dir, true);
            var result = await _semantic.RefreshAsync(_id, "full", true, 30, CancellationToken.None);
            if (result.Success)
            {
                // even a "successful" cycle must not claim Current for an
                // unenumerable repository
                Assert.False(IsCurrent(_semantic.GetSnapshot(_id)!.State));
            }
            Assert.False(IsCurrent(_semantic.GetSnapshot(_id)!.State));
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); }
    }

    public async ValueTask DisposeAsync()
    {
        if (_semantic is IAsyncDisposable sd) await sd.DisposeAsync();
        if (_host is IAsyncDisposable hd) await hd.DisposeAsync();
        if (_sp is IDisposable d) d.Dispose();
    }
}
