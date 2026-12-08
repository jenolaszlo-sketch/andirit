namespace Andirit.Refresh;

/// <summary>
/// Native filesystem notification source. Notifications are treated only as
/// invalidation hints. Excluded directory segments are filtered, paths outside
/// the repository are dropped, and every failure is reported to the coordinator.
/// </summary>
public sealed class FileSystemWatchSource : IRepositoryWatchSource
{
    private static readonly string[] DefaultExclusions =
        [".git", "bin", "obj", "node_modules", "dist", "packages", "vendor"];

    private readonly HashSet<string> _exclusions;
    private readonly int _internalBufferSize;

    public FileSystemWatchSource(
        IReadOnlyCollection<string>? excludedDirectoryNames = null,
        int internalBufferSize = 64 * 1024)
    {
        if (internalBufferSize < 4096)
            throw new ArgumentOutOfRangeException(nameof(internalBufferSize));
        _exclusions = (excludedDirectoryNames ?? DefaultExclusions)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        _internalBufferSize = internalBufferSize;
    }

    public string Name => "filesystem";

    public IRepositoryWatchSubscription Watch(
        CodeRepositoryDescriptor descriptor,
        Action<RepositoryWatchSignal> onSignal)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(onSignal);
        if (!TryResolveRoot(descriptor.Location, out var root))
            return new FailedSubscription("watch-root", "The repository location is not a local absolute path or file URI.");
        if (!Directory.Exists(root))
            return new FailedSubscription("watch-root", $"Repository directory '{root}' does not exist.");

        try
        {
            var watcher = new FileSystemWatcher(root)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName |
                               NotifyFilters.DirectoryName |
                               NotifyFilters.LastWrite |
                               NotifyFilters.Size,
                InternalBufferSize = _internalBufferSize
            };
            var subscription = new Subscription(watcher, root, _exclusions, onSignal);
            watcher.EnableRaisingEvents = true;
            return subscription;
        }
        catch (Exception exception) when (
            exception is ArgumentException
                or IOException
                or NotSupportedException
                or UnauthorizedAccessException)
        {
            return new FailedSubscription(
                "watch-create",
                $"{exception.GetType().Name}: {exception.Message}");
        }
    }

    private static bool TryResolveRoot(string location, out string root)
    {
        root = string.Empty;
        if (Uri.TryCreate(location, UriKind.Absolute, out var uri) && uri.IsFile)
        {
            root = Path.GetFullPath(uri.LocalPath);
            return true;
        }

        if (!Path.IsPathRooted(location))
            return false;
        root = Path.GetFullPath(location);
        return true;
    }

    internal static bool IsExcluded(string relativePath, HashSet<string> exclusions)
    {
        var segments = relativePath.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);
        return segments.Any(exclusions.Contains);
    }

    private sealed class Subscription : IRepositoryWatchSubscription
    {
        private readonly FileSystemWatcher _watcher;
        private readonly string _root;
        private readonly HashSet<string> _exclusions;
        private readonly Action<RepositoryWatchSignal> _onSignal;
        private readonly object _gate = new();
        private bool _disposed;
        private bool _healthy = true;
        private string? _failureDetail;
        private long _overflowCount;

        public Subscription(
            FileSystemWatcher watcher,
            string root,
            HashSet<string> exclusions,
            Action<RepositoryWatchSignal> onSignal)
        {
            _watcher = watcher;
            _root = Path.TrimEndingDirectorySeparator(root);
            _exclusions = exclusions;
            _onSignal = onSignal;
            _watcher.Changed += OnChanged;
            _watcher.Created += OnCreated;
            _watcher.Deleted += OnDeleted;
            _watcher.Renamed += OnRenamed;
            _watcher.Error += OnError;
        }

        public bool IsHealthy
        {
            get { lock (_gate) return _healthy; }
        }

        public string? FailureDetail
        {
            get { lock (_gate) return _failureDetail; }
        }

        private void OnChanged(object sender, FileSystemEventArgs e) =>
            Emit(RefreshHintKind.Changed, e.FullPath, null);

        private void OnCreated(object sender, FileSystemEventArgs e) =>
            Emit(RefreshHintKind.Created, e.FullPath, null);

        private void OnDeleted(object sender, FileSystemEventArgs e) =>
            Emit(RefreshHintKind.Deleted, e.FullPath, null);

        private void OnRenamed(object sender, RenamedEventArgs e) =>
            Emit(RefreshHintKind.Renamed, e.FullPath, Normalize(e.OldFullPath));

        private void OnError(object sender, ErrorEventArgs e)
        {
            RefreshHintKind kind;
            string detail;
            lock (_gate)
            {
                if (_disposed)
                    return;
                if (e.GetException() is InternalBufferOverflowException overflow)
                {
                    _overflowCount++;
                    detail = $"watcher overflow #{_overflowCount}: hints may have been lost";
                    _healthy = false;
                    _failureDetail = detail;
                    kind = RefreshHintKind.Overflow;
                }
                else
                {
                    _healthy = false;
                    detail = $"watcher error: {e.GetException().GetType().Name}";
                    _failureDetail = detail;
                    kind = RefreshHintKind.Failed;
                }
            }

            _onSignal(new RepositoryWatchSignal(kind, null, detail));
        }

        private void Emit(RefreshHintKind kind, string fullPath, string? detail)
        {
            var relative = Normalize(fullPath);
            if (relative is null)
                return;
            if (IsExcluded(relative, _exclusions))
                return;
            lock (_gate)
            {
                if (_disposed)
                    return;
            }

            try
            {
                _onSignal(new RepositoryWatchSignal(kind, relative, detail));
            }
            catch
            {
                // A hint consumer must not break native notification delivery.
            }
        }

        private string? Normalize(string fullPath)
        {
            try
            {
                var relative = Path.GetRelativePath(_root, Path.GetFullPath(fullPath))
                    .Replace('\\', '/');
                return relative == "." ||
                       relative == ".." ||
                       relative.StartsWith("../", StringComparison.Ordinal)
                    ? null
                    : relative;
            }
            catch (Exception exception) when (
                exception is ArgumentException
                    or NotSupportedException
                    or PathTooLongException)
            {
                return null;
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed)
                    return;
                _disposed = true;
                _watcher.EnableRaisingEvents = false;
                _watcher.Changed -= OnChanged;
                _watcher.Created -= OnCreated;
                _watcher.Deleted -= OnDeleted;
                _watcher.Renamed -= OnRenamed;
                _watcher.Error -= OnError;
                _watcher.Dispose();
            }
        }
    }

    private sealed class FailedSubscription(string kind, string detail)
        : IRepositoryWatchSubscription
    {
        public bool IsHealthy => false;
        public string? FailureDetail { get; } = $"{kind}: {detail}";
        public void Dispose() { }
    }
}
