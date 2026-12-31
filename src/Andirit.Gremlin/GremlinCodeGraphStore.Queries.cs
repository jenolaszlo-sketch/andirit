using GremlinSharp;

namespace Andirit.Gremlin;

public sealed partial class GremlinCodeGraphStore
{
    public ValueTask<CodeRepositoryIndexState?> GetLatestIndexStateAsync(
        CodeRepositoryId repositoryId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            return ValueTask.FromResult(ReadIndexState(snapshot, repositoryId.Value));
        }
    }

    public ValueTask<CodeGraphPublication?> GetLatestPublicationAsync(
        CodeRepositoryId repositoryId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var state = ReadIndexState(snapshot, repositoryId.Value);
            return ValueTask.FromResult(state is null ? null : PublicationOf(state));
        }
    }

    public ValueTask<IReadOnlyList<CodeIndexUnitReplacement>> GetPublishedUnitsAsync(
        CodeRepositoryId repositoryId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var units = ReadCommittedUnits(snapshot, repositoryId.Value)
                .Values
                .OrderBy(unit => unit.Origin.PluginId.Value, StringComparer.Ordinal)
                .ThenBy(unit => unit.Origin.IndexUnitId.Value, StringComparer.Ordinal)
                .ToArray();
            return ValueTask.FromResult<IReadOnlyList<CodeIndexUnitReplacement>>(units);
        }
    }

    public ValueTask<CodeGraphNode?> GetNodeAsync(
        CodeRepositoryId repositoryId,
        CodeNodeId nodeId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        ArgumentNullException.ThrowIfNull(nodeId);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var model = LoadReadModel(snapshot, repositoryId.Value);
            return ValueTask.FromResult(model.Nodes.GetValueOrDefault(nodeId.Value));
        }
    }

    public ValueTask<CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphNode>>?>
        FindNodesByQualifiedNameWithProvenanceAsync(
            CodeRepositoryId repositoryId,
            string qualifiedName,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        ArgumentException.ThrowIfNullOrWhiteSpace(qualifiedName);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var model = LoadReadModel(snapshot, repositoryId.Value);
            if (model.Publication is null) return ValueTask.FromResult<CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphNode>>?>(null);
            var nodes = model.Nodes.Values
                .Where(node => string.Equals(node.QualifiedName, qualifiedName, StringComparison.Ordinal))
                .OrderBy(node => node.Id.Value, StringComparer.Ordinal)
                .ToArray();
            var provenance = ProvenanceForNodes(model, nodes).ToArray();
            return ValueTask.FromResult<CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphNode>>?>(
                new CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphNode>>(
                    model.Publication,
                    new CodeGraphQueryDescriptor(CodeQueryOperations.QualifiedName, qualifiedName),
                    nodes,
                    provenance));
        }
    }

    public ValueTask<CodeGraphQueryEnvelope<CodeGraphTraversalResult>?>
        TraverseWithProvenanceAsync(
            CodeRepositoryId repositoryId,
            CodeGraphTraversalQuery query,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        ArgumentNullException.ThrowIfNull(query);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var model = LoadReadModel(snapshot, repositoryId.Value);
            if (model.Publication is null) return ValueTask.FromResult<CodeGraphQueryEnvelope<CodeGraphTraversalResult>?>(null);
            var result = model.Nodes.ContainsKey(query.StartNodeId.Value)
                ? Traverse(model, query, cancellationToken)
                : new CodeGraphTraversalResult([], [], false);
            var provenance = ProvenanceForNodes(model, result.Nodes)
                .Concat(ProvenanceForEdges(model, result.Edges))
                .ToArray();
            return ValueTask.FromResult<CodeGraphQueryEnvelope<CodeGraphTraversalResult>?>(
                new CodeGraphQueryEnvelope<CodeGraphTraversalResult>(
                    model.Publication,
                    new CodeGraphQueryDescriptor(CodeQueryOperations.Traversal, Traversal: query),
                    result,
                    provenance));
        }
    }

    public ValueTask<CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphDeclaration>>?>
        GetDeclarationsWithProvenanceAsync(
            CodeRepositoryId repositoryId,
            CodeSymbolId symbolId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        ArgumentNullException.ThrowIfNull(symbolId);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var model = LoadReadModel(snapshot, repositoryId.Value);
            if (model.Publication is null) return ValueTask.FromResult<CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphDeclaration>>?>(null);
            var declarations = model.Declarations.Values
                .Where(declaration => declaration.SymbolId == symbolId)
                .OrderBy(declaration => declaration.Location.Path, StringComparer.Ordinal)
                .ThenBy(declaration => declaration.Location.StartLine)
                .ThenBy(declaration => declaration.Location.StartColumn)
                .ThenBy(declaration => declaration.Id.Value, StringComparer.Ordinal)
                .ToArray();
            var provenance = declarations.Select(declaration => new CodeGraphFactProvenance(
                CodeGraphFactKind.Declaration,
                declaration.Id.Value,
                model.DeclarationOrigins.GetValueOrDefault(declaration.Id.Value) ?? [])).ToArray();
            return ValueTask.FromResult<CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphDeclaration>>?>(
                new CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphDeclaration>>(
                    model.Publication,
                    new CodeGraphQueryDescriptor(CodeQueryOperations.Declarations),
                    declarations,
                    provenance));
        }
    }

    public ValueTask<CodeGraphNode?> FindSymbolAsync(
        CodeRepositoryId repositoryId,
        CodeSymbolId symbolId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        ArgumentNullException.ThrowIfNull(symbolId);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var model = LoadReadModel(snapshot, repositoryId.Value);
            var node = model.Nodes.Values
                .Where(candidate => candidate.SymbolId == symbolId)
                .OrderBy(candidate => candidate.Id.Value, StringComparer.Ordinal)
                .FirstOrDefault();
            return ValueTask.FromResult(node);
        }
    }

    public ValueTask<IReadOnlyList<CodeGraphNode>> FindNodesByQualifiedNameAsync(
        CodeRepositoryId repositoryId,
        string qualifiedName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        ArgumentException.ThrowIfNullOrWhiteSpace(qualifiedName);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var model = LoadReadModel(snapshot, repositoryId.Value);
            return ValueTask.FromResult<IReadOnlyList<CodeGraphNode>>(
                model.Nodes.Values
                    .Where(node => string.Equals(node.QualifiedName, qualifiedName, StringComparison.Ordinal))
                    .OrderBy(node => node.Id.Value, StringComparer.Ordinal)
                    .ToArray());
        }
    }

    public ValueTask<CodeNamePatternResult> FindNodesByNamePatternAsync(
        CodeRepositoryId repositoryId,
        string pattern,
        int maxResults = CodeNamePatternResult.DefaultMaxResults,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);
        if (maxResults < 1 || maxResults > CodeNamePatternResult.AbsoluteMaxResults)
            throw new ArgumentOutOfRangeException(nameof(maxResults));
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var model = LoadReadModel(snapshot, repositoryId.Value);
            var matches = model.Nodes.Values
                .Where(node => MatchesNamePattern(node, pattern))
                .OrderBy(node => node.QualifiedName, StringComparer.Ordinal)
                .ThenBy(node => node.Id.Value, StringComparer.Ordinal)
                .ToArray();
            return ValueTask.FromResult(new CodeNamePatternResult(
                matches.Take(maxResults).ToArray(),
                matches.Length));
        }
    }

    public ValueTask<IReadOnlyList<CodeGraphDeclaration>> GetDeclarationsAsync(
        CodeRepositoryId repositoryId,
        CodeSymbolId symbolId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        ArgumentNullException.ThrowIfNull(symbolId);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var model = LoadReadModel(snapshot, repositoryId.Value);
            return ValueTask.FromResult<IReadOnlyList<CodeGraphDeclaration>>(
                model.Declarations.Values
                    .Where(declaration => declaration.SymbolId == symbolId)
                    .OrderBy(declaration => declaration.Location.Path, StringComparer.Ordinal)
                    .ThenBy(declaration => declaration.Location.StartLine)
                    .ThenBy(declaration => declaration.Location.StartColumn)
                    .ThenBy(declaration => declaration.Id.Value, StringComparer.Ordinal)
                    .ToArray());
        }
    }

    public ValueTask<CodeGraphTraversalResult> TraverseAsync(
        CodeRepositoryId repositoryId,
        CodeGraphTraversalQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        ArgumentNullException.ThrowIfNull(query);
        cancellationToken.ThrowIfCancellationRequested();
        EnsureNotDisposed();
        lock (_gate)
        {
            using var snapshot = _consistent.OpenSnapshot();
            var model = LoadReadModel(snapshot, repositoryId.Value);
            if (!model.Nodes.ContainsKey(query.StartNodeId.Value))
                return ValueTask.FromResult(new CodeGraphTraversalResult([], [], false));
            return ValueTask.FromResult(Traverse(model, query, cancellationToken));
        }
    }

    // ------------------------------------------------------------------
    // Read-model materialization from provider graph vertices/edges
    // ------------------------------------------------------------------

    private CodeRepositoryIndexState? ReadIndexState(IGraphSession session, string repoId)
    {
        var vertex = FindVertex(session, LabelIndexState, "repo", repoId);
        if (vertex is null) return null;
        return Deserialize<CodeRepositoryIndexState>(
            GetRequired(GetString(vertex, "payload-json"), "index-state"));
    }

    private static CodeGraphPublication PublicationOf(CodeRepositoryIndexState state) =>
        new(state.RepositoryId, state.IndexRunId, state.SnapshotIdentity, state.IsConsistentSnapshot, state.IndexIdentity);

    private ReadModel LoadReadModel(IGraphSnapshot snapshot, string repoId)
    {
        if (_cachedReadModel is not null &&
            string.Equals(_cachedReadRepositoryId, repoId, StringComparison.Ordinal) &&
            _cachedReadToken.Equals(snapshot.Token))
        {
            return _cachedReadModel;
        }

        var state = ReadIndexState(snapshot, repoId);
        var nodes = new Dictionary<string, CodeGraphNode>(StringComparer.Ordinal);
        var declarations = new Dictionary<string, CodeGraphDeclaration>(StringComparer.Ordinal);
        var edges = new Dictionary<string, CodeGraphEdge>(StringComparer.Ordinal);

        foreach (var vertex in snapshot.VerticesByLabel(LabelNode))
        {
            if (!string.Equals(GetString(vertex, "repo"), repoId, StringComparison.Ordinal)) continue;
            var payload = GetString(vertex, "payload-json");
            if (payload is null) continue;
            var node = Deserialize<CodeGraphNode>(payload);
            nodes[node.Id.Value] = node;
        }
        foreach (var vertex in snapshot.VerticesByLabel(LabelDeclaration))
        {
            if (!string.Equals(GetString(vertex, "repo"), repoId, StringComparison.Ordinal)) continue;
            var payload = GetString(vertex, "payload-json");
            if (payload is null) continue;
            var declaration = Deserialize<CodeGraphDeclaration>(payload);
            declarations[declaration.Id.Value] = declaration;
        }
        foreach (var edge in snapshot.Edges())
        {
            if (!edge.Label.StartsWith(EdgeLabelPrefix, StringComparison.Ordinal)) continue;
            if (!string.Equals(GetString(edge, "repo"), repoId, StringComparison.Ordinal)) continue;
            var payload = GetString(edge, "payload-json");
            if (payload is null) continue;
            var fact = Deserialize<CodeGraphEdge>(payload);
            edges[fact.Id.Value] = fact;
        }

        var nodeOrigins = new Dictionary<string, List<CodeFactOrigin>>(StringComparer.Ordinal);
        var declarationOrigins = new Dictionary<string, List<CodeFactOrigin>>(StringComparer.Ordinal);
        var edgeOrigins = new Dictionary<string, List<CodeFactOrigin>>(StringComparer.Ordinal);
        foreach (var unit in ReadCommittedUnits(snapshot, repoId).Values)
        {
            foreach (var node in unit.Nodes)
                AddOrigin(nodeOrigins, node.Id.Value, unit.Origin);
            foreach (var declaration in unit.Declarations)
                AddOrigin(declarationOrigins, declaration.Id.Value, unit.Origin);
            foreach (var edge in unit.Edges)
                AddOrigin(edgeOrigins, edge.Id.Value, unit.Origin);
        }

        var outgoing = edges.Values
            .GroupBy(edge => edge.SourceId.Value, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<CodeGraphEdge>)CodeGraphMaterializer.OrderEdges(group).ToArray(),
                StringComparer.Ordinal);
        var incoming = edges.Values
            .GroupBy(edge => edge.TargetId.Value, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<CodeGraphEdge>)CodeGraphMaterializer.OrderEdges(group).ToArray(),
                StringComparer.Ordinal);

        var model = new ReadModel(
            state is null ? null : PublicationOf(state),
            nodes,
            declarations,
            edges,
            outgoing,
            incoming,
            FreezeOrigins(nodeOrigins),
            FreezeOrigins(declarationOrigins),
            FreezeOrigins(edgeOrigins));
        _cachedReadRepositoryId = repoId;
        _cachedReadToken = snapshot.Token;
        _cachedReadModel = model;
        return model;
    }

    private static void AddOrigin(
        IDictionary<string, List<CodeFactOrigin>> origins,
        string factId,
        CodeFactOrigin origin)
    {
        if (!origins.TryGetValue(factId, out var values))
        {
            values = [];
            origins.Add(factId, values);
        }
        if (!values.Contains(origin))
            values.Add(origin);
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<CodeFactOrigin>> FreezeOrigins(
        IReadOnlyDictionary<string, List<CodeFactOrigin>> origins) =>
        origins.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<CodeFactOrigin>)pair.Value
                .OrderBy(origin => origin.PluginId.Value, StringComparer.Ordinal)
                .ThenBy(origin => origin.IndexUnitId.Value, StringComparer.Ordinal)
                .ToArray(),
            StringComparer.Ordinal);

    private static IEnumerable<CodeGraphFactProvenance> ProvenanceForNodes(
        ReadModel model, IEnumerable<CodeGraphNode> nodes) =>
        nodes.Select(node => new CodeGraphFactProvenance(
            CodeGraphFactKind.Node,
            node.Id.Value,
            model.NodeOrigins.GetValueOrDefault(node.Id.Value) ?? []));

    private static IEnumerable<CodeGraphFactProvenance> ProvenanceForEdges(
        ReadModel model, IEnumerable<CodeGraphEdge> edges) =>
        edges.Select(edge => new CodeGraphFactProvenance(
            CodeGraphFactKind.Edge,
            edge.Id.Value,
            model.EdgeOrigins.GetValueOrDefault(edge.Id.Value) ?? []));

    private static bool MatchesNamePattern(CodeGraphNode node, string pattern) =>
        (node.QualifiedName is not null &&
            node.QualifiedName.Contains(pattern, StringComparison.OrdinalIgnoreCase)) ||
        node.Name.Contains(pattern, StringComparison.OrdinalIgnoreCase);

    private static CodeGraphTraversalResult Traverse(
        ReadModel graph,
        CodeGraphTraversalQuery query,
        CancellationToken cancellationToken)
    {
        var selectedKinds = query.EdgeKinds.Select(kind => kind.Value).ToHashSet(StringComparer.Ordinal);
        var selectedEvidence = query.EvidenceQualities.ToHashSet();
        var visited = new HashSet<string>(StringComparer.Ordinal) { query.StartNodeId.Value };
        var nodes = new List<CodeGraphNode> { graph.Nodes[query.StartNodeId.Value] };
        var edges = new List<CodeGraphEdge>();
        var edgeIds = new HashSet<string>(StringComparer.Ordinal);
        var queue = new Queue<(string NodeId, int Depth)>();
        queue.Enqueue((query.StartNodeId.Value, 0));
        var truncated = false;
        var truncationReason = CodeGraphTruncationReason.None;
        var depthReached = 0;
        var nodesExamined = 0;
        var edgesExamined = 0;
        var omittedFrontierCount = 0;

        while (queue.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (nodeId, depth) = queue.Dequeue();
            nodesExamined++;
            depthReached = Math.Max(depthReached, depth);
            if (depth >= query.MaxDepth)
            {
                var omitted = AdjacentEdges(graph, nodeId, query.Direction)
                    .DistinctBy(edge => edge.Id.Value)
                    .Count(edge =>
                        (selectedKinds.Count == 0 || selectedKinds.Contains(edge.Kind.Value)) &&
                        (selectedEvidence.Count == 0 || selectedEvidence.Contains(edge.Evidence.Quality)));
                if (omitted > 0)
                {
                    truncated = true;
                    truncationReason |= CodeGraphTruncationReason.MaxDepth;
                    omittedFrontierCount += omitted;
                }
                continue;
            }

            var candidates = AdjacentEdges(graph, nodeId, query.Direction)
                .Where(edge => selectedKinds.Count == 0 || selectedKinds.Contains(edge.Kind.Value))
                .Where(edge => selectedEvidence.Count == 0 || selectedEvidence.Contains(edge.Evidence.Quality))
                .DistinctBy(edge => edge.Id.Value)
                .OrderBy(edge => edge.Kind.Value, StringComparer.Ordinal)
                .ThenBy(edge => edge.SourceId.Value, StringComparer.Ordinal)
                .ThenBy(edge => edge.TargetId.Value, StringComparer.Ordinal)
                .ThenBy(edge => edge.Id.Value, StringComparer.Ordinal);

            foreach (var edge in candidates)
            {
                edgesExamined++;
                var adjacent = edge.SourceId.Value == nodeId ? edge.TargetId.Value : edge.SourceId.Value;
                var isNewNode = !visited.Contains(adjacent);
                if (isNewNode && nodes.Count >= query.MaxNodes)
                {
                    truncated = true;
                    truncationReason |= CodeGraphTruncationReason.MaxNodes;
                    omittedFrontierCount++;
                    continue;
                }

                if (edgeIds.Add(edge.Id.Value))
                {
                    if (edges.Count >= query.MaxEdges)
                    {
                        truncated = true;
                        truncationReason |= CodeGraphTruncationReason.MaxEdges;
                        break;
                    }
                    edges.Add(edge);
                }

                if (!isNewNode) continue;
                visited.Add(adjacent);
                nodes.Add(graph.Nodes[adjacent]);
                queue.Enqueue((adjacent, depth + 1));
            }

            if (truncated && edges.Count >= query.MaxEdges) break;
        }

        return new CodeGraphTraversalResult(
            nodes, edges, truncated, truncationReason, depthReached, nodesExamined, edgesExamined, omittedFrontierCount);
    }

    private static IEnumerable<CodeGraphEdge> AdjacentEdges(
        ReadModel graph, string nodeId, CodeGraphDirection direction) => direction switch
        {
            CodeGraphDirection.Outgoing => graph.Outgoing.GetValueOrDefault(nodeId) ?? [],
            CodeGraphDirection.Incoming => graph.Incoming.GetValueOrDefault(nodeId) ?? [],
            CodeGraphDirection.Both => (graph.Outgoing.GetValueOrDefault(nodeId) ?? [])
                .Concat(graph.Incoming.GetValueOrDefault(nodeId) ?? []),
            _ => throw new ArgumentOutOfRangeException(nameof(direction))
        };

    private sealed record ReadModel(
        CodeGraphPublication? Publication,
        IReadOnlyDictionary<string, CodeGraphNode> Nodes,
        IReadOnlyDictionary<string, CodeGraphDeclaration> Declarations,
        IReadOnlyDictionary<string, CodeGraphEdge> Edges,
        IReadOnlyDictionary<string, IReadOnlyList<CodeGraphEdge>> Outgoing,
        IReadOnlyDictionary<string, IReadOnlyList<CodeGraphEdge>> Incoming,
        IReadOnlyDictionary<string, IReadOnlyList<CodeFactOrigin>> NodeOrigins,
        IReadOnlyDictionary<string, IReadOnlyList<CodeFactOrigin>> DeclarationOrigins,
        IReadOnlyDictionary<string, IReadOnlyList<CodeFactOrigin>> EdgeOrigins);
}
