namespace Andirit.Mcp.Tools.Services;

using Andirit.Mcp.Abstractions.Contracts;
using Andirit;
using Andirit.Refresh;

/// <summary>
/// Service for semantic operations using Andirit.Host and Andirit.Refresh.
/// </summary>
public interface ISemanticService
{
    /// <summary>
    /// Gets the Andirit host instance.
    /// </summary>
    AndiritHost Host { get; }

    /// <summary>
    /// Gets the refresh coordinator.
    /// </summary>
    IRefreshCoordinator RefreshCoordinator { get; }

    /// <summary>
    /// Registers a repository for semantic operations.
    /// </summary>
    ValueTask<RepositoryFreshnessSnapshot> RegisterRepositoryAsync(CodeRepositoryDescriptor descriptor, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the repository snapshot by ID.
    /// </summary>
    RepositoryFreshnessSnapshot? GetSnapshot(string repositoryId);

    /// <summary>
    /// Gets all repository snapshots.
    /// </summary>
    IReadOnlyList<RepositoryFreshnessSnapshot> GetAllSnapshots();

    /// <summary>
    /// Checks if a repository is registered.
    /// </summary>
    bool IsRegistered(string repositoryId);

    /// <summary>
    /// Explores a symbol.
    /// </summary>
    ValueTask<ExploreResult> ExploreAsync(string repositoryId, string symbol, int depth, bool includeReferences, bool includeCallers, bool includeImplementations, FreshnessPolicy freshnessPolicy, ResponseBudget? budget, CancellationToken cancellationToken = default);

    /// <summary>
    /// Builds a bounded opt-in composite graph/source context response for a seed
    /// using the existing publication-bound query services.
    /// </summary>
    ValueTask<CompositeExploreResult> ExploreContextAsync(string repositoryId, string symbol, int depth, FreshnessPolicy freshnessPolicy, CompositeContextOptions context, CancellationToken cancellationToken = default);

    /// <summary>
    /// Analyzes impact of a change.
    /// </summary>
    ValueTask<ImpactResult> AnalyzeImpactAsync(string repositoryId, string target, string changeType, string scope, bool includeTests, FreshnessPolicy freshnessPolicy, ResponseBudget? budget, CancellationToken cancellationToken = default);

    /// <summary>
    /// Navigates relationships from a symbol.
    /// </summary>
    ValueTask<NavigateResult> NavigateAsync(string repositoryId, string from, string direction, int depth, string? filterKind, string? filterNamespace, FreshnessPolicy freshnessPolicy, ResponseBudget? budget, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches for symbols.
    /// </summary>
    ValueTask<SearchResult> SearchAsync(string repositoryId, string query, string kind, string? @namespace, int limit, FreshnessPolicy freshnessPolicy, ResponseBudget? budget, CancellationToken cancellationToken = default);

    /// <summary>
    /// Inspects a target's public API.
    /// </summary>
    ValueTask<InspectResult> InspectAsync(string repositoryId, string target, bool includePrivate, bool includeInherited, FreshnessPolicy freshnessPolicy, ResponseBudget? budget, CancellationToken cancellationToken = default);

    /// <summary>
    /// Triggers a refresh.
    /// </summary>
    ValueTask<RefreshResult> RefreshAsync(string repositoryId, string mode, bool waitForCompletion, int timeoutSeconds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Unregisters a repository.
    /// </summary>
    ValueTask<RepositoryFreshnessSnapshot> UnregisterRepositoryAsync(string repositoryId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of explore operation.
/// </summary>
public sealed record ExploreResult(
    SymbolInfo Symbol,
    IReadOnlyList<DeclarationInfo> Declarations,
    IReadOnlyList<ReferenceInfo> References,
    IReadOnlyList<CallerInfo> Callers,
    IReadOnlyList<ImplementationInfo> Implementations,
    FreshnessInfo Freshness,
    TruncationInfo Truncation
);

/// <summary>
/// Result of impact analysis.
/// </summary>
public sealed record ImpactResult(
    IReadOnlyList<AffectedEntity> DirectlyAffected,
    IReadOnlyList<AffectedEntity> TransitivelyAffected,
    IReadOnlyList<BreakingChange> BreakingChanges,
    IReadOnlyList<TestImpact> TestImpact,
    FreshnessInfo Freshness,
    TruncationInfo Truncation,
    int RiskScore
);

/// <summary>
/// Result of navigate operation.
/// </summary>
public sealed record NavigateResult(
    IReadOnlyList<NodeInfo> Nodes,
    IReadOnlyList<EdgeInfo> Edges,
    FreshnessInfo Freshness,
    TruncationInfo Truncation
);

/// <summary>
/// Result of search operation.
/// </summary>
public sealed record SearchResult(
    IReadOnlyList<Andirit.Mcp.Abstractions.Contracts.SearchResult> Results,
    int TotalCount,
    FreshnessInfo Freshness,
    TruncationInfo Truncation
);

/// <summary>
/// Result of inspect operation.
/// </summary>
public sealed record InspectResult(
    PublicApiInfo PublicApi,
    IReadOnlyList<MemberInfo> Members,
    FreshnessInfo Freshness,
    TruncationInfo Truncation
);

/// <summary>
/// Result of refresh operation.
/// </summary>
/// <param name="Outcome">
/// Truthful outcome of the requested operation: <c>published</c> (a new graph
/// generation was durably published and the analysis is complete),
/// <c>no-changes</c> (the authoritative observation found no source changes and
/// the existing publication stands and is current), <c>analysis-incomplete</c>
/// (the cycle completed, the sources match the publication, but the provider
/// reported its published analysis is incomplete, so freshness stays Stale and
/// the graph is not certified current), <c>no-publication</c> (no durable
/// publication exists yet), <c>failed</c> (the refresh cycle failed; the last
/// valid publication is preserved) or <c>unavailable</c> (the outcome could
/// not be established).
/// </param>
/// <param name="PublicationId">
/// Identity of the durable publication in force after the operation, or null
/// when none exists. A fabricated identity is never reported: absence of a
/// publication is reported as null, not as a minted run id.
/// </param>
/// <param name="IndexedFiles">
/// Number of source files contributing to the published graph, or null when
/// the count cannot be established from the indexing pipeline. A genuine zero
/// is reported as 0; an unavailable count is null, never 0.
/// </param>
/// <param name="Generation">
/// Publication generation in force after the operation, or null when no
/// publication exists.
/// </param>
/// <param name="Success">
/// False only when the requested operation failed or was cancelled; the last
/// valid publication is preserved and reported through the freshness payload.
/// </param>
/// <param name="DurationMs">Wall-clock duration of the requested operation.</param>
/// <param name="Freshness">Freshness state in force after the operation.</param>
public sealed record RefreshResult(
    bool Success,
    string? PublicationId,
    long? IndexedFiles,
    int DurationMs,
    FreshnessInfo Freshness,
    string Outcome = "unavailable",
    long? Generation = null
);
