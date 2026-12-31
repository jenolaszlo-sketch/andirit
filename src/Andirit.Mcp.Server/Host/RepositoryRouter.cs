namespace Andirit.Mcp.Server.Host;

using Andirit;
using Andirit.Mcp.Server.Configuration;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;

/// <summary>
/// Routes MCP tool calls to the correct per-repository context.
/// Manages lazy initialization and lifetime of per-repository hosts and services.
/// </summary>
public sealed class RepositoryRouter : IAsyncDisposable
{
    private readonly IReadOnlyDictionary<string, RepositoryRegistration> _registrations;
    private readonly StorageOptions _storageOptions;
    private readonly RefreshCoordinatorOptions _refreshOptions;
    private readonly IndexingOptions _indexingOptions;
    private readonly ILogger<RepositoryRouter> _logger;
    private readonly ActivitySource _activitySource;
    private readonly Dictionary<string, LazyRepository> _repositories = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _routerLock = new(1, 1);
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="RepositoryRouter"/> class.
    /// </summary>
    public RepositoryRouter(
        IOptions<McpServerOptions> options,
        ILogger<RepositoryRouter> logger,
        ActivitySource activitySource)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _activitySource = activitySource ?? throw new ArgumentNullException(nameof(activitySource));

        var serverOptions = options?.Value ?? throw new ArgumentNullException(nameof(options));

        // Validate the backend selection before any provider/store construction.
        _ = GraphStoreBackendConfiguration.Validate(serverOptions.Storage, serverOptions.Repositories);

        // Validate storage configuration
        if (serverOptions.Storage.Mode == StorageMode.Persistent)
        {
            if (string.IsNullOrWhiteSpace(serverOptions.Storage.DatabaseRoot))
            {
                throw new InvalidOperationException(
                    "Storage.DatabaseRoot is required when Storage.Mode is Persistent. " +
                    "Configure McpServer:Storage:DatabaseRoot in appsettings.json, environment variables, or command line.");
            }

            // Ensure database root exists
            Directory.CreateDirectory(serverOptions.Storage.DatabaseRoot!);
        }

        _storageOptions = serverOptions.Storage;
        _refreshOptions = serverOptions.RefreshOptions;
        _indexingOptions = serverOptions.Indexing;

        // Build registration map
        var registrations = new Dictionary<string, RepositoryRegistration>(StringComparer.Ordinal);
        if (serverOptions.Repositories is not null)
        {
            foreach (var reg in serverOptions.Repositories)
            {
                var location = reg.GetEffectiveLocation() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(location))
                {
                    throw new InvalidOperationException(
                        "A repository registration is missing its location. " +
                        "Set McpServer:Repositories[].Location (or the accepted Path alias) " +
                        "to an absolute path or file:// URI for every configured repository.");
                }
                var repoId = reg.RepositoryId ?? GenerateRepositoryId(NormalizeLocation(location));

                // Fail closed on an invalid repository identity: an
                // unaddressable repository must stop startup rather than
                // register silently (SW-HOST-01).
                _ = new CodeRepositoryId(repoId);

                if (registrations.ContainsKey(repoId))
                {
                    throw new InvalidOperationException(
                        $"Duplicate repository ID: '{repoId}'. " +
                        $"Each repository must have a unique RepositoryId (explicit or auto-generated).");
                }

                registrations[repoId] = reg;
            }
        }

        _registrations = registrations;

        _logger.LogInformation("Repository router configured with {Count} repositories: {Ids}",
            _registrations.Count, string.Join(", ", _registrations.Keys));
    }

    /// <summary>
    /// Gets the semantic service for the specified repository, initializing it lazily.
    /// </summary>
    /// <param name="repositoryId">The repository identifier. If null or empty, uses the first registered repository.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The semantic service for the repository.</returns>
    /// <exception cref="KeyNotFoundException">Thrown when the repository ID is not found.</exception>
    public async ValueTask<SemanticService> GetSemanticServiceAsync(string? repositoryId, CancellationToken cancellationToken)
    {
        var correlationId = CorrelationId();
        var resolvedId = ResolveRepositoryId(repositoryId);
        _logger.LogDebug("{CorrelationId} {EventId} {Phase} requestedRepository={RequestedRepositoryId} resolvedRepository={ResolvedRepositoryId}",
            correlationId, "repo.router", "select", repositoryId ?? "(implicit)", resolvedId);
        var repo = await GetOrCreateRepositoryAsync(resolvedId, cancellationToken).ConfigureAwait(false);
        return await repo.GetSemanticServiceAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets the refresh coordinator for the specified repository, initializing it lazily.
    /// </summary>
    public async ValueTask<RefreshCoordinator> GetRefreshCoordinatorAsync(string? repositoryId, CancellationToken cancellationToken)
    {
        var correlationId = CorrelationId();
        var resolvedId = ResolveRepositoryId(repositoryId);
        _logger.LogDebug("{CorrelationId} {EventId} {Phase} requestedRepository={RequestedRepositoryId} resolvedRepository={ResolvedRepositoryId}",
            correlationId, "repo.router", "select", repositoryId ?? "(implicit)", resolvedId);
        var repo = await GetOrCreateRepositoryAsync(resolvedId, cancellationToken).ConfigureAwait(false);
        return await repo.GetRefreshCoordinatorAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets the Andirit host for the specified repository, initializing it lazily.
    /// </summary>
    public async ValueTask<AndiritHost> GetHostAsync(string? repositoryId, CancellationToken cancellationToken)
    {
        var correlationId = CorrelationId();
        var resolvedId = ResolveRepositoryId(repositoryId);
        _logger.LogDebug("{CorrelationId} {EventId} {Phase} requestedRepository={RequestedRepositoryId} resolvedRepository={ResolvedRepositoryId}",
            correlationId, "repo.router", "select", repositoryId ?? "(implicit)", resolvedId);
        var repo = await GetOrCreateRepositoryAsync(resolvedId, cancellationToken).ConfigureAwait(false);
        return await repo.GetHostAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets all registered repository IDs.
    /// </summary>
    public IReadOnlyList<string> GetRepositoryIds() => _registrations.Keys.ToArray();

    /// <summary>
    /// Checks if a repository is registered.
    /// </summary>
    public bool IsRegistered(string repositoryId) => _registrations.ContainsKey(repositoryId);

    /// <summary>
    /// Gets the registration for a repository.
    /// </summary>
    public RepositoryRegistration? GetRegistration(string repositoryId) =>
        _registrations.TryGetValue(repositoryId, out var reg) ? reg : null;

    private string ResolveRepositoryId(string? repositoryId)
    {
        if (string.IsNullOrWhiteSpace(repositoryId))
        {
            // Implicit first-repository selection (documented limitation)
            var first = _registrations.Keys.FirstOrDefault();
            if (first is null)
                throw new InvalidOperationException("No repositories are configured. Cannot resolve implicit repository.");
            _logger.LogDebug("No explicit repositoryId provided; using first registered: {RepositoryId}", first);
            return first;
        }
        return repositoryId;
    }

    private async Task<LazyRepository> GetOrCreateRepositoryAsync(string repositoryId, CancellationToken cancellationToken)
    {
        var correlationId = CorrelationId();
        // Fast path: already created
        if (_repositories.TryGetValue(repositoryId, out var existing))
        {
            _logger.LogDebug("{CorrelationId} {EventId} {Phase} repository={RepositoryId} cacheHit=true",
                correlationId, "repo.router", "resolve", repositoryId);
            return existing;
        }

        // Slow path: create under lock
        await _routerLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Double-check after acquiring lock
            if (_repositories.TryGetValue(repositoryId, out existing))
            {
                _logger.LogDebug("{CorrelationId} {EventId} {Phase} repository={RepositoryId} cacheHit=true (after lock)",
                    correlationId, "repo.router", "resolve", repositoryId);
                return existing;
            }

            if (!_registrations.TryGetValue(repositoryId, out var registration))
            {
                _logger.LogWarning("{CorrelationId} {EventId} {Phase} repository={RepositoryId} notFound available={AvailableIds}",
                    correlationId, "repo.router", "resolve", repositoryId,
                    string.Join(", ", _registrations.Keys));
                throw new KeyNotFoundException(
                    $"Repository '{repositoryId}' is not configured. " +
                    $"Available repositories: {string.Join(", ", _registrations.Keys)}");
            }

            _logger.LogInformation("{CorrelationId} {EventId} {Phase} repository={RepositoryId} cacheHit=false initializing=true",
                correlationId, "repo.router", "resolve", repositoryId);

            var repo = new LazyRepository(
                repositoryId,
                registration,
                _storageOptions,
                _refreshOptions,
                _indexingOptions,
                _logger,
                _activitySource);

            _repositories[repositoryId] = repo;
            return repo;
        }
        finally
        {
            _routerLock.Release();
        }
    }

    private static string GenerateRepositoryId(string location)
    {
        var normalized = NormalizeLocation(location);
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(normalized));
        return $"repo:{Convert.ToHexString(hash)[..16].ToLowerInvariant()}";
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

    /// <summary>
    /// Produces a request correlation identifier for structured diagnostics.
    /// Prefers the current OpenTelemetry activity id when one is active, so
    /// related events across the request lifecycle can be joined; otherwise
    /// falls back to a short random identifier.
    /// </summary>
    private static string CorrelationId() =>
        Activity.Current?.Id ?? Guid.NewGuid().ToString("N")[..16];

    /// <summary>
    /// Asynchronously disposes all repository resources.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            _disposed = true;

            _logger.LogInformation("Disposing repository router with {Count} repositories", _repositories.Count);

            var disposeTasks = _repositories.Values
                .Select(repo => repo.DisposeAsync().AsTask())
                .ToArray();

            if (disposeTasks.Length > 0)
            {
                await Task.WhenAll(disposeTasks).ConfigureAwait(false);
            }

            _repositories.Clear();
            _routerLock.Dispose();
        }
    }
}
