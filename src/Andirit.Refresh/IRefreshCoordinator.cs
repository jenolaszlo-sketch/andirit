namespace Andirit.Refresh;

/// <summary>
/// Opt-in coordinator that keeps an Andirit graph publication aligned with a
/// live repository. It never duplicates planning, hashing, staging or
/// publication; every current claim is backed by
/// <see cref="AndiritHost.CheckFreshnessAsync"/>.
/// </summary>
public interface IRefreshCoordinator : IAsyncDisposable, IDisposable
{
    RefreshCoordinatorOptions Options { get; }

    string WatchSourceName { get; }

    string? SchedulerFailure { get; }

    RefreshCoordinatorHealth GetHealth();

    IReadOnlyList<RepositoryFreshnessSnapshot> GetSnapshots();

    RepositoryFreshnessSnapshot GetSnapshot(CodeRepositoryId repositoryId);

    ValueTask<RepositoryFreshnessSnapshot> RegisterRepositoryAsync(
        CodeRepositoryDescriptor descriptor,
        CancellationToken cancellationToken = default);

    ValueTask<RepositoryFreshnessSnapshot> UnregisterRepositoryAsync(
        CodeRepositoryId repositoryId,
        CancellationToken cancellationToken = default);

    /// <summary>Requests one refresh cycle that starts after this call; coalesced when a cycle is active.</summary>
    ValueTask<RepositoryFreshnessSnapshot> RefreshNowAsync(
        CodeRepositoryId repositoryId,
        CancellationToken cancellationToken = default);

    /// <summary>Requests one refresh cycle with an explicit, diagnostics-safe reason.</summary>
    ValueTask<RepositoryFreshnessSnapshot> RefreshNowAsync(
        CodeRepositoryId repositoryId,
        string reason,
        CancellationToken cancellationToken = default);

    /// <summary>Resolves a publication under the requested freshness policy.</summary>
    ValueTask<PublicationAccess> OpenPublicationAsync(
        CodeRepositoryId repositoryId,
        PublicationAccessPolicy policy,
        CancellationToken cancellationToken = default);

    /// <summary>Resolves a publication and opens a publication-bound query view.</summary>
    ValueTask<BoundPublicationAccess> OpenBoundPublicationAsync(
        CodeRepositoryId repositoryId,
        PublicationAccessPolicy policy,
        CancellationToken cancellationToken = default);
}
