namespace Andirit.Mcp.Server.Host;

using Andirit;
using Andirit.CSharp;
#if ANDIRIT_GREMLIN
using Andirit.Gremlin.InMemory;
#endif
using Andirit.LatticeDb;
using Andirit.TreeSitter;
using Andirit.Verse;
using Andirit.Mcp.Server.Configuration;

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
    /// <para>
    /// This creates an in-memory host (non-persistent). For persistent storage,
    /// use <see cref="CreateWithLatticeStore"/>.
    /// </para>
    /// </summary>
    public static AndiritHost Create() =>
        new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .AddPlugin(new TreeSitterTypeScriptPlugin())
            .AddPlugin(new TreeSitterJavaScriptPlugin())
            .AddPlugin(new TreeSitterElixirPlugin())
            .AddVerse()
            .Build();

    /// <summary>
    /// Creates an Andirit host with persistent LatticeDB storage.
    /// </summary>
    /// <param name="databasePath">Path to the LatticeDB database file.</param>
    /// <param name="options">Optional LatticeDB store options.</param>
    /// <returns>An Andirit host configured with the specified persistent store.</returns>
    public static AndiritHost CreateWithLatticeStore(string databasePath, LatticeDbStoreOptions? options = null) =>
        new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .AddPlugin(new TreeSitterTypeScriptPlugin())
            .AddPlugin(new TreeSitterJavaScriptPlugin())
            .AddPlugin(new TreeSitterElixirPlugin())
            .AddVerse()
            .UseLatticeStore(databasePath, options)
            .Build();

#if ANDIRIT_GREMLIN
    /// <summary>
    /// Creates a host configured with the opt-in volatile GremlinSharp InMemory
    /// reference store and every supported language plugin. This route is for
    /// development, tests and isolated demonstrations only: the graph is
    /// process-local and discarded on disposal. It never substitutes for
    /// durable storage.
    /// </summary>
    public static AndiritHost CreateWithGremlinInMemoryStore() =>
        CreateBuilder()
            .UseGremlinInMemoryStore()
            .Build();
#endif

    /// <summary>
    /// Creates an AndiritHostBuilder pre-configured with all supported language plugins.
    /// Callers can further customize (e.g., add custom plugins, configure store) before calling Build().
    /// </summary>
    public static AndiritHostBuilder CreateBuilder() =>
        new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .AddPlugin(new TreeSitterTypeScriptPlugin())
            .AddPlugin(new TreeSitterJavaScriptPlugin())
            .AddPlugin(new TreeSitterElixirPlugin())
            .AddVerse();
}
