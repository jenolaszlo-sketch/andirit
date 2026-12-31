using GremlinSharp;

namespace Andirit.Gremlin.Tests;

internal sealed class NonConsistentProvider : IGraphProvider
{
    private readonly IGraphProvider _inner;

    public NonConsistentProvider(IGraphProvider inner) => _inner = inner;

    public GraphCapabilities Capabilities => _inner.Capabilities;

    public IGraphSession OpenSession(bool readOnly) => _inner.OpenSession(readOnly);
}

internal sealed class CapabilityOverrideProvider : IGraphConsistentProvider
{
    private readonly IGraphConsistentProvider _inner;

    public CapabilityOverrideProvider(IGraphConsistentProvider inner, string capabilityName)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        var source = inner.ConsistencyCapabilities;
        var forced = CapabilityStatus.Unsupported("negative-control-capability-withheld");
        ConsistencyCapabilities = new ConsistencyCapabilities
        {
            AtomicUnitOfWork = capabilityName == nameof(ConsistencyCapabilities.AtomicUnitOfWork) ? forced : source.AtomicUnitOfWork,
            Rollback = capabilityName == nameof(ConsistencyCapabilities.Rollback) ? forced : source.Rollback,
            ReadYourWrites = capabilityName == nameof(ConsistencyCapabilities.ReadYourWrites) ? forced : source.ReadYourWrites,
            AtomicBatch = capabilityName == nameof(ConsistencyCapabilities.AtomicBatch) ? forced : source.AtomicBatch,
            SnapshotIsolation = capabilityName == nameof(ConsistencyCapabilities.SnapshotIsolation) ? forced : source.SnapshotIsolation,
            AtomicGraphIndexPublication = capabilityName == nameof(ConsistencyCapabilities.AtomicGraphIndexPublication) ? forced : source.AtomicGraphIndexPublication,
            OptimisticConcurrency = capabilityName == nameof(ConsistencyCapabilities.OptimisticConcurrency) ? forced : source.OptimisticConcurrency,
            Cancellation = capabilityName == nameof(ConsistencyCapabilities.Cancellation) ? forced : source.Cancellation,
            ReadOnlyEnforcement = capabilityName == nameof(ConsistencyCapabilities.ReadOnlyEnforcement) ? forced : source.ReadOnlyEnforcement,
            Durability = source.Durability,
            CrashRecovery = source.CrashRecovery,
            MultiProcess = source.MultiProcess,
        };
    }

    public GraphCapabilities Capabilities => _inner.Capabilities;
    public ConsistencyCapabilities ConsistencyCapabilities { get; }
    public GraphPublicationToken CurrentPublicationToken => _inner.CurrentPublicationToken;
    public IGraphSession OpenSession(bool readOnly) => _inner.OpenSession(readOnly);
    public IGraphUnitOfWork BeginUnitOfWork(bool readOnly = false, CancellationToken cancellationToken = default) =>
        _inner.BeginUnitOfWork(readOnly, cancellationToken);
    public IGraphSnapshot OpenSnapshot() => _inner.OpenSnapshot();
}

internal sealed class CardinalityHidingProvider : IGraphConsistentProvider
{
    private readonly IGraphConsistentProvider _inner;

    public CardinalityHidingProvider(IGraphConsistentProvider inner) => _inner = inner;

    public GraphCapabilities Capabilities => _inner.Capabilities;
    public ConsistencyCapabilities ConsistencyCapabilities => _inner.ConsistencyCapabilities;
    public GraphPublicationToken CurrentPublicationToken => _inner.CurrentPublicationToken;
    public IGraphSession OpenSession(bool readOnly) => _inner.OpenSession(readOnly);
    public IGraphSnapshot OpenSnapshot() => _inner.OpenSnapshot();

    public IGraphUnitOfWork BeginUnitOfWork(bool readOnly = false, CancellationToken cancellationToken = default) =>
        new UnitProxy(_inner.BeginUnitOfWork(readOnly, cancellationToken));

    private sealed class UnitProxy : IGraphUnitOfWork
    {
        private readonly IGraphUnitOfWork _inner;

        public UnitProxy(IGraphUnitOfWork inner) => _inner = inner;

        public GraphPublicationToken BaseToken => _inner.BaseToken;
        public GraphUnitState State => _inner.State;
        public IEnumerable<IVertex> Vertices() => _inner.Vertices();
        public IEnumerable<IEdge> Edges() => _inner.Edges();
        public IVertex? VertexById(object id) => _inner.VertexById(id);
        public IEdge? EdgeById(object id) => _inner.EdgeById(id);
        public IEnumerable<IVertex> VerticesByLabel(string label) => _inner.VerticesByLabel(label);
        public IEnumerable<IEdge> OutEdges(IVertex v, IReadOnlyList<string> labels) => _inner.OutEdges(v, labels);
        public IEnumerable<IEdge> InEdges(IVertex v, IReadOnlyList<string> labels) => _inner.InEdges(v, labels);
        public IEnumerable<IEdge> BothEdges(IVertex v, IReadOnlyList<string> labels) => _inner.BothEdges(v, labels);
        public IVertex AddVertex(string label, IReadOnlyDictionary<string, object?> properties) => _inner.AddVertex(label, properties);
        public IEdge AddEdge(string label, IVertex outV, IVertex inV, IReadOnlyDictionary<string, object?> properties) => _inner.AddEdge(label, outV, inV, properties);
        public void SetProperty(IElement e, string key, object? value) => _inner.SetProperty(e, key, value);
        public void Drop(IElement e) => _inner.Drop(e);
        public GraphPublicationToken Commit(CancellationToken cancellationToken = default) => _inner.Commit(cancellationToken);
        public void Rollback() => _inner.Rollback();
        public void Dispose() => _inner.Dispose();
    }
}
