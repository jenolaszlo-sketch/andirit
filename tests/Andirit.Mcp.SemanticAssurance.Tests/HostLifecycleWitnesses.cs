using System.Diagnostics;
using Andirit;
using Andirit.Mcp.Server.Configuration;
using Andirit.Mcp.Server.Host;
using Andirit.Mcp.Tools.Registry;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Andirit.Verse;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace Andirit.Mcp.SemanticAssurance.Tests;

/// <summary>
/// Host-level lifecycle witnesses (Phase G, D-H326 REM-01/REM-02).
/// SW-HOST-01 pins fail-closed startup for an invalid repository id; SW-HOST-02
/// pins lifecycle-guard idempotency for stop paths.
/// </summary>
public sealed class HostLifecycleWitnesses : IAsyncDisposable
{
    private readonly IServiceProvider _sp;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;
    private readonly ToolRegistry _tools;

    public HostLifecycleWitnesses()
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
        _tools = _sp.GetRequiredService<ToolRegistry>();
    }

    private McpServerHost CreateHost(McpServerOptions options)
    {
        var logger = _sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<McpServerHost>>();
        var router = new RepositoryRouter(
            new OptionsWrapper<McpServerOptions>(options),
            _sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<RepositoryRouter>>(),
            new ActivitySource("Andirit.Mcp.Test.HostLifecycle"));
        return new McpServerHost(
            logger,
            new OptionsWrapper<McpServerOptions>(options),
            _tools,
            _semantic,
            router,
            activitySource: null,
            lifetime: null);
    }

    // SW-HOST-01: an invalid repository id in configuration must fail startup —
    // the server must not silently run "successfully" with an unindexed repository
    // (the observable half of mutant #52's concern).
    [Fact]
    public async Task SW_HOST_01_InvalidRepositoryIdInConfiguration_FailsStartupClosed()
    {
        var dir = Path.Combine(Path.GetTempPath(), "andirit-host-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "arena.verse"), "Arena := module: Counter := class: var Total:int = 0");
        try
        {
            var options = new McpServerOptions
            {
                Transport = TransportMode.Stdio,
                Repositories = new[]
                {
                    new RepositoryRegistration
                    {
                        Location = dir,
                        // Invalid by the CodeRepositoryId contract (control characters
                        // are rejected) — the host must fail startup, not run silently.
                        RepositoryId = "bad\u0001id",
                    }
                }
            };
            // Fail-closed: an invalid repository identity must stop startup — at
            // configuration binding (router construction) or at start.
            await Assert.ThrowsAnyAsync<Exception>(async () =>
            {
                var host = CreateHost(options);
                await host.StartAsync(CancellationToken.None);
            });
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    // SW-HOST-02: lifecycle guards are idempotent — stopping a host that never
    // started, and stopping twice, must not throw (mutant #22 family).
    [Fact]
    public async Task SW_HOST_02_StopLifecycleGuards_AreIdempotent()
    {
        var options = new McpServerOptions
        {
            Transport = TransportMode.Stdio,
            Repositories = Array.Empty<RepositoryRegistration>()
        };
        var host = CreateHost(options);
        await host.StopAsync(CancellationToken.None);
        await host.StopAsync(CancellationToken.None);
        await host.DisposeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_semantic is IAsyncDisposable sd) await sd.DisposeAsync();
        if (_host is IAsyncDisposable hd) await hd.DisposeAsync();
        if (_sp is IDisposable d) d.Dispose();
    }
}
