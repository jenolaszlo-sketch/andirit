namespace Andirit.Mcp.Tools.Extensions;

using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Shared JSON serialization options for MCP tool responses.
/// </summary>
public static class JsonSerialization
{
    /// <summary>
    /// JSON serializer options with camelCase naming policy for MCP protocol compliance.
    /// </summary>
    public static readonly JsonSerializerOptions McpOptions = new(JsonSerializerOptions.Default)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    static JsonSerialization()
    {
        // Enums (e.g. FreshnessInfo.State) must serialize as strings so clients
        // receive a stable, type-consistent schema across all responses.
        McpOptions.Converters.Add(new JsonStringEnumConverter());
    }
}
