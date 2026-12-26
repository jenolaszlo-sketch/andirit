namespace Andirit.Refresh;

/// <summary>One authoritative observation of live sources against the published state.</summary>
public sealed record RefreshObservation(
    DateTimeOffset ObservedAtUtc,
    CodeFreshnessStatus Status,
    CodeGraphPublication? Publication,
    int NewCount,
    int ChangedCount,
    int UnchangedCount,
    int DeletedCount,
    long Generation,
    bool AnalysisComplete = true,
    IReadOnlyList<string>? AnalysisWarningCodes = null)
{
    /// <summary>True when this observation was itself a source conflict.</summary>
    public bool SourceConflict => Status == CodeFreshnessStatus.SourceConflict;

    /// <summary>
    /// True when the published graph's analysis of the observed sources was
    /// incomplete. Current certification is prohibited in that case (DEF-H03-E).
    /// </summary>
    public bool AnalysisIncomplete => !AnalysisComplete;
}

/// <summary>Classified failure of one observation, indexing, publication or verification phase.</summary>
public sealed record RefreshFailure(
    DateTimeOffset ObservedAtUtc,
    string Kind,
    string Phase,
    string Message,
    bool Retryable,
    int Attempt);

/// <summary>Identity and phase of an active refresh cycle.</summary>
public sealed record RefreshOperation(
    string Reason,
    CodeIndexRunId RunId,
    DateTimeOffset StartedAtUtc,
    RefreshActivity Phase);

/// <summary>
/// Immutable freshness snapshot. <see cref="State"/> and
/// <see cref="Publication"/> are intentionally independent: a snapshot may
/// carry the last successful publication while reporting that the graph is
/// stale, degraded, refreshing or unverified.
/// </summary>
public sealed record RepositoryFreshnessSnapshot(
    CodeRepositoryDescriptor Descriptor,
    RepositoryRefreshState State,
    RefreshLifecycle Lifecycle,
    RefreshActivity Activity,
    WatchHealth WatcherHealth,
    KnownFreshness KnownFreshness,
    CodeGraphPublication? Publication,
    RefreshObservation? LastObservation,
    DateTimeOffset? LastSuccessfulRefreshAtUtc,
    long InvalidationGeneration,
    long ObservedGeneration,
    long PublishedGeneration,
    int PendingInvalidationCount,
    DateTimeOffset? PendingSinceUtc,
    string? CurrentOperationReason,
    CodeIndexRunId? CurrentOperationRunId,
    DateTimeOffset? CurrentOperationStartedAtUtc,
    RefreshFailure? LastFailure,
    long HintCount,
    long CoalescedHintCount,
    long OverflowCount,
    long ObservationCount,
    long IndexingRunCount,
    long PublicationChangedCount,
    long UnchangedIndexingRunCount,
    long FailedRefreshCount,
    long RetryCount,
    long ConsecutiveAutomaticCycles,
    long WatcherRestartCount,
    bool DisposeDrainTimedOut,
    string? Detail)
{
    /// <summary>
    /// True only when the composite state is <see cref="RepositoryRefreshState.Current"/>,
    /// the repository is still registered, no invalidation is pending, and the
    /// last authoritative observation covered every received generation.
    /// </summary>
    public bool IsCurrent =>
        Lifecycle == RefreshLifecycle.Registered &&
        State == RepositoryRefreshState.Current &&
        KnownFreshness == KnownFreshness.Current &&
        PendingInvalidationCount == 0 &&
        InvalidationGeneration == ObservedGeneration;

    /// <summary>True when a consumer may use the publication with explicit freshness metadata.</summary>
    public bool HasUsablePublication =>
        Publication is not null &&
        Lifecycle == RefreshLifecycle.Registered &&
        State is not RepositoryRefreshState.Uninitialized
            and not RepositoryRefreshState.Stopped;

    /// <summary>True when a background mechanism is configured and healthy enough to be relied on.</summary>
    public bool HasReconciliationBackstop =>
        State is not RepositoryRefreshState.Stopped &&
        (WatcherHealth == WatchHealth.Disabled || WatcherHealth == WatchHealth.Healthy);
}

/// <summary>Aggregate coordinator health for operational diagnostics.</summary>
public sealed record RefreshCoordinatorHealth(
    int RegisteredRepositories,
    int ActiveCycles,
    bool IsDisposed,
    bool DisposeDrainTimedOut,
    string? SchedulerFailure,
    long HintCount,
    long ObservationCount,
    long IndexingRunCount,
    long FailedRefreshCount);

/// <summary>A publication plus the freshness facts observed when it was resolved.</summary>
public sealed record PublicationAccess(
    CodeGraphPublication Publication,
    RepositoryFreshnessSnapshot Freshness);

/// <summary>A publication-bound query view and the freshness observed when it was opened.</summary>
public sealed record BoundPublicationAccess(
    CodeGraphPublicationQuery Query,
    RepositoryFreshnessSnapshot Freshness);

/// <summary>Raised when a consumer policy refuses a graph that is not current.</summary>
public sealed class RepositoryNotCurrentException : Exception
{
    public RepositoryNotCurrentException(RepositoryFreshnessSnapshot snapshot)
        : base(CreateMessage(snapshot))
    {
        Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
    }

    public RepositoryFreshnessSnapshot Snapshot { get; }

    private static string CreateMessage(RepositoryFreshnessSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return $"Repository '{snapshot.Descriptor.Id.Value}' is {snapshot.State}, not current. " +
               $"Known freshness: {snapshot.KnownFreshness}; " +
               $"pending invalidations: {snapshot.PendingInvalidationCount}; " +
               $"watcher: {snapshot.WatcherHealth}. " +
               $"Detail: {snapshot.Detail ?? "none"}.";
    }
}
