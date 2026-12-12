using System.Text.Json;
using Xunit;

namespace Andirit.Mcp.Transport.Tests;

/// <summary>
/// Permanent production-transport regression: drives the actual server executable
/// over stdio with an independent raw JSON-RPC client. These tests fail if tool
/// registration becomes a no-op, if discovery/invocation is disconnected from the
/// registry, if a required tool is omitted, or if the public response serialization
/// violates the accepted contract.
/// </summary>
public sealed class TransportTests : IClassFixture<StdioServerFixture>, IAsyncLifetime
{
    private static readonly string[] ExpectedTools =
        ["explore", "impact", "navigate", "search", "inspect", "status", "refresh"];

    private readonly StdioServerFixture _server;

    public TransportTests(StdioServerFixture server)
    {
        _server = server;
    }

    public async Task InitializeAsync()
    {
        var init = await _server.SendAsync("initialize", new
        {
            protocolVersion = "2024-11-05",
            capabilities = new { },
            clientInfo = new { name = "transport-tests", version = "1.0" }
        });
        Assert.True(init.TryGetProperty("result", out var result));
        Assert.True(result.TryGetProperty("serverInfo", out _));

        await _server.SendAsync("notifications/initialized", new { }, isNotification: true);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ToolsList_AdvertisesAllSevenTools()
    {
        var list = await _server.SendAsync("tools/list", new { });
        var tools = list.GetProperty("result").GetProperty("tools");
        var names = tools.EnumerateArray().Select(t => t.GetProperty("name").GetString()).ToArray();
        foreach (var expected in ExpectedTools)
        {
            Assert.Contains(expected, names);
        }
        Assert.Equal(7, names.Length);
    }

    [Fact]
    public async Task ToolDefinitions_HaveDescriptionAndInputSchema()
    {
        var list = await _server.SendAsync("tools/list", new { });
        foreach (var tool in list.GetProperty("result").GetProperty("tools").EnumerateArray())
        {
            Assert.False(string.IsNullOrWhiteSpace(tool.GetProperty("description").GetString()));
            Assert.True(tool.TryGetProperty("inputSchema", out var schema));
            Assert.Equal(JsonValueKind.Object, schema.ValueKind);
        }
    }

    [Fact]
    public async Task Explore_RegisteredRepository_SucceedsWithStringFreshnessState()
    {
        var response = await _server.SendAsync("tools/call", new
        {
            name = "explore",
            arguments = new { symbol = "Test.MyClass" }
        });
        var result = response.GetProperty("result");
        Assert.False(result.GetProperty("isError").GetBoolean());
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var doc = JsonDocument.Parse(text);
        Assert.True(doc.RootElement.TryGetProperty("freshness", out var freshness));
        var state = freshness.GetProperty("state");
        Assert.Equal(JsonValueKind.String, state.ValueKind);
        Assert.True(freshness.TryGetProperty("generation", out var generation));
        Assert.Equal(JsonValueKind.String, generation.ValueKind);
    }

    [Fact]
    public async Task Explore_UnknownRepository_ReturnsNotRegisteredEnvelope()
    {
        var response = await _server.SendAsync("tools/call", new
        {
            name = "explore",
            arguments = new { symbol = "Test.MyClass", repositoryId = "test:does-not-exist" }
        });
        var result = response.GetProperty("result");
        Assert.True(result.GetProperty("isError").GetBoolean());
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var doc = JsonDocument.Parse(text);
        Assert.Equal("not_registered", doc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task Refresh_UnregisteredRepository_ReturnsNotRegisteredEnvelope()
    {
        var response = await _server.SendAsync("tools/call", new
        {
            name = "refresh",
            arguments = new { repositoryId = "unregistered:repo", mode = "incremental", waitForCompletion = true, timeout = 30 }
        });
        var result = response.GetProperty("result");
        Assert.True(result.GetProperty("isError").GetBoolean());
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var doc = JsonDocument.Parse(text);
        Assert.Equal("not_registered", doc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task UnknownTool_ReturnsToolNotFoundEnvelope()
    {
        var response = await _server.SendAsync("tools/call", new
        {
            name = "no_such_tool",
            arguments = new { }
        });
        var result = response.GetProperty("result");
        Assert.True(result.GetProperty("isError").GetBoolean());
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var doc = JsonDocument.Parse(text);
        Assert.Equal("tool_not_found", doc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task Refresh_RegisteredRepository_ReturnsRunPrefixedPublicationId()
    {
        var response = await _server.SendAsync("tools/call", new
        {
            name = "refresh",
            arguments = new { repositoryId = _server.RepositoryId, mode = "incremental", waitForCompletion = true, timeout = 60 }
        });
        var result = response.GetProperty("result");
        Assert.False(result.GetProperty("isError").GetBoolean());
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var doc = JsonDocument.Parse(text);
        var publicationId = doc.RootElement.GetProperty("publicationId").GetString();
        Assert.False(string.IsNullOrWhiteSpace(publicationId));
        Assert.StartsWith("run:", publicationId);
    }

    [Fact]
    public async Task Status_RegisteredRepository_Succeeds()
    {
        var response = await _server.SendAsync("tools/call", new
        {
            name = "status",
            arguments = new { }
        });
        Assert.False(response.GetProperty("result").GetProperty("isError").GetBoolean());
    }

    [Fact]
    public async Task Stdout_CarriesOnlyProtocolJson()
    {
        // Exercise several requests; any non-JSON line on stdout is protocol corruption.
        await _server.SendAsync("tools/list", new { });
        await _server.SendAsync("tools/call", new { name = "status", arguments = new { } });
        Assert.Equal(0, _server.StdoutNoiseLines);
    }
}

/// <summary>
/// Clean shutdown: after the client closes stdin, the server process must exit on
/// its own. Uses its own server instance so it does not disturb the shared fixture.
/// </summary>
public sealed class CleanShutdownTests
{
    [Fact]
    public async Task Server_ExitsCleanlyOnStdinEof()
    {
        await using var server = new StdioServerFixture();
        var init = await server.SendAsync("initialize", new
        {
            protocolVersion = "2024-11-05",
            capabilities = new { },
            clientInfo = new { name = "transport-tests", version = "1.0" }
        });
        Assert.True(init.TryGetProperty("result", out _));

        server.CloseStdin();
        Assert.True(server.WaitForExit(15000), "server did not exit within 15s of stdin EOF");
    }
}
