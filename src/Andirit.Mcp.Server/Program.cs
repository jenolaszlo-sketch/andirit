using Andirit;
using Andirit.Mcp.Server.Configuration;
using Andirit.Mcp.Server.Host;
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

        // Configuration
        builder.Configuration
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

        // Andirit Host. All supported language plugins are registered by
        // AndiritHostFactory; an unconfigured host builder registers none, which
        // indexes zero files and silently answers every query with "no matches".
        builder.Services.AddSingleton<AndiritHost>(_ => AndiritHostFactory.Create());

        // Refresh Coordinator
        builder.Services.AddSingleton<IRefreshCoordinator>(sp =>
        {
            var host = sp.GetRequiredService<AndiritHost>();
            var logger = sp.GetRequiredService<ILogger<RefreshCoordinator>>();
            var options = sp.GetRequiredService<IOptions<McpServerOptions>>().Value.RefreshOptions;
            var timeProvider = TimeProvider.System;
            return new RefreshCoordinator(host, options, timeProvider);
        });

        // Semantic Service
        builder.Services.AddSingleton<ISemanticService, SemanticService>();

        // Tool Registry
        builder.Services.AddAndiritMcpTools();

        // MCP Server Host
        builder.Services.AddHostedService<McpServerHost>();

        // ActivitySource for telemetry
        builder.Services.AddSingleton(new ActivitySource("Andirit.Mcp"));

        var host = builder.Build();

        try
        {
            await host.RunAsync();
            return 0;
        }
        catch (Exception ex)
        {
            var logger = host.Services.GetRequiredService<ILogger<McpServerHost>>();
            logger.LogCritical(ex, "MCP Server terminated unexpectedly");
            return 1;
        }
    }
}
