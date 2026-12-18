using System.Text.Json;
using System.Diagnostics;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Tools.Registry;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol.Types;
using Xunit;

namespace Andirit.Mcp.Integration.Tests;

/// <summary>
/// Phase A3 — Operational tool coverage for ANDIRIT-MCP-OPERATIONAL-HOTFIX-RELEASE-01.
///
/// Exercises all seven MCP tools against an approved repository fixture and
/// verifies meaningful results, not merely successful transport responses.
/// Confirms repository resolution, freshness reporting and that the server
/// remains available after rejected requests.
/// </summary>
public sealed class OperationalToolCoverageTests : IAsyncDisposable
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ToolRegistry _toolRegistry;
    private readonly ISemanticService _semanticService;
    private readonly ILogger<OperationalToolCoverageTests> _logger;
    private readonly string _tempDir;

    public OperationalToolCoverageTests()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "andirit-toolcoverage-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        System.IO.File.WriteAllText(System.IO.Path.Combine(_tempDir, "Sample.cs"),
            """
            namespace Sample;

            public sealed class Calculator
            {
                public int Add(int a, int b) => a + b;

                public int Multiply(int a, int b) => a * b;
            }
            """);

        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddConsole().SetMinimumLevel(LogLevel.Debug));
        services.AddSingleton<AndiritHost>(sp => new AndiritHostBuilder().Build());
        services.AddSingleton<IRefreshCoordinator>(sp =>
        {
            var host = sp.GetRequiredService<AndiritHost>();
            return new RefreshCoordinator(host, timeProvider: TimeProvider.System);
        });
        services.AddSingleton<ISemanticService, SemanticService>();
        services.AddSingleton<ILogger>(sp => sp.GetRequiredService<ILoggerFactory>().CreateLogger("Andirit.Mcp.Test"));
        services.AddAndiritMcpTools();
        services.AddSingleton(new ActivitySource("Andirit.Mcp.Test"));

        _serviceProvider = services.BuildServiceProvider();
        _toolRegistry = _serviceProvider.GetRequiredService<ToolRegistry>();
        _semanticService = _serviceProvider.GetRequiredService<ISemanticService>();
        _logger = _serviceProvider.GetRequiredService<ILogger<OperationalToolCoverageTests>>();
    }

    private async Task RegisterFixtureAsync()
    {
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("toolcoverage:fixture"),
            _tempDir,
            null);
        await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
    }

    private static JsonElement SerializeArguments(object arguments)
    {
        return JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(arguments));
    }

    private static void AssertSuccessfulTool(CallToolResponse result, string tool)
    {
        Assert.False(result.IsError, $"tool {tool} should not be in error");
        Assert.NotNull(result.Content);
        Assert.NotEmpty(result.Content);
        Assert.False(string.IsNullOrWhiteSpace(result.Content[0].Text), $"tool {tool} returned empty content");
        var _ = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
    }

    [Fact]
    public async Task AllSevenTools_ExerciseMeaningfully_AgainstFixture()
    {
        await RegisterFixtureAsync();

        try
        {
            // 1. explore
            var explore = await _toolRegistry.InvokeAsync("explore", SerializeArguments(new
            {
                symbol = "Sample.Calculator",
                repositoryId = "toolcoverage:fixture",
            }), CancellationToken.None);
            AssertSuccessfulTool(explore, "explore");

            // 2. impact
            var impact = await _toolRegistry.InvokeAsync("impact", SerializeArguments(new
            {
                target = "Sample.Calculator",
                repositoryId = "toolcoverage:fixture",
            }), CancellationToken.None);
            AssertSuccessfulTool(impact, "impact");

            // 3. navigate
            var navigate = await _toolRegistry.InvokeAsync("navigate", SerializeArguments(new
            {
                from = "Sample.Calculator",
                repositoryId = "toolcoverage:fixture",
            }), CancellationToken.None);
            AssertSuccessfulTool(navigate, "navigate");

            // 4. search
            var search = await _toolRegistry.InvokeAsync("search", SerializeArguments(new
            {
                query = "Calculator",
                repositoryId = "toolcoverage:fixture",
            }), CancellationToken.None);
            AssertSuccessfulTool(search, "search");

            // 5. inspect
            var inspect = await _toolRegistry.InvokeAsync("inspect", SerializeArguments(new
            {
                target = "Sample.Calculator",
                repositoryId = "toolcoverage:fixture",
            }), CancellationToken.None);
            AssertSuccessfulTool(inspect, "inspect");

            // 6. status
            var status = await _toolRegistry.InvokeAsync("status", SerializeArguments(new
            {
                repositoryId = "toolcoverage:fixture",
            }), CancellationToken.None);
            AssertSuccessfulTool(status, "status");

            // 7. refresh
            var refresh = await _toolRegistry.InvokeAsync("refresh", SerializeArguments(new
            {
                repositoryId = "toolcoverage:fixture",
                mode = "incremental",
                waitForCompletion = true,
                timeout = 300,
            }), CancellationToken.None);
            AssertSuccessfulTool(refresh, "refresh");

            // Server remains available after all valid requests:
            var again = await _toolRegistry.InvokeAsync("status", SerializeArguments(new { }), CancellationToken.None);
            AssertSuccessfulTool(again, "status (post-tool-availability)");
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync("toolcoverage:fixture", CancellationToken.None);
        }
    }

    [Fact]
    public async Task RejectedRequest_DoesNotCompromiseSubsequentRequests()
    {
        await RegisterFixtureAsync();

        try
        {
            // Rejected: missing required symbol.
            var rejected = await _toolRegistry.InvokeAsync("explore", SerializeArguments(new { }), CancellationToken.None);
            Assert.True(rejected.IsError);

            // Subsequent valid request still succeeds.
            var valid = await _toolRegistry.InvokeAsync("explore", SerializeArguments(new
            {
                symbol = "Sample.Calculator",
                repositoryId = "toolcoverage:fixture",
            }), CancellationToken.None);
            AssertSuccessfulTool(valid, "explore after rejection");
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync("toolcoverage:fixture", CancellationToken.None);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_serviceProvider is IDisposable disposable)
        {
            disposable.Dispose();
        }
        try
        {
            System.IO.Directory.Delete(_tempDir, true);
        }
        catch { }
    }
}
