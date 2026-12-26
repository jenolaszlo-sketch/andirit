using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Andirit.Refresh;

/// <summary>
/// Production-shaped, opt-in refresh coordinator around <see cref="AndiritHost"/>.
/// </summary>
/// <remarks>
/// Invariants:
/// <list type="bullet">
/// <item>A hint only changes a generation counter; it never establishes freshness.</item>
/// <item>At most one coordinator-owned cycle is in flight per repository.</item>
/// <item>A completed cycle cannot clear an invalidation that arrived after the
/// cycle started, because the generation captured at cycle start is compared
/// with the live generation before any <c>Current</c> transition.</item>
/// <item>Caller cancellation stops only that caller's wait; native work that has
/// started is awaited and a bounded drain timeout is recorded instead of being
/// claimed as cancelled.</item>
/// <item>The last successful publication is preserved across failures.</item>
/// </list>
/// </remarks>
public sealed class RefreshCoordinator : IRefreshCoordinator
{
    private readonly AndiritHost _host;
    private readonly RefreshCoordinatorOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly IRepositoryWatchSource _watchSource;
    private readonly IRefreshScheduler _scheduler;
    private readonly ConcurrentDictionary<string, RepositoryEntry> _entries =
        new(StringComparer.Ordinal);
    private readonly ILogger? _logger;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly SemaphoreSlim _refreshConcurrency;
    private readonly object _registrationGate = new();
    private Task? _schedulerTask;
    private int _disposed;
    private string? _schedulerFailure;
    private long _diagnosticSequence;

    public RefreshCoordinator(
        AndiritHost host,
        RefreshCoordinatorOptions? options = null,
        TimeProvider? timeProvider = null,
        IRepositoryWatchSource? watchSource = null,
        ILogger? logger = null)
        : this(host, options, timeProvider, watchSource, scheduler: null, logger: logger)
    {
    }

    internal RefreshCoordinator(
        AndiritHost host,
        RefreshCoordinatorOptions? options,
        TimeProvider? timeProvider,
        IRepositoryWatchSource? watchSource,
        IRefreshScheduler? scheduler,
        ILogger? logger = null)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _options = options ?? new RefreshCoordinatorOptions();
        _options.Validate();
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _watchSource = watchSource ?? new FileSystemWatchSource(
            _options.ExcludedDirectoryNames,
            _options.WatcherInternalBufferSize);
        _scheduler = scheduler ?? new PeriodicRefreshScheduler(_timeProvider);
        _refreshConcurrency = new SemaphoreSlim(_options.MaxConcurrentRefreshes);

        if (_options.Mode.UsesScheduler())
            _schedulerTask = Task.Run(() => RunSchedulerAsync(_lifetime.Token));
    }

    public RefreshCoordinatorOptions Options => _options;

    public string WatchSourceName => _watchSource.Name;

    public string? SchedulerFailure => Volatile.Read(ref _schedulerFailure);

    public RefreshCoordinatorHealth GetHealth()
    {
        var entries = _entries.Values.ToArray();
        return new RefreshCoordinatorHealth(
            entries.Length,
            entries.Count(entry => entry.IsActive),
            Volatile.Read(ref _disposed) != 0,
            entries.Any(entry => entry.DisposeDrainTimedOut),
            SchedulerFailure,
            entries.Sum(entry => entry.HintCount),
            entries.Sum(entry => entry.ObservationCount),
            entries.Sum(entry => entry.IndexingRunCount),
            entries.Sum(entry => entry.FailedRefreshCount));
    }

    public IReadOnlyList<RepositoryFreshnessSnapshot> GetSnapshots() =>
        _entries.Values
            .OrderBy(entry => entry.Descriptor.Id.Value, StringComparer.Ordinal)
            .Select(entry => entry.Snapshot())
            .ToArray();

    public RepositoryFreshnessSnapshot GetSnapshot(CodeRepositoryId repositoryId)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        return GetEntry(repositoryId).Snapshot();
    }

    public async ValueTask<RepositoryFreshnessSnapshot> RegisterRepositoryAsync(
        CodeRepositoryDescriptor descriptor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

        CodeGraphPublication? publication;
        try
        {
            publication = await _host.Reader.GetLatestPublicationAsync(
                descriptor.Id,
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Registration must remain observable while the store is empty or
            // the root is temporarily unavailable.
            publication = null;
        }

        RepositoryEntry entry;
        var startRefresh = false;
        lock (_registrationGate)
        {
            if (_entries.TryGetValue(descriptor.Id.Value, out var existing))
            {
                if (!string.Equals(
                        existing.Descriptor.Location,
                        descriptor.Location,
                        StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"Repository '{descriptor.Id.Value}' is already registered at a different location.");
                }

                entry = existing;
            }
            else
            {
                entry = new RepositoryEntry(this, descriptor, publication);
                _entries[descriptor.Id.Value] = entry;
                entry.StartWatch();
            }

            startRefresh = _options.RefreshOnRegistration &&
                _options.WaitForRegistrationRefresh;
        }

        if (!startRefresh)
        {
            if (_options.RefreshOnRegistration)
                entry.RequestNoWait("registration");
            return entry.Snapshot();
        }

        return await entry.RequestRefreshAsync("registration", cancellationToken)
            .ConfigureAwait(false);
    }

    public ValueTask<RepositoryFreshnessSnapshot> RefreshNowAsync(
        CodeRepositoryId repositoryId,
        CancellationToken cancellationToken = default) =>
        RefreshNowAsync(repositoryId, "consumer", cancellationToken);

    public ValueTask<RepositoryFreshnessSnapshot> RefreshNowAsync(
        CodeRepositoryId repositoryId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ArgumentNullException.ThrowIfNull(repositoryId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        return GetEntry(repositoryId).RequestRefreshAsync(reason, cancellationToken);
    }

    public async ValueTask<PublicationAccess> OpenPublicationAsync(
        CodeRepositoryId repositoryId,
        PublicationAccessPolicy policy,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        var entry = GetEntry(repositoryId);
        RepositoryFreshnessSnapshot snapshot = policy switch
        {
            PublicationAccessPolicy.ReconcileThenReturn =>
                await entry.RequestRefreshAsync("consumer-query", cancellationToken)
                    .ConfigureAwait(false),
            _ => entry.Snapshot()
        };

        if (policy is not PublicationAccessPolicy.ReturnLastKnown && !snapshot.IsCurrent)
            throw new RepositoryNotCurrentException(snapshot);

        var publication = snapshot.Publication ??
            throw new RepositoryNotCurrentException(snapshot);
        return new PublicationAccess(publication, snapshot);
    }

    public async ValueTask<BoundPublicationAccess> OpenBoundPublicationAsync(
        CodeRepositoryId repositoryId,
        PublicationAccessPolicy policy,
        CancellationToken cancellationToken = default)
    {
        var access = await OpenPublicationAsync(repositoryId, policy, cancellationToken)
            .ConfigureAwait(false);
        var view = await _host.Queries.OpenLatestPublicationAsync(repositoryId, cancellationToken)
            .ConfigureAwait(false) ??
            throw new CodeGraphPublicationChangedException(access.Publication, null);
        if (view.Publication != access.Publication)
            throw new CodeGraphPublicationChangedException(access.Publication, view.Publication);
        return new BoundPublicationAccess(view, access.Freshness);
    }

    public async ValueTask<RepositoryFreshnessSnapshot> UnregisterRepositoryAsync(
        CodeRepositoryId repositoryId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repositoryId);
        RepositoryEntry? entry;
        lock (_registrationGate)
        {
            if (!_entries.TryRemove(repositoryId.Value, out entry))
            {
                throw new KeyNotFoundException(
                    $"Repository '{repositoryId.Value}' is not registered.");
            }
        }

        return await entry.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        _lifetime.Cancel();
        if (_schedulerTask is not null)
        {
            try
            {
                await _schedulerTask.WaitAsync(_options.DisposeDrainTimeout).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
            catch (TimeoutException)
            {
            }
        }

        var entries = _entries.Values.ToArray();
        _entries.Clear();
        await Task.WhenAll(entries.Select(
            entry => entry.StopAsync(CancellationToken.None).AsTask())).ConfigureAwait(false);
        _refreshConcurrency.Dispose();
        _lifetime.Dispose();
    }

    public void Dispose() => DisposeAsync().AsTask().GetAwaiter().GetResult();

    private RepositoryEntry GetEntry(CodeRepositoryId repositoryId) =>
        _entries.TryGetValue(repositoryId.Value, out var entry)
            ? entry
            : throw new KeyNotFoundException(
                $"Repository '{repositoryId.Value}' is not registered.");

    private async Task RunSchedulerAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _scheduler.RunAsync(TickAsync, _options.EffectiveReconciliationInterval, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            var detail = $"scheduler-failed: {exception.GetType().Name}";
            Volatile.Write(ref _schedulerFailure, detail);
            foreach (var entry in _entries.Values)
                entry.MarkSchedulerFailed(detail);
            Emit(
                "*",
                RefreshDiagnosticKind.SchedulerFailed,
                RepositoryRefreshState.Degraded,
                detail);
        }
    }

    private ValueTask TickAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        foreach (var entry in _entries.Values)
        {
            entry.EnsureWatchAsync(allowBudgetReset: true);
            entry.RequestNoWait("scheduled-reconciliation");
        }

        return ValueTask.CompletedTask;
    }

    internal SemaphoreSlim RefreshConcurrency => _refreshConcurrency;

    internal TimeProvider TimeProvider => _timeProvider;

    internal AndiritHost Host => _host;

    private void Emit(
        string repositoryId,
        RefreshDiagnosticKind kind,
        RepositoryRefreshState state,
        string? detail,
        string? relativePath = null)
    {
        var observer = _options.DiagnosticObserver;
        if (observer is null)
            return;

        var sequence = Interlocked.Increment(ref _diagnosticSequence);
        var value = new RefreshDiagnosticEvent(
            sequence,
            _timeProvider.GetUtcNow(),
            repositoryId,
            kind,
            state,
            detail,
            _options.IncludePathsInDiagnostics ? relativePath : null);
        try
        {
            observer.OnEvent(value);
        }
        catch
        {
            // Diagnostics must never corrupt indexing or cause background failure.
        }
    }

    private sealed class RepositoryEntry
    {
        private readonly RefreshCoordinator _coordinator;
        private readonly CancellationTokenSource _lifetime;
        private readonly object _gate = new();
        private readonly List<Waiter> _waiters = [];
        private IRepositoryWatchSubscription? _watch;
        private CodeGraphPublication? _publication;
        private RefreshLifecycle _lifecycle = RefreshLifecycle.Registered;
        private RefreshActivity _activity;
        private WatchHealth _watchHealth;
        private KnownFreshness _knownFreshness;
        private RefreshObservation? _lastObservation;
        private DateTimeOffset? _lastSuccessfulRefreshAtUtc;
        private RefreshFailure? _lastFailure;
        private RefreshOperation? _operation;
        private bool _pending;
        private string _pendingReason = "none";
        private long _invalidationGeneration;
        private long _observedGeneration;
        private long _publishedGeneration;
        private bool _adoptedPublication;
        private int _pendingCount;
        private DateTimeOffset? _pendingSinceUtc;
        private long _cycleCount;
        private long _cycleGeneration;
        private int _retryAttempt;
        private long _consecutiveAutomaticCycles;
        private long _hintCount;
        private long _coalescedHintCount;
        private long _overflowCount;
        private long _observationCount;
        private long _indexingRunCount;
        private long _publicationChangedCount;
        private long _unchangedIndexingRunCount;
        private long _failedRefreshCount;
        private long _retryCount;
        private long _watcherRestartCount;
        private int _watcherRestartAttempts;
        private bool _degraded;
        private string? _degradedDetail;
        private bool _disposeDrainTimedOut;
        private string? _detail;
        private Task? _cycleTask;
        private Task? _backoffTask;
        private Task? _watchRestartTask;
        private bool _debounceScheduled;

        public RepositoryEntry(
            RefreshCoordinator coordinator,
            CodeRepositoryDescriptor descriptor,
            CodeGraphPublication? initialPublication)
        {
            _coordinator = coordinator;
            Descriptor = descriptor;
            _publication = initialPublication;
            // A durable publication adopted from persistent storage at
            // registration is acknowledged as a published generation: the
            // generation must not read 0 next to a live publication id.
            _adoptedPublication = initialPublication is not null;
            if (_adoptedPublication)
                _publishedGeneration = 1;
            _knownFreshness = KnownFreshness.Unknown;
            _watchHealth = coordinator._options.Mode.UsesWatcher()
                ? WatchHealth.Unhealthy
                : WatchHealth.Disabled;
            _detail = initialPublication is null
                ? "repository has no successful publication"
                : "existing publication has not been observed";
            _lifetime = CancellationTokenSource.CreateLinkedTokenSource(
                coordinator._lifetime.Token);
        }

        public CodeRepositoryDescriptor Descriptor { get; }

        public bool IsActive
        {
            get { lock (_gate) return _activity != RefreshActivity.Idle; }
        }

        public bool DisposeDrainTimedOut
        {
            get { lock (_gate) return _disposeDrainTimedOut; }
        }

        public long HintCount
        {
            get { lock (_gate) return _hintCount; }
        }

        public long ObservationCount
        {
            get { lock (_gate) return _observationCount; }
        }

        public long IndexingRunCount
        {
            get { lock (_gate) return _indexingRunCount; }
        }

        public long FailedRefreshCount
        {
            get { lock (_gate) return _failedRefreshCount; }
        }

        public void StartWatch()
        {
            if (!_coordinator._options.Mode.UsesWatcher())
            {
                lock (_gate)
                    _watchHealth = WatchHealth.Disabled;
                return;
            }

            StartWatchCore();
            EnsureWatchAsync();
        }

        private void StartWatchCore()
        {
            IRepositoryWatchSubscription? subscription = null;
            string? failure = null;
            try
            {
                subscription = _coordinator._watchSource.Watch(Descriptor, OnSignal);
                if (!subscription.IsHealthy)
                    failure = subscription.FailureDetail;
            }
            catch (Exception exception) when (
                exception is ArgumentException
                    or IOException
                    or NotSupportedException
                    or UnauthorizedAccessException)
            {
                failure = $"{exception.GetType().Name}: {exception.Message}";
            }

            RepositoryRefreshState state;
            lock (_gate)
            {
                _watch?.Dispose();
                _watch = subscription;
                if (subscription is not null && failure is null)
                {
                    _watchHealth = WatchHealth.Healthy;
                    _watcherRestartAttempts = 0;
                }
                else
                {
                    _watchHealth = WatchHealth.Unhealthy;
                    _watcherRestartAttempts++;
                }

                _detail = failure is null
                    ? "watcher subscribed"
                    : $"watcher unhealthy: {failure}";
                state = DeriveStateLocked();
            }

            _coordinator.Emit(
                Descriptor.Id.Value,
                failure is null ? RefreshDiagnosticKind.WatcherRestarted : RefreshDiagnosticKind.WatcherFailed,
                state,
                failure ?? "watcher subscribed");
        }

        public void EnsureWatchAsync(bool allowBudgetReset = false)
        {
            lock (_gate)
            {
                if (_lifecycle == RefreshLifecycle.Stopped ||
                    !_coordinator._options.Mode.UsesWatcher() ||
                    _watchHealth != WatchHealth.Unhealthy ||
                    _watchRestartTask is not null)
                {
                    return;
                }

                if (_watcherRestartAttempts >= _coordinator._options.MaxWatcherRestarts)
                {
                    // A new scheduler tick starts a fresh bounded episode.
                    if (!allowBudgetReset)
                        return;
                    _watcherRestartAttempts = 0;
                }

                _watchRestartTask = Task.Run(RestartWatchAsync);
            }
        }

        private async Task RestartWatchAsync()
        {
            try
            {
                await Task.Delay(
                    _coordinator._options.WatcherRestartDelay,
                    _coordinator._timeProvider,
                    _lifetime.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
            {
                return;
            }
            finally
            {
                lock (_gate)
                    _watchRestartTask = null;
            }

            lock (_gate)
            {
                if (_lifecycle == RefreshLifecycle.Stopped)
                    return;
                _watcherRestartCount++;
            }

            RefreshDiagnostics.WatcherRestartCounter.Add(
                1,
                new KeyValuePair<string, object?>("andirit.repository", Descriptor.Id.Value));
            StartWatchCore();
            EnsureWatchAsync();
        }

        private void OnSignal(RepositoryWatchSignal signal)
        {
            bool launchDebounce = false;
            bool coalesced = false;
            long generation;
            RepositoryRefreshState state;
            lock (_gate)
            {
                if (_lifecycle == RefreshLifecycle.Stopped)
                    return;

                _hintCount++;
                if (_pending)
                {
                    _coalescedHintCount++;
                    coalesced = true;
                }

                _pending = true;
                _pendingReason = MergeReason(_pendingReason, signal.Kind.ToString().ToLowerInvariant());
                _pendingCount++;
                _invalidationGeneration++;
                generation = _invalidationGeneration;
                _pendingSinceUtc ??= _coordinator._timeProvider.GetUtcNow();

                if (signal.Kind == RefreshHintKind.Overflow)
                {
                    _overflowCount++;
                    _watchHealth = WatchHealth.Unhealthy;
                    _detail = signal.Detail ?? "watcher overflow";
                }
                else if (signal.Kind == RefreshHintKind.Failed)
                {
                    _watchHealth = WatchHealth.Unhealthy;
                    _detail = signal.Detail ?? "watcher failed";
                }

                if (_cycleTask is null)
                    _retryAttempt = 0;

                if (!_debounceScheduled)
                {
                    _debounceScheduled = true;
                    launchDebounce = true;
                }

                state = DeriveStateLocked();
            }

            RefreshDiagnostics.HintCounter.Add(
                1,
                new KeyValuePair<string, object?>("andirit.repository", Descriptor.Id.Value),
                new KeyValuePair<string, object?>("andirit.hint.kind", signal.Kind.ToString()));
            if (coalesced)
            {
                RefreshDiagnostics.CoalescedHintCounter.Add(
                    1,
                    new KeyValuePair<string, object?>("andirit.repository", Descriptor.Id.Value));
            }

            _coordinator.Emit(
                Descriptor.Id.Value,
                coalesced ? RefreshDiagnosticKind.HintCoalesced : RefreshDiagnosticKind.HintReceived,
                state,
                signal.Kind.ToString(),
                signal.RelativePath);

            if (signal.Kind is RefreshHintKind.Overflow or RefreshHintKind.Failed)
            {
                _coordinator.Emit(
                    Descriptor.Id.Value,
                    signal.Kind == RefreshHintKind.Overflow
                        ? RefreshDiagnosticKind.WatcherFailed
                        : RefreshDiagnosticKind.WatcherFailed,
                    state,
                    signal.Detail ?? signal.Kind.ToString());

                // A failed or overflowing watcher may be recreated; the
                // scheduled backstop still reconciles in the meantime.
                EnsureWatchAsync();
            }

            if (launchDebounce)
                _ = DebounceLoopAsync(generation);
        }

        private async Task DebounceLoopAsync(long observedGeneration)
        {
            try
            {
                while (true)
                {
                    long version;
                    DateTimeOffset? firstPending;
                    TimeSpan delay;
                    lock (_gate)
                    {
                        if (_lifecycle == RefreshLifecycle.Stopped)
                        {
                            _debounceScheduled = false;
                            return;
                        }

                        version = _invalidationGeneration;
                        firstPending = _pendingSinceUtc;
                        delay = _coordinator._options.DebounceInterval;
                        if (firstPending is { } since)
                        {
                            var elapsed = _coordinator._timeProvider.GetUtcNow() - since;
                            var remaining = _coordinator._options.MaxCoalescingInterval - elapsed;
                            if (remaining < delay)
                                delay = remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining;
                        }
                    }

                    if (delay > TimeSpan.Zero)
                    {
                        await Task.Delay(
                            delay,
                            _coordinator._timeProvider,
                            _lifetime.Token).ConfigureAwait(false);
                    }

                    lock (_gate)
                    {
                        if (_lifecycle == RefreshLifecycle.Stopped)
                        {
                            _debounceScheduled = false;
                            return;
                        }

                        if (version != _invalidationGeneration)
                            continue;

                        _debounceScheduled = false;
                        if (_pending)
                            EnsureCycleLocked();
                        return;
                    }
                }
            }
            catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
            {
                lock (_gate)
                    _debounceScheduled = false;
            }
            catch (Exception exception)
            {
                lock (_gate)
                {
                    _debounceScheduled = false;
                    _degraded = true;
                    _degradedDetail = $"notification-scheduling-failed: {exception.GetType().Name}";
                    _pending = true;
                    _pendingCount = Math.Max(_pendingCount, 1);
                }

                ScheduleBackoffWake();
            }
        }

        public void MarkSchedulerFailed(string detail)
        {
            lock (_gate)
            {
                if (_lifecycle == RefreshLifecycle.Stopped)
                    return;
                _degraded = true;
                _degradedDetail = detail;
                _detail = detail;
            }
        }

        public RepositoryFreshnessSnapshot Snapshot()
        {
            lock (_gate)
                return SnapshotLocked();
        }

        private RepositoryFreshnessSnapshot SnapshotLocked() =>
            new(
                Descriptor,
                DeriveStateLocked(),
                _lifecycle,
                _activity,
                _watchHealth,
                _knownFreshness,
                _publication,
                _lastObservation,
                _lastSuccessfulRefreshAtUtc,
                _invalidationGeneration,
                _observedGeneration,
                _publishedGeneration,
                _pendingCount,
                _pendingSinceUtc,
                _operation?.Reason,
                _operation?.RunId,
                _operation?.StartedAtUtc,
                _lastFailure,
                _hintCount,
                _coalescedHintCount,
                _overflowCount,
                _observationCount,
                _indexingRunCount,
                _publicationChangedCount,
                _unchangedIndexingRunCount,
                _failedRefreshCount,
                _retryCount,
                _consecutiveAutomaticCycles,
                _watcherRestartCount,
                _disposeDrainTimedOut,
                _detail);

        private RepositoryRefreshState DeriveStateLocked()
        {
            if (_lifecycle == RefreshLifecycle.Stopped)
                return RepositoryRefreshState.Stopped;
            if (_activity != RefreshActivity.Idle)
                return RepositoryRefreshState.Refreshing;
            if (_publication is null)
                return RepositoryRefreshState.Uninitialized;
            if (_degraded)
                return RepositoryRefreshState.Degraded;
            if (_knownFreshness == KnownFreshness.Stale)
                return RepositoryRefreshState.Stale;
            if (_pendingCount > 0)
                return RepositoryRefreshState.Dirty;
            if (_knownFreshness == KnownFreshness.Current)
                return RepositoryRefreshState.Current;
            return RepositoryRefreshState.Degraded;
        }

        public void RequestNoWait(string reason)
        {
            lock (_gate)
            {
                if (_lifecycle == RefreshLifecycle.Stopped)
                    return;
                if (_cycleTask is null)
                    _retryAttempt = 0;
                // Explicit requests trigger a cycle but are not source
                // invalidation hints: they do not advance the invalidation
                // generation and cannot make a fresh graph Dirty.
                _pending = true;
                _pendingReason = MergeReason(_pendingReason, reason);
                EnsureCycleLocked();
            }
        }

        public async ValueTask<RepositoryFreshnessSnapshot> RequestRefreshAsync(
            string reason,
            CancellationToken callerCancellationToken)
        {
            Task<RepositoryFreshnessSnapshot> waiterTask;
            Waiter waiter;
            lock (_gate)
            {
                if (_lifecycle == RefreshLifecycle.Stopped)
                    return SnapshotLocked();
                if (_cycleTask is null)
                    _retryAttempt = 0;
                _pending = true;
                _pendingReason = MergeReason(_pendingReason, reason);
                EnsureCycleLocked();
                waiter = new Waiter(
                    _cycleCount + 1,
                    new TaskCompletionSource<RepositoryFreshnessSnapshot>(
                        TaskCreationOptions.RunContinuationsAsynchronously));
                _waiters.Add(waiter);
                waiterTask = waiter.Completion.Task;
            }

            try
            {
                return await waiterTask.WaitAsync(callerCancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                lock (_gate)
                    _waiters.Remove(waiter);
                throw;
            }
        }

        private void EnsureCycleLocked()
        {
            if (_lifecycle == RefreshLifecycle.Stopped || _cycleTask is not null)
                return;
            _cycleTask = Task.Run(RefreshLoopAsync);
        }

        private async Task RefreshLoopAsync()
        {
            try
            {
                while (true)
                {
                    Waiter[] completing;
                    string reason;
                    CodeIndexRunId runId;
                    long cycleGeneration;
                    RepositoryRefreshState startedState;
                    lock (_gate)
                    {
                        if (_lifecycle == RefreshLifecycle.Stopped)
                        {
                            CompleteAllWaitersLocked();
                            _cycleTask = null;
                            return;
                        }

                        if (!_pending && _waiters.Count == 0)
                        {
                            _cycleTask = null;
                            _consecutiveAutomaticCycles = 0;
                            return;
                        }

                        _pending = false;
                        _pendingCount = 0;
                        _pendingSinceUtc = null;
                        reason = _pendingReason;
                        _pendingReason = "none";
                        _cycleGeneration = _invalidationGeneration;
                        cycleGeneration = _cycleGeneration;
                        _cycleCount++;
                        runId = new CodeIndexRunId(
                            $"run:refresh:{Descriptor.Id.Value}:{_cycleCount}:{Guid.NewGuid():N}");
                        completing = _waiters
                            .Where(waiter => waiter.RequiredCycle <= _cycleCount)
                            .ToArray();
                        foreach (var waiter in completing)
                            _waiters.Remove(waiter);
                        _activity = RefreshActivity.Observing;
                        _operation = new RefreshOperation(
                            reason,
                            runId,
                            _coordinator._timeProvider.GetUtcNow(),
                            RefreshActivity.Observing);
                        _detail = "observing";
                        startedState = DeriveStateLocked();
                    }

                    _coordinator.Emit(
                        Descriptor.Id.Value,
                        RefreshDiagnosticKind.CycleStarted,
                        startedState,
                        reason);
                    _coordinator._logger?.LogInformation(
                        "Refresh cycle starting for repository {RepositoryId} (reason: {Reason})",
                        Descriptor.Id.Value, reason);

                    var cycleStopwatch = Stopwatch.StartNew();
                    CycleResult result;
                    await _coordinator.RefreshConcurrency.WaitAsync(_lifetime.Token)
                        .ConfigureAwait(false);
                    try
                    {
                        result = await ExecuteCycleAsync(reason, runId, cycleGeneration, _lifetime.Token)
                            .ConfigureAwait(false);
                    }
                    finally
                    {
                        _coordinator.RefreshConcurrency.Release();
                    }

                    cycleStopwatch.Stop();
                    RefreshDiagnostics.CycleDuration.Record(
                        cycleStopwatch.Elapsed.TotalMilliseconds,
                        new KeyValuePair<string, object?>("andirit.repository", Descriptor.Id.Value),
                        new KeyValuePair<string, object?>("andirit.outcome", result.Detail));

                    RepositoryFreshnessSnapshot completedSnapshot;
                    bool pending;
                    bool hasExplicitWaiters;
                    bool capped = false;
                    TimeSpan retryDelay = TimeSpan.Zero;
                    RepositoryRefreshState completedState;
                    lock (_gate)
                    {
                        _activity = RefreshActivity.Idle;
                        _operation = null;

                        var advanced = _invalidationGeneration != cycleGeneration;
                        if (advanced)
                        {
                            _pending = true;
                            _pendingCount = Math.Max(_pendingCount, 1);
                            _pendingSinceUtc ??= _coordinator._timeProvider.GetUtcNow();
                        }

                        if (result.Success)
                        {
                            _retryAttempt = 0;
                        }
                        else
                        {
                            _retryAttempt++;
                            if (result.Retryable &&
                                _retryAttempt <= _coordinator._options.MaxRetries &&
                                _lifecycle != RefreshLifecycle.Stopped)
                            {
                                _pending = true;
                                _pendingReason = MergeReason(_pendingReason, "retry");
                                retryDelay = RetryDelayLocked();
                                _retryCount++;
                            }
                            else
                            {
                                _degraded = true;
                                _degradedDetail = result.Detail;
                                _detail = result.Detail;
                            }
                        }

                        pending = _pending;
                        hasExplicitWaiters = _waiters.Count > 0;
                        if (pending)
                            _consecutiveAutomaticCycles++;
                        else
                            _consecutiveAutomaticCycles = 0;

                        completedSnapshot = SnapshotLocked();
                        completedState = completedSnapshot.State;
                        foreach (var waiter in completing)
                            waiter.Completion.TrySetResult(completedSnapshot);

                        if (!hasExplicitWaiters &&
                            pending &&
                            _consecutiveAutomaticCycles >= _coordinator._options.MaxConsecutiveAutomaticRefreshes)
                        {
                            _detail = "sustained changes; automatic refresh paused before another bounded cycle";
                            capped = true;
                        }

                        if (!pending && _waiters.Count == 0 && !capped)
                        {
                            _consecutiveAutomaticCycles = 0;
                            _cycleTask = null;
                        }
                    }

                    RefreshDiagnostics.CycleCounter.Add(
                        1,
                        new KeyValuePair<string, object?>("andirit.repository", Descriptor.Id.Value),
                        new KeyValuePair<string, object?>("andirit.outcome", result.Detail));
                    _coordinator.Emit(
                        Descriptor.Id.Value,
                        RefreshDiagnosticKind.CycleCompleted,
                        completedState,
                        result.Detail);
                    _coordinator._logger?.LogInformation(
                        "Refresh cycle completed for repository {RepositoryId}: outcome={Outcome}, state={State}, duration={DurationMs}ms",
                        Descriptor.Id.Value, result.Detail, completedState, cycleStopwatch.ElapsedMilliseconds);

                    if (capped)
                    {
                        lock (_gate)
                        {
                            _cycleTask = null;
                            ScheduleBackoffWakeLocked();
                        }

                        return;
                    }

                    if (!result.Success && retryDelay > TimeSpan.Zero)
                    {
                        try
                        {
                            await Task.Delay(
                                retryDelay,
                                _coordinator._timeProvider,
                                _lifetime.Token).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
                        {
                            break;
                        }
                    }

                    lock (_gate)
                    {
                        if (_lifecycle == RefreshLifecycle.Stopped)
                        {
                            CompleteAllWaitersLocked();
                            _cycleTask = null;
                            return;
                        }

                        if (!_pending && _waiters.Count == 0)
                        {
                            _consecutiveAutomaticCycles = 0;
                            _cycleTask = null;
                            return;
                        }

                        if (_waiters.Count > 0)
                            _pending = true;
                    }
                }
            }
            catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
            {
                lock (_gate)
                {
                    CompleteAllWaitersLocked();
                    _cycleTask = null;
                }
            }
            catch (Exception exception)
            {
                _coordinator._logger?.LogError(exception,
                    "Unhandled exception in refresh loop for repository {RepositoryId}",
                    Descriptor.Id.Value);
                lock (_gate)
                {
                    _failedRefreshCount++;
                    _degraded = true;
                    _degradedDetail = $"unhandled-refresh-loop: {exception.GetType().Name}";
                    _detail = _degradedDetail;
                    _lastFailure = new RefreshFailure(
                        _coordinator._timeProvider.GetUtcNow(),
                        "coordinator-unhandled",
                        "loop",
                        exception.Message,
                        Retryable: false,
                        Attempt: _retryAttempt + 1);
                    CompleteAllWaitersLocked();
                    _cycleTask = null;
                }
            }
        }

        private TimeSpan RetryDelayLocked()
        {
            var exponent = Math.Min(Math.Max(_retryAttempt, 1) - 1, 16);
            var millis = _coordinator._options.RetryBaseDelay.TotalMilliseconds *
                Math.Pow(2, exponent);
            return TimeSpan.FromMilliseconds(Math.Min(
                millis,
                _coordinator._options.RetryMaxDelay.TotalMilliseconds));
        }

        private void ScheduleBackoffWake()
        {
            lock (_gate)
                ScheduleBackoffWakeLocked();
        }

        private void ScheduleBackoffWakeLocked()
        {
            if (_lifecycle == RefreshLifecycle.Stopped || _backoffTask is not null)
                return;
            _backoffTask = Task.Run(BackoffWakeAsync);
        }

        private async Task BackoffWakeAsync()
        {
            try
            {
                await Task.Delay(
                    _coordinator._options.SustainedChangeBackoff,
                    _coordinator._timeProvider,
                    _lifetime.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
            {
            }
            finally
            {
                lock (_gate)
                {
                    _backoffTask = null;
                    if (_lifecycle != RefreshLifecycle.Stopped && _pending)
                        EnsureCycleLocked();
                }
            }
        }

        private async ValueTask<CycleResult> ExecuteCycleAsync(
            string reason,
            CodeIndexRunId runId,
            long cycleGeneration,
            CancellationToken cancellationToken)
        {
            using var activity = RefreshDiagnostics.ActivitySource.StartActivity(
                "Andirit.Refresh.Cycle",
                ActivityKind.Internal);
            activity?.SetTag("andirit.repository", Descriptor.Id.Value);
            activity?.SetTag("andirit.reason", reason);
            activity?.SetTag("andirit.generation", cycleGeneration);

            CodeFreshnessResult observation;
            SetActivity(RefreshActivity.Observing);
            var observationWatch = Stopwatch.StartNew();
            try
            {
                observation = await _coordinator._host.CheckFreshnessAsync(
                    Descriptor,
                    _coordinator._options.IndexingOptions,
                    cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                return RecordFailure(exception, "observation");
            }

            observationWatch.Stop();
            RefreshDiagnostics.ObservationDuration.Record(
                observationWatch.Elapsed.TotalMilliseconds,
                new KeyValuePair<string, object?>("andirit.repository", Descriptor.Id.Value));
            ApplyObservation(observation, cycleGeneration);
            _coordinator._logger?.LogDebug(
                "Observation for repository {RepositoryId}: {Status} (new={New}, changed={Changed}, unchanged={Unchanged}, deleted={Deleted}, analysisComplete={AnalysisComplete}) after {ObservationMs}ms",
                Descriptor.Id.Value, observation.Status,
                observation.NewCount, observation.ChangedCount, observation.UnchangedCount, observation.DeletedCount,
                observation.AnalysisComplete, observationWatch.ElapsedMilliseconds);
            _coordinator.Emit(
                Descriptor.Id.Value,
                RefreshDiagnosticKind.ObservationCompleted,
                SnapshotState(),
                observation.Status.ToString());

            if (observation.Status == CodeFreshnessStatus.Fresh)
            {
                CompleteFresh(observation, cycleGeneration);
                return CycleResult.Ok;
            }

            if (observation.Status == CodeFreshnessStatus.SourceConflict)
            {
                return RecordFailure(
                    "source-conflict",
                    "observation",
                    "live sources changed during the authoritative observation",
                    retryable: true);
            }

            SetActivity(RefreshActivity.Indexing);
            lock (_gate)
                _indexingRunCount++;
            var indexWatch = Stopwatch.StartNew();
            CodeIndexingResult indexed;
            try
            {
                indexed = await _coordinator._host.IndexRepositoryAsync(
                    Descriptor,
                    runId,
                    _coordinator._options.IndexingOptions,
                    diagnostics: null,
                    cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                return RecordFailure(exception, "indexing");
            }

            indexWatch.Stop();
            RefreshDiagnostics.IndexingDuration.Record(
                indexWatch.Elapsed.TotalMilliseconds,
                new KeyValuePair<string, object?>("andirit.repository", Descriptor.Id.Value));

            bool changed;
            lock (_gate)
            {
                changed = _publication is null || indexed.Publication != _publication;
                _publication = indexed.Publication;
                _lastSuccessfulRefreshAtUtc = _coordinator._timeProvider.GetUtcNow();
                _knownFreshness = KnownFreshness.Unknown;
                if (changed)
                {
                    _publicationChangedCount++;
                    // The publication generation is the durable publication
                    // sequence observed by this process: an adopted durable
                    // publication counts as generation 1, and each new
                    // publication advances it. A no-change re-run never
                    // advances it.
                    _publishedGeneration = (_adoptedPublication ? 1 : 0) + _publicationChangedCount;
                }
                else
                {
                    _unchangedIndexingRunCount++;
                }
            }

            if (changed)
            {
                _coordinator._logger?.LogInformation(
                    "Indexing completed for repository {RepositoryId}: publication changed, duration={IndexMs}ms",
                    Descriptor.Id.Value, indexWatch.ElapsedMilliseconds);
                RefreshDiagnostics.PublicationChangedCounter.Add(
                    1,
                    new KeyValuePair<string, object?>("andirit.repository", Descriptor.Id.Value));
            }

            _coordinator.Emit(
                Descriptor.Id.Value,
                RefreshDiagnosticKind.IndexingCompleted,
                SnapshotState(),
                changed ? "publication-changed" : "publication-unchanged");

            SetActivity(RefreshActivity.Verifying);
            var verifyWatch = Stopwatch.StartNew();
            CodeFreshnessResult post;
            try
            {
                post = await _coordinator._host.CheckFreshnessAsync(
                    Descriptor,
                    _coordinator._options.IndexingOptions,
                    cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                return RecordFailure(exception, "verification");
            }

            verifyWatch.Stop();
            RefreshDiagnostics.VerificationDuration.Record(
                verifyWatch.Elapsed.TotalMilliseconds,
                new KeyValuePair<string, object?>("andirit.repository", Descriptor.Id.Value));
            ApplyObservation(post, cycleGeneration);
            _coordinator.Emit(
                Descriptor.Id.Value,
                RefreshDiagnosticKind.VerificationCompleted,
                SnapshotState(),
                post.Status.ToString());

            if (post.Status == CodeFreshnessStatus.Fresh)
            {
                CompleteFresh(post, cycleGeneration);
                return CycleResult.Ok;
            }

            if (post.Status == CodeFreshnessStatus.SourceConflict)
            {
                return RecordFailure(
                    "post-refresh-source-conflict",
                    "verification",
                    "sources changed after publication",
                    retryable: true);
            }

            // DEF-H03-E: the sources match, but the provider reported that its own
            // analysis of them is incomplete. The graph must not be certified as
            // current; the incompleteness is reported explicitly rather than being
            // disguised as pending changes.
            if (post.Status == CodeFreshnessStatus.IncompleteAnalysis)
            {
                // The last usable graph is retained for availability, but the
                // snapshot reports a non-Current state with an explicit detail:
                // incomplete analysis must never be certified as current.
                lock (_gate)
                {
                    _knownFreshness = KnownFreshness.Stale;
                    _degraded = false;
                    _detail = "published analysis is incomplete; the graph must not be certified as current";
                }

                _coordinator.Emit(
                    Descriptor.Id.Value,
                    RefreshDiagnosticKind.StateChanged,
                    SnapshotState(),
                    "analysis-incomplete");

                // The cycle itself completed: the publication is retained and the
                // invariant held. Re-running the cycle on unchanged sources would
                // deterministically produce the same incomplete analysis, so the
                // outcome is terminal (no retry, no operational degradation).
                return new CycleResult(
                    true,
                    Retryable: false,
                    "post-refresh-analysis-incomplete");
            }

            lock (_gate)
            {
                _knownFreshness = KnownFreshness.Stale;
                _degraded = false;
                _detail = "changes arrived during publication; a follow-up cycle is required";
            }

            return new CycleResult(
                false,
                Retryable: true,
                "post-refresh-not-fresh");
        }

        private void CompleteFresh(CodeFreshnessResult observation, long cycleGeneration)
        {
            RepositoryRefreshState state;
            string detail;
            lock (_gate)
            {
                _publication = observation.Publication ?? _publication;
                _lastSuccessfulRefreshAtUtc = _coordinator._timeProvider.GetUtcNow();
                _knownFreshness = KnownFreshness.Current;
                _observedGeneration = cycleGeneration;
                // A fresh observation publishes nothing: the publication
                // generation stays at the last durably published generation.
                _degraded = false;
                _degradedDetail = null;
                _lastFailure = null;
                _detail = _invalidationGeneration == cycleGeneration
                    ? "authoritative observation matched live sources"
                    : "authoritative observation completed; a later invalidation remains pending";
                state = DeriveStateLocked();
                detail = _detail;
            }

            _coordinator.Emit(
                Descriptor.Id.Value,
                RefreshDiagnosticKind.StateChanged,
                state,
                detail);
        }

        private void ApplyObservation(CodeFreshnessResult observation, long cycleGeneration)
        {
            lock (_gate)
            {
                _observationCount++;
                if (observation.Publication is not null)
                    _publication = observation.Publication;
                _lastObservation = new RefreshObservation(
                    _coordinator._timeProvider.GetUtcNow(),
                    observation.Status,
                    observation.Publication,
                    observation.NewCount,
                    observation.ChangedCount,
                    observation.UnchangedCount,
                    observation.DeletedCount,
                    cycleGeneration,
                    observation.AnalysisComplete,
                    observation.AnalysisWarningCodes);
            }
        }

        private CycleResult RecordFailure(Exception exception, string phase)
        {
            var classification = Classify(exception);
            _coordinator._logger?.LogError(exception,
                "Refresh cycle failed for repository {RepositoryId} in phase {Phase} (kind: {Kind}, retryable: {Retryable})",
                Descriptor.Id.Value, phase, classification.Kind, classification.Retryable);
            return RecordFailure(
                classification.Kind,
                phase,
                Truncate(exception.Message, 500),
                classification.Retryable);
        }

        private CycleResult RecordFailure(
            string kind,
            string phase,
            string message,
            bool retryable)
        {
            RefreshDiagnostics.FailureCounter.Add(
                1,
                new KeyValuePair<string, object?>("andirit.repository", Descriptor.Id.Value),
                new KeyValuePair<string, object?>("andirit.failure", kind));
            lock (_gate)
            {
                _failedRefreshCount++;
                _lastFailure = new RefreshFailure(
                    _coordinator._timeProvider.GetUtcNow(),
                    kind,
                    phase,
                    message,
                    retryable,
                    _retryAttempt + 1);
                _degraded = true;
                _degradedDetail = $"{kind} ({phase})";
                _detail = $"refresh failed: {kind} ({phase})";
            }

            return new CycleResult(false, retryable, kind);
        }

        private void SetActivity(RefreshActivity activity)
        {
            lock (_gate)
            {
                _activity = activity;
                if (_operation is { } operation)
                    _operation = operation with { Phase = activity };
            }
        }

        private RepositoryRefreshState SnapshotState()
        {
            lock (_gate)
                return DeriveStateLocked();
        }

        private static (string Kind, bool Retryable) Classify(Exception exception) =>
            exception switch
            {
                CodeSourceChangedDuringIndexingException =>
                    ("source-changed", true),
                CodeRepositoryEnumerationLimitException =>
                    ("bounds-exceeded", false),
                CodeSourceSizeLimitException =>
                    ("bounds-exceeded", false),
                CodeRepositoryProviderNotFoundException =>
                    ("provider-missing", false),
                CodeRepositoryProviderSelectionException =>
                    ("provider-missing", false),
                DirectoryNotFoundException =>
                    ("root-unavailable", true),
                UnauthorizedAccessException =>
                    ("access-denied", false),
                IOException =>
                    ("io", true),
                ArgumentException =>
                    ("invalid-configuration", false),
                InvalidOperationException invalidOperation
                    when invalidOperation.Message.Contains(
                        "superseded publication",
                        StringComparison.OrdinalIgnoreCase) =>
                    ("publication-superseded", true),
                _ when exception.GetType().Name == "CodeGraphCommitOutcomeUnknownException" =>
                    // A commit may have happened. The only safe recovery is an
                    // authoritative reconciliation of persisted state.
                    ("commit-outcome-unknown", true),
                _ => ("refresh-error", true)
            };

        private static string Truncate(string value, int maximum) =>
            value.Length <= maximum ? value : value[..maximum];

        private static string MergeReason(string current, string next) =>
            current is "none" ? next : current.Contains(next, StringComparison.Ordinal)
                ? current
                : $"{current}|{next}";

        private void CompleteAllWaitersLocked()
        {
            var snapshot = SnapshotLocked();
            foreach (var waiter in _waiters)
                waiter.Completion.TrySetResult(snapshot);
            _waiters.Clear();
        }

        public async ValueTask<RepositoryFreshnessSnapshot> StopAsync(
            CancellationToken cancellationToken)
        {
            Task? task;
            Task? restart;
            Task? backoff;
            lock (_gate)
            {
                if (_lifecycle == RefreshLifecycle.Stopped)
                    return SnapshotLocked();
                _lifecycle = RefreshLifecycle.Stopped;
                _detail = "repository stopped";
                _watch?.Dispose();
                _watch = null;
                _watchHealth = WatchHealth.Disabled;
                CompleteAllWaitersLocked();
                task = _cycleTask;
                restart = _watchRestartTask;
                backoff = _backoffTask;
            }

            _lifetime.Cancel();
            var pending = new[] { task, restart, backoff }
                .Where(item => item is not null)
                .Cast<Task>()
                .ToArray();
            if (pending.Length > 0)
            {
                try
                {
                    await Task.WhenAll(pending).WaitAsync(
                        _coordinator._options.DisposeDrainTimeout,
                        cancellationToken).ConfigureAwait(false);
                }
                catch (TimeoutException)
                {
                    lock (_gate)
                        _disposeDrainTimedOut = true;
                    _coordinator.Emit(
                        Descriptor.Id.Value,
                        RefreshDiagnosticKind.DrainTimedOut,
                        RepositoryRefreshState.Stopped,
                        "disposal drain timeout");
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    lock (_gate)
                        _disposeDrainTimedOut = true;
                    throw;
                }
                catch (OperationCanceledException)
                {
                }
            }

            RepositoryFreshnessSnapshot snapshot;
            lock (_gate)
                snapshot = SnapshotLocked();

            _coordinator.Emit(
                Descriptor.Id.Value,
                RefreshDiagnosticKind.RepositoryStopped,
                snapshot.State,
                "repository stopped");
            return snapshot;
        }

        private sealed record Waiter(
            long RequiredCycle,
            TaskCompletionSource<RepositoryFreshnessSnapshot> Completion);
    }

    private sealed record CycleResult(
        bool Success,
        bool Retryable,
        string Detail)
    {
        public static CycleResult Ok { get; } = new(true, false, "current");
    }
}
