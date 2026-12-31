using Andirit;
using Andirit.Gremlin;
using GremlinSharp;

namespace Andirit.Gremlin.InMemory;

/// <summary>
/// Composition-owned lifetime for the opt-in volatile GremlinSharp InMemory
/// reference backend. One provider instance is created per store and reused for
/// the lifetime of the owning host/repository scope; it is never re-created per
/// request or per query.
/// </summary>
/// <remarks>
/// The provider is volatile: no persistence, reopen, crash-recovery or
/// multi-process guarantee applies. Disposing this store disposes the adapter;
/// the GremlinSharp InMemory provider holds only managed process-local state.
/// </remarks>
public sealed class GremlinInMemoryGraphStore :
    ICodeGraphStore,
    ICodeGraphStoreHealthCheck,
    IDisposable
{
    private readonly InMemoryGraph _provider;
    private readonly GremlinCodeGraphStore _store;
    private bool _disposed;

    public GremlinInMemoryGraphStore()
        : this(new InMemoryGraph())
    {
    }

    public GremlinInMemoryGraphStore(InMemoryGraph provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _provider = provider;
        _store = new GremlinCodeGraphStore(provider);
    }

    /// <summary>The shared neutral provider contract; the same instance backs every operation.</summary>
    public IGraphConsistentProvider Provider => _provider;

    /// <summary>The owned provider-neutral adapter (diagnostics, metrics and fault witnesses).</summary>
    public GremlinCodeGraphStore Store => _store;

    /// <summary>The provider publication token of the shared InMemory instance.</summary>
    public GraphPublicationToken CurrentPublicationToken => _provider.CurrentPublicationToken;

    public ValueTask UpsertRepositoryAsync(CodeRepositoryManifest repository, CancellationToken cancellationToken = default) =>
        _store.UpsertRepositoryAsync(repository, cancellationToken);

    public ValueTask<CodeRepositoryManifest?> GetRepositoryAsync(CodeRepositoryId repositoryId, CancellationToken cancellationToken = default) =>
        _store.GetRepositoryAsync(repositoryId, cancellationToken);

    public ValueTask StoreIndexRunAsync(CodeIndexRunManifest run, CancellationToken cancellationToken = default) =>
        _store.StoreIndexRunAsync(run, cancellationToken);

    public ValueTask<CodeIndexRunManifest?> GetIndexRunAsync(CodeRepositoryId repositoryId, CodeIndexRunId runId, CancellationToken cancellationToken = default) =>
        _store.GetIndexRunAsync(repositoryId, runId, cancellationToken);

    public ValueTask CompleteIndexRunAsync(CodeIndexRunManifest completedRun, CodeRepositoryIndexState state, CancellationToken cancellationToken = default) =>
        _store.CompleteIndexRunAsync(completedRun, state, cancellationToken);

    public ValueTask<CodeRepositoryIndexState?> GetLatestIndexStateAsync(CodeRepositoryId repositoryId, CancellationToken cancellationToken = default) =>
        _store.GetLatestIndexStateAsync(repositoryId, cancellationToken);

    public ValueTask StageIndexUnitAsync(CodeIndexUnitReplacement replacement, CancellationToken cancellationToken = default) =>
        _store.StageIndexUnitAsync(replacement, cancellationToken);

    public ValueTask StageIndexUnitDeletionAsync(CodeRepositoryId repositoryId, CodeIndexRunId indexRunId, CodePluginId pluginId, CodeIndexUnitId indexUnitId, CancellationToken cancellationToken = default) =>
        _store.StageIndexUnitDeletionAsync(repositoryId, indexRunId, pluginId, indexUnitId, cancellationToken);

    public ValueTask<CodeGraphPublication?> GetLatestPublicationAsync(CodeRepositoryId repositoryId, CancellationToken cancellationToken = default) =>
        _store.GetLatestPublicationAsync(repositoryId, cancellationToken);

    public ValueTask<IReadOnlyList<CodeIndexUnitReplacement>> GetPublishedUnitsAsync(CodeRepositoryId repositoryId, CancellationToken cancellationToken = default) =>
        _store.GetPublishedUnitsAsync(repositoryId, cancellationToken);

    public ValueTask<CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphNode>>?> FindNodesByQualifiedNameWithProvenanceAsync(CodeRepositoryId repositoryId, string qualifiedName, CancellationToken cancellationToken = default) =>
        _store.FindNodesByQualifiedNameWithProvenanceAsync(repositoryId, qualifiedName, cancellationToken);

    public ValueTask<CodeGraphQueryEnvelope<CodeGraphTraversalResult>?> TraverseWithProvenanceAsync(CodeRepositoryId repositoryId, CodeGraphTraversalQuery query, CancellationToken cancellationToken = default) =>
        _store.TraverseWithProvenanceAsync(repositoryId, query, cancellationToken);

    public ValueTask<CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphDeclaration>>?> GetDeclarationsWithProvenanceAsync(CodeRepositoryId repositoryId, CodeSymbolId symbolId, CancellationToken cancellationToken = default) =>
        _store.GetDeclarationsWithProvenanceAsync(repositoryId, symbolId, cancellationToken);

    public ValueTask<CodeGraphNode?> GetNodeAsync(CodeRepositoryId repositoryId, CodeNodeId nodeId, CancellationToken cancellationToken = default) =>
        _store.GetNodeAsync(repositoryId, nodeId, cancellationToken);

    public ValueTask<CodeGraphNode?> FindSymbolAsync(CodeRepositoryId repositoryId, CodeSymbolId symbolId, CancellationToken cancellationToken = default) =>
        _store.FindSymbolAsync(repositoryId, symbolId, cancellationToken);

    public ValueTask<IReadOnlyList<CodeGraphNode>> FindNodesByQualifiedNameAsync(CodeRepositoryId repositoryId, string qualifiedName, CancellationToken cancellationToken = default) =>
        _store.FindNodesByQualifiedNameAsync(repositoryId, qualifiedName, cancellationToken);

    public ValueTask<CodeNamePatternResult> FindNodesByNamePatternAsync(CodeRepositoryId repositoryId, string pattern, int maxResults = CodeNamePatternResult.DefaultMaxResults, CancellationToken cancellationToken = default) =>
        _store.FindNodesByNamePatternAsync(repositoryId, pattern, maxResults, cancellationToken);

    public ValueTask<IReadOnlyList<CodeGraphDeclaration>> GetDeclarationsAsync(CodeRepositoryId repositoryId, CodeSymbolId symbolId, CancellationToken cancellationToken = default) =>
        _store.GetDeclarationsAsync(repositoryId, symbolId, cancellationToken);

    public ValueTask<CodeGraphTraversalResult> TraverseAsync(CodeRepositoryId repositoryId, CodeGraphTraversalQuery query, CancellationToken cancellationToken = default) =>
        _store.TraverseAsync(repositoryId, query, cancellationToken);

    public ValueTask<CodeGraphStoreHealth> CheckHealthAsync(CancellationToken cancellationToken = default) =>
        _store.CheckHealthAsync(cancellationToken);

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _store.Dispose();
    }
}
