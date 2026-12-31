namespace Andirit.Gremlin;

/// <summary>One applied provider mutation inside a committed publication transaction.</summary>
public sealed record GraphMutationEvent(
    long Sequence,
    string Operation,
    string EntityKind,
    string? FactId,
    string? OwnerKey,
    object? ElementId);

/// <summary>Counts for the last successfully committed publication unit of work.</summary>
public sealed record GraphCommitMetrics(
    int NodesAdded,
    int NodesUpdated,
    int NodesDropped,
    int DeclarationsAdded,
    int DeclarationsUpdated,
    int DeclarationsDropped,
    int EdgesAdded,
    int EdgesUpdated,
    int EdgesDropped,
    int MetadataVerticesAdded,
    int MetadataVerticesUpdated,
    int MetadataVerticesDropped,
    int UnitsReplaced,
    int UnitsDeleted,
    int TotalElementMutations)
{
    public static GraphCommitMetrics Empty { get; } = new(
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
}
