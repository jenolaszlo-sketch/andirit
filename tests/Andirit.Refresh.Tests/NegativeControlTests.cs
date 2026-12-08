using Andirit.CSharp;

namespace Andirit.Refresh.Tests;

/// <summary>
/// Negative controls. Each test demonstrates that a specific correctness
/// defect is detected, not merely that the happy path works.
/// </summary>
public sealed class NegativeControlTests
{
    [Fact]
    public async Task LostInvalidationGeneration_IsDetectedAndRetained()
    {
        using var repository = new TemporaryRepository("nc-generation");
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
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 2;
            }
            """);
        block = true;
        var refreshTask = coordinator.RefreshNowAsync(descriptor.Id);
        await indexingStarted.Task;

        // An invalidation arrives while extraction is in flight.
        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 3;
                public int Later() => 4;
            }
            """);
        watch.EmitChanged("Fixture.App/Service.cs");
        gate.SetResult();

        var firstCycle = await refreshTask;
        Assert.False(firstCycle.IsCurrent);
        Assert.NotEqual(RepositoryRefreshState.Current, firstCycle.State);
        Assert.True(firstCycle.InvalidationGeneration > firstCycle.ObservedGeneration);

        block = false;
        await TestWaits.PumpAsync(
            clock,
            () => coordinator.GetSnapshot(descriptor.Id).IsCurrent);
        var final = coordinator.GetSnapshot(descriptor.Id);
        Assert.True(final.IsCurrent);
        Assert.Equal(final.InvalidationGeneration, final.ObservedGeneration);
        await AssertMatchesCleanRebuildAsync(descriptor, host);
    }

    [Fact]
    public async Task IncorrectCurrentTransition_IsPreventedWhenDegraded()
    {
        using var repository = new TemporaryRepository("nc-current");
        repository.CreateSimpleProject();
        var provider = new ControllableRepositoryProvider(new FileSystemCodeRepositoryProvider());
        await using var host = new AndiritHostBuilder()
            .ClearRepositoryProviders()
            .AddRepositoryProvider(provider)
            .AddPlugin(new CSharpCodeGraphPlugin())
            .UseStore(new InMemoryCodeGraphStore())
            .Build();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(maxRetries: 0), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 9;
            }
            """);
        provider.FailOpen = () => true;
        var degraded = await coordinator.RefreshNowAsync(descriptor.Id);

        Assert.Equal(RepositoryRefreshState.Degraded, degraded.State);
        Assert.False(degraded.IsCurrent);
        Assert.NotNull(degraded.Publication);
        Assert.True(degraded.HasUsablePublication);
    }

    [Fact]
    public async Task OverlappingIndexing_IsPreventedAcrossConcurrentRequests()
    {
        using var repository = new TemporaryRepository("nc-overlap");
        repository.CreateSimpleProject();
        var plugin = new HookedPlugin(new CSharpCodeGraphPlugin());
        var concurrent = 0;
        var maxConcurrent = 0;
        plugin.BeforeExtract = async cancellationToken =>
        {
            var current = Interlocked.Increment(ref concurrent);
            var observed = maxConcurrent;
            while (current > observed &&
                   Interlocked.CompareExchange(ref maxConcurrent, current, observed) != observed)
            {
                observed = maxConcurrent;
            }

            await Task.Delay(20, cancellationToken);
            Interlocked.Decrement(ref concurrent);
        };
        await using var host = new AndiritHostBuilder()
            .AddPlugin(plugin)
            .UseStore(new InMemoryCodeGraphStore())
            .Build();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 4;
            }
            """);

        await Task.WhenAll(Enumerable.Range(0, 6)
            .Select(_ => coordinator.RefreshNowAsync(descriptor.Id).AsTask()));

        Assert.Equal(1, maxConcurrent);
        Assert.True(coordinator.GetHealth().ActiveCycles <= 1);
    }

    [Fact]
    public async Task RetryExhaustion_DoesNotSilentlySucceed()
    {
        using var repository = new TemporaryRepository("nc-exhaustion");
        repository.CreateSimpleProject();
        var provider = new ControllableRepositoryProvider(new FileSystemCodeRepositoryProvider());
        await using var host = new AndiritHostBuilder()
            .ClearRepositoryProviders()
            .AddRepositoryProvider(provider)
            .AddPlugin(new CSharpCodeGraphPlugin())
            .UseStore(new InMemoryCodeGraphStore())
            .Build();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(maxRetries: 2), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        var baseline = await coordinator.RegisterRepositoryAsync(descriptor);

        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 6;
            }
            """);
        provider.FailOpen = () => true;
        await coordinator.RefreshNowAsync(descriptor.Id);
        await TestWaits.PumpAsync(
            clock,
            () => coordinator.GetSnapshot(descriptor.Id).FailedRefreshCount >= 3);

        var snapshot = coordinator.GetSnapshot(descriptor.Id);
        Assert.Equal(RepositoryRefreshState.Degraded, snapshot.State);
        Assert.Equal(baseline.Publication, snapshot.Publication);
        Assert.NotNull(snapshot.LastFailure);
        Assert.False(snapshot.IsCurrent);
        Assert.Equal(3, snapshot.FailedRefreshCount);
        Assert.Equal(2, snapshot.RetryCount);
    }

    [Fact]
    public async Task StalePublicationAssociation_IsDetectedByBoundQuery()
    {
        using var repository = new TemporaryRepository("nc-stale-publication");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        // An external writer publishes a new generation behind the coordinator.
        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 100;
            }
            """);
        await host.IndexRepositoryAsync(
            descriptor,
            new CodeIndexRunId($"external:{Guid.NewGuid():N}"));

        await Assert.ThrowsAsync<CodeGraphPublicationChangedException>(async () =>
            await coordinator.OpenBoundPublicationAsync(
                descriptor.Id, PublicationAccessPolicy.ReturnLastKnown));

        await coordinator.RefreshNowAsync(descriptor.Id);
        var bound = await coordinator.OpenBoundPublicationAsync(
            descriptor.Id, PublicationAccessPolicy.RequireCurrent);
        Assert.Equal(coordinator.GetSnapshot(descriptor.Id).Publication, bound.Query.Publication);
    }

    [Fact]
    public async Task IncompleteDisposal_IsDetectedByHealthAndWatchCounts()
    {
        using var repository = new TemporaryRepository("nc-disposal");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);
        Assert.Equal(1, watch.ActiveSubscriptionCount);

        await coordinator.DisposeAsync();

        Assert.Equal(0, watch.ActiveSubscriptionCount);
        var health = coordinator.GetHealth();
        Assert.True(health.IsDisposed);
        Assert.Equal(0, health.ActiveCycles);
        Assert.Equal(0, health.RegisteredRepositories);

        watch.EmitChanged("Fixture.App/Service.cs");
        clock.Advance(TimeSpan.FromSeconds(10));
        Assert.Equal(0, coordinator.GetHealth().IndexingRunCount);
    }

    [Fact]
    public async Task SemanticInvalidationOmission_IsDetectedByCleanRebuildComparison()
    {
        using var repository = new TemporaryRepository("nc-semantic");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);
        var before = await GraphCanonical.CaptureAsync(host, descriptor.Id);

        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 1;
                public int AddedDeclaration() => 2;
            }
            """);
        await coordinator.RefreshNowAsync(descriptor.Id);
        var after = await GraphCanonical.CaptureAsync(host, descriptor.Id);

        Assert.NotEqual(before.Units, after.Units);
        Assert.Contains(after.Units, line => line.Contains("AddedDeclaration", StringComparison.Ordinal));
        await AssertMatchesCleanRebuildAsync(descriptor, host);
    }

    private static async Task AssertMatchesCleanRebuildAsync(
        CodeRepositoryDescriptor descriptor,
        AndiritHost refreshedHost)
    {
        await using var cleanHost = TestHosts.InMemory();
        await cleanHost.IndexRepositoryAsync(
            descriptor,
            new CodeIndexRunId($"clean:{Guid.NewGuid():N}"));
        var actual = await GraphCanonical.CaptureAsync(refreshedHost, descriptor.Id);
        var expected = await GraphCanonical.CaptureAsync(cleanHost, descriptor.Id);
        Assert.Equal(expected.IndexIdentity, actual.IndexIdentity);
        Assert.Equal(expected.Sources, actual.Sources);
        Assert.Equal(expected.Units, actual.Units);
    }
}
