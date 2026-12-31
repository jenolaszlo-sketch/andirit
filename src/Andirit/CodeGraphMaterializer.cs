namespace Andirit;

/// <summary>The deterministic graph read model materialized from published index units.</summary>
internal sealed record MaterializedGraph(
    IReadOnlyDictionary<string, CodeGraphNode> Nodes,
    IReadOnlyDictionary<string, CodeGraphDeclaration> Declarations,
    IReadOnlyDictionary<string, CodeGraphEdge> Edges,
    IReadOnlyDictionary<string, IReadOnlyList<CodeGraphEdge>> Outgoing,
    IReadOnlyDictionary<string, IReadOnlyList<CodeGraphEdge>> Incoming,
    IReadOnlyDictionary<string, IReadOnlyList<CodeFactOrigin>> NodeOrigins,
    IReadOnlyDictionary<string, IReadOnlyList<CodeFactOrigin>> DeclarationOrigins,
    IReadOnlyDictionary<string, IReadOnlyList<CodeFactOrigin>> EdgeOrigins);

/// <summary>
/// Shared graph materialization, validation and deterministic ordering rules.
/// One implementation backs the in-memory store and provider-neutral stores so
/// identity, merge and conflict semantics cannot drift between them.
/// </summary>
internal static class CodeGraphMaterializer
{
    public static IReadOnlyList<CodeGraphValidationError> ValidateMaterializedGraph(
        CodeRepositoryId repositoryId,
        IReadOnlyDictionary<OwnerKey, CodeIndexUnitReplacement> units)
    {
        var errors = new List<CodeGraphValidationError>();
        foreach (var unit in units.Values.Where(unit =>
                     unit.Origin.RepositoryId == repositoryId))
        {
            AddDuplicateErrors(
                unit.Nodes.Select(node => node.Id.Value),
                "node",
                errors);
            AddDuplicateErrors(
                unit.Declarations.Select(declaration => declaration.Id.Value),
                "declaration",
                errors);
            AddDuplicateErrors(
                unit.Edges.Select(edge => edge.Id.Value),
                "edge",
                errors);
        }

        _ = Materialize(repositoryId, units, errors);
        return errors.Take(100).ToArray();
    }

    public static void AddDuplicateErrors(
        IEnumerable<string> ids,
        string factKind,
        ICollection<CodeGraphValidationError> errors)
    {
        foreach (var duplicate in ids
                     .GroupBy(id => id, StringComparer.Ordinal)
                     .Where(group => group.Count() > 1)
                     .Select(group => group.Key))
        {
            errors.Add(Error(
                CodeGraphValidationErrorKind.DuplicateFact,
                $"replacement.{factKind}.duplicate",
                $"An index-unit replacement contains a duplicate {factKind} identity.",
                duplicate));
        }
    }

    public static MaterializedGraph Materialize(
        CodeRepositoryId repositoryId,
        IReadOnlyDictionary<OwnerKey, CodeIndexUnitReplacement> units,
        ICollection<CodeGraphValidationError>? errors)
    {
        var nodes = new Dictionary<string, CodeGraphNode>(StringComparer.Ordinal);
        var declarations = new Dictionary<string, CodeGraphDeclaration>(
            StringComparer.Ordinal);
        var edges = new Dictionary<string, CodeGraphEdge>(StringComparer.Ordinal);
        var nodeOrigins = new Dictionary<string, List<CodeFactOrigin>>(StringComparer.Ordinal);
        var declarationOrigins = new Dictionary<string, List<CodeFactOrigin>>(StringComparer.Ordinal);
        var edgeOrigins = new Dictionary<string, List<CodeFactOrigin>>(StringComparer.Ordinal);

        foreach (var unit in units
                     .Where(pair => pair.Key.RepositoryId == repositoryId.Value)
                     .OrderBy(pair => pair.Key.PluginId, StringComparer.Ordinal)
                     .ThenBy(pair => pair.Key.IndexUnitId, StringComparer.Ordinal)
                     .Select(pair => pair.Value))
        {
            foreach (var node in unit.Nodes)
                AddOrigin(nodeOrigins, node.Id.Value, unit.Origin);
            foreach (var declaration in unit.Declarations)
                AddOrigin(declarationOrigins, declaration.Id.Value, unit.Origin);
            foreach (var edge in unit.Edges)
                AddOrigin(edgeOrigins, edge.Id.Value, unit.Origin);
            Merge(
                unit.Nodes,
                nodes,
                node => node.Id.Value,
                GraphFactEquality.Equivalent,
                "node",
                errors);
            Merge(
                unit.Declarations,
                declarations,
                declaration => declaration.Id.Value,
                GraphFactEquality.Equivalent,
                "declaration",
                errors);
            Merge(
                unit.Edges,
                edges,
                edge => edge.Id.Value,
                GraphFactEquality.Equivalent,
                "edge",
                errors);
        }

        foreach (var duplicate in nodes.Values
                     .Where(node => node.SymbolId is not null)
                     .GroupBy(node => node.SymbolId!.Value, StringComparer.Ordinal)
                     .Where(group => group.Count() > 1))
        {
            errors?.Add(Error(
                CodeGraphValidationErrorKind.DuplicateFact,
                "graph.symbol.duplicate",
                "A semantic symbol identity maps to multiple node identities.",
                duplicate.Key));
        }

        foreach (var declaration in declarations.Values)
        {
            if (!nodes.TryGetValue(
                    declaration.SymbolNodeId.Value,
                    out var symbolNode) ||
                symbolNode.SymbolId != declaration.SymbolId)
            {
                errors?.Add(Error(
                    CodeGraphValidationErrorKind.MissingEndpoint,
                    "graph.declaration.symbol-missing",
                    "A declaration does not reference its matching semantic symbol node.",
                    declaration.Id.Value));
            }
        }

        var visibleEdges = new Dictionary<string, CodeGraphEdge>(StringComparer.Ordinal);
        foreach (var edge in edges.Values)
        {
            if (nodes.ContainsKey(edge.SourceId.Value) &&
                nodes.ContainsKey(edge.TargetId.Value))
            {
                visibleEdges.Add(edge.Id.Value, edge);
            }
            else
            {
                errors?.Add(Error(
                    CodeGraphValidationErrorKind.MissingEndpoint,
                    "graph.edge.endpoint-missing",
                    "An edge endpoint does not exist in the materialized graph.",
                    edge.Id.Value));
            }
        }

        var outgoing = visibleEdges.Values
            .GroupBy(edge => edge.SourceId.Value, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<CodeGraphEdge>)OrderEdges(group).ToArray(),
                StringComparer.Ordinal);
        var incoming = visibleEdges.Values
            .GroupBy(edge => edge.TargetId.Value, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<CodeGraphEdge>)OrderEdges(group).ToArray(),
                StringComparer.Ordinal);
        return new MaterializedGraph(
            nodes,
            declarations,
            visibleEdges,
            outgoing,
            incoming,
            FreezeOrigins(nodeOrigins),
            FreezeOrigins(declarationOrigins),
            FreezeOrigins(edgeOrigins));
    }

    public static IOrderedEnumerable<CodeGraphEdge> OrderEdges(
        IEnumerable<CodeGraphEdge> edges) =>
        edges.OrderBy(edge => edge.Kind.Value, StringComparer.Ordinal)
            .ThenBy(edge => edge.SourceId.Value, StringComparer.Ordinal)
            .ThenBy(edge => edge.TargetId.Value, StringComparer.Ordinal)
            .ThenBy(edge => edge.Id.Value, StringComparer.Ordinal);

    public static CodeGraphValidationError Error(
        CodeGraphValidationErrorKind kind,
        string code,
        string message,
        string? factId = null) =>
        new(kind, code, message, factId);

    public static CodeGraphBatchRejectedException Rejected(
        CodeGraphValidationErrorKind kind,
        string code,
        string message) =>
        new(message, [Error(kind, code, message)]);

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

    private static void Merge<T>(
        IEnumerable<T> contributions,
        IDictionary<string, T> materialized,
        Func<T, string> getId,
        Func<T, T, bool> equivalent,
        string factKind,
        ICollection<CodeGraphValidationError>? errors)
    {
        foreach (var contribution in contributions)
        {
            var id = getId(contribution);
            if (!materialized.TryGetValue(id, out var existing))
            {
                materialized.Add(id, contribution);
                continue;
            }

            if (!equivalent(existing, contribution))
            {
                errors?.Add(Error(
                    CodeGraphValidationErrorKind.DuplicateFact,
                    $"graph.{factKind}.conflict",
                    $"Contributions for one {factKind} identity are inconsistent.",
                    id));
            }
        }
    }
}
