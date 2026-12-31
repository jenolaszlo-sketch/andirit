namespace Andirit.Mcp.Server.Configuration;

/// <summary>Recognized graph store backend names.</summary>
public static class GraphStoreBackends
{
    /// <summary>The existing default store selection (unchanged behaviour).</summary>
    public const string Default = "Default";

    /// <summary>The opt-in volatile GremlinSharp InMemory reference backend.</summary>
    public const string GremlinInMemory = "GremlinInMemory";
}

/// <summary>
/// Validates the graph store backend selection before any provider is constructed.
/// Unknown, unavailable and held (SQLite/Hybrid/SQLitePCL/WASM) selections fail
/// closed with an actionable diagnostic and never fall back to another backend.
/// </summary>
public static class GraphStoreBackendConfiguration
{
    /// <summary>
    /// Whether this build includes the GremlinSharp InMemory reference backend.
    /// The dependency is opt-in at build time; a build without the authenticated
    /// GremlinSharp source rejects the selection with an actionable diagnostic.
    /// </summary>
    public static bool IsGremlinInMemoryAvailable
    {
        get
        {
#if ANDIRIT_GREMLIN
            return true;
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// Validates and normalizes <see cref="StorageOptions.Backend"/> together with
    /// the repository registrations before store construction.
    /// </summary>
    public static string Validate(
        StorageOptions storage,
        IEnumerable<RepositoryRegistration>? registrations = null)
    {
        ArgumentNullException.ThrowIfNull(storage);
        var raw = string.IsNullOrWhiteSpace(storage.Backend)
            ? GraphStoreBackends.Default
            : storage.Backend.Trim();

        if (string.Equals(raw, GraphStoreBackends.Default, StringComparison.OrdinalIgnoreCase))
            return GraphStoreBackends.Default;

        if (string.Equals(raw, GraphStoreBackends.GremlinInMemory, StringComparison.OrdinalIgnoreCase))
        {
            if (storage.Mode == StorageMode.Persistent)
            {
                throw new InvalidOperationException(
                    "McpServer:Storage:Backend=GremlinInMemory is a volatile reference backend and " +
                    "cannot be combined with McpServer:Storage:Mode=Persistent. Set Mode to InMemory " +
                    "or select another backend explicitly. Nothing was constructed.");
            }
            if (!string.IsNullOrWhiteSpace(storage.DatabaseRoot))
            {
                throw new InvalidOperationException(
                    "McpServer:Storage:Backend=GremlinInMemory is volatile and does not use " +
                    "McpServer:Storage:DatabaseRoot. Remove DatabaseRoot or select the Default backend. " +
                    "Nothing was constructed.");
            }
            if (registrations is not null &&
                registrations.Any(registration =>
                    registration is not null && !string.IsNullOrWhiteSpace(registration.DatabasePath)))
            {
                throw new InvalidOperationException(
                    "McpServer:Storage:Backend=GremlinInMemory is volatile and does not use a " +
                    "repository DatabasePath. Remove the per-repository DatabasePath or select the " +
                    "Default backend. Nothing was constructed.");
            }
#if ANDIRIT_GREMLIN
            return GraphStoreBackends.GremlinInMemory;
#else
            throw new InvalidOperationException(
                "McpServer:Storage:Backend=GremlinInMemory was requested, but this Andirit.Mcp.Server " +
                "build does not include the GremlinSharp neutral store dependency. Rebuild with an " +
                "authenticated GremlinSharp source tree supplied via " +
                "-p:GremlinSharpSourceRoot=<path> (see docs/gremlin-store.md). Nothing was constructed " +
                "and no fallback backend was selected.");
#endif
        }

        var lower = raw.ToLowerInvariant();
        if (lower.Contains("sqlite", StringComparison.Ordinal) ||
            lower.Contains("hybrid", StringComparison.Ordinal) ||
            lower.Contains("wasm", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"McpServer:Storage:Backend='{raw}' is on security hold and is not available in this " +
                $"build. Supported values: {GraphStoreBackends.Default} (existing store) and " +
                $"{GraphStoreBackends.GremlinInMemory} (volatile opt-in reference backend). " +
                "Nothing was constructed and no fallback backend was selected.");
        }

        throw new InvalidOperationException(
            $"Unknown McpServer:Storage:Backend value '{raw}'. Supported values: " +
            $"{GraphStoreBackends.Default} (existing store) and {GraphStoreBackends.GremlinInMemory} " +
            "(volatile opt-in reference backend). Nothing was constructed and no fallback backend was selected.");
    }
}
