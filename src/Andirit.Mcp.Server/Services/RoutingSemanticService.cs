namespace Andirit.Mcp.Server.Services;

using Andirit;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Server.Host;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using ToolsSearchResult = Andirit.Mcp.Tools.Services.SearchResult;
using ContractsSearchResult = Andirit.Mcp.Abstractions.Contracts.SearchResult;

/// <summary>
/// Routes semantic service calls to the correct per-repository SemanticService.
/// This is a facade that implements ISemanticService by delegating to
/// repository-specific SemanticService instances managed by the RepositoryRouter.
/// </summary>
internal sealed class RoutingSemanticService : ISemanticService, IDisposable, IAsyncDisposable
{
    private readonly RepositoryRouter _router;
    private readonly ILogger<RoutingSemanticService> _logger;
    private readonly ActivitySource _activitySource;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="RoutingSemanticService"/> class.
    /// </summary>
    public RoutingSemanticService(
        RepositoryRouter router,
        ILogger<RoutingSemanticService> logger,
        ActivitySource? activitySource = null)
    {
        _router = router ?? throw new ArgumentNullException(nameof(router));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _activitySource = activitySource ?? new ActivitySource("Andirit.Mcp.Tools.Routing");
    }

    /// <inheritdoc />
    public AndiritHost Host => throw new NotSupportedException("RoutingSemanticService does not expose a single Host. Use RepositoryRouter.GetHostAsync(repositoryId).");

    /// <inheritdoc />
    public IRefreshCoordinator RefreshCoordinator => throw new NotSupportedException("RoutingSemanticService does not expose a single RefreshCoordinator. Use RepositoryRouter.GetRefreshCoordinatorAsync(repositoryId).");

    /// <inheritdoc />
    public async ValueTask<RepositoryFreshnessSnapshot> RegisterRepositoryAsync(CodeRepositoryDescriptor descriptor, CancellationToken cancellationToken = default)
    {
        // Registration is handled by RepositoryRouter at startup; this should not be called directly.
        // But for compatibility, delegate to the repository's refresh coordinator.
        var repoId = descriptor.Id.Value;
        var refreshCoordinator = await _router.GetRefreshCoordinatorAsync(repoId, cancellationToken).ConfigureAwait(false);
        return await refreshCoordinator.RegisterRepositoryAsync(descriptor, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public RepositoryFreshnessSnapshot? GetSnapshot(string repositoryId)
    {
        try
        {
            var refreshCoordinator = _router.GetRefreshCoordinatorAsync(repositoryId, CancellationToken.None).AsTask().GetAwaiter().GetResult();
            return refreshCoordinator.GetSnapshot(new CodeRepositoryId(repositoryId));
        }
        catch (KeyNotFoundException)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to get snapshot for repository {RepositoryId}", repositoryId);
            return null;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<RepositoryFreshnessSnapshot> GetAllSnapshots()
    {
        var snapshots = new List<RepositoryFreshnessSnapshot>();
        var repoIds = _router.GetRepositoryIds();

        foreach (var repoId in repoIds)
        {
            try
            {
                var refreshCoordinator = _router.GetRefreshCoordinatorAsync(repoId, CancellationToken.None).AsTask().GetAwaiter().GetResult();
                var snapshot = refreshCoordinator.GetSnapshot(new CodeRepositoryId(repoId));
                if (snapshot != null)
                    snapshots.Add(snapshot);
            }
            catch (Exception ex)
            {
                // A configured repository whose initialization failed must be
                // visible in operational logs (it cannot appear in the status
                // payload until the degraded-state contract exists); Debug-level
                // logging hid the condition behind an empty repository list.
                _logger.LogWarning(ex,
                    "Repository {RepositoryId} is configured but has no snapshot (initialization failed); it is absent from status results until it can be initialized",
                    repoId);
            }
        }

        return snapshots;
    }

    /// <inheritdoc />
    public bool IsRegistered(string repositoryId)
    {
        return _router.IsRegistered(repositoryId);
    }

    /// <inheritdoc />
    public async ValueTask<ExploreResult> ExploreAsync(
        string repositoryId,
        string symbol,
        int depth,
        bool includeReferences,
        bool includeCallers,
        bool includeImplementations,
        FreshnessPolicy freshnessPolicy,
        ResponseBudget? budget,
        CancellationToken cancellationToken = default)
    {
        var semanticService = await _router.GetSemanticServiceAsync(repositoryId, cancellationToken).ConfigureAwait(false);
        return await semanticService.ExploreAsync(
            repositoryId, symbol, depth, includeReferences, includeCallers, includeImplementations,
            freshnessPolicy, budget, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<ImpactResult> AnalyzeImpactAsync(
        string repositoryId,
        string target,
        string changeType,
        string scope,
        bool includeTests,
        FreshnessPolicy freshnessPolicy,
        ResponseBudget? budget,
        CancellationToken cancellationToken = default)
    {
        var semanticService = await _router.GetSemanticServiceAsync(repositoryId, cancellationToken).ConfigureAwait(false);
        return await semanticService.AnalyzeImpactAsync(
            repositoryId, target, changeType, scope, includeTests,
            freshnessPolicy, budget, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<NavigateResult> NavigateAsync(
        string repositoryId,
        string from,
        string direction,
        int depth,
        string? filterKind,
        string? filterNamespace,
        FreshnessPolicy freshnessPolicy,
        ResponseBudget? budget,
        CancellationToken cancellationToken = default)
    {
        var semanticService = await _router.GetSemanticServiceAsync(repositoryId, cancellationToken).ConfigureAwait(false);
        return await semanticService.NavigateAsync(
            repositoryId, from, direction, depth, filterKind, filterNamespace,
            freshnessPolicy, budget, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<ToolsSearchResult> SearchAsync(
        string repositoryId,
        string query,
        string kind,
        string? @namespace,
        int limit,
        FreshnessPolicy freshnessPolicy,
        ResponseBudget? budget,
        CancellationToken cancellationToken = default)
    {
        var semanticService = await _router.GetSemanticServiceAsync(repositoryId, cancellationToken).ConfigureAwait(false);
        return await semanticService.SearchAsync(
            repositoryId, query, kind, @namespace, limit,
            freshnessPolicy, budget, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<InspectResult> InspectAsync(
        string repositoryId,
        string target,
        bool includePrivate,
        bool includeInherited,
        FreshnessPolicy freshnessPolicy,
        ResponseBudget? budget,
        CancellationToken cancellationToken = default)
    {
        var semanticService = await _router.GetSemanticServiceAsync(repositoryId, cancellationToken).ConfigureAwait(false);
        return await semanticService.InspectAsync(
            repositoryId, target, includePrivate, includeInherited,
            freshnessPolicy, budget, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<RefreshResult> RefreshAsync(
        string repositoryId,
        string mode,
        bool waitForCompletion,
        int timeoutSeconds,
        CancellationToken cancellationToken = default)
    {
        var semanticService = await _router.GetSemanticServiceAsync(repositoryId, cancellationToken).ConfigureAwait(false);
        return await semanticService.RefreshAsync(
            repositoryId, mode, waitForCompletion, timeoutSeconds, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<RepositoryFreshnessSnapshot> UnregisterRepositoryAsync(string repositoryId, CancellationToken cancellationToken = default)
    {
        var refreshCoordinator = await _router.GetRefreshCoordinatorAsync(repositoryId, cancellationToken).ConfigureAwait(false);
        return await refreshCoordinator.UnregisterRepositoryAsync(new CodeRepositoryId(repositoryId), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Disposes the routing service.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _activitySource?.Dispose();
        }
    }

    /// <summary>
    /// Asynchronously disposes the routing service.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            _disposed = true;
            _activitySource?.Dispose();
            await Task.CompletedTask;
        }
    }
}