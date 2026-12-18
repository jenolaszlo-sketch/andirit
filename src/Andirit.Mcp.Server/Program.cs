using Andirit;
using Andirit.Mcp.Server.Configuration;
using Andirit.Mcp.Server.Host;
using Andirit.Mcp.Server.Services;
using Andirit.Mcp.Tools.Registry;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;

/// <summary>
/// Entry point for the Andirit MCP Server.
/// </summary>
public static class Program
{
    /// <summary>
    /// Main entry point for the Andirit MCP Server.
    /// </summary>
    /// <param name="args">Command line arguments.</param>
    /// <returns>Exit code: 0 for success, 1 for failure.</returns>
    public static async Task<int> Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // Configuration discovery precedence (OD-03, deterministic and portable):
        //   1. Packaged defaults from the application base directory: the
        //      distributed tool carries its appsettings.json wherever it is
        //      installed, so the launch working directory cannot strip them.
        //   2. appsettings.json (and appsettings.{Environment}.json) from the
        //      content root (the process working directory): an explicit
        //      deployment override of the packaged defaults.
        //   3. Environment variables with the ANDIRIT_MCP_ prefix.
        //   4. Command-line arguments.
        // Later sources win, so explicit configuration remains authoritative
        // and a local file never silently disappears behind the packaged
        // defaults. Configuration resolution is logged below.
        var appBaseSettings = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        var appBaseEnvironmentSettings = Path.Combine(
            AppContext.BaseDirectory, $"appsettings.{builder.Environment.EnvironmentName}.json");
        builder.Configuration
            .AddJsonFile(appBaseSettings, optional: true)
            .AddJsonFile(appBaseEnvironmentSettings, optional: true)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
            .AddEnvironmentVariables("ANDIRIT_MCP_")
            .AddCommandLine(args);

        builder.Services.Configure<McpServerOptions>(builder.Configuration.GetSection("McpServer"));

        // Logging. All console logging must go to stderr: stdout carries the MCP
        // stdio protocol stream and any non-protocol output there corrupts it.
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
        builder.Logging.SetMinimumLevel(LogLevel.Information);

        // Repository Router (manages per-repository hosts, stores, and services)
        builder.Services.AddSingleton<RepositoryRouter>();

        // Routing Semantic Service (facade that delegates to per-repository SemanticService)
        builder.Services.AddSingleton<ISemanticService, RoutingSemanticService>();

        // Tool Registry
        builder.Services.AddAndiritMcpTools();

        // MCP Server Host
        builder.Services.AddHostedService<McpServerHost>();

        // ActivitySource for telemetry
        builder.Services.AddSingleton(new ActivitySource("Andirit.Mcp"));

        var host = builder.Build();

        // Configuration resolution is observable: record which configuration
        // files were discovered, where, and what the effective configuration
        // registers. The RepositoryRouter additionally logs the resulting
        // repository set at startup.
        var configurationLogger = host.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("Andirit.Mcp.Server.Configuration");
        var effectiveOptions = host.Services
            .GetRequiredService<IOptions<McpServerOptions>>().Value;
        configurationLogger.LogInformation(
            "Configuration resolved: application base {AppBase} (appsettings.json present: {AppBaseSettingsPresent}), working directory {WorkingDirectory} (appsettings.json present: {WorkingDirectorySettingsPresent}); repositories configured: {RepositoryCount}, storage mode: {StorageMode}",
            AppContext.BaseDirectory,
            File.Exists(appBaseSettings),
            Environment.CurrentDirectory,
            File.Exists(Path.Combine(Environment.CurrentDirectory, "appsettings.json")),
            effectiveOptions.Repositories?.Count() ?? 0,
            effectiveOptions.Storage.Mode);

        // Capture the logger factory before RunAsync: when startup fails inside
        // RunAsync the host disposes its service provider, so resolving a logger
        // from host.Services in the catch block threw ObjectDisposedException and
        // hid the real startup failure (for example a missing DatabaseRoot in
        // persistent storage mode) behind an unhandled disposal error.
        var startupFailureLogger = host.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("Andirit.Mcp.Server.Startup");
        try
        {
            await host.RunAsync();
            return 0;
        }
        catch (Exception ex)
        {
            startupFailureLogger.LogCritical(ex, "MCP Server terminated unexpectedly");
            return 1;
        }
    }
}
