namespace Andirit.Refresh;

/// <summary>
/// Selects how the coordinator is allowed to discover repository changes.
/// Every mode is explicit opt-in; the default performs no background work.
/// </summary>
public enum RefreshMode
{
    /// <summary>Only explicit <see cref="IRefreshCoordinator.RefreshNowAsync"/> requests run.</summary>
    Manual = 0,

    /// <summary>
    /// Filesystem notifications drive refresh, with a low-frequency scheduled
    /// reconciliation safety net. Notifications are hints, never authority.
    /// </summary>
    Notifications = 1,

    /// <summary>Scheduled authoritative reconciliation only; no filesystem watcher.</summary>
    Scheduled = 2,

    /// <summary>Filesystem notifications plus scheduled authoritative reconciliation.</summary>
    Hybrid = 3
}

/// <summary>Coordinator lifecycle, orthogonal to freshness.</summary>
public enum RefreshLifecycle
{
    /// <summary>The repository is registered and owned by this coordinator.</summary>
    Registered = 0,

    /// <summary>The repository was unregistered or the coordinator was disposed.</summary>
    Stopped = 1
}

/// <summary>What the coordinator is doing right now, orthogonal to the composite state.</summary>
public enum RefreshActivity
{
    Idle = 0,
    Observing = 1,
    Indexing = 2,
    Publishing = 3,
    Verifying = 4
}

/// <summary>Health of the native notification subscription, orthogonal to freshness.</summary>
public enum WatchHealth
{
    /// <summary>No watcher is configured by the selected mode.</summary>
    Disabled = 0,

    /// <summary>The watcher is subscribed and has not reported a failure.</summary>
    Healthy = 1,

    /// <summary>The watcher failed, overflowed, or could not be created.</summary>
    Unhealthy = 2
}

/// <summary>The last authoritative comparison outcome, orthogonal to how it was reached.</summary>
public enum KnownFreshness
{
    /// <summary>No authoritative comparison has succeeded yet.</summary>
    Unknown = 0,

    /// <summary>The last authoritative comparison matched live sources.</summary>
    Current = 1,

    /// <summary>The last authoritative comparison found a difference.</summary>
    Stale = 2
}

/// <summary>
/// Composite consumer-visible state. It is derived from the orthogonal
/// lifecycle, activity, watcher health, known freshness, pending invalidations
/// and last failure dimensions; it is never inferred from a hint alone.
/// </summary>
public enum RepositoryRefreshState
{
    /// <summary>The repository has never produced a successful publication.</summary>
    Uninitialized = 0,

    /// <summary>The graph matched an authoritative observation and no invalidation is pending.</summary>
    Current = 1,

    /// <summary>An invalidation hint is pending; no authoritative observation has resolved it yet.</summary>
    Dirty = 2,

    /// <summary>A coordinator-owned observation/indexing cycle is active.</summary>
    Refreshing = 3,

    /// <summary>An authoritative observation confirmed a difference; the published graph is known stale.</summary>
    Stale = 4,

    /// <summary>Freshness cannot be established (failure, exhausted retries, uncertain commit, missing backstop).</summary>
    Degraded = 5,

    /// <summary>The repository was unregistered or the coordinator was disposed.</summary>
    Stopped = 6
}

/// <summary>Controls what a consumer accepts when resolving a publication.</summary>
public enum PublicationAccessPolicy
{
    /// <summary>Return the last successful publication with its freshness snapshot.</summary>
    ReturnLastKnown = 0,

    /// <summary>Reject unless the graph is current as of a completed authoritative observation.</summary>
    RequireCurrent = 1,

    /// <summary>Run one bounded reconciliation cycle, then require current.</summary>
    ReconcileThenReturn = 2
}

/// <summary>The kind of non-authoritative invalidation hint.</summary>
public enum RefreshHintKind
{
    Changed = 0,
    Created = 1,
    Deleted = 2,
    Renamed = 3,
    Overflow = 4,
    Failed = 5
}

internal static class RefreshModeExtensions
{
    public static bool UsesWatcher(this RefreshMode mode) =>
        mode is RefreshMode.Notifications or RefreshMode.Hybrid;

    public static bool UsesScheduler(this RefreshMode mode) =>
        mode is RefreshMode.Notifications or RefreshMode.Scheduled or RefreshMode.Hybrid;
}
