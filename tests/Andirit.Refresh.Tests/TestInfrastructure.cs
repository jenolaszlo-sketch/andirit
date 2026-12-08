using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using Andirit.CSharp;
using Andirit.LatticeDb;

namespace Andirit.Refresh.Tests;

internal static class TestPaths
{
    public static string WorkspaceRoot { get; } =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    public static string FixtureRoot(string name) =>
        Path.Combine(WorkspaceRoot, "fixtures", "refresh-tests", $"{name}-{Guid.NewGuid():N}");
}

internal sealed class TemporaryRepository : IDisposable
{
    public TemporaryRepository(string name)
    {
        Root = TestPaths.FixtureRoot(name);
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public string Write(string relativePath, string content)
    {
        var full = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
        return full;
    }

    public void Delete(string relativePath)
    {
        var full = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(full))
            File.Delete(full);
        else if (Directory.Exists(full))
            Directory.Delete(full, recursive: true);
    }

    public void Move(string fromRelative, string toRelative)
    {
        var from = Path.Combine(Root, fromRelative.Replace('/', Path.DirectorySeparatorChar));
        var to = Path.Combine(Root, toRelative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        File.Move(from, to, overwrite: true);
    }

    public void AtomicReplace(string relativePath, string content)
    {
        var full = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        var temporary = full + ".tmp-" + Guid.NewGuid().ToString("N");
        File.WriteAllText(temporary, content);
        File.Move(temporary, full, overwrite: true);
    }

    public string FullPath(string relativePath) =>
        Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));

    public void CreateSimpleProject(
        string projectName = "Fixture.App",
        string source = "Fixture.App",
        string className = "Service",
        string body = "public int Value() => 1;")
    {
        Write($"{projectName}/{projectName}.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <EnableDefaultCompileItems>true</EnableDefaultCompileItems>
              </PropertyGroup>
            </Project>
            """);
        Write($"{projectName}/{className}.cs", $$"""
            namespace {{source}};

            public sealed class {{className}}
            {
                {{body}}
            }
            """);
    }

    public void Dispose()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                if (Directory.Exists(Root))
                    Directory.Delete(Root, recursive: true);
                return;
            }
            catch (IOException)
            {
                Thread.Sleep(100);
            }
            catch (UnauthorizedAccessException)
            {
                Thread.Sleep(100);
            }
        }
    }
}

internal static class TestHosts
{
    public static AndiritHost InMemory(ICodeGraphStore? store = null) =>
        new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .UseStore(store ?? new InMemoryCodeGraphStore())
            .Build();

    public static AndiritHost Lattice(string databasePath) =>
        new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .UseLatticeStore(databasePath)
            .Build();

    public static CodeRepositoryDescriptor Descriptor(
        TemporaryRepository repository,
        string id = "repo:test") =>
        new(new CodeRepositoryId(id), repository.Root);
}

internal static class TestWaits
{
    public static async Task WaitUntilAsync(
        Func<bool> condition,
        TimeSpan? timeout = null,
        string? message = null)
    {
        var limit = timeout ?? TimeSpan.FromSeconds(20);
        var started = Stopwatch.StartNew();
        while (started.Elapsed < limit)
        {
            if (condition())
                return;
            await Task.Delay(10);
        }

        if (!condition())
            throw new TimeoutException(message ?? "Condition was not satisfied in time.");
    }

    public static async Task WaitUntilAsync(
        Func<Task<bool>> condition,
        TimeSpan? timeout = null,
        string? message = null)
    {
        var limit = timeout ?? TimeSpan.FromSeconds(20);
        var started = Stopwatch.StartNew();
        while (started.Elapsed < limit)
        {
            if (await condition())
                return;
            await Task.Delay(10);
        }

        throw new TimeoutException(message ?? "Condition was not satisfied in time.");
    }

    public static async Task PumpAsync(
        ManualTimeProvider clock,
        Func<bool> condition,
        int maxSteps = 500,
        string? message = null)
    {
        for (var step = 0; step < maxSteps && !condition(); step++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(50));
            await Task.Delay(2);
        }

        if (!condition())
            throw new TimeoutException(message ?? "Condition was not satisfied by clock advance.");
    }
}

internal static class TestOptions
{
    public static RefreshCoordinatorOptions Create(
        RefreshMode mode = RefreshMode.Hybrid,
        bool refreshOnRegistration = true,
        bool waitForRegistrationRefresh = true,
        int maxRetries = 3,
        int maxConsecutive = 4,
        IRefreshDiagnosticObserver? observer = null) =>
        new()
        {
            Mode = mode,
            RefreshOnRegistration = refreshOnRegistration,
            WaitForRegistrationRefresh = waitForRegistrationRefresh,
            DebounceInterval = TimeSpan.FromMilliseconds(10),
            MaxCoalescingInterval = TimeSpan.FromSeconds(1),
            ReconciliationInterval = TimeSpan.FromSeconds(1),
            NotificationSafetyNetInterval = TimeSpan.FromSeconds(1),
            MaxRetries = maxRetries,
            RetryBaseDelay = TimeSpan.FromMilliseconds(10),
            RetryMaxDelay = TimeSpan.FromMilliseconds(50),
            MaxConsecutiveAutomaticRefreshes = maxConsecutive,
            SustainedChangeBackoff = TimeSpan.FromMilliseconds(20),
            DisposeDrainTimeout = TimeSpan.FromSeconds(5),
            DiagnosticObserver = observer
        };
}

internal static class TestCoordinators
{
    public static RefreshCoordinator Create(
        AndiritHost host,
        RefreshCoordinatorOptions options,
        ManualTimeProvider clock,
        ManualReconciliationScheduler scheduler,
        ScriptedWatchSource watch) =>
        new(host, options, clock, watch, scheduler);
}

internal sealed class ScriptedWatchSource : IRepositoryWatchSource
{
    private readonly object _gate = new();
    private readonly List<ScriptedSubscription> _subscriptions = [];

    public string Name => "scripted";

    public CodeRepositoryDescriptor? LastDescriptor { get; private set; }

    public int ActiveSubscriptionCount
    {
        get { lock (_gate) return _subscriptions.Count; }
    }

    public IRepositoryWatchSubscription Watch(
        CodeRepositoryDescriptor descriptor,
        Action<RepositoryWatchSignal> onSignal)
    {
        lock (_gate)
        {
            LastDescriptor = descriptor;
            var subscription = new ScriptedSubscription(this, onSignal);
            _subscriptions.Add(subscription);
            return subscription;
        }
    }

    public void Emit(RepositoryWatchSignal signal)
    {
        ScriptedSubscription[] subscriptions;
        lock (_gate)
            subscriptions = _subscriptions.ToArray();
        foreach (var subscription in subscriptions)
            subscription.Emit(signal);
    }

    public void EmitChanged(string path) =>
        Emit(new RepositoryWatchSignal(RefreshHintKind.Changed, path, null));

    public void EmitCreated(string path) =>
        Emit(new RepositoryWatchSignal(RefreshHintKind.Created, path, null));

    public void EmitDeleted(string path) =>
        Emit(new RepositoryWatchSignal(RefreshHintKind.Deleted, path, null));

    public void EmitOverflow(string detail = "simulated overflow") =>
        Emit(new RepositoryWatchSignal(RefreshHintKind.Overflow, null, detail));

    public void EmitFailure(string detail = "simulated watcher failure") =>
        Emit(new RepositoryWatchSignal(RefreshHintKind.Failed, null, detail));

    private void Remove(ScriptedSubscription subscription)
    {
        lock (_gate)
            _subscriptions.Remove(subscription);
    }

    private sealed class ScriptedSubscription(
        ScriptedWatchSource owner,
        Action<RepositoryWatchSignal> onSignal) : IRepositoryWatchSubscription
    {
        private bool _disposed;

        public bool IsHealthy => !_disposed;

        public string? FailureDetail { get; private set; }

        public void Emit(RepositoryWatchSignal signal)
        {
            if (_disposed)
                return;
            if (signal.Kind == RefreshHintKind.Failed)
                FailureDetail = signal.Detail;
            onSignal(signal);
        }

        public void Dispose()
        {
            _disposed = true;
            owner.Remove(this);
        }
    }
}

/// <summary>A fully deterministic TimeProvider used for debounce, retry and backoff.</summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    private readonly object _gate = new();
    private DateTimeOffset _now = DateTimeOffset.UnixEpoch;
    private readonly List<TimerEntry> _timers = [];

    public override DateTimeOffset GetUtcNow()
    {
        lock (_gate)
            return _now;
    }

    public override long GetTimestamp()
    {
        lock (_gate)
            return (_now - DateTimeOffset.UnixEpoch).Ticks * Stopwatch.Frequency / TimeSpan.TicksPerSecond;
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var entry = new TimerEntry(this, callback, state, dueTime, period);
        lock (_gate)
            _timers.Add(entry);
        return entry;
    }

    public void Advance(TimeSpan delta)
    {
        List<TimerEntry> fired;
        lock (_gate)
        {
            _now += delta;
            fired = _timers.Where(t => t.IsDue(_now)).ToList();
            foreach (var t in fired)
                t.OnFiredLocked(_now);
        }

        foreach (var t in fired)
            t.Invoke();
    }

    private void Remove(TimerEntry entry)
    {
        lock (_gate)
            _timers.Remove(entry);
    }

    private sealed class TimerEntry : ITimer
    {
        private readonly ManualTimeProvider _provider;
        private readonly TimerCallback _callback;
        private readonly object? _state;
        private readonly object _gate = new();
        private DateTimeOffset _dueAt;
        private TimeSpan _period;
        private bool _disposed;
        private bool _due;

        public TimerEntry(
            ManualTimeProvider provider,
            TimerCallback callback,
            object? state,
            TimeSpan dueTime,
            TimeSpan period)
        {
            _provider = provider;
            _callback = callback;
            _state = state;
            _dueAt = provider.GetUtcNow() + dueTime;
            _period = period;
        }

        internal bool IsDue(DateTimeOffset now)
        {
            lock (_gate)
                return !_disposed && !_due && now >= _dueAt;
        }

        internal void OnFiredLocked(DateTimeOffset now)
        {
            lock (_gate)
            {
                if (_disposed || _due)
                    return;
                _due = true;
                if (_period != Timeout.InfiniteTimeSpan)
                    _dueAt = now + _period;
            }
        }

        internal void Invoke()
        {
            var oneShot = false;
            lock (_gate)
            {
                if (_disposed)
                    return;
                oneShot = _period == Timeout.InfiniteTimeSpan;
                if (oneShot)
                    _disposed = true;
            }

            _callback(_state);

            if (oneShot)
            {
                _provider.Remove(this);
                return;
            }

            lock (_gate)
            {
                if (!_disposed)
                    _due = false;
            }
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (_gate)
            {
                if (_disposed)
                    return false;
                _dueAt = _provider.GetUtcNow() + dueTime;
                _period = period;
                _due = false;
                return true;
            }
        }

        public void Dispose()
        {
            lock (_gate)
                _disposed = true;
            _provider.Remove(this);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

internal sealed class ManualReconciliationScheduler : IRefreshScheduler
{
    private readonly TaskCompletionSource _started =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Func<CancellationToken, ValueTask>? _tick;
    private CancellationToken _cancellationToken;

    public Task Started => _started.Task;

    public async Task RunAsync(
        Func<CancellationToken, ValueTask> tick,
        TimeSpan interval,
        CancellationToken cancellationToken)
    {
        _tick = tick;
        _cancellationToken = cancellationToken;
        _started.TrySetResult();
        await Task.Delay(Timeout.Infinite, cancellationToken);
    }

    public async ValueTask FireAsync()
    {
        await Started;
        var tick = _tick ?? throw new InvalidOperationException("Scheduler has not started.");
        await tick(_cancellationToken);
    }
}

/// <summary>
/// Canonical, run-independent projection of a published graph. Index run
/// identities and unit provenance run identities are deliberately omitted;
/// source hashes, facts, declarations, edges and the published source identity
/// are compared exactly.
/// </summary>
internal sealed class GraphCanonical
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    public required string IndexIdentity { get; init; }
    public required IReadOnlyList<string> Units { get; init; }
    public required IReadOnlyList<string> Sources { get; init; }

    public static async Task<GraphCanonical> CaptureAsync(
        AndiritHost host,
        CodeRepositoryId repositoryId)
    {
        var state = host.Reader is ICodeGraphIndexStore indexStore
            ? await indexStore.GetLatestIndexStateAsync(repositoryId)
            : null;
        var units = await host.Reader.GetPublishedUnitsAsync(repositoryId);
        var unitLines = new List<string>();
        foreach (var unit in units
                     .OrderBy(item => item.Origin.PluginId.Value, StringComparer.Ordinal)
                     .ThenBy(item => item.Origin.IndexUnitId.Value, StringComparer.Ordinal))
        {
            unitLines.Add($"UNIT|{unit.Origin.PluginId.Value}|{unit.Origin.PluginVersion}|" +
                          $"{unit.Origin.IndexUnitId.Value}|{unit.Origin.SourcePath}|{unit.Origin.SourceHash}");
            foreach (var node in unit.Nodes.OrderBy(node => node.Id.Value, StringComparer.Ordinal))
            {
                unitLines.Add($"NODE|{node.Id.Value}|{node.Kind.Value}|{node.Name}|" +
                              $"{node.QualifiedName}|{node.SymbolId?.Value}|{Serialize(node.Properties)}");
            }

            foreach (var declaration in unit.Declarations
                         .OrderBy(item => item.Id.Value, StringComparer.Ordinal))
            {
                unitLines.Add($"DECL|{declaration.Id.Value}|{declaration.SymbolId.Value}|" +
                              $"{declaration.SymbolNodeId.Value}|{declaration.Location.Path}|" +
                              $"{declaration.Location.StartLine}|{declaration.Location.StartColumn}|" +
                              $"{declaration.Location.EndLine}|{declaration.Location.EndColumn}|" +
                              $"{Serialize(declaration.Properties)}");
            }

            foreach (var edge in unit.Edges.OrderBy(edge => edge.Id.Value, StringComparer.Ordinal))
            {
                unitLines.Add($"EDGE|{edge.Id.Value}|{edge.SourceId.Value}|{edge.TargetId.Value}|" +
                              $"{edge.Kind.Value}|{JsonSerializer.Serialize(edge.Evidence, JsonOptions)}|" +
                              $"{Serialize(edge.Properties)}");
            }

            foreach (var occurrence in unit.Occurrences
                         .OrderBy(item => item.Id.Value, StringComparer.Ordinal))
            {
                unitLines.Add($"OCC|{JsonSerializer.Serialize(occurrence, JsonOptions)}");
            }
        }

        return new GraphCanonical
        {
            IndexIdentity = state?.IndexIdentity.Value ?? "none",
            Units = unitLines,
            Sources = state?.Sources
                .OrderBy(source => source.PluginId.Value, StringComparer.Ordinal)
                .ThenBy(source => source.SourcePath, StringComparer.Ordinal)
                .Select(source =>
                    $"{source.PluginId.Value}|{source.PluginVersion}|{source.SourcePath}|{source.SourceHash}")
                .ToArray() ?? []
        };
    }

    private static string Serialize(IReadOnlyDictionary<string, CodePropertyValue> properties) =>
        string.Join(
            ";",
            properties
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => $"{pair.Key}={JsonSerializer.Serialize(pair.Value, JsonOptions)}"));
}

internal sealed class HookedRepositoryProvider(
    ICodeRepositoryProvider inner,
    Action? beforeEnumerate = null,
    Action<string>? beforeOpenRead = null) : ICodeRepositoryProvider
{
    public string Name => inner.Name;

    public bool CanOpen(CodeRepositoryDescriptor repository) => inner.CanOpen(repository);

    public async ValueTask<ICodeRepositorySource> OpenAsync(
        CodeRepositoryDescriptor repository,
        CancellationToken cancellationToken = default) =>
        new HookedSource(
            await inner.OpenAsync(repository, cancellationToken),
            beforeEnumerate,
            beforeOpenRead);

    private sealed class HookedSource(
        ICodeRepositorySource inner,
        Action? beforeEnumerate,
        Action<string>? beforeOpenRead) : ICodeRepositorySource
    {
        private int _enumerated;

        public CodeRepositoryId RepositoryId => inner.RepositoryId;
        public string ProviderName => inner.ProviderName;
        public string? SnapshotIdentity => inner.SnapshotIdentity;
        public bool IsConsistentSnapshot => inner.IsConsistentSnapshot;

        public async IAsyncEnumerable<CodeRepositoryEntry> EnumerateAsync(
            CodeRepositoryEnumerationOptions options,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (Interlocked.Exchange(ref _enumerated, 1) == 0)
                beforeEnumerate?.Invoke();
            await foreach (var entry in inner.EnumerateAsync(options, cancellationToken))
                yield return entry;
        }

        public ValueTask<Stream> OpenReadAsync(
            CodeRepositoryEntry entry,
            CancellationToken cancellationToken = default)
        {
            beforeOpenRead?.Invoke(entry.Path);
            return inner.OpenReadAsync(entry, cancellationToken);
        }

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}

internal sealed class HookedPlugin(ICodeGraphPlugin inner) : ICodeGraphPlugin
{
    public Func<CodeGraphPluginContext, CancellationToken, ValueTask>? BeforeCreateSession { get; set; }

    public Func<CancellationToken, ValueTask>? BeforeExtract { get; set; }

    public CodePluginId Id => inner.Id;
    public string Version => inner.Version;
    public string Language => inner.Language;
    public IReadOnlyCollection<string> FileExtensions => inner.FileExtensions;
    public CodeGraphCapabilities Capabilities => inner.Capabilities;
    public bool CanHandle(string path) => inner.CanHandle(path);

    public async ValueTask<ICodeGraphExtractionSession> CreateSessionAsync(
        CodeGraphPluginContext context,
        CancellationToken cancellationToken = default)
    {
        if (BeforeCreateSession is not null)
            await BeforeCreateSession(context, cancellationToken);
        return new HookedSession(await inner.CreateSessionAsync(context, cancellationToken), this);
    }

    private sealed class HookedSession(ICodeGraphExtractionSession inner, HookedPlugin owner)
        : ICodeGraphExtractionSession
    {
        public async ValueTask<CodeGraphExtractionResult> ExtractAsync(
            ICodeGraphSink sink,
            CancellationToken cancellationToken = default)
        {
            if (owner.BeforeExtract is not null)
                await owner.BeforeExtract(cancellationToken);
            return await inner.ExtractAsync(sink, cancellationToken);
        }

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}

internal sealed class FailingRepositoryProvider(string name = "failing") : ICodeRepositoryProvider
{
    public string Name => name;

    public bool CanOpen(CodeRepositoryDescriptor repository) => true;

    public ValueTask<ICodeRepositorySource> OpenAsync(
        CodeRepositoryDescriptor repository,
        CancellationToken cancellationToken = default) =>
        throw new IOException("simulated persistent repository failure");
}

internal sealed class ControllableRepositoryProvider(ICodeRepositoryProvider inner)
    : ICodeRepositoryProvider
{
    public Func<bool> FailOpen { get; set; } = () => false;

    public int OpenCount;

    public string Name => inner.Name;

    public bool CanOpen(CodeRepositoryDescriptor repository) => inner.CanOpen(repository);

    public ValueTask<ICodeRepositorySource> OpenAsync(
        CodeRepositoryDescriptor repository,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref OpenCount);
        if (FailOpen())
            throw new IOException("simulated transient repository failure");
        return inner.OpenAsync(repository, cancellationToken);
    }
}

/// <summary>Store decorator used for fault injection and commit-outcome experiments.</summary>
internal sealed class InterceptingStore(ICodeGraphStore inner) : ICodeGraphStore
{
    public Func<CodeIndexRunManifest, CodeRepositoryIndexState, ValueTask>? BeforeComplete { get; set; }

    public Action<CodeIndexRunManifest, CodeRepositoryIndexState>? AfterComplete { get; set; }

    /// <summary>When set, the returned exception is thrown after the inner commit completed.</summary>
    public Func<CodeIndexRunManifest, Exception?>? AfterCommitException { get; set; }

    public int CompleteCount;

    public ValueTask UpsertRepositoryAsync(CodeRepositoryManifest repository, CancellationToken cancellationToken = default) =>
        inner.UpsertRepositoryAsync(repository, cancellationToken);

    public ValueTask<CodeRepositoryManifest?> GetRepositoryAsync(CodeRepositoryId repositoryId, CancellationToken cancellationToken = default) =>
        inner.GetRepositoryAsync(repositoryId, cancellationToken);

    public ValueTask StoreIndexRunAsync(CodeIndexRunManifest run, CancellationToken cancellationToken = default) =>
        inner.StoreIndexRunAsync(run, cancellationToken);

    public ValueTask<CodeIndexRunManifest?> GetIndexRunAsync(CodeRepositoryId repositoryId, CodeIndexRunId runId, CancellationToken cancellationToken = default) =>
        inner.GetIndexRunAsync(repositoryId, runId, cancellationToken);

    public async ValueTask CompleteIndexRunAsync(
        CodeIndexRunManifest completedRun,
        CodeRepositoryIndexState state,
        CancellationToken cancellationToken = default)
    {
        if (BeforeComplete is not null)
            await BeforeComplete(completedRun, state);
        await inner.CompleteIndexRunAsync(completedRun, state, cancellationToken);
        Interlocked.Increment(ref CompleteCount);
        AfterComplete?.Invoke(completedRun, state);
        var injected = AfterCommitException?.Invoke(completedRun);
        if (injected is not null)
            throw injected;
    }

    public ValueTask<CodeRepositoryIndexState?> GetLatestIndexStateAsync(CodeRepositoryId repositoryId, CancellationToken cancellationToken = default) =>
        inner.GetLatestIndexStateAsync(repositoryId, cancellationToken);

    public ValueTask StageIndexUnitAsync(CodeIndexUnitReplacement replacement, CancellationToken cancellationToken = default) =>
        inner.StageIndexUnitAsync(replacement, cancellationToken);

    public ValueTask StageIndexUnitDeletionAsync(
        CodeRepositoryId repositoryId,
        CodeIndexRunId indexRunId,
        CodePluginId pluginId,
        CodeIndexUnitId indexUnitId,
        CancellationToken cancellationToken = default) =>
        inner.StageIndexUnitDeletionAsync(repositoryId, indexRunId, pluginId, indexUnitId, cancellationToken);

    public ValueTask<CodeGraphPublication?> GetLatestPublicationAsync(CodeRepositoryId repositoryId, CancellationToken cancellationToken = default) =>
        inner.GetLatestPublicationAsync(repositoryId, cancellationToken);

    public ValueTask<IReadOnlyList<CodeIndexUnitReplacement>> GetPublishedUnitsAsync(CodeRepositoryId repositoryId, CancellationToken cancellationToken = default) =>
        inner.GetPublishedUnitsAsync(repositoryId, cancellationToken);

    public ValueTask<CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphNode>>?> FindNodesByQualifiedNameWithProvenanceAsync(
        CodeRepositoryId repositoryId,
        string qualifiedName,
        CancellationToken cancellationToken = default) =>
        inner.FindNodesByQualifiedNameWithProvenanceAsync(repositoryId, qualifiedName, cancellationToken);

    public ValueTask<CodeGraphQueryEnvelope<CodeGraphTraversalResult>?> TraverseWithProvenanceAsync(
        CodeRepositoryId repositoryId,
        CodeGraphTraversalQuery query,
        CancellationToken cancellationToken = default) =>
        inner.TraverseWithProvenanceAsync(repositoryId, query, cancellationToken);

    public ValueTask<CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphDeclaration>>?> GetDeclarationsWithProvenanceAsync(
        CodeRepositoryId repositoryId,
        CodeSymbolId symbolId,
        CancellationToken cancellationToken = default) =>
        inner.GetDeclarationsWithProvenanceAsync(repositoryId, symbolId, cancellationToken);

    public ValueTask<CodeGraphNode?> GetNodeAsync(CodeRepositoryId repositoryId, CodeNodeId nodeId, CancellationToken cancellationToken = default) =>
        inner.GetNodeAsync(repositoryId, nodeId, cancellationToken);

    public ValueTask<CodeGraphNode?> FindSymbolAsync(CodeRepositoryId repositoryId, CodeSymbolId symbolId, CancellationToken cancellationToken = default) =>
        inner.FindSymbolAsync(repositoryId, symbolId, cancellationToken);

    public ValueTask<IReadOnlyList<CodeGraphNode>> FindNodesByQualifiedNameAsync(
        CodeRepositoryId repositoryId,
        string qualifiedName,
        CancellationToken cancellationToken = default) =>
        inner.FindNodesByQualifiedNameAsync(repositoryId, qualifiedName, cancellationToken);

    public ValueTask<CodeNamePatternResult> FindNodesByNamePatternAsync(
        CodeRepositoryId repositoryId,
        string pattern,
        int maxResults = CodeNamePatternResult.DefaultMaxResults,
        CancellationToken cancellationToken = default) =>
        inner.FindNodesByNamePatternAsync(repositoryId, pattern, maxResults, cancellationToken);

    public ValueTask<IReadOnlyList<CodeGraphDeclaration>> GetDeclarationsAsync(
        CodeRepositoryId repositoryId,
        CodeSymbolId symbolId,
        CancellationToken cancellationToken = default) =>
        inner.GetDeclarationsAsync(repositoryId, symbolId, cancellationToken);

    public ValueTask<CodeGraphTraversalResult> TraverseAsync(
        CodeRepositoryId repositoryId,
        CodeGraphTraversalQuery query,
        CancellationToken cancellationToken = default) =>
        inner.TraverseAsync(repositoryId, query, cancellationToken);
}

internal sealed class RecordingObserver : IRefreshDiagnosticObserver
{
    public ConcurrentQueue<RefreshDiagnosticEvent> Events { get; } = new();

    public bool Throw { get; set; }

    public void OnEvent(RefreshDiagnosticEvent value)
    {
        Events.Enqueue(value);
        if (Throw)
            throw new InvalidOperationException("observer failure");
    }
}
