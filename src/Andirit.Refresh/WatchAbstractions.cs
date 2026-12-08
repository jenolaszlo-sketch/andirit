namespace Andirit.Refresh;

/// <summary>
/// A non-authoritative invalidation hint. A hint never asserts that a source
/// changed, and an absent hint never asserts that it did not.
/// </summary>
public sealed record RepositoryWatchSignal(
    RefreshHintKind Kind,
    string? RelativePath,
    string? Detail);

/// <summary>Native or synthetic source of repository invalidation hints.</summary>
public interface IRepositoryWatchSource
{
    /// <summary>A stable, non-sensitive name for diagnostics.</summary>
    string Name { get; }

    /// <summary>Subscribes to hints for one repository.</summary>
    IRepositoryWatchSubscription Watch(
        CodeRepositoryDescriptor descriptor,
        Action<RepositoryWatchSignal> onSignal);
}

/// <summary>One live hint subscription. Disposal must stop native delivery.</summary>
public interface IRepositoryWatchSubscription : IDisposable
{
    bool IsHealthy { get; }

    string? FailureDetail { get; }
}
