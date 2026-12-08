using Andirit.CSharp;

namespace Andirit.Refresh.Tests;

public sealed class CoordinatorDeterministicTests
{
    [Fact]
    public async Task Registration_PublishesAndReachesCurrent()
    {
        using var repository = new TemporaryRepository("registration");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);

        var snapshot = await coordinator.RegisterRepositoryAsync(descriptor);

        Assert.Equal(RepositoryRefreshState.Current, snapshot.State);
        Assert.True(snapshot.IsCurrent);
        Assert.NotNull(snapshot.Publication);
        Assert.Equal(RefreshLifecycle.Registered, snapshot.Lifecycle);
        Assert.Equal(KnownFreshness.Current, snapshot.KnownFreshness);
        Assert.Equal(RefreshActivity.Idle, snapshot.Activity);
        Assert.Equal(1, snapshot.IndexingRunCount);
        Assert.Equal(1, snapshot.PublicationChangedCount);
        Assert.Equal(1, watch.ActiveSubscriptionCount);
    }

    [Fact]
    public async Task NoOpRefresh_DoesNotReplacePublication()
    {
        using var repository = new TemporaryRepository("noop");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        var first = await coordinator.RegisterRepositoryAsync(descriptor);

        var again = await coordinator.RefreshNowAsync(descriptor.Id);

        Assert.Equal(first.Publication, again.Publication);
        Assert.Equal(first.IndexingRunCount, again.IndexingRunCount);
        Assert.Equal(0, again.PublicationChangedCount - first.PublicationChangedCount);
        Assert.True(again.IsCurrent);
    }

    [Fact]
    public async Task ModifiedSource_RefreshMatchesIndependentCleanRebuild()
    {
        using var repository = new TemporaryRepository("modify");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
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
                public int Value() => 42;
                public int Extra() => 7;
            }
            """);

        var refreshed = await coordinator.RefreshNowAsync(descriptor.Id);
        Assert.True(refreshed.IsCurrent);
        await AssertMatchesCleanRebuildAsync(descriptor, host);
    }

    [Fact]
    public async Task DeleteAndRename_MatchesIndependentCleanRebuild()
    {
        using var repository = new TemporaryRepository("delete-rename");
        repository.CreateSimpleProject();
        repository.Write("Fixture.App/Other.cs", """
            namespace Fixture.App;

            public sealed class Other
            {
                public int Number() => 5;
            }
            """);
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        repository.Move("Fixture.App/Other.cs", "Fixture.App/Renamed.cs");
        repository.Delete("Fixture.App/Service.cs");

        var refreshed = await coordinator.RefreshNowAsync(descriptor.Id);
        Assert.True(refreshed.IsCurrent);
        await AssertMatchesCleanRebuildAsync(descriptor, host);
    }

    [Fact]
    public async Task ConcurrentRefreshRequests_NeverOverlapIndexing()
    {
        using var repository = new TemporaryRepository("single-flight");
        repository.CreateSimpleProject();
        var plugin = new HookedPlugin(new CSharpCodeGraphPlugin());
        var concurrent = 0;
        var maxConcurrent = 0;
        plugin.BeforeExtract = async cancellationToken =>
        {
            var current = Interlocked.Increment(ref concurrent);
            InterlockedMax(ref maxConcurrent, current);
            await Task.Delay(25, cancellationToken);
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
                public int Value() => 2;
            }
            """);

        var requests = Enumerable.Range(0, 8)
            .Select(_ => coordinator.RefreshNowAsync(descriptor.Id).AsTask())
            .ToArray();
        var snapshots = await Task.WhenAll(requests);

        Assert.All(snapshots, snapshot => Assert.True(snapshot.IsCurrent));
        Assert.Equal(1, maxConcurrent);
        var final = coordinator.GetSnapshot(descriptor.Id);
        Assert.Equal(2, final.IndexingRunCount);
        Assert.Equal(2, final.PublicationChangedCount);
    }

    [Fact]
    public async Task WatchBurst_CoalescesIntoBoundedCycle()
    {
        using var repository = new TemporaryRepository("burst");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        for (var i = 0; i < 25; i++)
            watch.EmitChanged($"Fixture.App/Service.cs");

        await TestWaits.PumpAsync(
            clock,
            () => coordinator.GetSnapshot(descriptor.Id).IsCurrent);

        var snapshot = coordinator.GetSnapshot(descriptor.Id);
        Assert.True(snapshot.CoalescedHintCount >= 20);
        Assert.Equal(1, snapshot.IndexingRunCount);
        Assert.Equal(1, snapshot.PublicationChangedCount);
    }

    [Fact]
    public async Task MissedNotification_RecoveredByReconciliation()
    {
        using var repository = new TemporaryRepository("missed");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        var baseline = await coordinator.RegisterRepositoryAsync(descriptor);

        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 99;
            }
            """);

        // Negative control: no hint, no reconciliation, state remains Current.
        var beforeTick = coordinator.GetSnapshot(descriptor.Id);
        Assert.Equal(baseline.Publication, beforeTick.Publication);
        Assert.Equal(RepositoryRefreshState.Current, beforeTick.State);

        await scheduler.FireAsync();
        await TestWaits.PumpAsync(
            clock,
            () =>
            {
                var snapshot = coordinator.GetSnapshot(descriptor.Id);
                return snapshot.IsCurrent &&
                       snapshot.PublicationChangedCount > baseline.PublicationChangedCount;
            });

        var recovered = coordinator.GetSnapshot(descriptor.Id);
        Assert.True(recovered.IsCurrent);
        Assert.NotEqual(baseline.Publication, recovered.Publication);
        await AssertMatchesCleanRebuildAsync(descriptor, host);
    }

    [Fact]
    public async Task DuplicateAndReorderedHints_RemainIdempotent()
    {
        using var repository = new TemporaryRepository("duplicates");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        var baseline = await coordinator.RegisterRepositoryAsync(descriptor);

        watch.EmitCreated("Fixture.App/New.cs");
        watch.EmitChanged("Fixture.App/Service.cs");
        watch.EmitCreated("Fixture.App/New.cs");
        watch.EmitDeleted("Fixture.App/New.cs");
        watch.EmitChanged("Fixture.App/Service.cs");

        await TestWaits.PumpAsync(
            clock,
            () => coordinator.GetSnapshot(descriptor.Id).IsCurrent);

        var snapshot = coordinator.GetSnapshot(descriptor.Id);
        Assert.Equal(baseline.Publication, snapshot.Publication);
        Assert.Equal(1, snapshot.IndexingRunCount);
    }

    [Fact]
    public async Task OverflowHint_RecoversWithoutLosingChange()
    {
        using var repository = new TemporaryRepository("overflow");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        var baseline = await coordinator.RegisterRepositoryAsync(descriptor);

        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 123;
            }
            """);
        watch.EmitOverflow();

        await TestWaits.PumpAsync(
            clock,
            () =>
            {
                var snapshot = coordinator.GetSnapshot(descriptor.Id);
                return snapshot.IsCurrent &&
                       snapshot.PublicationChangedCount > baseline.PublicationChangedCount;
            });

        var snapshot = coordinator.GetSnapshot(descriptor.Id);
        Assert.Equal(1, snapshot.OverflowCount);
        Assert.NotEqual(baseline.Publication, snapshot.Publication);
        Assert.True(snapshot.IsCurrent);
    }

    [Fact]
    public async Task RetryableFailure_RetriesThenRecovers()
    {
        using var repository = new TemporaryRepository("retry-recover");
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
            host, TestOptions.Create(maxRetries: 3), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 55;
            }
            """);
        provider.FailOpen = () => true;

        var failed = await coordinator.RefreshNowAsync(descriptor.Id);
        Assert.Equal(RepositoryRefreshState.Degraded, failed.State);
        Assert.False(failed.IsCurrent);

        provider.FailOpen = () => false;
        await TestWaits.PumpAsync(
            clock,
            () => coordinator.GetSnapshot(descriptor.Id).IsCurrent);

        var recovered = coordinator.GetSnapshot(descriptor.Id);
        Assert.True(recovered.IsCurrent);
        Assert.True(recovered.RetryCount >= 1);
        await AssertMatchesCleanRebuildAsync(descriptor, host);
    }

    [Fact]
    public async Task RetryExhaustion_DegradesAndPreservesLastPublication()
    {
        using var repository = new TemporaryRepository("retry-exhaustion");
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
                public int Value() => 77;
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
        Assert.Equal(3, snapshot.FailedRefreshCount);
        Assert.False(snapshot.IsCurrent);
        Assert.True(snapshot.HasUsablePublication);
    }

    [Fact]
    public async Task SourceChangedDuringIndexing_IsNeverReportedCurrent()
    {
        using var repository = new TemporaryRepository("source-changed");
        repository.CreateSimpleProject();
        var injectConflict = false;
        var reads = 0;
        var provider = new HookedRepositoryProvider(
            new FileSystemCodeRepositoryProvider(),
            beforeOpenRead: path =>
            {
                if (!injectConflict ||
                    !path.EndsWith("Service.cs", StringComparison.OrdinalIgnoreCase))
                    return;

                var read = Interlocked.Increment(ref reads);
                repository.Write("Fixture.App/Service.cs", read % 2 == 0
                    ? """
                      namespace Fixture.App;

                      public sealed class Service
                      {
                          public int Conflict() => 22222;
                      }
                      """
                    : """
                      namespace Fixture.App;

                      public sealed class Service
                      {
                          public int Conflict() => 11111;
                      }
                      """);
            });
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
            host, TestOptions.Create(maxRetries: 1), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        var baseline = await coordinator.RegisterRepositoryAsync(descriptor);

        injectConflict = true;
        var conflicted = await coordinator.RefreshNowAsync(descriptor.Id);
        Assert.False(conflicted.IsCurrent);
        Assert.Contains(
            conflicted.State,
            new[] { RepositoryRefreshState.Stale, RepositoryRefreshState.Degraded });
        Assert.Equal("source-changed", conflicted.LastFailure?.Kind);
        Assert.Equal(baseline.Publication, conflicted.Publication);

        injectConflict = false;
        await TestWaits.PumpAsync(
            clock,
            () => coordinator.GetSnapshot(descriptor.Id).IsCurrent);
        Assert.True(coordinator.GetSnapshot(descriptor.Id).IsCurrent);
    }

    [Fact]
    public async Task ConsumerPolicies_RespectFreshnessTruthfully()
    {
        using var repository = new TemporaryRepository("policies");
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
        var baseline = await coordinator.RegisterRepositoryAsync(descriptor);

        var current = await coordinator.OpenPublicationAsync(
            descriptor.Id, PublicationAccessPolicy.RequireCurrent);
        Assert.Equal(baseline.Publication, current.Publication);

        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 5;
            }
            """);
        provider.FailOpen = () => true;
        var degraded = await coordinator.RefreshNowAsync(descriptor.Id);
        Assert.Equal(RepositoryRefreshState.Degraded, degraded.State);

        var lastKnown = await coordinator.OpenPublicationAsync(
            descriptor.Id, PublicationAccessPolicy.ReturnLastKnown);
        Assert.Equal(baseline.Publication, lastKnown.Publication);
        Assert.Equal(RepositoryRefreshState.Degraded, lastKnown.Freshness.State);

        await Assert.ThrowsAsync<RepositoryNotCurrentException>(async () =>
            await coordinator.OpenPublicationAsync(descriptor.Id, PublicationAccessPolicy.RequireCurrent));
        await Assert.ThrowsAsync<RepositoryNotCurrentException>(async () =>
            await coordinator.OpenPublicationAsync(descriptor.Id, PublicationAccessPolicy.ReconcileThenReturn));

        provider.FailOpen = () => false;
        var reconciled = await coordinator.OpenPublicationAsync(
            descriptor.Id, PublicationAccessPolicy.ReconcileThenReturn);
        Assert.True(reconciled.Freshness.IsCurrent);
        Assert.NotEqual(baseline.Publication, reconciled.Publication);
    }

    [Fact]
    public async Task BoundPublicationQuery_IsPublicationScoped()
    {
        using var repository = new TemporaryRepository("bound");
        repository.CreateSimpleProject();
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var descriptor = TestHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);

        var bound = await coordinator.OpenBoundPublicationAsync(
            descriptor.Id, PublicationAccessPolicy.RequireCurrent);
        var snapshot = coordinator.GetSnapshot(descriptor.Id);
        Assert.Equal(snapshot.Publication, bound.Query.Publication);

        repository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 8;
            }
            """);
        await coordinator.RefreshNowAsync(descriptor.Id);
        var after = coordinator.GetSnapshot(descriptor.Id);
        Assert.NotEqual(bound.Query.Publication, after.Publication);
    }

    [Fact]
    public async Task CallerCancellation_DoesNotCancelCoordinatorIndexing()
    {
        using var repository = new TemporaryRepository("cancellation");
        repository.CreateSimpleProject();
        var plugin = new HookedPlugin(new CSharpCodeGraphPlugin());
        plugin.BeforeExtract = async cancellationToken =>
            await Task.Delay(100, cancellationToken);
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
                public int Value() => 11;
            }
            """);

        using var cancellation = new CancellationTokenSource();
        var waiters = Enumerable.Range(0, 6)
            .Select(index => coordinator.RefreshNowAsync(descriptor.Id, cancellation.Token).AsTask())
            .ToArray();
        cancellation.CancelAfter(TimeSpan.FromMilliseconds(10));

        var cancelled = 0;
        foreach (var waiter in waiters)
        {
            try
            {
                await waiter;
            }
            catch (OperationCanceledException)
            {
                cancelled++;
            }
        }

        Assert.Equal(6, cancelled);
        await TestWaits.WaitUntilAsync(
            () => coordinator.GetSnapshot(descriptor.Id).IsCurrent,
            message: "Coordinator indexing did not complete after caller cancellation.");
        Assert.Equal(2, coordinator.GetSnapshot(descriptor.Id).IndexingRunCount);
    }

    [Fact]
    public async Task Disposal_StopsWatchersAndIsDeterministic()
    {
        using var repository = new TemporaryRepository("disposal");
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
        Assert.True(coordinator.GetHealth().IsDisposed);
        Assert.Empty(coordinator.GetSnapshots());

        await coordinator.DisposeAsync();
        watch.EmitChanged("Fixture.App/Service.cs");
        clock.Advance(TimeSpan.FromSeconds(5));
        Assert.Equal(0, watch.ActiveSubscriptionCount);
    }

    [Fact]
    public async Task MultipleRepositories_AreIndependent()
    {
        using var firstRepository = new TemporaryRepository("multi-a");
        using var secondRepository = new TemporaryRepository("multi-b");
        firstRepository.CreateSimpleProject();
        secondRepository.CreateSimpleProject(projectName: "Fixture.Other", source: "Fixture.Other");
        await using var host = TestHosts.InMemory();
        var clock = new ManualTimeProvider();
        var scheduler = new ManualReconciliationScheduler();
        var watch = new ScriptedWatchSource();
        await using var coordinator = TestCoordinators.Create(
            host, TestOptions.Create(), clock, scheduler, watch);
        var first = TestHosts.Descriptor(firstRepository, "repo:first");
        var second = TestHosts.Descriptor(secondRepository, "repo:second");
        await coordinator.RegisterRepositoryAsync(first);
        var secondBaseline = await coordinator.RegisterRepositoryAsync(second);
        Assert.Equal(2, watch.ActiveSubscriptionCount);

        firstRepository.Write("Fixture.App/Service.cs", """
            namespace Fixture.App;

            public sealed class Service
            {
                public int Value() => 3;
            }
            """);
        await coordinator.RefreshNowAsync(first.Id);

        var secondSnapshot = coordinator.GetSnapshot(second.Id);
        Assert.Equal(secondBaseline.Publication, secondSnapshot.Publication);
        Assert.Equal(secondBaseline.IndexingRunCount, secondSnapshot.IndexingRunCount);
        Assert.True(secondSnapshot.IsCurrent);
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

    private static void InterlockedMax(ref int location, int value)
    {
        int current;
        do
        {
            current = Volatile.Read(ref location);
            if (value <= current)
                return;
        }
        while (Interlocked.CompareExchange(ref location, value, current) != current);
    }
}
