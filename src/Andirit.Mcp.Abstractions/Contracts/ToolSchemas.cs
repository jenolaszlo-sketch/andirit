namespace Andirit.Mcp.Abstractions.Contracts;

/// <summary>
/// Input for the explore tool.
/// </summary>
/// <param name="Symbol">Symbol name or qualified name to explore.</param>
/// <param name="RepositoryId">Optional repository identifier; if not provided, the first registered repository is used.</param>
/// <param name="Depth">Traversal depth for relationships (default: 1).</param>
/// <param name="IncludeReferences">Include references to the symbol (default: false).</param>
/// <param name="IncludeCallers">Include callers of the symbol (default: false).</param>
/// <param name="IncludeImplementations">Include implementations of the symbol (default: false).</param>
/// <param name="FreshnessPolicy">Freshness requirement for the query (default: RequireCurrent).</param>
/// <param name="ResponseBudget">Budget constraints for response size (default: null).</param>
/// <param name="Detail">Response detail level (default: Summary).</param>
public sealed record ExploreInput(
    string Symbol,
    string? RepositoryId = null,
    int? Depth = 1,
    bool? IncludeReferences = false,
    bool? IncludeCallers = false,
    bool? IncludeImplementations = false,
    FreshnessPolicy? FreshnessPolicy = FreshnessPolicy.RequireCurrent,
    ResponseBudget? ResponseBudget = null,
    ResponseDetail? Detail = ResponseDetail.Summary
);

/// <summary>
/// Output for the explore tool.
/// </summary>
/// <param name="Symbol">The explored symbol information.</param>
/// <param name="Declarations">Declarations of the symbol.</param>
/// <param name="References">References to the symbol.</param>
/// <param name="Callers">Callers of the symbol.</param>
/// <param name="Implementations">Implementations of the symbol.</param>
/// <param name="Freshness">Freshness information for the repository.</param>
/// <param name="Truncation">Truncation information if response was limited.</param>
public sealed record ExploreOutput(
    SymbolInfo Symbol,
    IReadOnlyList<DeclarationInfo> Declarations,
    IReadOnlyList<ReferenceInfo> References,
    IReadOnlyList<CallerInfo> Callers,
    IReadOnlyList<ImplementationInfo> Implementations,
    FreshnessInfo Freshness,
    TruncationInfo Truncation
);

/// <summary>
/// Input for the impact tool.
/// </summary>
/// <param name="Target">Target symbol or qualified name to analyze.</param>
/// <param name="RepositoryId">Optional repository identifier; if not provided, the first registered repository is used.</param>
/// <param name="ChangeType">Type of change (e.g., modify, delete, add_parameter).</param>
/// <param name="Scope">Analysis scope (e.g., direct, transitive).</param>
/// <param name="IncludeTests">Include test impact analysis (default: true).</param>
/// <param name="FreshnessPolicy">Freshness requirement for the query (default: RequireCurrent).</param>
/// <param name="ResponseBudget">Budget constraints for response size (default: null).</param>
/// <param name="Detail">Response detail level (default: Standard).</param>
public sealed record ImpactInput(
    string Target,
    string? RepositoryId = null,
    string ChangeType = "modify",
    string Scope = "transitive",
    bool? IncludeTests = true,
    FreshnessPolicy? FreshnessPolicy = FreshnessPolicy.RequireCurrent,
    ResponseBudget? ResponseBudget = null,
    ResponseDetail? Detail = ResponseDetail.Standard
);

/// <summary>
/// Output for the impact tool.
/// </summary>
/// <param name="DirectlyAffected">Entities directly affected by the change.</param>
/// <param name="TransitivelyAffected">Entities transitively affected by the change.</param>
/// <param name="BreakingChanges">Identified breaking changes.</param>
/// <param name="TestImpact">Impact on tests.</param>
/// <param name="Freshness">Freshness information for the repository.</param>
/// <param name="Truncation">Truncation information if response was limited.</param>
/// <param name="RiskScore">Calculated risk score (0-100).</param>
public sealed record ImpactOutput(
    IReadOnlyList<AffectedEntity> DirectlyAffected,
    IReadOnlyList<AffectedEntity> TransitivelyAffected,
    IReadOnlyList<BreakingChange> BreakingChanges,
    IReadOnlyList<TestImpact> TestImpact,
    FreshnessInfo Freshness,
    TruncationInfo Truncation,
    int RiskScore
);

/// <summary>
/// Input for the navigate tool.
/// </summary>
/// <param name="From">Starting symbol qualified name.</param>
/// <param name="RepositoryId">Optional repository identifier; if not provided, the first registered repository is used.</param>
/// <param name="Direction">Traversal direction (callers, callees, both).</param>
/// <param name="Depth">Maximum traversal depth (default: 2).</param>
/// <param name="FilterKind">Optional symbol kind filter.</param>
/// <param name="FilterNamespace">Optional namespace filter.</param>
/// <param name="FreshnessPolicy">Freshness requirement for the query (default: RequireCurrent).</param>
/// <param name="ResponseBudget">Budget constraints for response size (default: null).</param>
/// <param name="Detail">Response detail level (default: Standard).</param>
public sealed record NavigateInput(
    string From,
    string? RepositoryId = null,
    string Direction = "callees",
    int? Depth = 2,
    string? FilterKind = null,
    string? FilterNamespace = null,
    FreshnessPolicy? FreshnessPolicy = FreshnessPolicy.RequireCurrent,
    ResponseBudget? ResponseBudget = null,
    ResponseDetail? Detail = ResponseDetail.Standard
);

/// <summary>
/// Output for the navigate tool.
/// </summary>
/// <param name="Nodes">Nodes in the navigation graph.</param>
/// <param name="Edges">Edges connecting the nodes.</param>
/// <param name="Freshness">Freshness information for the repository.</param>
/// <param name="Truncation">Truncation information if response was limited.</param>
public sealed record NavigateOutput(
    IReadOnlyList<NodeInfo> Nodes,
    IReadOnlyList<EdgeInfo> Edges,
    FreshnessInfo Freshness,
    TruncationInfo Truncation
);

/// <summary>
/// Input for the search tool.
/// </summary>
/// <param name="Query">Search query string.</param>
/// <param name="RepositoryId">Optional repository identifier; if not provided, the first registered repository is used.</param>
/// <param name="Kind">Symbol kind filter (default: symbol).</param>
/// <param name="Namespace">Optional namespace filter.</param>
/// <param name="Limit">Maximum number of results (default: 20).</param>
/// <param name="FreshnessPolicy">Freshness requirement for the query (default: RequireCurrent).</param>
/// <param name="ResponseBudget">Budget constraints for response size (default: null).</param>
/// <param name="Detail">Response detail level (default: Summary).</param>
public sealed record SearchInput(
    string Query,
    string? RepositoryId = null,
    string Kind = "symbol",
    string? Namespace = null,
    int? Limit = 20,
    FreshnessPolicy? FreshnessPolicy = FreshnessPolicy.RequireCurrent,
    ResponseBudget? ResponseBudget = null,
    ResponseDetail? Detail = ResponseDetail.Summary
);

/// <summary>
/// Output for the search tool.
/// </summary>
/// <param name="Results">Search results matching the query.</param>
/// <param name="TotalCount">Total number of matches (may exceed returned results).</param>
/// <param name="Freshness">Freshness information for the repository.</param>
/// <param name="Truncation">Truncation information if response was limited.</param>
public sealed record SearchOutput(
    IReadOnlyList<SearchResult> Results,
    int TotalCount,
    FreshnessInfo Freshness,
    TruncationInfo Truncation
);

/// <summary>
/// Input for the inspect tool.
/// </summary>
/// <param name="Target">Type or namespace qualified name to inspect.</param>
/// <param name="RepositoryId">Optional repository identifier; if not provided, the first registered repository is used.</param>
/// <param name="IncludePrivate">Include private members (default: false).</param>
/// <param name="IncludeInherited">Include inherited members (default: true).</param>
/// <param name="FreshnessPolicy">Freshness requirement for the query (default: RequireCurrent).</param>
/// <param name="ResponseBudget">Budget constraints for response size (default: null).</param>
/// <param name="Detail">Response detail level (default: Standard).</param>
public sealed record InspectInput(
    string Target,
    string? RepositoryId = null,
    bool? IncludePrivate = false,
    bool? IncludeInherited = true,
    FreshnessPolicy? FreshnessPolicy = FreshnessPolicy.RequireCurrent,
    ResponseBudget? ResponseBudget = null,
    ResponseDetail? Detail = ResponseDetail.Standard
);

/// <summary>
/// Member information for inspect.
/// </summary>
/// <param name="Id">Unique identifier for the member.</param>
/// <param name="Name">Member name.</param>
/// <param name="Kind">Member kind (e.g., Method, Property, Field, Event).</param>
/// <param name="Signature">Member signature.</param>
/// <param name="Modifiers">List of modifiers (e.g., public, static, async).</param>
/// <param name="ReturnType">Return type for methods, null for other members.</param>
/// <param name="TypeParameters">Generic type parameters, if any.</param>
/// <param name="Parameters">Method parameters, if applicable.</param>
public sealed record MemberInfo(
    string Id,
    string Name,
    string Kind,
    string Signature,
    IReadOnlyList<string> Modifiers,
    string? ReturnType = null,
    IReadOnlyList<string>? TypeParameters = null,
    IReadOnlyList<string>? Parameters = null
);

/// <summary>
/// Public API information.
/// </summary>
/// <param name="Target">Inspected target qualified name.</param>
/// <param name="Namespaces">Namespaces in the public API.</param>
/// <param name="Types">Public types in the API.</param>
/// <param name="Members">Public members of the target.</param>
public sealed record PublicApiInfo(
    string Target,
    IReadOnlyList<string> Namespaces,
    IReadOnlyList<string> Types,
    IReadOnlyList<MemberInfo> Members
);

/// <summary>
/// Output for the inspect tool.
/// </summary>
/// <param name="PublicApi">Public API summary information.</param>
/// <param name="Members">Detailed member information.</param>
/// <param name="Freshness">Freshness information for the repository.</param>
/// <param name="Truncation">Truncation information if response was limited.</param>
public sealed record InspectOutput(
    PublicApiInfo PublicApi,
    IReadOnlyList<MemberInfo> Members,
    FreshnessInfo Freshness,
    TruncationInfo Truncation
);

/// <summary>
/// Input for the status tool.
/// </summary>
/// <param name="RepositoryId">Optional specific repository ID; null for all.</param>
/// <param name="IncludeFreshness">Include freshness information (default: true).</param>
/// <param name="IncludeIndexStats">Include index statistics (default: false).</param>
public sealed record StatusInput(
    string? RepositoryId = null,
    bool? IncludeFreshness = true,
    bool? IncludeIndexStats = false
);

/// <summary>
/// Output for the status tool.
/// </summary>
/// <param name="Repositories">List of repository statuses.</param>
/// <param name="TotalRepositories">Total number of registered repositories.</param>
public sealed record StatusOutput(
    IReadOnlyList<RepositoryStatus> Repositories,
    int TotalRepositories
);

/// <summary>
/// Input for the refresh tool.
/// </summary>
/// <param name="RepositoryId">Repository identifier to refresh.</param>
/// <param name="Mode">Refresh mode (incremental, full).</param>
/// <param name="WaitForCompletion">Wait for refresh to complete (default: true).</param>
/// <param name="TimeoutSeconds">Timeout in seconds (default: 300).</param>
public sealed record RefreshInput(
    string RepositoryId,
    string Mode = "incremental",
    bool? WaitForCompletion = true,
    int? TimeoutSeconds = 300
);

/// <summary>
/// Output for the refresh tool.
/// </summary>
/// <param name="Success">Whether the refresh completed successfully.</param>
/// <param name="PublicationId">Identifier of the new publication, if successful.</param>
/// <param name="IndexedFiles">Number of files indexed during refresh.</param>
/// <param name="DurationMs">Duration of the refresh operation in milliseconds.</param>
/// <param name="Freshness">Freshness information after refresh.</param>
public sealed record RefreshOutput(
    bool Success,
    string PublicationId,
    int IndexedFiles,
    int DurationMs,
    FreshnessInfo Freshness
);
