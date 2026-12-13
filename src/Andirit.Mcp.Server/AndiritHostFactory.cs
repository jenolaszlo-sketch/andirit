namespace Andirit.Mcp.Server.Host;

using Andirit;
using Andirit.CSharp;
using Andirit.TreeSitter;
using Andirit.Verse;

/// <summary>
/// Builds the Andirit host used by the MCP server.
/// <para>
/// The host builder starts with no language plugins, so an unconfigured host
/// indexes zero files and every graph query correctly returns empty results —
/// which is indistinguishable from "no matches" for a consumer. The server
/// therefore registers all supported language providers here, once, in one
/// auditable place.
/// </para>
/// </summary>
public static class AndiritHostFactory
{
    /// <summary>
    /// Creates an Andirit host with every supported language plugin registered:
    /// C# (Roslyn), TypeScript, JavaScript and Elixir (Tree-sitter), and the
    /// opt-in experimental Verse structural frontend.
    /// </summary>
    public static AndiritHost Create() =>
        new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .AddPlugin(new TreeSitterTypeScriptPlugin())
            .AddPlugin(new TreeSitterJavaScriptPlugin())
            .AddPlugin(new TreeSitterElixirPlugin())
            .AddVerse()
            .Build();
}
