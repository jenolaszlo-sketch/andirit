using System.Text.Json;
using Xunit;

namespace Andirit.Mcp.Transport.Tests;

/// <summary>
/// Permanent regression for DEF-OA04 (ANDIRIT-MCP-OPERATIONAL-ADOPTION-01).
/// <para>
/// The query tools (<c>explore</c>, <c>impact</c>, <c>navigate</c>,
/// <c>search</c>, <c>inspect</c>) accept and honour a <c>repositoryId</c>
/// argument, but it was absent from their advertised <c>inputSchema</c>. A
/// client that cannot see the parameter cannot use it, and the server's default
/// silently narrows every query to the first registered repository: with two
/// repositories registered, a search for a symbol in the second returns an empty
/// result that is indistinguishable from "does not exist".
/// </para>
/// <para>
/// This witness asserts the advertised contract, not the implementation, because
/// the defect lived in what the server publishes to its clients.
/// </para>
/// </summary>
public sealed class SchemaScopeWitnesses : IClassFixture<StdioServerFixture>
{
    /// <summary>Tools whose results are scoped to one repository.</summary>
    private static readonly string[] RepositoryScopedTools =
        ["explore", "impact", "navigate", "search", "inspect"];

    private readonly StdioServerFixture _server;

    public SchemaScopeWitnesses(StdioServerFixture server)
    {
        _server = server;
    }

    [Fact]
    public async Task DEF_OA04_EveryRepositoryScopedToolAdvertisesItsScopeParameter()
    {
        var list = await _server.SendAsync("tools/list", new { });
        var tools = list.GetProperty("result").GetProperty("tools");

        var advertised = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var tool in tools.EnumerateArray())
        {
            advertised[tool.GetProperty("name").GetString()!] =
                tool.GetProperty("inputSchema");
        }

        foreach (var name in RepositoryScopedTools)
        {
            Assert.True(advertised.TryGetValue(name, out var schema), $"tool {name} is not advertised");

            Assert.True(
                schema.TryGetProperty("properties", out var properties),
                $"tool {name} advertises no properties");

            Assert.True(
                properties.TryGetProperty("repositoryId", out var property),
                $"DEF-OA04: tool {name} accepts repositoryId but does not advertise it, " +
                "so a client cannot discover the scope parameter and silently receives " +
                "results from the first registered repository only");

            Assert.Equal(JsonValueKind.String, property.GetProperty("type").ValueKind);
        }
    }

    [Fact]
    public async Task DEF_OA04_RepositoryScopeParameterSurvivesARoundTrip()
    {
        // Proof that the advertised parameter is honoured end to end: an unknown
        // repository must be refused rather than silently substituted.
        var response = await _server.SendAsync("tools/call", new
        {
            name = "search",
            arguments = new { query = "MyClass", repositoryId = "test:not-registered" }
        });

        var result = response.GetProperty("result");
        Assert.True(result.GetProperty("isError").GetBoolean());
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var doc = JsonDocument.Parse(text);
        Assert.Equal(
            "not_registered",
            doc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task DEF_OA04_ToolInventoryRemainsExactlySeven()
    {
        var list = await _server.SendAsync("tools/list", new { });
        var names = list.GetProperty("result").GetProperty("tools")
            .EnumerateArray()
            .Select(t => t.GetProperty("name").GetString()!)
            .ToArray();

        Assert.Equal(7, names.Length);
        Assert.Contains("search", names);
    }
}
