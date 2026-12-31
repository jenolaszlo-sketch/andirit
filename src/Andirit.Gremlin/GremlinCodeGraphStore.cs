using System.Text.Json;
using GremlinSharp;

namespace Andirit.Gremlin;

/// <summary>
/// Provider-neutral <see cref="ICodeGraphStore"/> over the GremlinSharp
/// <see cref="IGraphProvider"/> / <see cref="IGraphConsistentProvider"/> mutation seam.
/// All committed graph facts, unit contributions, run manifests, index state and the
/// publication identity live in the injected provider and are published by a single
/// <see cref="IGraphUnitOfWork"/> commit. The concrete provider is selected only at the
/// composition boundary. There is no InMemory cast, reflection, SQL or provider-specific
/// behavior in this assembly.
/// </summary>
/// <remarks>
/// The store is volatile unless the injected provider is durable: it makes no durability,
/// crash-recovery or multi-process claim. Graph facts, unit contributions and the publication
/// identity commit atomically in one provider unit of work; run-status metadata is written in
/// separate small provider units per the Andirit run-history contract.
/// </remarks>
public sealed partial class GremlinCodeGraphStore : ICodeGraphStore, ICodeGraphStoreHealthCheck, IDisposable
{
    private const string LabelRepository = "andirit-repository";
    private const string LabelRun = "andirit-run";
    private const string LabelIndexState = "andirit-index-state";
    private const string LabelUnit = "andirit-unit";
    private const string LabelNode = "code-node";
    private const string LabelDeclaration = "code-declaration";
    private const string EdgeLabelPrefix = "code-edge:";

    private static JsonSerializerOptions JsonOptions => CodeJsonDefaults.Options;

    private readonly IGraphProvider _provider;
    private readonly IGraphConsistentProvider _consistent;
    private readonly object _gate = new();
    private readonly Dictionary<RunKey, StagedRun> _staged = [];
    private readonly List<GraphMutationEvent> _lastMutationEvents = [];
    private GraphCommitMetrics _lastCommitMetrics = GraphCommitMetrics.Empty;
    private ReadModel? _cachedReadModel;
    private string? _cachedReadRepositoryId;
    private GraphPublicationToken _cachedReadToken;
    private long _mutationSequence;
    private bool _disposed;

    public GremlinCodeGraphStore(IGraphProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _provider = provider;

        if (provider.Capabilities.ReadOnly || !provider.Capabilities.SupportsMutation)
        {
            throw new GraphStoreCapabilityException(
                "mutation-support",
                "The injected provider does not advertise writable mutation support.");
        }
        if (provider is not IGraphConsistentProvider consistent)
        {
            throw new GraphStoreCapabilityException(
                "consistent-provider",
                "The injected provider does not implement IGraphConsistentProvider; atomic graph mutation is unavailable.");
        }
        _consistent = consistent;
        RequireSupported(consistent.ConsistencyCapabilities.AtomicUnitOfWork, "AtomicUnitOfWork");
        RequireSupported(consistent.ConsistencyCapabilities.Rollback, "Rollback");
        RequireSupported(consistent.ConsistencyCapabilities.ReadYourWrites, "ReadYourWrites");
        RequireSupported(consistent.ConsistencyCapabilities.AtomicBatch, "AtomicBatch");
        RequireSupported(consistent.ConsistencyCapabilities.SnapshotIsolation, "SnapshotIsolation");
        RequireSupported(consistent.ConsistencyCapabilities.OptimisticConcurrency, "OptimisticConcurrency");
        RequireSupported(consistent.ConsistencyCapabilities.Cancellation, "Cancellation");
        RequireSupported(consistent.ConsistencyCapabilities.ReadOnlyEnforcement, "ReadOnlyEnforcement");
    }

    /// <summary>
    /// Optional deterministic hook invoked after every applied fact/metadata mutation in a
    /// publication commit. Intended for failure, cancellation and reader-visibility witnesses.
    /// </summary>
    public Action<GraphMutationEvent>? MutationHook { get; set; }

    /// <summary>Provider identity and capability status sampled from the injected interface.</summary>
    public string ProviderId => _provider.Capabilities.ProviderId;

    /// <summary>Mutations applied by the last successful publication commit.</summary>
    public GraphCommitMetrics LastCommitMetrics
    {
        get { lock (_gate) return _lastCommitMetrics; }
    }

    /// <summary>Ordered mutation events from the last successful publication commit.</summary>
    public IReadOnlyList<GraphMutationEvent> LastMutationEvents
    {
        get { lock (_gate) return _lastMutationEvents.ToArray(); }
    }

    /// <summary>Reports content-free readiness and counts from the injected provider.</summary>
    public ValueTask<CodeGraphStoreHealth> CheckHealthAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            return ValueTask.FromResult(new CodeGraphStoreHealth(
                CodeGraphStoreHealthStatus.Healthy,
                _provider.Capabilities.ProviderId,
                "Provider-neutral GremlinSharp store; volatile unless the injected provider is durable.",
                RepositoryCount: snapshot.VerticesByLabel(LabelRepository).Count(),
                RunCount: snapshot.VerticesByLabel(LabelRun).Count(),
                IndexUnitCount: snapshot.VerticesByLabel(LabelUnit).Count()));
        }
    }

    private static void RequireSupported(CapabilityStatus status, string capability)
    {
        if (status.State != CapabilityState.Supported)
        {
            throw new GraphStoreCapabilityException(
                capability,
                $"Required atomic mutation capability '{capability}' is {status.State}:{status.Code}.");
        }
    }

    private IGraphUnitOfWork BeginWritableUnit(CancellationToken cancellationToken)
    {
        var unit = _consistent.BeginUnitOfWork(readOnly: false, cancellationToken);
        if (unit is not IPropertyCardinalitySession)
        {
            unit.Dispose();
            throw new GraphStoreCapabilityException(
                "explicit-property-cardinality",
                "The provider's unit of work does not implement the advertised explicit-cardinality contract IPropertyCardinalitySession.");
        }
        return unit;
    }

    private void EnsureNotDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    // ------------------------------------------------------------------
    // ICodeGraphIndexStore: metadata / staging / atomic publication
    // ------------------------------------------------------------------

    public ValueTask UpsertRepositoryAsync(
        CodeRepositoryManifest repository,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repository);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        var payload = Serialize(repository);
        lock (_gate)
        {
            using var unit = BeginWritableUnit(cancellationToken);
            try
            {
                var cardinal = (IPropertyCardinalitySession)unit;
                var existing = FindVertex(unit, LabelRepository, "repo", repository.Id.Value);
                var desired = Props(("repo", repository.Id.Value), ("payload-json", payload));
                if (existing is null)
                {
                    unit.AddVertex(LabelRepository, desired);
                }
                else
                {
                    var changed = SetProperties(cardinal, existing, desired);
                    if (!changed)
                    {
                        unit.Rollback();
                        return ValueTask.CompletedTask;
                    }
                }
                unit.Commit(cancellationToken);
            }
            catch
            {
                TryRollback(unit);
                throw;
            }
        }
        return ValueTask.CompletedTask;
    }

    public ValueTask<CodeRepositoryManifest?> GetRepositoryAsync(
        CodeRepositoryId repositoryId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var vertex = FindVertex(snapshot, LabelRepository, "repo", repositoryId.Value);
            return ValueTask.FromResult(vertex is null ? null : DeserializeRepository(vertex));
        }
    }

    public ValueTask StoreIndexRunAsync(
        CodeIndexRunManifest run,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(run);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        if (run.Status == CodeIndexRunStatus.Completed)
        {
            throw new ArgumentException(
                "Successful runs must be stored with CompleteIndexRunAsync.", nameof(run));
        }

        var payload = Serialize(run);
        lock (_gate)
        {
            var runKey = new RunKey(run.RepositoryId.Value, run.Id.Value);

            // Read current state through a snapshot to decide transitions before opening a write unit.
            string? existingPayload = null;
            string? existingBaseline = null;
            using (var read = _consistent.OpenSnapshot())
            {
                if (FindVertex(read, LabelRepository, "repo", run.RepositoryId.Value) is null)
                {
                    throw Rejected(
                        CodeGraphValidationErrorKind.OwnershipMismatch,
                        "run.repository.missing",
                        "The index run repository is not registered.");
                }
                var existingVertex = FindVertex(read, LabelRun, "repo", run.RepositoryId.Value, "run-id", run.Id.Value);
                if (existingVertex is not null)
                {
                    existingPayload = GetString(existingVertex, "payload-json");
                    existingBaseline = GetString(existingVertex, "baseline-run-id");
                }
            }

            if (existingPayload is not null)
            {
                var existing = Deserialize<CodeIndexRunManifest>(existingPayload);
                if (RunsEquivalent(existing, run))
                    return ValueTask.CompletedTask;
                ValidateRunTransition(existing, run);
            }

            using var unit = BeginWritableUnit(cancellationToken);
            try
            {
                var cardinal = (IPropertyCardinalitySession)unit;
                var vertex = FindVertex(unit, LabelRun, "repo", run.RepositoryId.Value, "run-id", run.Id.Value);
                string baseline;
                if (vertex is null)
                {
                    var stateVertex = FindVertex(unit, LabelIndexState, "repo", run.RepositoryId.Value);
                    baseline = stateVertex is null
                        ? string.Empty
                        : Deserialize<CodeRepositoryIndexState>(GetRequired(GetString(stateVertex, "payload-json"), "index-state"))
                            .IndexRunId.Value;
                }
                else
                {
                    baseline = GetString(vertex, "baseline-run-id") ?? existingBaseline ?? string.Empty;
                }

                var desired = Props(
                    ("repo", run.RepositoryId.Value),
                    ("run-id", run.Id.Value),
                    ("payload-json", payload),
                    ("baseline-run-id", baseline));
                if (vertex is null)
                    unit.AddVertex(LabelRun, desired);
                else
                    SetProperties(cardinal, vertex, desired);

                unit.Commit(cancellationToken);
            }
            catch
            {
                TryRollback(unit);
                throw;
            }

            if (run.Status is CodeIndexRunStatus.Failed or CodeIndexRunStatus.Cancelled)
                _staged.Remove(runKey);
        }
        return ValueTask.CompletedTask;
    }

    public ValueTask<CodeIndexRunManifest?> GetIndexRunAsync(
        CodeRepositoryId repositoryId,
        CodeIndexRunId runId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        ArgumentNullException.ThrowIfNull(runId);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var vertex = FindVertex(snapshot, LabelRun, "repo", repositoryId.Value, "run-id", runId.Value);
            return ValueTask.FromResult(vertex is null
                ? null
                : Deserialize<CodeIndexRunManifest>(GetRequired(GetString(vertex, "payload-json"), "run")));
        }
    }

    public ValueTask StageIndexUnitAsync(
        CodeIndexUnitReplacement replacement,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(replacement);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            var origin = replacement.Origin;
            using var snapshot = _consistent.OpenSnapshot();
            EnsureKnownOwnership(snapshot, origin);
            var runKey = new RunKey(origin.RepositoryId.Value, origin.IndexRunId.Value);
            var owner = OwnerKey.From(origin);

            var existingUnits = ReadCommittedUnits(snapshot, origin.RepositoryId.Value);
            var prospective = new Dictionary<OwnerKey, CodeIndexUnitReplacement>(existingUnits);
            if (_staged.TryGetValue(runKey, out var existingStaged))
            {
                foreach (var deleted in existingStaged.Deletions)
                    prospective.Remove(deleted);
                foreach (var (key, value) in existingStaged.Replacements)
                    prospective[key] = value;
            }
            prospective[owner] = replacement;
            var errors = CodeGraphMaterializer.ValidateMaterializedGraph(origin.RepositoryId, prospective);
            if (errors.Count > 0)
            {
                throw new CodeGraphBatchRejectedException(
                    "The index-unit replacement would violate graph invariants.", errors);
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (!_staged.TryGetValue(runKey, out var staged))
            {
                staged = new StagedRun();
                _staged.Add(runKey, staged);
            }
            staged.Deletions.Remove(owner);
            staged.Replacements[owner] = replacement;
        }
        return ValueTask.CompletedTask;
    }

    public ValueTask StageIndexUnitDeletionAsync(
        CodeRepositoryId repositoryId,
        CodeIndexRunId indexRunId,
        CodePluginId pluginId,
        CodeIndexUnitId indexUnitId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        ArgumentNullException.ThrowIfNull(indexRunId);
        ArgumentNullException.ThrowIfNull(pluginId);
        ArgumentNullException.ThrowIfNull(indexUnitId);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var runKey = new RunKey(repositoryId.Value, indexRunId.Value);
            EnsureRunningRun(snapshot, repositoryId, indexRunId, pluginId);
            var owner = new OwnerKey(repositoryId.Value, pluginId.Value, indexUnitId.Value);

            var existingUnits = ReadCommittedUnits(snapshot, repositoryId.Value);
            var prospective = new Dictionary<OwnerKey, CodeIndexUnitReplacement>(existingUnits);
            if (_staged.TryGetValue(runKey, out var existingStaged))
            {
                foreach (var deleted in existingStaged.Deletions)
                    prospective.Remove(deleted);
                foreach (var (key, value) in existingStaged.Replacements)
                    prospective[key] = value;
            }
            prospective.Remove(owner);
            var errors = CodeGraphMaterializer.ValidateMaterializedGraph(repositoryId, prospective);
            if (errors.Count > 0)
            {
                throw new CodeGraphBatchRejectedException(
                    "The staged index-unit deletion would violate graph invariants.", errors);
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (!_staged.TryGetValue(runKey, out var staged))
            {
                staged = new StagedRun();
                _staged.Add(runKey, staged);
            }
            staged.Replacements.Remove(owner);
            staged.Deletions.Add(owner);
        }
        return ValueTask.CompletedTask;
    }

    public ValueTask CompleteIndexRunAsync(
        CodeIndexRunManifest completedRun,
        CodeRepositoryIndexState state,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(completedRun);
        ArgumentNullException.ThrowIfNull(state);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        if (completedRun.Status != CodeIndexRunStatus.Completed || completedRun.CompletedAt is null)
        {
            throw new ArgumentException(
                "Atomic index completion requires a completed run manifest.", nameof(completedRun));
        }
        if (state.RepositoryId != completedRun.RepositoryId || state.IndexRunId != completedRun.Id)
        {
            throw new ArgumentException(
                "Index state ownership must match the completed run.", nameof(state));
        }

        lock (_gate)
        {
            var repoId = completedRun.RepositoryId.Value;
            var runKey = new RunKey(repoId, completedRun.Id.Value);

            using (var read = _consistent.OpenSnapshot())
            {
                var existingRunVertex = FindVertex(read, LabelRun, "repo", repoId, "run-id", completedRun.Id.Value);
                if (existingRunVertex is null)
                {
                    throw new InvalidOperationException(
                        "The index run must be registered before it can be completed.");
                }
                var running = Deserialize<CodeIndexRunManifest>(
                    GetRequired(GetString(existingRunVertex, "payload-json"), "run"));
                var existingState = FindVertex(read, LabelIndexState, "repo", repoId);
                if (RunsEquivalent(running, completedRun))
                {
                    if (existingState is not null &&
                        StatesEquivalent(
                            Deserialize<CodeRepositoryIndexState>(
                                GetRequired(GetString(existingState, "payload-json"), "index-state")),
                            state))
                    {
                        _lastCommitMetrics = GraphCommitMetrics.Empty;
                        _lastMutationEvents.Clear();
                        return ValueTask.CompletedTask;
                    }
                    throw new InvalidOperationException(
                        "A completed index run cannot publish different incremental state.");
                }

                ValidateRunTransition(running, completedRun);
                var baseline = GetString(existingRunVertex, "baseline-run-id") ?? string.Empty;
                var currentRunId = existingState is null
                    ? null
                    : Deserialize<CodeRepositoryIndexState>(
                        GetRequired(GetString(existingState, "payload-json"), "index-state")).IndexRunId.Value;
                if (!string.IsNullOrEmpty(baseline) && !string.Equals(baseline, currentRunId, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "The index run planned against a superseded publication; " +
                        "re-plan against the latest publication and retry with a new run.");
                }
            }

            _staged.TryGetValue(runKey, out var stagedForRun);
            var events = new List<GraphMutationEvent>();
            var counters = new CommitCounters();
            GraphCommitMetrics metrics;

            using var unit = BeginWritableUnit(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var cardinal = (IPropertyCardinalitySession)unit;
                var existingUnits = ReadCommittedUnits(unit, repoId);
                var prospectiveUnits = new Dictionary<OwnerKey, CodeIndexUnitReplacement>(existingUnits);
                if (stagedForRun is not null)
                {
                    foreach (var deleted in stagedForRun.Deletions)
                        prospectiveUnits.Remove(deleted);
                    foreach (var (key, value) in stagedForRun.Replacements)
                        prospectiveUnits[key] = value;
                }

                var errors = CodeGraphMaterializer.ValidateMaterializedGraph(completedRun.RepositoryId, prospectiveUnits);
                if (errors.Count > 0)
                {
                    throw new CodeGraphBatchRejectedException(
                        "The staged index run would violate graph invariants.", errors);
                }

                var prospective = CodeGraphMaterializer.Materialize(completedRun.RepositoryId, prospectiveUnits, null);
                ApplyFactDelta(unit, cardinal, repoId, prospective, events, counters, cancellationToken);

                // Metadata publication happens in the same unit of work as graph facts.
                var desiredUnits = prospectiveUnits;
                SyncUnitVertices(unit, cardinal, repoId, desiredUnits, stagedForRun, events, counters, cancellationToken);

                var runVertex = FindVertex(unit, LabelRun, "repo", repoId, "run-id", completedRun.Id.Value)
                    ?? throw new InvalidOperationException("The index run vertex disappeared during completion.");
                var runDesired = Props(
                    ("repo", repoId),
                    ("run-id", completedRun.Id.Value),
                    ("payload-json", Serialize(completedRun)),
                    ("baseline-run-id", GetString(runVertex, "baseline-run-id") ?? string.Empty));
                if (SetProperties(cardinal, runVertex, runDesired))
                {
                    counters.MetadataVerticesUpdated++;
                    Record(events, counters, "UpdateVertex", "MetaRun", completedRun.Id.Value, null, runVertex.Id);
                }
                cancellationToken.ThrowIfCancellationRequested();

                var statePayload = Serialize(state);
                var stateVertex = FindVertex(unit, LabelIndexState, "repo", repoId);
                var stateDesired = Props(("repo", repoId), ("payload-json", statePayload));
                if (stateVertex is null)
                {
                    unit.AddVertex(LabelIndexState, stateDesired);
                    counters.MetadataVerticesAdded++;
                    Record(events, counters, "AddVertex", "MetaIndexState", state.IndexRunId.Value, null, null);
                }
                else if (SetProperties(cardinal, stateVertex, stateDesired))
                {
                    counters.MetadataVerticesUpdated++;
                    Record(events, counters, "UpdateVertex", "MetaIndexState", state.IndexRunId.Value, null, stateVertex.Id);
                }
                cancellationToken.ThrowIfCancellationRequested();

                var token = unit.Commit(cancellationToken);
                metrics = counters.ToMetrics();
                _lastCommitMetrics = metrics;
                _lastMutationEvents.Clear();
                _lastMutationEvents.AddRange(events);
                _staged.Remove(runKey);
                _ = token;
            }
            catch
            {
                try { unit.Rollback(); } catch { }
                throw;
            }
        }

        return ValueTask.CompletedTask;
    }

    // ------------------------------------------------------------------
    // Publication commit: incremental fact delta + metadata in one UoW
    // ------------------------------------------------------------------

    private void ApplyFactDelta(
        IGraphSession unit,
        IPropertyCardinalitySession cardinal,
        string repoId,
        MaterializedGraph prospective,
        List<GraphMutationEvent> events,
        CommitCounters counters,
        CancellationToken cancellationToken)
    {
        var existingNodes = new Dictionary<string, IVertex>(StringComparer.Ordinal);
        var existingDeclarations = new Dictionary<string, IVertex>(StringComparer.Ordinal);
        foreach (var vertex in unit.Vertices())
        {
            if (!string.Equals(GetString(vertex, "repo"), repoId, StringComparison.Ordinal))
                continue;
            var factId = GetString(vertex, "fact-id");
            if (factId is null) continue;
            if (vertex.Label == LabelNode) existingNodes[factId] = vertex;
            else if (vertex.Label == LabelDeclaration) existingDeclarations[factId] = vertex;
        }

        var existingEdges = new Dictionary<string, IEdge>(StringComparer.Ordinal);
        foreach (var edge in unit.Edges())
        {
            if (!edge.Label.StartsWith(EdgeLabelPrefix, StringComparison.Ordinal))
                continue;
            if (!string.Equals(GetString(edge, "repo"), repoId, StringComparison.Ordinal))
                continue;
            var factId = GetString(edge, "fact-id");
            if (factId is not null) existingEdges[factId] = edge;
        }

        var desiredNodePayloads = prospective.Nodes.ToDictionary(
            pair => pair.Key, pair => Serialize(pair.Value), StringComparer.Ordinal);
        var desiredDeclarationPayloads = prospective.Declarations.ToDictionary(
            pair => pair.Key, pair => Serialize(pair.Value), StringComparer.Ordinal);
        var desiredEdgePayloads = prospective.Edges.ToDictionary(
            pair => pair.Key, pair => Serialize(pair.Value), StringComparer.Ordinal);

        // Determine removals and structural edge changes first so vertices stay consistent.
        var removedEdges = existingEdges.Keys
            .Where(id => !prospective.Edges.ContainsKey(id))
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();
        var structuralEdgeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (factId, desired) in prospective.Edges)
        {
            if (!existingEdges.TryGetValue(factId, out var existing))
                continue;
            var desiredLabel = EdgeLabelPrefix + desired.Kind.Value;
            var existingSource = GetString(existing, "source-id");
            var existingTarget = GetString(existing, "target-id");
            if (!string.Equals(existing.Label, desiredLabel, StringComparison.Ordinal) ||
                !string.Equals(existingSource, desired.SourceId.Value, StringComparison.Ordinal) ||
                !string.Equals(existingTarget, desired.TargetId.Value, StringComparison.Ordinal))
            {
                structuralEdgeIds.Add(factId);
            }
        }

        foreach (var factId in removedEdges.Concat(structuralEdgeIds.OrderBy(id => id, StringComparer.Ordinal)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var edge = existingEdges[factId];
            unit.Drop(edge);
            counters.EdgesDropped++;
            Record(events, counters, "DropEdge", "Edge", factId, null, edge.Id);
        }

        var removedDeclarations = existingDeclarations.Keys
            .Where(id => !prospective.Declarations.ContainsKey(id))
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();
        foreach (var factId in removedDeclarations)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var vertex = existingDeclarations[factId];
            unit.Drop(vertex);
            counters.DeclarationsDropped++;
            Record(events, counters, "DropVertex", "Declaration", factId, null, vertex.Id);
        }

        var removedNodes = existingNodes.Keys
            .Where(id => !prospective.Nodes.ContainsKey(id))
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();
        foreach (var factId in removedNodes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var vertex = existingNodes[factId];
            unit.Drop(vertex);
            counters.NodesDropped++;
            Record(events, counters, "DropVertex", "Node", factId, null, vertex.Id);
        }

        var nodeHandles = new Dictionary<string, IVertex>(StringComparer.Ordinal);
        foreach (var (factId, node) in prospective.Nodes.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var desired = NodeDesired(repoId, factId, node, desiredNodePayloads[factId]);
            if (existingNodes.TryGetValue(factId, out var existing))
            {
                if (SetProperties(cardinal, existing, desired))
                {
                    counters.NodesUpdated++;
                    Record(events, counters, "UpdateVertex", "Node", factId, null, existing.Id);
                }
                nodeHandles[factId] = existing;
            }
            else
            {
                var added = unit.AddVertex(LabelNode, desired);
                counters.NodesAdded++;
                Record(events, counters, "AddVertex", "Node", factId, null, added.Id);
                nodeHandles[factId] = added;
            }
        }

        foreach (var (factId, declaration) in prospective.Declarations.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var desired = DeclarationDesired(repoId, factId, declaration, desiredDeclarationPayloads[factId]);
            if (existingDeclarations.TryGetValue(factId, out var existing))
            {
                if (SetProperties(cardinal, existing, desired))
                {
                    counters.DeclarationsUpdated++;
                    Record(events, counters, "UpdateVertex", "Declaration", factId, null, existing.Id);
                }
            }
            else
            {
                var added = unit.AddVertex(LabelDeclaration, desired);
                counters.DeclarationsAdded++;
                Record(events, counters, "AddVertex", "Declaration", factId, null, added.Id);
            }
        }

        foreach (var (factId, edge) in prospective.Edges.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var desired = EdgeDesired(repoId, factId, edge, desiredEdgePayloads[factId]);
            var label = EdgeLabelPrefix + edge.Kind.Value;
            if (existingEdges.TryGetValue(factId, out var existing) && !structuralEdgeIds.Contains(factId))
            {
                if (SetProperties(cardinal, existing, desired))
                {
                    counters.EdgesUpdated++;
                    Record(events, counters, "UpdateEdge", "Edge", factId, null, existing.Id);
                }
                continue;
            }

            if (!nodeHandles.TryGetValue(edge.SourceId.Value, out var outVertex) ||
                !nodeHandles.TryGetValue(edge.TargetId.Value, out var inVertex))
            {
                throw new CodeGraphBatchRejectedException(
                    "An edge endpoint does not exist in the materialized graph.",
                    [CodeGraphMaterializer.Error(
                        CodeGraphValidationErrorKind.MissingEndpoint,
                        "graph.edge.endpoint-missing",
                        "An edge endpoint does not exist in the materialized graph.",
                        factId)]);
            }
            var added = unit.AddEdge(label, outVertex, inVertex, desired);
            counters.EdgesAdded++;
            Record(events, counters, "AddEdge", "Edge", factId, null, added.Id);
        }
    }

    private void SyncUnitVertices(
        IGraphSession unit,
        IPropertyCardinalitySession cardinal,
        string repoId,
        IReadOnlyDictionary<OwnerKey, CodeIndexUnitReplacement> prospectiveUnits,
        StagedRun? stagedForRun,
        List<GraphMutationEvent> events,
        CommitCounters counters,
        CancellationToken cancellationToken)
    {
        var existing = new Dictionary<OwnerKey, IVertex>();
        foreach (var vertex in unit.VerticesByLabel(LabelUnit))
        {
            if (!string.Equals(GetString(vertex, "repo"), repoId, StringComparison.Ordinal))
                continue;
            var pluginId = GetString(vertex, "plugin-id");
            var unitId = GetString(vertex, "unit-id");
            if (pluginId is null || unitId is null) continue;
            existing[new OwnerKey(repoId, pluginId, unitId)] = vertex;
        }

        foreach (var owner in existing.Keys.Where(key => !prospectiveUnits.ContainsKey(key))
                     .OrderBy(key => key.PluginId, StringComparer.Ordinal)
                     .ThenBy(key => key.IndexUnitId, StringComparer.Ordinal)
                     .ToArray())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var vertex = existing[owner];
            unit.Drop(vertex);
            counters.UnitVerticesDropped++;
            counters.MetadataVerticesDropped++;
            Record(events, counters, "DropVertex", "MetaUnit", owner.IndexUnitId, DisplayKey(owner), vertex.Id);
        }

        foreach (var (owner, replacement) in prospectiveUnits
                     .OrderBy(pair => pair.Key.PluginId, StringComparer.Ordinal)
                     .ThenBy(pair => pair.Key.IndexUnitId, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var desired = Props(
                ("repo", repoId),
                ("plugin-id", owner.PluginId),
                ("unit-id", owner.IndexUnitId),
                ("payload-json", Serialize(replacement)));
            if (existing.TryGetValue(owner, out var vertex))
            {
                if (SetProperties(cardinal, vertex, desired))
                {
                    counters.UnitVerticesUpdated++;
                    counters.MetadataVerticesUpdated++;
                    Record(events, counters, "UpdateVertex", "MetaUnit", owner.IndexUnitId, DisplayKey(owner), vertex.Id);
                }
            }
            else
            {
                var added = unit.AddVertex(LabelUnit, desired);
                counters.UnitVerticesAdded++;
                counters.MetadataVerticesAdded++;
                Record(events, counters, "AddVertex", "MetaUnit", owner.IndexUnitId, DisplayKey(owner), added.Id);
            }
        }

        if (stagedForRun is not null)
        {
            counters.UnitsReplaced += stagedForRun.Replacements.Count;
            counters.UnitsDeleted += stagedForRun.Deletions.Count;
        }
    }

    private static Dictionary<string, object?> NodeDesired(
        string repoId, string factId, CodeGraphNode node, string payloadJson)
    {
        var props = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["repo"] = repoId,
            ["fact-id"] = factId,
            ["payload-json"] = payloadJson,
            ["name"] = node.Name,
            ["node-kind"] = node.Kind.Value
        };
        if (node.QualifiedName is not null) props["qualifiedName"] = node.QualifiedName;
        if (node.SymbolId is not null) props["symbol-id"] = node.SymbolId.Value;
        return props;
    }

    private static Dictionary<string, object?> DeclarationDesired(
        string repoId, string factId, CodeGraphDeclaration declaration, string payloadJson) =>
        new(StringComparer.Ordinal)
        {
            ["repo"] = repoId,
            ["fact-id"] = factId,
            ["payload-json"] = payloadJson,
            ["symbol-id"] = declaration.SymbolId.Value,
            ["symbol-node-id"] = declaration.SymbolNodeId.Value
        };

    private static Dictionary<string, object?> EdgeDesired(
        string repoId, string factId, CodeGraphEdge edge, string payloadJson) =>
        new(StringComparer.Ordinal)
        {
            ["repo"] = repoId,
            ["fact-id"] = factId,
            ["payload-json"] = payloadJson,
            ["source-id"] = edge.SourceId.Value,
            ["target-id"] = edge.TargetId.Value
        };

    // ------------------------------------------------------------------
    // Metadata helpers
    // ------------------------------------------------------------------

    private static Dictionary<OwnerKey, CodeIndexUnitReplacement> ReadCommittedUnits(
        IGraphSession session, string repoId)
    {
        var units = new Dictionary<OwnerKey, CodeIndexUnitReplacement>();
        foreach (var vertex in session.VerticesByLabel(LabelUnit))
        {
            if (!string.Equals(GetString(vertex, "repo"), repoId, StringComparison.Ordinal))
                continue;
            var payload = GetString(vertex, "payload-json");
            if (payload is null) continue;
            var unit = Deserialize<CodeIndexUnitReplacement>(payload);
            units[OwnerKey.From(unit.Origin)] = unit;
        }
        return units;
    }

    private void EnsureKnownOwnership(IGraphSession session, CodeFactOrigin origin)
    {
        if (FindVertex(session, LabelRepository, "repo", origin.RepositoryId.Value) is null)
        {
            throw Rejected(
                CodeGraphValidationErrorKind.OwnershipMismatch,
                "replacement.repository.missing",
                "The replacement repository is not registered.");
        }
        var runVertex = FindVertex(
            session, LabelRun, "repo", origin.RepositoryId.Value, "run-id", origin.IndexRunId.Value);
        if (runVertex is null)
        {
            throw Rejected(
                CodeGraphValidationErrorKind.OwnershipMismatch,
                "replacement.run.not-running",
                "The replacement index run is not registered and running.");
        }
        var run = Deserialize<CodeIndexRunManifest>(
            GetRequired(GetString(runVertex, "payload-json"), "run"));
        if (run.Status != CodeIndexRunStatus.Running)
        {
            throw Rejected(
                CodeGraphValidationErrorKind.OwnershipMismatch,
                "replacement.run.not-running",
                "The replacement index run is not registered and running.");
        }
        if (!run.Plugins.Contains(origin.PluginId))
        {
            throw Rejected(
                CodeGraphValidationErrorKind.OwnershipMismatch,
                "replacement.plugin.not-in-run",
                "The replacement plugin is not registered for the index run.");
        }
    }

    private static void EnsureRunningRun(
        IGraphSession session,
        CodeRepositoryId repositoryId,
        CodeIndexRunId indexRunId,
        CodePluginId pluginId)
    {
        if (FindVertex(session, LabelRepository, "repo", repositoryId.Value) is null)
        {
            throw Rejected(
                CodeGraphValidationErrorKind.OwnershipMismatch,
                "deletion.run.not-running",
                "The deletion index run and plugin must be registered and running.");
        }
        var runVertex = FindVertex(session, LabelRun, "repo", repositoryId.Value, "run-id", indexRunId.Value);
        if (runVertex is null)
        {
            throw Rejected(
                CodeGraphValidationErrorKind.OwnershipMismatch,
                "deletion.run.not-running",
                "The deletion index run and plugin must be registered and running.");
        }
        var run = Deserialize<CodeIndexRunManifest>(
            GetRequired(GetString(runVertex, "payload-json"), "run"));
        if (run.Status != CodeIndexRunStatus.Running || !run.Plugins.Contains(pluginId))
        {
            throw Rejected(
                CodeGraphValidationErrorKind.OwnershipMismatch,
                "deletion.run.not-running",
                "The deletion index run and plugin must be registered and running.");
        }
    }

    private CodeRepositoryManifest DeserializeRepository(IVertex vertex) =>
        Deserialize<CodeRepositoryManifest>(GetRequired(GetString(vertex, "payload-json"), "repository"));

    private static IVertex? FindVertex(
        IGraphSession session,
        string label,
        params string[] keyValuePairs)
    {
        for (var i = 0; i + 1 < keyValuePairs.Length; i += 2)
        {
            var key = keyValuePairs[i];
            var expected = keyValuePairs[i + 1];
            foreach (var vertex in session.VerticesByLabel(label))
            {
                if (string.Equals(GetString(vertex, key), expected, StringComparison.Ordinal) &&
                    AllMatch(vertex, keyValuePairs))
                    return vertex;
            }
        }
        return null;
    }

    private static bool AllMatch(IElement element, string[] keyValuePairs)
    {
        for (var i = 0; i + 1 < keyValuePairs.Length; i += 2)
        {
            if (!string.Equals(GetString(element, keyValuePairs[i]), keyValuePairs[i + 1], StringComparison.Ordinal))
                return false;
        }
        return true;
    }

    private static string? GetString(IElement element, string key) =>
        element.GetProperty(key) is string value ? value : null;

    private static string GetRequired(string? value, string what) =>
        value ?? throw new InvalidDataException($"Missing persisted metadata '{what}'.");

    private static Dictionary<string, object?> Props(params (string Key, object? Value)[] entries)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (key, value) in entries)
            result[key] = value;
        return result;
    }

    private static bool SetProperties(
        IPropertyCardinalitySession session,
        IElement element,
        IReadOnlyDictionary<string, object?> desired)
    {
        var changed = false;
        foreach (var key in element.PropertyKeys.OrderBy(key => key, StringComparer.Ordinal).ToArray())
        {
            if (desired.TryGetValue(key, out var desiredValue) && desiredValue is not null)
                continue;
            session.SetProperty(element, key, null, PropertyCardinality.Single);
            changed = true;
        }

        foreach (var (key, value) in desired.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (value is null) continue;
            var current = element.GetProperty(key);
            if (current is not Missing && GraphSemantics.ValuesEquivalent(current, value))
                continue;
            session.SetProperty(element, key, value, PropertyCardinality.Single);
            changed = true;
        }
        return changed;
    }

    private void Record(
        List<GraphMutationEvent> events,
        CommitCounters counters,
        string operation,
        string entityKind,
        string? factId,
        string? ownerKey,
        object? elementId)
    {
        counters.ElementMutations++;
        var evt = new GraphMutationEvent(
            ++_mutationSequence, operation, entityKind, factId, ownerKey, elementId);
        events.Add(evt);
        MutationHook?.Invoke(evt);
    }

    private static void TryRollback(IGraphUnitOfWork unit)
    {
        try { unit.Rollback(); } catch { }
    }

    private static string DisplayKey(OwnerKey owner) =>
        owner.RepositoryId + "|" + owner.PluginId + "|" + owner.IndexUnitId;

    private static bool RunsEquivalent(CodeIndexRunManifest first, CodeIndexRunManifest second) =>
        first.RepositoryId == second.RepositoryId &&
        first.Id == second.Id &&
        first.StartedAt == second.StartedAt &&
        first.Status == second.Status &&
        first.CompletedAt == second.CompletedAt &&
        first.Plugins.Count == second.Plugins.Count &&
        first.Plugins.All(second.Plugins.Contains);

    private static bool StatesEquivalent(CodeRepositoryIndexState first, CodeRepositoryIndexState second) =>
        first.RepositoryId == second.RepositoryId &&
        first.IndexRunId == second.IndexRunId &&
        first.SnapshotIdentity == second.SnapshotIdentity &&
        first.IsConsistentSnapshot == second.IsConsistentSnapshot &&
        first.IndexIdentity == second.IndexIdentity &&
        first.AnalysisComplete == second.AnalysisComplete &&
        first.AnalysisWarningCodes.SequenceEqual(second.AnalysisWarningCodes, StringComparer.Ordinal) &&
        first.Sources.Count == second.Sources.Count &&
        first.Sources.Zip(second.Sources).All(pair =>
            pair.First.PluginId == pair.Second.PluginId &&
            pair.First.PluginVersion == pair.Second.PluginVersion &&
            pair.First.SourcePath == pair.Second.SourcePath &&
            pair.First.SourceHash == pair.Second.SourceHash &&
            pair.First.SemanticContextFingerprint == pair.Second.SemanticContextFingerprint &&
            pair.First.ContextIdentity == pair.Second.ContextIdentity);

    private static void ValidateRunTransition(CodeIndexRunManifest existing, CodeIndexRunManifest replacement)
    {
        if (existing.RepositoryId != replacement.RepositoryId ||
            existing.Id != replacement.Id ||
            existing.StartedAt != replacement.StartedAt ||
            existing.Plugins.Count != replacement.Plugins.Count ||
            !existing.Plugins.All(replacement.Plugins.Contains) ||
            existing.Status != CodeIndexRunStatus.Running ||
            replacement.Status == CodeIndexRunStatus.Running)
        {
            throw new InvalidOperationException(
                "Index runs are immutable except for one running-to-terminal transition.");
        }
    }

    private static CodeGraphBatchRejectedException Rejected(
        CodeGraphValidationErrorKind kind,
        string code,
        string message) =>
        new(message, [CodeGraphMaterializer.Error(kind, code, message)]);

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, JsonOptions);

    private static T Deserialize<T>(string json) where T : class =>
        JsonSerializer.Deserialize<T>(json, JsonOptions)
        ?? throw new InvalidDataException($"Persisted payload for {typeof(T).Name} is empty.");

    public void Dispose()
    {
        _disposed = true;
        _staged.Clear();
        _cachedReadModel = null;
    }

    private sealed class CommitCounters
    {
        public int NodesAdded;
        public int NodesUpdated;
        public int NodesDropped;
        public int DeclarationsAdded;
        public int DeclarationsUpdated;
        public int DeclarationsDropped;
        public int EdgesAdded;
        public int EdgesUpdated;
        public int EdgesDropped;
        public int MetadataVerticesAdded;
        public int MetadataVerticesUpdated;
        public int MetadataVerticesDropped;
        public int UnitVerticesAdded;
        public int UnitVerticesUpdated;
        public int UnitVerticesDropped;
        public int UnitsReplaced;
        public int UnitsDeleted;
        public int ElementMutations;

        public GraphCommitMetrics ToMetrics() => new(
            NodesAdded, NodesUpdated, NodesDropped,
            DeclarationsAdded, DeclarationsUpdated, DeclarationsDropped,
            EdgesAdded, EdgesUpdated, EdgesDropped,
            MetadataVerticesAdded, MetadataVerticesUpdated, MetadataVerticesDropped,
            UnitsReplaced, UnitsDeleted, ElementMutations);
    }
}
