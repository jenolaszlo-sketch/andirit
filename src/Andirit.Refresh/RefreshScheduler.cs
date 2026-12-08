namespace Andirit.Refresh;

/// <summary>Internal seam for periodic reconciliation; replaced in deterministic tests.</summary>
internal interface IRefreshScheduler
{
    Task RunAsync(
        Func<CancellationToken, ValueTask> tick,
        TimeSpan interval,
        CancellationToken cancellationToken);
}

internal sealed class PeriodicRefreshScheduler(TimeProvider timeProvider) : IRefreshScheduler
{
    public async Task RunAsync(
        Func<CancellationToken, ValueTask> tick,
        TimeSpan interval,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tick);
        if (interval <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(interval));

        using var timer = new PeriodicTimer(interval, timeProvider);
        while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            await tick(cancellationToken).ConfigureAwait(false);
    }
}
