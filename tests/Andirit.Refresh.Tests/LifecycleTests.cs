using Andirit.CSharp;

namespace Andirit.Refresh.Tests;

public sealed class LifecycleTests
{
    [Fact]
    public async Task ManualMode_PerformsNoBackgroundWork()
    {
        using var repository = new TemporaryRepository("manual");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host,
            TestOptions.Create(mode: RefreshMode.Manual, refreshOnRegistration: false),
            clock,
            scheduler,
            watch);
        var descriptor = TestHosts.Descriptor(repository);

        var registered = await coordinator.RegisterRepositoryAsync(descriptor);

        Assert.Equal(RepositoryRefreshState.Uninitialized, registered.State);
        Assert.Equal(0, registered.IndexingRunCount);
        Assert.Equal(0, watch.ActiveSubscriptionCount);
        Assert.False(scheduler.Started.IsCompleted);

        var refreshed = await coordinator.RefreshNowAsync(descriptor.Id);
        Assert.True(refreshed.IsCurrent);
    }

    [Fact]
    public async Task NotificationsMode_RequiresReconciliationBackstop()
    {
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        var options = TestOptions.Create(mode: RefreshMode.Notifications) with
        {
            NotificationSafetyNetInterval = TimeSpan.Zero
        };

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RefreshCoordinator(host, options, clock, watch, scheduler));
    }

    [Fact]
    public async Task RepeatedRegistration_IsIdempotent()
    {
        using var repository = new TemporaryRepository("repeat-register");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);

        await coordinator.RegisterRepositoryAsync(descriptor);
        var second = await coordinator.RegisterRepositoryAsync(descriptor);

        Assert.Equal(1, second.IndexingRunCount);
        Assert.Equal(1, watch.ActiveSubscriptionCount);
        Assert.Single(coordinator.GetSnapshots());
        Assert.True(second.IsCurrent);
    }

    [Fact]
    public async Task Unregister_StopsRepositoryAndDisposesWatcher()
    {
        using var repository = new TemporaryRepository("unregister");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        var stopped = await coordinator.UnregisterRepositoryAsync(descriptor.Id);

        Assert.Equal(RepositoryRefreshState.Stopped, stopped.State);
        Assert.Equal(RefreshLifecycle.Stopped, stopped.Lifecycle);
        Assert.Equal(0, watch.ActiveSubscriptionCount);
        Assert.Empty(coordinator.GetSnapshots());
    }

    [Fact]
    public async Task UnavailableRepository_IsNeverReportedCurrent()
    {
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(maxRetries: 0), clock, scheduler, watch);
        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("repo:missing"),
            Path.Combine(TestPaths.WorkspaceRoot, "fixtures", "definitely-absent", Guid.NewGuid().ToString("N")));

        var snapshot = await coordinator.RegisterRepositoryAsync(descriptor);

        Assert.False(snapshot.IsCurrent);
        Assert.NotEqual(RepositoryRefreshState.Current, snapshot.State);
    }

    [Fact]
    public async Task UnregisterDuringIndexing_RecordsBoundedDrainTimeout()
    {
        using var repository = new TemporaryRepository("drain-timeout");
        repository.CreateSimpleProject();
        var plugin = new HookedPlugin(new CSharpCodeGraphPlugin());
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var indexingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var block = false;
        plugin.BeforeExtract = async _ =>
        {
            if (!block)
                return;
            indexingStarted.TrySetResult();
            await gate.Task;
        };
        await using var host = new AndiritHostBuilder()
            .AddPlugin(plugin)
            .UseStore(new InMemoryCodeGraphStore())
            .Build();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host,
            TestOptions.Create() with { DisposeDrainTimeout = TimeSpan.FromMilliseconds(50) },
            clock,
            scheduler,
            watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 12;
            }
            """);
        block = true;
        _ = coordinator.RefreshNowAsync(descriptor.Id);
        await indexingStarted.Task;

        var stopped = await coordinator.UnregisterRepositoryAsync(descriptor.Id);
        Assert.True(stopped.DisposeDrainTimedOut);

        gate.SetResult();
    }

    [Fact]
    public async Task ProcessRestart_PersistedLatticePublicationIsReconciledWithoutReindexing()
    {
        using var repository = new TemporaryRepository("restart");
        repository.CreateSimpleProject();
        var databasePath = Path.Combine(repository.Root, "graph.lattice");
        var descriptor = TestHosts.Descriptor(repository);

        await using (var host = TestHosts.Lattice(databasePath))
        {
            var clock = new ManualTimeProvider();
            var scheduler = new ManualReconciliationScheduler();
            var watch = new ScriptedWatchSource();
            await using var coordinator = TestCoordinators.Create(
                host, TestOptions.Create(), clock, scheduler, watch);
            var indexed = await coordinator.RegisterRepositoryAsync(descriptor);
            Assert.True(indexed.IsCurrent);
        }

        await using var reopenedHost = TestHosts.Lattice(databasePath);
        var reopenedClock = new ManualTimeProvider();
        var reopenedScheduler = new ManualReconciliationScheduler();
        var reopenedWatch = new ScriptedWatchSource();
        await using var reopenedCoordinator = TestCoordinators.Create(
            reopenedHost, TestOptions.Create(), reopenedClock, reopenedScheduler, reopenedWatch);
        var reopened = await reopenedCoordinator.RegisterRepositoryAsync(descriptor);

        Assert.True(reopened.IsCurrent);
        Assert.Equal(0, reopened.IndexingRunCount);
        Assert.NotNull(reopened.Publication);
    }
}
