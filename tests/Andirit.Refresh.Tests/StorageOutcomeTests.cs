using Andirit.CSharp;
using Andirit.LatticeDb;

namespace Andirit.Refresh.Tests;

/// <summary>
/// Simulated uncertain-commit recovery contract. These are deterministic fault
/// injections at the ICodeGraphStore boundary; they are not native LatticeDB
/// failure evidence.
/// </summary>
public sealed class StorageOutcomeTests
{
    [Fact]
    public async Task UncertainCommitThatActuallyCommitted_ReconcilesPersistedState()
    {
        using var repository = new TemporaryRepository("uncertain-committed");
        repository.CreateSimpleProject();
        var store = new InterceptingStore(new InMemoryCodeGraphStore());
        var uncertain = false;
        store.AfterCommitException = _ => uncertain
            ? new CodeGraphCommitOutcomeUnknownException("simulated uncertain commit after durable commit")
            : null;
        await using var host = new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .UseStore(store)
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
                public int Value() => 21;
            }
            """);
        uncertain = true;
        var failed = await coordinator.RefreshNowAsync(descriptor.Id);

        Assert.Equal(RepositoryRefreshState.Degraded, failed.State);
        Assert.Equal("commit-outcome-unknown", failed.LastFailure?.Kind);
        Assert.False(failed.IsCurrent);

        // Recovery must reconcile the actual persisted state, not assume the
        // exception meant "no publication happened".
        uncertain = false;
        await TestWaits.PumpAsync(
            clock,
            () => coordinator.GetSnapshot(descriptor.Id).IsCurrent);

        var recovered = coordinator.GetSnapshot(descriptor.Id);
        Assert.True(recovered.IsCurrent);
        Assert.NotEqual(baseline.Publication, recovered.Publication);
        await AssertMatchesCleanRebuildAsync(descriptor, host);
    }

    [Fact]
    public async Task UncertainCommitThatDidNotCommit_ReindexesOnReconciliation()
    {
        using var repository = new TemporaryRepository("uncertain-not-committed");
        repository.CreateSimpleProject();
        var store = new InterceptingStore(new InMemoryCodeGraphStore());
        var uncertain = false;
        store.BeforeComplete = (_, _) => uncertain
            ? ValueTask.FromException(
                new CodeGraphCommitOutcomeUnknownException("simulated uncertain commit before durable commit"))
            : ValueTask.CompletedTask;
        await using var host = new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .UseStore(store)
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
                public int Value() => 34;
            }
            """);
        uncertain = true;
        var failed = await coordinator.RefreshNowAsync(descriptor.Id);

        Assert.Equal(RepositoryRefreshState.Degraded, failed.State);
        Assert.Equal("commit-outcome-unknown", failed.LastFailure?.Kind);
        Assert.Equal(baseline.Publication, failed.Publication);

        uncertain = false;
        await TestWaits.PumpAsync(
            clock,
            () => coordinator.GetSnapshot(descriptor.Id).IsCurrent);

        var recovered = coordinator.GetSnapshot(descriptor.Id);
        Assert.True(recovered.IsCurrent);
        Assert.NotEqual(baseline.Publication, recovered.Publication);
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
