using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Andirit.Refresh;

/// <summary>Structured, source-content-free diagnostic event kinds.</summary>
public enum RefreshDiagnosticKind
{
    HintReceived = 0,
    HintCoalesced = 1,
    WatcherFailed = 2,
    WatcherRestarted = 3,
    CycleStarted = 4,
    CycleCompleted = 5,
    ObservationCompleted = 6,
    IndexingCompleted = 7,
    VerificationCompleted = 8,
    RetryScheduled = 9,
    RetryExhausted = 10,
    StateChanged = 11,
    RepositoryStopped = 12,
    DrainTimedOut = 13,
    SchedulerFailed = 14
}

/// <summary>
/// One bounded diagnostic event. Paths are only present when explicitly
/// enabled; source contents are never included.
/// </summary>
public sealed record RefreshDiagnosticEvent(
    long Sequence,
    DateTimeOffset TimestampUtc,
    string RepositoryId,
    RefreshDiagnosticKind Kind,
    RepositoryRefreshState State,
    string? Detail,
    string? RelativePath);

/// <summary>
/// Optional synchronous diagnostics sink. Implementations must be fast and
/// must not throw; the coordinator isolates exceptions regardless.
/// </summary>
public interface IRefreshDiagnosticObserver
{
    void OnEvent(RefreshDiagnosticEvent value);
}

/// <summary>
/// .NET diagnostics conventions for Andirit.Refresh: an <see cref="ActivitySource"/>
/// for traces and a <see cref="Meter"/> for bounded operational metrics.
/// </summary>
public static class RefreshDiagnostics
{
    public const string SourceName = "Andirit.Refresh";

    public static ActivitySource ActivitySource { get; } = new(SourceName, Version);

    public static Meter Meter { get; } = new(SourceName, Version);

    internal static readonly Counter<long> HintCounter = Meter.CreateCounter<long>(
        "andirit.refresh.hints",
        unit: "{hint}",
        description: "Invalidation hints received, by kind.");

    internal static readonly Counter<long> CoalescedHintCounter = Meter.CreateCounter<long>(
        "andirit.refresh.hints.coalesced",
        unit: "{hint}",
        description: "Hints coalesced into an already-pending cycle.");

    internal static readonly Counter<long> CycleCounter = Meter.CreateCounter<long>(
        "andirit.refresh.cycles",
        unit: "{cycle}",
        description: "Refresh cycles completed, by outcome.");

    internal static readonly Counter<long> FailureCounter = Meter.CreateCounter<long>(
        "andirit.refresh.failures",
        unit: "{failure}",
        description: "Classified refresh failures.");

    internal static readonly Counter<long> RetryCounter = Meter.CreateCounter<long>(
        "andirit.refresh.retries",
        unit: "{retry}",
        description: "Retry attempts scheduled.");

    internal static readonly Counter<long> PublicationChangedCounter = Meter.CreateCounter<long>(
        "andirit.refresh.publications.changed",
        unit: "{publication}",
        description: "Refreshes that moved the published graph.");

    internal static readonly Counter<long> WatcherRestartCounter = Meter.CreateCounter<long>(
        "andirit.refresh.watcher.restarts",
        unit: "{restart}",
        description: "Watcher recreation attempts.");

    internal static readonly Histogram<double> CycleDuration = Meter.CreateHistogram<double>(
        "andirit.refresh.cycle.duration",
        unit: "ms",
        description: "End-to-end refresh cycle duration.");

    internal static readonly Histogram<double> ObservationDuration = Meter.CreateHistogram<double>(
        "andirit.refresh.observation.duration",
        unit: "ms",
        description: "Authoritative freshness observation duration.");

    internal static readonly Histogram<double> IndexingDuration = Meter.CreateHistogram<double>(
        "andirit.refresh.index.duration",
        unit: "ms",
        description: "Coordinator-owned indexing duration.");

    internal static readonly Histogram<double> VerificationDuration = Meter.CreateHistogram<double>(
        "andirit.refresh.verification.duration",
        unit: "ms",
        description: "Post-publication verification duration.");

    private static string Version =>
        typeof(RefreshDiagnostics).Assembly.GetName().Version?.ToString() ?? "0.0.0";
}
