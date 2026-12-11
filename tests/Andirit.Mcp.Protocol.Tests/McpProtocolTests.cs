using System.Diagnostics;
using System.Text.Json;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Abstractions.Tools;
using Andirit.Mcp.Server.Configuration;
using Andirit.Mcp.Tools.Registry;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol.Types;
using Xunit;

namespace Andirit.Mcp.Protocol.Tests;

/// <summary>
/// MCP protocol compliance tests for Andirit MCP server.
/// </summary>
public sealed class McpProtocolTests : IAsyncDisposable
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ToolRegistry _toolRegistry;
    private readonly ISemanticService _semanticService;
    private readonly AndiritHost _andiritHost;
    private readonly IRefreshCoordinator _refreshCoordinator;
    private readonly ILogger<McpProtocolTests> _logger;

    public McpProtocolTests()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddConsole().SetMinimumLevel(LogLevel.Debug));
        services.AddSingleton<AndiritHost>(sp => new AndiritHostBuilder().Build());
        services.AddSingleton<IRefreshCoordinator>(sp =>
        {
            var host = sp.GetRequiredService<AndiritHost>();
            return new RefreshCoordinator(host, timeProvider: TimeProvider.System);
        });
        services.AddSingleton<ISemanticService, SemanticService>();
        services.AddAndiritMcpTools();
        services.AddSingleton(new ActivitySource("Andirit.Mcp.Test"));

        _serviceProvider = services.BuildServiceProvider();
        _toolRegistry = _serviceProvider.GetRequiredService<ToolRegistry>();
        _semanticService = _serviceProvider.GetRequiredService<ISemanticService>();
        _andiritHost = _serviceProvider.GetRequiredService<AndiritHost>();
        _refreshCoordinator = _serviceProvider.GetRequiredService<IRefreshCoordinator>();
        _logger = _serviceProvider.GetRequiredService<ILogger<McpProtocolTests>>();
    }

    [Fact]
    public async Task Initialize_ValidCapabilities_Negotiated()
    {
        // Verify server capabilities are properly exposed
        var tools = _toolRegistry.GetToolDefinitions();
        
        Assert.Equal(7, tools.Count);
        Assert.Contains(tools, t => t.Name == "explore");
        Assert.Contains(tools, t => t.Name == "impact");
        Assert.Contains(tools, t => t.Name == "navigate");
        Assert.Contains(tools, t => t.Name == "search");
        Assert.Contains(tools, t => t.Name == "inspect");
        Assert.Contains(tools, t => t.Name == "status");
        Assert.Contains(tools, t => t.Name == "refresh");
    }

    [Fact]
    public async Task ToolDiscovery_ReturnsAllSevenTools()
    {
        var tools = _toolRegistry.GetToolDefinitions();
        
        Assert.Equal(7, tools.Count);
        
        // Verify each tool has required properties
        foreach (var tool in tools)
        {
            Assert.False(string.IsNullOrWhiteSpace(tool.Name));
            Assert.False(string.IsNullOrWhiteSpace(tool.Description));
            Assert.NotEqual(JsonValueKind.Undefined, tool.InputSchema.ValueKind);
        }
    }

    [Fact]
    public async Task ToolInvocation_Explore_WithValidArguments_ReturnsStructuredResponse()
    {
        // Register a test repository first
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");
        
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId($"test:{Guid.NewGuid():N}"),
            tempDir,
            null);
        
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        Assert.NotNull(snapshot);
        
        try
        {
            // Invoke explore tool
            var arguments = JsonSerializer.SerializeToElement(new
            {
                symbol = "Test.MyClass",
                depth = 1,
                includeReferences = false,
                includeCallers = false,
                includeImplementations = false,
                freshnessPolicy = "require_current",
                detail = "standard"
            });
            
            var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
            
            Assert.False(result.IsError);
            Assert.NotNull(result.Content);
            Assert.Single(result.Content);
            Assert.Equal("text", result.Content[0].Type);
            
            // Verify response is valid JSON
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
            Assert.True(response.ValueKind == JsonValueKind.Object);
            Assert.True(response.TryGetProperty("symbol", out _));
            Assert.True(response.TryGetProperty("freshness", out _));
            Assert.True(response.TryGetProperty("truncation", out _));
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task ToolInvocation_Explore_WithMissingRequiredParameter_ReturnsError()
    {
        var arguments = JsonSerializer.SerializeToElement(new
        {
            depth = 1
            // symbol is missing
        });
        
        var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
        
        Assert.True(result.IsError);
        Assert.NotNull(result.Content);
        Assert.Single(result.Content);
        
        var error = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
        Assert.True(error.TryGetProperty("error", out var errorObj));
        Assert.Equal("missing_parameter", errorObj.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ToolInvocation_Explore_WithInvalidRepository_ReturnsError()
    {
        // Don't register any repository
        var arguments = JsonSerializer.SerializeToElement(new
        {
            symbol = "Test.MyClass"
        });
        
        var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
        
        Assert.True(result.IsError);
        var error = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
        Assert.Equal("no_repositories", error.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task ToolInvocation_Impact_WithValidArguments_ReturnsStructuredResponse()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");
        
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId($"test:{Guid.NewGuid():N}"),
            tempDir,
            null);
        
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        
        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                target = "Test.MyClass",
                changeType = "modify",
                scope = "transitive",
                includeTests = true,
                freshnessPolicy = "require_current",
                detail = "standard"
            });
            
            var result = await _toolRegistry.InvokeAsync("impact", arguments, CancellationToken.None);
            
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
            Assert.True(response.TryGetProperty("directlyAffected", out _));
            Assert.True(response.TryGetProperty("transitivelyAffected", out _));
            Assert.True(response.TryGetProperty("breakingChanges", out _));
            Assert.True(response.TryGetProperty("testImpact", out _));
            Assert.True(response.TryGetProperty("freshness", out _));
            Assert.True(response.TryGetProperty("truncation", out _));
            Assert.True(response.TryGetProperty("riskScore", out _));
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task ToolInvocation_Navigate_WithValidArguments_ReturnsStructuredResponse()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");
        
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId($"test:{Guid.NewGuid():N}"),
            tempDir,
            null);
        
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        
        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                from = "Test.MyClass",
                direction = "callees",
                depth = 2,
                freshnessPolicy = "require_current",
                detail = "standard"
            });
            
            var result = await _toolRegistry.InvokeAsync("navigate", arguments, CancellationToken.None);
            
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
            Assert.True(response.TryGetProperty("nodes", out _));
            Assert.True(response.TryGetProperty("edges", out _));
            Assert.True(response.TryGetProperty("freshness", out _));
            Assert.True(response.TryGetProperty("truncation", out _));
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task ToolInvocation_Search_WithValidArguments_ReturnsStructuredResponse()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");
        
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId($"test:{Guid.NewGuid():N}"),
            tempDir,
            null);
        
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        
        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                query = "MyClass",
                kind = "symbol",
                limit = 20,
                freshnessPolicy = "require_current",
                detail = "summary"
            });
            
            var result = await _toolRegistry.InvokeAsync("search", arguments, CancellationToken.None);
            
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
            Assert.True(response.TryGetProperty("results", out _));
            Assert.True(response.TryGetProperty("totalCount", out _));
            Assert.True(response.TryGetProperty("freshness", out _));
            Assert.True(response.TryGetProperty("truncation", out _));
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task ToolInvocation_Inspect_WithValidArguments_ReturnsStructuredResponse()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");
        
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId($"test:{Guid.NewGuid():N}"),
            tempDir,
            null);
        
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        
        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                target = "Test",
                includePrivate = false,
                includeInherited = true,
                freshnessPolicy = "require_current",
                detail = "standard"
            });
            
            var result = await _toolRegistry.InvokeAsync("inspect", arguments, CancellationToken.None);
            
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
            Assert.True(response.TryGetProperty("publicApi", out _));
            Assert.True(response.TryGetProperty("members", out _));
            Assert.True(response.TryGetProperty("freshness", out _));
            Assert.True(response.TryGetProperty("truncation", out _));
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task ToolInvocation_Status_WithValidArguments_ReturnsStructuredResponse()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");
        
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId($"test:{Guid.NewGuid():N}"),
            tempDir,
            null);
        
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        
        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                includeFreshness = true,
                includeIndexStats = true
            });
            
            var result = await _toolRegistry.InvokeAsync("status", arguments, CancellationToken.None);
            
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
            Assert.True(response.TryGetProperty("repositories", out _));
            Assert.True(response.TryGetProperty("totalRepositories", out _));
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task ToolInvocation_Status_WithSpecificRepositoryId_ReturnsSingleRepository()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");
        
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId($"test:{Guid.NewGuid():N}"),
            tempDir,
            null);
        
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        
        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                repositoryId = descriptor.Id.Value,
                includeFreshness = true,
                includeIndexStats = true
            });
            
            var result = await _toolRegistry.InvokeAsync("status", arguments, CancellationToken.None);
            
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
            Assert.True(response.TryGetProperty("repositories", out var repos));
            Assert.Equal(1, repos.GetArrayLength());
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task ToolInvocation_Refresh_WithValidArguments_ReturnsStructuredResponse()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");
        
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId($"test:{Guid.NewGuid():N}"),
            tempDir,
            null);
        
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        
        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                repositoryId = descriptor.Id.Value,
                mode = "incremental",
                waitForCompletion = true,
                timeout = 300
            });
            
            var result = await _toolRegistry.InvokeAsync("refresh", arguments, CancellationToken.None);
            
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
            Assert.True(response.TryGetProperty("success", out _));
            Assert.True(response.TryGetProperty("publicationId", out _));
            Assert.True(response.TryGetProperty("indexedFiles", out _));
            Assert.True(response.TryGetProperty("durationMs", out _));
            Assert.True(response.TryGetProperty("freshness", out _));
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task ToolInvocation_Refresh_WithInvalidRepositoryId_ReturnsError()
    {
        var arguments = JsonSerializer.SerializeToElement(new
        {
            repositoryId = "invalid-repo-id",
            mode = "incremental",
            waitForCompletion = true,
            timeout = 300
        });
        
        var result = await _toolRegistry.InvokeAsync("refresh", arguments, CancellationToken.None);
        
        Assert.True(result.IsError);
        var responseText = result.Content[0].Text ?? "";
        
        var error = JsonSerializer.Deserialize<JsonElement>(responseText);
        var code = error.GetProperty("error").GetProperty("code").GetString();
        
        // The ID format is valid but not registered
        Assert.Equal("not_registered", code);
    }

    [Fact]
    public async Task ToolInvocation_UnknownTool_ReturnsError()
    {
        var arguments = JsonSerializer.SerializeToElement(new { });
        
        var result = await _toolRegistry.InvokeAsync("unknown_tool", arguments, CancellationToken.None);
        
        Assert.True(result.IsError);
        var error = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
        Assert.Equal("tool_not_found", error.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task ResponseBudget_EnforcedOnExplore()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");
        
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId($"test:{Guid.NewGuid():N}"),
            tempDir,
            null);
        
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        
        try
        {
            // Very restrictive budget
            var arguments = JsonSerializer.SerializeToElement(new
            {
                symbol = "Test.MyClass",
                responseBudget = new
                {
                    maxTokens = 10,
                    maxNodes = 1,
                    maxEdges = 1,
                    maxDepth = 1,
                    preferSummary = true
                },
                detail = "standard"
            });
            
            var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
            
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
            Assert.True(response.TryGetProperty("truncation", out var truncation));
            
            // With empty results (placeholder implementation), truncation should not occur
            // but the truncation object should be present
            Assert.True(truncation.TryGetProperty("truncated", out _));
            Assert.True(truncation.TryGetProperty("returnedCount", out _));
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task FreshnessPolicy_RequireCurrent_WhenUninitialized_ReturnsError()
    {
        // Don't register any repository - so freshness is uninitialized
        var arguments = JsonSerializer.SerializeToElement(new
        {
            symbol = "Test.MyClass",
            freshnessPolicy = "require_current"
        });
        
        var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
        
        Assert.True(result.IsError);
        var error = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
        Assert.Equal("no_repositories", error.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task DetailLevel_Summary_ReturnsMinimalFields()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");
        
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId($"test:{Guid.NewGuid():N}"),
            tempDir,
            null);
        
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        
        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                symbol = "Test.MyClass",
                detail = "summary"
            });
            
            var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
            
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
            
            // Summary should have counts but not full arrays
            Assert.True(response.TryGetProperty("declarationCount", out _));
            Assert.True(response.TryGetProperty("referenceCount", out _));
            Assert.True(response.TryGetProperty("callerCount", out _));
            Assert.True(response.TryGetProperty("implementationCount", out _));
            Assert.False(response.TryGetProperty("declarations", out _));
            Assert.False(response.TryGetProperty("references", out _));
            Assert.False(response.TryGetProperty("callers", out _));
            Assert.False(response.TryGetProperty("implementations", out _));
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task DetailLevel_Standard_ReturnsFullArrays()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");
        
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId($"test:{Guid.NewGuid():N}"),
            tempDir,
            null);
        
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        
        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                symbol = "Test.MyClass",
                detail = "standard"
            });
            
            var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
            
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content[0].Text!);
            
            // Standard should have full arrays
            Assert.True(response.TryGetProperty("declarations", out _));
            Assert.True(response.TryGetProperty("references", out _));
            Assert.True(response.TryGetProperty("callers", out _));
            Assert.True(response.TryGetProperty("implementations", out _));
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task ResponseIncludesFreshnessMetadata()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");
        
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId($"test:{Guid.NewGuid():N}"),
            tempDir,
            null);
        
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        
        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                symbol = "Test.MyClass"
            });
            
            var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
            
            Assert.False(result.IsError);
            Assert.NotNull(result.Content);
            Assert.NotEmpty(result.Content);
            
            var responseText = result.Content[0].Text ?? "";
            
            // Throw exception with response text to see it in test output
            if (string.IsNullOrEmpty(responseText))
            {
                throw new InvalidOperationException("Response text is empty");
            }
            
            var response = JsonSerializer.Deserialize<JsonElement>(responseText);
            
            Assert.True(response.TryGetProperty("freshness", out var freshness), "freshness property not found");
            Assert.True(freshness.TryGetProperty("state", out _));
            Assert.True(freshness.TryGetProperty("generation", out _));
            Assert.True(freshness.TryGetProperty("pendingInvalidations", out _));
            Assert.True(freshness.TryGetProperty("lastRefresh", out _));
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_refreshCoordinator is IAsyncDisposable asyncDisposable)
        {
            await asyncDisposable.DisposeAsync();
        }
        else
        {
            _refreshCoordinator?.Dispose();
        }
        
        if (_serviceProvider is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
}