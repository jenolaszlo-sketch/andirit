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
public sealed record RefreshResult(
    bool Success,
    string PublicationId,
    int IndexedFiles,
    int DurationMs,
    FreshnessInfo Freshness
);
