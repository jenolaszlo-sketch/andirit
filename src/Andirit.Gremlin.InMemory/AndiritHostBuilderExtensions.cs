using Andirit;

namespace Andirit.Gremlin.InMemory;

/// <summary>Composition-time opt-in for the volatile GremlinSharp InMemory reference store.</summary>
public static class AndiritHostBuilderExtensions
{
    /// <summary>
    /// Configures the host with a new single-instance GremlinSharp InMemory
    /// reference store whose lifetime is owned by the host. The store is
    /// volatile (process-local) and never substitutes for a durable provider.
    /// </summary>
    public static AndiritHostBuilder UseGremlinInMemoryStore(this AndiritHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.UseStore(() => new GremlinInMemoryGraphStore());
    }
}
