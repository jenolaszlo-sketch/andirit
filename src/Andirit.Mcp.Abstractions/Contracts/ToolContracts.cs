using System.Text.Json.Serialization;

namespace Andirit.Mcp.Abstractions.Contracts;

/// <summary>
/// Freshness state of a repository index.
/// </summary>
public enum FreshnessState
{
    /// <summary>
    /// Repository has not been indexed yet.
    /// </summary>
    Uninitialized,

    /// <summary>
    /// Repository index is up to date with source.
    /// </summary>
    Current,

    /// <summary>
    /// Source has changed since last index; index is stale.
    /// </summary>
    Dirty,

    /// <summary>
    /// Index refresh is in progress.
    /// </summary>
    Refreshing,

    /// <summary>
    /// Index is stale but within acceptable bounds for the current policy.
    /// </summary>
    Stale,

    /// <summary>
    /// Index is degraded due to errors or watcher failure.
    /// </summary>
    Degraded,

    /// <summary>
    /// Repository has been unregistered and is no longer maintained.
    /// </summary>
    Stopped
}

/// <summary>
/// Freshness policy for tool invocations.
/// </summary>
public enum FreshnessPolicy
{
    /// <summary>
    /// Require current index; fail if not current.
    /// </summary>
    RequireCurrent,

    /// <summary>
    /// Allow stale index; return available data.
    /// </summary>
    AllowStale,

    /// <summary>
    /// Trigger reconciliation to bring index current.
    /// </summary>
    Reconcile
}

/// <summary>
/// Refresh modes supported by the coordinator.
/// </summary>
public enum RefreshMode
{
    /// <summary>
    /// Manual refresh only; no automatic watching.
    /// </summary>
    Manual,

    /// <summary>
    /// Watch for file system notifications and refresh on change.
    /// </summary>
    Notifications,

    /// <summary>
    /// Scheduled periodic reconciliation.
    /// </summary>
    Scheduled,

    /// <summary>
    /// Hybrid of notifications and scheduled reconciliation.
    /// </summary>
    Hybrid
}

/// <summary>
/// Response detail profile.
/// </summary>
public enum ResponseDetail
{
    /// <summary>
    /// Minimal response with counts only.
    /// </summary>
    Summary,

    /// <summary>
    /// Standard response with full data.
    /// </summary>
    Standard,

    /// <summary>
    /// Detailed response with all available metadata.
    /// </summary>
    Detailed
}

/// <summary>
/// Information about index freshness.
/// </summary>
/// <param name="State">Current freshness state of the repository.</param>
/// <param name="Generation">Generation identifier for the current index publication.</param>
/// <param name="PendingInvalidations">Number of pending invalidation events not yet processed.</param>
/// <param name="LastRefresh">Timestamp of the last successful refresh operation.</param>
/// <param name="LastObservation">Timestamp of the last filesystem observation, if available.</param>
/// <param name="Reason">
/// Human-readable reason for the reported state (for example the coordinator's
/// detail for an incomplete analysis or a failed cycle), or null when the
/// state carries no specific reason.
/// </param>
/// <param name="ReasonCode">
/// Stable machine-readable classification of the reported state: current,
/// stale, analysis_incomplete, not_indexed, refreshing, dirty, refresh_failed,
/// degraded or stopped, or null when unavailable.
/// </param>
/// <param name="AnalysisComplete">
/// Provider-published analysis completeness of the current publication when a
/// recent observation exists (false means the graph must not be certified as
/// current regardless of source state), or null when no observation exists.
/// </param>
/// <param name="AnalysisWarningCodes">
/// Bounded provider warning codes that limited the published analysis (for
/// example csharp.provenance.incomplete). Codes are identifiers only; no paths
/// or source material are disclosed. Null when no publication exists or the
/// analysis was complete.
/// </param>
/// <param name="AnalyzedSnapshotIdentity">
/// Deterministic content identity of the source snapshot represented by the
/// current publication (the graph publication's index identity). It reflects
/// the actual analyzed inputs (including uncommitted working-tree content when
/// they were analyzed) and is tied to the same publication as the graph
/// queries. Null when no publication exists. It is not a Git commit SHA.
/// </param>
public sealed record FreshnessInfo(
    FreshnessState State,
    string Generation,
    int PendingInvalidations,
    DateTimeOffset LastRefresh,
    DateTimeOffset? LastObservation = null,
    string? Reason = null,
    string? ReasonCode = null,
    bool? AnalysisComplete = null,
    IReadOnlyList<string>? AnalysisWarningCodes = null,
    string? AnalyzedSnapshotIdentity = null
);

/// <summary>
/// Symbol identity and basic metadata.
/// </summary>
/// <param name="Id">Unique identifier for the symbol.</param>
/// <param name="Name">Simple name of the symbol.</param>
/// <param name="QualifiedName">Fully qualified name including namespace.</param>
/// <param name="Kind">Symbol kind (e.g., Class, Interface, Method, Property).</param>
/// <param name="Namespace">Containing namespace.</param>
/// <param name="Signature">Optional signature for disambiguation.</param>
public sealed record SymbolInfo(
    string Id,
    string Name,
    string QualifiedName,
    string Kind,
    string Namespace,
    string? Signature = null
);

/// <summary>
/// Source declaration location.
/// </summary>
/// <param name="Id">Unique identifier for the declaration.</param>
/// <param name="SymbolId">Identifier of the symbol this declaration defines.</param>
/// <param name="File">Source file path relative to repository root.</param>
/// <param name="Line">Starting line number (1-based).</param>
/// <param name="Column">Starting column number (1-based).</param>
/// <param name="EndLine">Optional ending line number.</param>
/// <param name="EndColumn">Optional ending column number.</param>
public sealed record DeclarationInfo(
    string Id,
    string SymbolId,
    string File,
    int Line,
    int Column,
    int? EndLine = null,
    int? EndColumn = null
);

/// <summary>
/// Reference to a symbol.
/// </summary>
/// <param name="TargetId">Identifier of the referenced symbol.</param>
/// <param name="Kind">Kind of reference (e.g., Read, Write, Call).</param>
/// <param name="File">Source file path relative to repository root.</param>
/// <param name="Line">Line number of the reference (1-based).</param>
/// <param name="Column">Column number of the reference (1-based).</param>
/// <param name="Name">Simple name of the referencing symbol when available.</param>
/// <param name="QualifiedName">Qualified name of the referencing symbol when available.</param>
public sealed record ReferenceInfo(
    string TargetId,
    string Kind,
    string File,
    int Line,
    int Column,
    string? Name = null,
    string? QualifiedName = null
);

/// <summary>
/// Caller information.
/// </summary>
/// <param name="CallerId">Identifier of the calling symbol.</param>
/// <param name="Method">Name of the calling method.</param>
/// <param name="Location">Source location of the call.</param>
public sealed record CallerInfo(
    string CallerId,
    string Method,
    string Location
);

/// <summary>
/// Implementation information.
/// </summary>
/// <param name="Id">Unique identifier for the implementation.</param>
/// <param name="Name">Simple name of the implementation.</param>
/// <param name="QualifiedName">Fully qualified name of the implementation.</param>
/// <param name="File">Source file path relative to repository root.</param>
/// <param name="Line">Starting line number (1-based).</param>
/// <param name="Column">Starting column number (1-based).</param>
public sealed record ImplementationInfo(
    string Id,
    string Name,
    string QualifiedName,
    string File,
    int Line,
    int Column
);

/// <summary>
/// Search result entry.
/// </summary>
/// <param name="Id">Unique identifier for the search result.</param>
/// <param name="Name">Simple name of the symbol.</param>
/// <param name="QualifiedName">Fully qualified name including namespace.</param>
/// <param name="Kind">Symbol kind (e.g., Class, Interface, Method, Property).</param>
/// <param name="Namespace">Containing namespace.</param>
/// <param name="Signature">Optional signature for disambiguation.</param>
public sealed record SearchResult(
    string Id,
    string Name,
    string QualifiedName,
    string Kind,
    string Namespace,
    string? Signature = null
);

/// <summary>
/// Node in a navigation graph.
/// </summary>
/// <param name="Id">Unique identifier for the node.</param>
/// <param name="Name">Simple name of the symbol.</param>
/// <param name="QualifiedName">Fully qualified name including namespace.</param>
/// <param name="Kind">Symbol kind (e.g., Class, Interface, Method, Property).</param>
/// <param name="File">Source file path relative to repository root.</param>
/// <param name="Line">Line number of the declaration (1-based).</param>
/// <param name="Column">Column number of the declaration (1-based).</param>
public sealed record NodeInfo(
    string Id,
    string Name,
    string QualifiedName,
    string Kind,
    string File,
    int Line,
    int Column
);

/// <summary>
/// Edge in a navigation graph.
/// </summary>
/// <param name="SourceId">Identifier of the source node.</param>
/// <param name="TargetId">Identifier of the target node.</param>
/// <param name="Kind">Relationship kind (e.g., Calls, Inherits, Implements).</param>
public sealed record EdgeInfo(
    string SourceId,
    string TargetId,
    string Kind
);

/// <summary>
/// Affected entity in impact analysis.
/// </summary>
/// <param name="Id">Unique identifier for the affected entity.</param>
/// <param name="Name">Simple name of the entity.</param>
/// <param name="QualifiedName">Fully qualified name including namespace.</param>
/// <param name="Kind">Entity kind (e.g., Class, Interface, Method, Property).</param>
/// <param name="ChangeType">Type of change affecting this entity (e.g., Modified, Deleted, SignatureChanged).</param>
/// <param name="Severity">Severity level (e.g., Breaking, NonBreaking, PotentiallyBreaking).</param>
/// <param name="Description">Human-readable description of the impact.</param>
public sealed record AffectedEntity(
    string Id,
    string Name,
    string QualifiedName,
    string Kind,
    string ChangeType,
    string Severity,
    string Description
);

/// <summary>
/// Breaking change detail.
/// </summary>
/// <param name="ConsumerId">Identifier of the affected consumer.</param>
/// <param name="ConsumerName">Name of the affected consumer.</param>
/// <param name="Change">Description of the breaking change.</param>
/// <param name="MigrationGuidance">Guidance for migrating affected code.</param>
public sealed record BreakingChange(
    string ConsumerId,
    string ConsumerName,
    string Change,
    string MigrationGuidance
);

/// <summary>
/// Test impact information.
/// </summary>
/// <param name="TestId">Unique identifier for the test.</param>
/// <param name="TestName">Name of the test.</param>
/// <param name="ImpactType">Type of impact (e.g., MustRerun, PotentiallyAffected, Unaffected).</param>
/// <param name="Description">Description of the test impact.</param>
public sealed record TestImpact(
    string TestId,
    string TestName,
    string ImpactType,
    string Description
);

/// <summary>
/// Repository status information.
/// </summary>
/// <param name="RepositoryId">Unique identifier for the repository.</param>
/// <param name="Location">Repository location (file path or URI).</param>
/// <param name="Freshness">Current freshness information.</param>
/// <param name="IndexedFiles">Number of files in the index, if available.</param>
/// <param name="IndexSizeBytes">Size of the index in bytes, if available.</param>
/// <param name="LastIndexed">Timestamp of the last successful indexing, if available.</param>
/// <param name="PublicationId">
/// Durable identity of the published graph currently in force, or null when no
/// publication exists. This is the stable cross-restart publication identity;
/// the generation counter in <see cref="FreshnessInfo"/> is the publication
/// sequence observed by the running server process.
/// </param>
public sealed record RepositoryStatus(
    string RepositoryId,
    string Location,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] FreshnessInfo? Freshness,
    int? IndexedFiles = null,
    long? IndexSizeBytes = null,
    DateTimeOffset? LastIndexed = null,
    string? PublicationId = null
);

/// <summary>
/// Response budget for tool invocations.
/// </summary>
/// <param name="MaxTokens">Maximum approximate tokens in response.</param>
/// <param name="MaxNodes">Maximum number of nodes to return.</param>
/// <param name="MaxEdges">Maximum number of edges to return.</param>
/// <param name="MaxDepth">Maximum traversal depth.</param>
/// <param name="PreferSummary">Whether to prefer summary-level detail.</param>
public sealed record ResponseBudget(
    int? MaxTokens = 4000,
    int? MaxNodes = 100,
    int? MaxEdges = 200,
    int? MaxDepth = 3,
    bool PreferSummary = true
);

/// <summary>
/// Truncation information.
/// </summary>
/// <param name="Truncated">Whether the response was truncated.</param>
/// <param name="TruncationReason">Reason for truncation (e.g., node_limit, token_limit).</param>
/// <param name="ReturnedCount">Number of items returned in the response.</param>
/// <param name="TotalCount">Total number of items available, if known.</param>
/// <param name="HasMore">Whether more items are available beyond what was returned.</param>
public sealed record TruncationInfo(
    bool Truncated,
    string? TruncationReason,
    int ReturnedCount,
    int? TotalCount = null,
    bool? HasMore = null
);
