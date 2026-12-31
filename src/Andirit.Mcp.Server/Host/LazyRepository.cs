namespace Andirit.Mcp.Server.Host;

using Andirit;
using Andirit.CSharp;
using Andirit.LatticeDb;
using Andirit.Mcp.Server.Configuration;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Andirit.TreeSitter;
using Andirit.Verse;
#if ANDIRIT_GREMLIN
using Andirit.Gremlin.InMemory;
#endif
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;

/// <summary>
/// Lazy-initialized per-repository Andirit host, store, and services.
/// Database and host are created on first operation, not at registration.
/// </summary>
internal sealed class LazyRepository : IAsyncDisposable
{
    private readonly string _repositoryId;
    private readonly RepositoryRegistration _registration;
    private readonly StorageOptions _storageOptions;
    private readonly RefreshCoordinatorOptions _refreshOptions;
    private readonly IndexingOptions _indexingOptions;
    private readonly ILogger _logger;
    private readonly ActivitySource _activitySource;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private AndiritHost? _host;
    private ICodeGraphStore? _store;
    private RefreshCoordinator? _refreshCoordinator;
    private SemanticService? _semanticService;
    private bool _initialized;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="LazyRepository"/> class.
    /// </summary>
    public LazyRepository(
        string repositoryId,
        RepositoryRegistration registration,
        StorageOptions storageOptions,
        RefreshCoordinatorOptions refreshOptions,
        IndexingOptions indexingOptions,
        ILogger logger,
        ActivitySource activitySource)
    {
        _repositoryId = repositoryId ?? throw new ArgumentNullException(nameof(repositoryId));
        _registration = registration ?? throw new ArgumentNullException(nameof(registration));
        _storageOptions = storageOptions ?? throw new ArgumentNullException(nameof(storageOptions));
        _refreshOptions = refreshOptions ?? throw new ArgumentNullException(nameof(refreshOptions));
        _indexingOptions = indexingOptions ?? throw new ArgumentNullException(nameof(indexingOptions));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _activitySource = activitySource ?? throw new ArgumentNullException(nameof(activitySource));
    }

    /// <summary>
    /// Gets the semantic service for this repository, initializing if necessary.
    /// </summary>
    public async ValueTask<SemanticService> GetSemanticServiceAsync(CancellationToken cancellationToken)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(LazyRepository), $"Repository '{_repositoryId}' has been disposed.");

        if (!_initialized)
            await InitializeAsync(cancellationToken).ConfigureAwait(false);

        return _semanticService!;
    }

    /// <summary>
    /// Gets the Andirit host for this repository, initializing if necessary.
    /// </summary>
    public async ValueTask<AndiritHost> GetHostAsync(CancellationToken cancellationToken)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(LazyRepository), $"Repository '{_repositoryId}' has been disposed.");

        if (!_initialized)
            await InitializeAsync(cancellationToken).ConfigureAwait(false);

        return _host!;
    }

    /// <summary>
    /// Gets the refresh coordinator for this repository, initializing if necessary.
    /// </summary>
    public async ValueTask<RefreshCoordinator> GetRefreshCoordinatorAsync(CancellationToken cancellationToken)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(LazyRepository), $"Repository '{_repositoryId}' has been disposed.");

        if (!_initialized)
            await InitializeAsync(cancellationToken).ConfigureAwait(false);

        return _refreshCoordinator!;
    }

    /// <summary>
    /// Checks if this repository has been initialized.
    /// </summary>
    public bool IsInitialized => _initialized;

    /// <summary>
    /// Gets the repository identifier.
    /// </summary>
    public string RepositoryId => _repositoryId;

    /// <summary>
    /// Gets the repository registration.
    /// </summary>
    public RepositoryRegistration Registration => _registration;

    private async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await _initLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_initialized || _disposed)
                return;

            using var activity = _activitySource.StartActivity("repository.initialize", ActivityKind.Internal);
            activity?.SetTag("repository.id", _repositoryId);

            _logger.LogInformation("Initializing repository: {RepositoryId}", _repositoryId);

            var backend = GraphStoreBackendConfiguration.Validate(_storageOptions, [_registration]);
            if (string.Equals(backend, GraphStoreBackends.GremlinInMemory, StringComparison.Ordinal))
            {
#if ANDIRIT_GREMLIN
                // One provider/adapter instance per repository scope, reused by
                // every request through this LazyRepository. Disposed with the host.
                _logger.LogInformation(
                    "Repository {RepositoryId} uses the volatile GremlinSharp InMemory reference store " +
                    "(Storage.Backend=GremlinInMemory): process-local graph, discarded on disposal.",
                    _repositoryId);
                _store = new GremlinInMemoryGraphStore();
#else
                throw new InvalidOperationException(
                    "McpServer:Storage:Backend=GremlinInMemory is not available in this build.");
#endif
            }
            else
            {
                // 1. Determine database path. Precedence: explicit per-repository
                // DatabasePath, then Storage:DatabaseRoot in persistent mode. In
                // in-memory mode the store is process-local: a per-process
                // temporary path keeps the mode truthful (graphs do not persist
                // across restarts) and removes the machine-specific default.
                // An explicit DatabasePath or DatabaseRoot always wins and is
                // honored regardless of mode.
                string dbPath;
                var processLocalStore = false;
                if (!string.IsNullOrWhiteSpace(_registration.DatabasePath))
                {
                    dbPath = _registration.DatabasePath!;
                }
                else if (!string.IsNullOrWhiteSpace(_storageOptions.DatabaseRoot))
                {
                    var sanitizedId = SanitizePathComponent(_repositoryId);
                    dbPath = Path.Combine(_storageOptions.DatabaseRoot!, sanitizedId, "graph.ltdb");
                }
                else if (_storageOptions.Mode == StorageMode.Persistent)
                {
                    throw new InvalidOperationException(
                        $"A database path is required for repository '{_repositoryId}': set " +
                        $"McpServer:Storage:DatabaseRoot (persistent mode) or " +
                        $"McpServer:Repositories[{_repositoryId}]:DatabasePath.");
                }
                else
                {
                    // InMemory without an explicit path: process-local store.
                    processLocalStore = true;
                    var sanitizedId = SanitizePathComponent(_repositoryId);
                    dbPath = Path.Combine(
                        Path.GetTempPath(), "andirit-inmemory", Environment.ProcessId.ToString(), sanitizedId, "graph.ltdb");
                }

                // Ensure directory exists
                var dbDirectory = Path.GetDirectoryName(dbPath);
                if (!string.IsNullOrEmpty(dbDirectory))
                {
                    Directory.CreateDirectory(dbDirectory);
                }

                // 2. Open/create LatticeDB store
                var latticeOptions = _storageOptions.LatticeOptions ?? new LatticeDbStoreOptions();
                if (processLocalStore)
                {
                    _logger.LogInformation(
                        "Repository {RepositoryId} uses a process-local graph store (Storage.Mode=InMemory): {DatabasePath}",
                        _repositoryId, dbPath);
                }
                else
                {
                    _logger.LogDebug("Opening LatticeDB store at: {DatabasePath}", dbPath);
                }

                _store = await LatticeCodeGraphStore.OpenAsync(dbPath, latticeOptions, cancellationToken).ConfigureAwait(false);
            }

            // 3. Build AndiritHost with this store
            var nuGetResolver = CreateNuGetResolver(_indexingOptions.NuGet);
            _host = new AndiritHostBuilder()
                .AddPlugin(new CSharpCodeGraphPlugin(nuGetResolver))
                .AddPlugin(new TreeSitterTypeScriptPlugin())
                .AddPlugin(new TreeSitterJavaScriptPlugin())
                .AddPlugin(new TreeSitterElixirPlugin())
                .AddVerse()
                .UseStore(_store)
                .Build();

            // 4. Create RefreshCoordinator scoped to this host/store
            _refreshCoordinator = new RefreshCoordinator(
                _host,
                _refreshOptions,
                TimeProvider.System,
                logger: _logger);

            // 5. Create SemanticService
            _semanticService = new SemanticService(
                _host,
                _refreshCoordinator,
                _logger,
                _activitySource);

            // 6. Register repository with the refresh coordinator (triggers initial refresh if configured)
            var descriptor = new CodeRepositoryDescriptor(
                new CodeRepositoryId(_repositoryId),
                NormalizeLocation(_registration.GetEffectiveLocation() ?? string.Empty),
                _registration.Settings);

            await _refreshCoordinator.RegisterRepositoryAsync(descriptor, cancellationToken).ConfigureAwait(false);

            _initialized = true;

            _logger.LogInformation("Repository initialized: {RepositoryId}", _repositoryId);
            activity?.SetTag("status", "initialized");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to initialize repository: {RepositoryId}", _repositoryId);
            // Release partially constructed resources without disposing the
            // initialization lock: a failed initialization must leave the
            // repository retryable by a later call. Disposing the lock here
            // poisoned every subsequent call with ObjectDisposedException on
            // the semaphore and hid the original failure behind a misleading
            // "Cannot access a disposed object" error.
            await CleanupResourcesAsync().ConfigureAwait(false);
            throw;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private static string NormalizeLocation(string location)
    {
        if (string.IsNullOrWhiteSpace(location))
            return string.Empty;
        if (location.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            return new Uri(location).LocalPath;
        }
        return Path.GetFullPath(location);
    }

    private static string SanitizePathComponent(string component)
    {
        if (string.IsNullOrWhiteSpace(component))
            return "unknown";

        var invalidChars = Path.GetInvalidFileNameChars();
        var result = new char[component.Length];
        int length = 0;

        foreach (var c in component)
        {
            if (length >= 100)
                break;

            if (Array.IndexOf(invalidChars, c) >= 0 || c == Path.DirectorySeparatorChar || c == Path.AltDirectorySeparatorChar)
            {
                result[length++] = '-';
            }
            else
            {
                result[length++] = c;
            }
        }

        var sanitized = new string(result, 0, length).Trim('-', '.', ' ');
        return string.IsNullOrEmpty(sanitized) ? "unknown" : sanitized;
    }

    /// <summary>
    /// Asynchronously disposes the repository resources.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            _disposed = true;
            await CleanupResourcesAsync().ConfigureAwait(false);
            _initLock.Dispose();
        }
    }

    /// <summary>
    /// Disposes any partially or fully constructed services, coordinator, host
    /// and store without touching the initialization lock or the disposed
    /// flag, so a failed initialization can be retried by a later call.
    /// </summary>
    private async ValueTask CleanupResourcesAsync()
    {
        {

            _logger.LogDebug("Disposing repository: {RepositoryId}", _repositoryId);

            var tasks = new List<ValueTask>();

            if (_semanticService is not null)
                tasks.Add(_semanticService.DisposeAsync());

            if (_refreshCoordinator is not null)
                tasks.Add(_refreshCoordinator.DisposeAsync());

            if (_host is not null)
                tasks.Add(_host.DisposeAsync());

            // Wait for all disposals
            foreach (var task in tasks)
            {
                try
                {
                    await task.ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error during disposal of repository {RepositoryId}", _repositoryId);
                }
            }

            _store = null; // Disposed via host
        }
    }

    private static INuGetDependencyResolver CreateNuGetResolver(NuGetIndexingOptions options)
    {
        if (!options.Enabled)
        {
            // Return a resolver that always returns null (triggering MissingRestoredAssets refusal)
            return new DisabledNuGetDependencyResolver();
        }

        return new DefaultNuGetDependencyResolver();
    }

    /// <summary>
    /// NuGet resolver that always returns null, triggering the MissingRestoredAssets refusal.
    /// Used when NuGet.Enabled is false.
    /// </summary>
    private sealed class DisabledNuGetDependencyResolver : INuGetDependencyResolver
    {
        public ValueTask<PackageResolutionResult?> ResolvePackageReferencesAsync(
            CSharpProjectModel project,
            string? repositoryLocation,
            string? previousFingerprint = null,
            CancellationToken ct = default)
        {
            return ValueTask.FromResult<PackageResolutionResult?>(null);
        }
    }
}
