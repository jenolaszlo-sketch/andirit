using System.Collections.Concurrent;
using System.Diagnostics.Metrics;

namespace Andirit.Refresh.Tests;

public sealed class ObservabilityTests
{
    [Fact]
    public async Task ObserverThrowing_DoesNotCorruptRefresh()
    {
        using var repository = new TemporaryRepository("observer-throws");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        var observer = new RecordingObserver { Throw = true };
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(observer: observer), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);

        var snapshot = await coordinator.RegisterRepositoryAsync(descriptor);

        Assert.True(snapshot.IsCurrent);
        Assert.False(observer.Events.IsEmpty);
        Assert.All(observer.Events, e => Assert.Null(e.RelativePath));
    }

    [Fact]
    public async Task Diagnostics_IncludePathsOnlyWhenExplicitlyEnabled()
    {
        using var repository = new TemporaryRepository("observer-paths");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        var observer = new RecordingObserver();
        await using var coordinator = TestCoordinators.Create(
            host,
            TestOptions.Create(observer: observer) with { IncludePathsInDiagnostics = true },
            clock,
            scheduler,
            watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        watch.EmitChanged("Fixture.App/Service.cs");

        Assert.Contains(observer.Events, e =>
            e.RelativePath is not null &&
            e.RelativePath.EndsWith("Service.cs", StringComparison.Ordinal));
        Assert.DoesNotContain(observer.Events, e =>
            e.Detail is not null && e.Detail.Contains("public int Value", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Metrics_AreRecordedForRefreshCycles()
    {
        using var repository = new TemporaryRepository("metrics");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        var instruments = new ConcurrentQueue<string>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, meterListener) =>
            {
                if (instrument.Meter.Name == RefreshDiagnostics.SourceName)
                    meterListener.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((instrument, _, _, _) =>
            instruments.Enqueue(instrument.Name));
        listener.SetMeasurementEventCallback<double>((instrument, _, _, _) =>
            instruments.Enqueue(instrument.Name));
        listener.Start();

        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);
        await coordinator.RefreshNowAsync(descriptor.Id);

        Assert.Contains("andirit.refresh.cycles", instruments);
        Assert.Contains("andirit.refresh.observation.duration", instruments);
        Assert.Contains("andirit.refresh.index.duration", instruments);
    }
}
