namespace Andirit.Refresh;

/// <summary>
/// Coordinator policy. Every automatic mechanism is opt-in. The defaults
/// perform no background work and match the experimental evidence: 250 ms
/// debounce, 2 s maximum coalescing, 30 s authoritative reconciliation,
/// bounded retries and a bounded sustained-change loop.
/// </summary>
public sealed record RefreshCoordinatorOptions
{
    /// <summary>Operating mode. Defaults to <see cref="RefreshMode.Manual"/>.</summary>
    public RefreshMode Mode { get; init; } = RefreshMode.Manual;

    /// <summary>Performs an initial authoritative observation at registration.</summary>
    public bool RefreshOnRegistration { get; init; } = true;

    /// <summary>Waits for the registration refresh before returning from registration.</summary>
    public bool WaitForRegistrationRefresh { get; init; } = true;

    /// <summary>Quiet period used to coalesce filesystem invalidation hints.</summary>
    public TimeSpan DebounceInterval { get; init; } = TimeSpan.FromMilliseconds(250);

    /// <summary>
    /// Hard ceiling on how long a stream of hints may postpone a cycle. Even
    /// under sustained activity the pending invalidation is acted on at least
    /// this often.
    /// </summary>
    public TimeSpan MaxCoalescingInterval { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>Authoritative reconciliation period for <see cref="RefreshMode.Scheduled"/> and <see cref="RefreshMode.Hybrid"/>.</summary>
    public TimeSpan ReconciliationInterval { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Low-frequency safety-net reconciliation period for <see cref="RefreshMode.Notifications"/>.
    /// Notifications alone cannot recover silently missed events, so this
    /// backstop is mandatory and cannot be disabled.
    /// </summary>
    public TimeSpan NotificationSafetyNetInterval { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>Maximum automatic retries for one trigger after a retryable failure.</summary>
    public int MaxRetries { get; init; } = 3;

    public TimeSpan RetryBaseDelay { get; init; } = TimeSpan.FromMilliseconds(250);

    public TimeSpan RetryMaxDelay { get; init; } = TimeSpan.FromSeconds(4);

    /// <summary>Bound on consecutive automatic refresh cycles caused by sustained hints.</summary>
    public int MaxConsecutiveAutomaticRefreshes { get; init; } = 4;

    /// <summary>Delay before a bounded sustained-change loop is allowed to resume.</summary>
    public TimeSpan SustainedChangeBackoff { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>Bound on concurrent refresh cycles across all repositories.</summary>
    public int MaxConcurrentRefreshes { get; init; } = 2;

    /// <summary>Bound on time disposal waits for coordinator-owned work before recording a drain timeout.</summary>
    public TimeSpan DisposeDrainTimeout { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>Filesystem watcher internal buffer size in bytes.</summary>
    public int WatcherInternalBufferSize { get; init; } = 64 * 1024;

    /// <summary>Delay before attempting to recreate a failed watcher.</summary>
    public TimeSpan WatcherRestartDelay { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>Maximum consecutive watcher recreation attempts before waiting for the next reconciliation tick.</summary>
    public int MaxWatcherRestarts { get; init; } = 3;

    /// <summary>Directory names never treated as a repository invalidation.</summary>
    public IReadOnlyCollection<string>? ExcludedDirectoryNames { get; init; }

    /// <summary>Optional indexing overrides passed unchanged to the existing Andirit APIs.</summary>
    public CodeIndexingOptions? IndexingOptions { get; init; }

    /// <summary>
    /// Optional structured diagnostics sink. Calls are exception-isolated and
    /// never carry source contents. A throwing observer cannot corrupt indexing.
    /// </summary>
    public IRefreshDiagnosticObserver? DiagnosticObserver { get; init; }

    /// <summary>
    /// Includes repository-relative paths in diagnostic events. Disabled by
    /// default so default diagnostics never disclose file names or contents.
    /// </summary>
    public bool IncludePathsInDiagnostics { get; init; }

    internal TimeSpan EffectiveReconciliationInterval =>
        Mode == RefreshMode.Notifications ? NotificationSafetyNetInterval : ReconciliationInterval;

    internal void Validate()
    {
        if (!Enum.IsDefined(Mode))
            throw new ArgumentOutOfRangeException(nameof(Mode));
        if (DebounceInterval < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(DebounceInterval));
        if (MaxCoalescingInterval < DebounceInterval)
            throw new ArgumentOutOfRangeException(
                nameof(MaxCoalescingInterval),
                "MaxCoalescingInterval must be greater than or equal to DebounceInterval.");
        if (ReconciliationInterval <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(ReconciliationInterval));
        if (NotificationSafetyNetInterval <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(NotificationSafetyNetInterval));
        if (MaxRetries < 0)
            throw new ArgumentOutOfRangeException(nameof(MaxRetries));
        if (RetryBaseDelay < TimeSpan.Zero || RetryMaxDelay < RetryBaseDelay)
            throw new ArgumentOutOfRangeException(nameof(RetryBaseDelay));
        if (MaxConsecutiveAutomaticRefreshes < 1)
            throw new ArgumentOutOfRangeException(nameof(MaxConsecutiveAutomaticRefreshes));
        if (SustainedChangeBackoff < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(SustainedChangeBackoff));
        if (MaxConcurrentRefreshes < 1)
            throw new ArgumentOutOfRangeException(nameof(MaxConcurrentRefreshes));
        if (DisposeDrainTimeout < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(DisposeDrainTimeout));
        if (WatcherInternalBufferSize < 4096)
            throw new ArgumentOutOfRangeException(nameof(WatcherInternalBufferSize));
        if (WatcherRestartDelay < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(WatcherRestartDelay));
        if (MaxWatcherRestarts < 0)
            throw new ArgumentOutOfRangeException(nameof(MaxWatcherRestarts));
    }
}
