using System.Diagnostics;
using Xunit.Abstractions;

namespace Andirit.Refresh.Native.Tests;

/// <summary>
/// Real native filesystem qualification. These tests use the actual
/// FileSystemWatcher on the host operating system and must not be confused
/// with the deterministic injected-event suite.
/// </summary>
public sealed class NativeWatcherTests(ITestOutputHelper output)
{
    [Fact]
    public async Task CreateModifyRenameDelete_AreDetectedNatively()
    {
        using var repository = new NativeRepository("crud");
        repository.CreateSimpleProject();
        await using var host = NativeHosts.InMemory();
        await using var coordinator = new RefreshCoordinator(host, NativeHosts.Options());
        var descriptor = NativeHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);
        await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id);
        var changed = coordinator.GetSnapshot(descriptor.Id).PublicationChangedCount;

        repository.Write("Fixture.App/Service.cs", Source("public int Value() => 2;"));
        changed = await WaitForChangeAsync(coordinator, descriptor.Id, changed, "modify");

        repository.Write("Fixture.App/New.cs", """
            namespace Fixture.App;

            public sealed class New
            {
                public int Id() => 1;
            }
            """);
        changed = await WaitForChangeAsync(coordinator, descriptor.Id, changed, "create");

        repository.Move("Fixture.App/New.cs", "Fixture.App/Renamed.cs");
        changed = await WaitForChangeAsync(coordinator, descriptor.Id, changed, "rename");

        repository.Delete("Fixture.App/Renamed.cs");
        changed = await WaitForChangeAsync(coordinator, descriptor.Id, changed, "delete");

        Assert.Equal(WatchHealth.Healthy, coordinator.GetSnapshot(descriptor.Id).WatcherHealth);
        output.WriteLine($"native CRUD converged; publicationChanges={changed}");
    }

    [Fact]
    public async Task AtomicReplacement_IsReconciled()
    {
        using var repository = new NativeRepository("atomic");
        repository.CreateSimpleProject();
        await using var host = NativeHosts.InMemory();
        await using var coordinator = new RefreshCoordinator(host, NativeHosts.Options());
        var descriptor = NativeHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);
        await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id);
        var changed = coordinator.GetSnapshot(descriptor.Id).PublicationChangedCount;

        repository.AtomicReplace("Fixture.App/Service.cs", Source("public int Value() => 99;"));

        await WaitForChangeAsync(coordinator, descriptor.Id, changed, "atomic-replace");
    }

    [Fact]
    public async Task DirectoryReplacement_IsReconciled()
    {
        using var repository = new NativeRepository("dir-replace");
        repository.CreateSimpleProject();
        repository.Write("Fixture.App/Sub/Thing.cs", """
            namespace Fixture.App.Sub;

            public sealed class Thing
            {
                public int Id() => 1;
            }
            """);
        await using var host = NativeHosts.InMemory();
        await using var coordinator = new RefreshCoordinator(host, NativeHosts.Options());
        var descriptor = NativeHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);
        await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id);
        var changed = coordinator.GetSnapshot(descriptor.Id).PublicationChangedCount;

        repository.Delete("Fixture.App/Sub");
        repository.Write("Fixture.App/Sub/Other.cs", """
            namespace Fixture.App.Sub;

            public sealed class Other
            {
                public int Id() => 2;
            }
            """);

        await WaitForChangeAsync(coordinator, descriptor.Id, changed, "directory-replace");
    }

    [Fact]
    public async Task RapidWrites_ConvergeWithBoundedIndexing()
    {
        using var repository = new NativeRepository("rapid");
        repository.CreateSimpleProject();
        await using var host = NativeHosts.InMemory();
        await using var coordinator = new RefreshCoordinator(host, NativeHosts.Options());
        var descriptor = NativeHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);
        await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id);

        var stopwatch = Stopwatch.StartNew();
        for (var i = 0; i < 100; i++)
            repository.Write("Fixture.App/Service.cs", Source($"public int Value() => {i};"));

        await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id);
        stopwatch.Stop();
        var snapshot = coordinator.GetSnapshot(descriptor.Id);
        output.WriteLine(
            $"rapid-writes converged in {stopwatch.ElapsedMilliseconds} ms; " +
            $"hints={snapshot.HintCount} coalesced={snapshot.CoalescedHintCount} " +
            $"indexingRuns={snapshot.IndexingRunCount} observations={snapshot.ObservationCount}");
        Assert.True(snapshot.IndexingRunCount < 100);
        Assert.True(snapshot.IsCurrent);
    }

    [Fact]
    public async Task ExcludedDirectories_ProduceNoInvalidationHints()
    {
        using var repository = new NativeRepository("exclusions");
        repository.CreateSimpleProject();
        await using var host = NativeHosts.InMemory();
        await using var coordinator = new RefreshCoordinator(host, NativeHosts.Options());
        var descriptor = NativeHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);
        await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id);

        // Native notification delivery is asynchronous and platform-dependent:
        // macOS FSEvents coalesces and can deliver setup activity seconds after
        // the index first reaches Current. Drain setup activity to bounded
        // quiescence before recording the baseline so the exclusion assertion
        // measures the excluded mutations only. The positive control at the end
        // of this test still proves the watcher delivers: a non-delivering or
        // disabled watcher cannot pass vacuously (its final wait times out).
        await NativeWaits.WaitForQuiescentHintsAsync(coordinator, descriptor.Id);

        var baselineHints = coordinator.GetSnapshot(descriptor.Id).HintCount;
        repository.Write("bin/Generated.cs", Source("public int Value() => 1;"));
        repository.Write("obj/Temp.cs", Source("public int Value() => 2;"));
        await Task.Delay(TimeSpan.FromMilliseconds(1500));
        Assert.Equal(baselineHints, coordinator.GetSnapshot(descriptor.Id).HintCount);

        // Second bounded observation point: excluded-directory delivery on macOS
        // FSEvents can exceed the first window; a genuine exclusion leak arriving
        // later must still fail this witness.
        await Task.Delay(TimeSpan.FromMilliseconds(2500));
        Assert.Equal(baselineHints, coordinator.GetSnapshot(descriptor.Id).HintCount);

        repository.Write("Fixture.App/Real.cs", """
            namespace Fixture.App;

            public sealed class Real
            {
                public int Id() => 1;
            }
            """);
        await NativeWaits.WaitUntilAsync(
            () => coordinator.GetSnapshot(descriptor.Id).HintCount > baselineHints);
    }

    [Fact]
    public async Task RootDisappearanceAndRecreation_DegradesThenRecovers()
    {
        using var repository = new NativeRepository("root-cycle");
        repository.CreateSimpleProject();
        await using var host = NativeHosts.InMemory();
        await using var coordinator = new RefreshCoordinator(host, NativeHosts.Options());
        var descriptor = NativeHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);
        await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id);

        Directory.Delete(repository.Root, recursive: true);
        await NativeWaits.WaitUntilAsync(
            () => !coordinator.GetSnapshot(descriptor.Id).IsCurrent,
            TimeSpan.FromSeconds(45),
            () => coordinator.GetSnapshot(descriptor.Id).State.ToString());

        repository.CreateSimpleProject(body: "public int Value() => 5;");
        await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id, TimeSpan.FromSeconds(60));
        Assert.True(coordinator.GetSnapshot(descriptor.Id).IsCurrent);
    }

    [Fact]
    public async Task GitCheckoutBranchSwitch_IsReconciled()
    {
        using var repository = new NativeRepository("git-checkout");
        repository.CreateSimpleProject();
        await using var host = NativeHosts.InMemory();
        await using var coordinator = new RefreshCoordinator(host, NativeHosts.Options());
        var descriptor = NativeHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);
        await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id);

        Git(repository.Root, "init -b main");
        Git(repository.Root, "config user.email test@example.invalid");
        Git(repository.Root, "config user.name Test");
        Git(repository.Root, "add .");
        Git(repository.Root, "commit -m initial");
        Git(repository.Root, "checkout -b feature");
        // Converge before capturing the baseline. Each baseline must be taken
        // while the coordinator is quiescent, so that the mutation which
        // follows it is guaranteed to produce a further publication. Capturing
        // a baseline after the mutation it is meant to observe introduces a
        // race: the coordinator may already have published that mutation, and
        // the subsequent wait for a *further* publication then times out even
        // though the system reconciled correctly.
        await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id);
        var baseline = coordinator.GetSnapshot(descriptor.Id).PublicationChangedCount;

        repository.Write("Fixture.App/Service.cs", Source("public int Value() => 5;"));
        Git(repository.Root, "commit -am change");
        // Ensure the feature revision is actually published before switching
        // back; otherwise a fast checkout can legitimately coalesce into a
        // no-op refresh and the scenario proves nothing.
        var changed = await WaitForChangeAsync(coordinator, descriptor.Id, baseline, "feature-change");

        Git(repository.Root, "checkout main");
        changed = await WaitForChangeAsync(coordinator, descriptor.Id, changed, "checkout-main");

        Git(repository.Root, "checkout feature");
        await WaitForChangeAsync(coordinator, descriptor.Id, changed, "checkout-feature");
    }

    [Fact]
    public async Task NativeOverflow_BoundedAttemptConvergesRegardlessOfOutcome()
    {
        using var repository = new NativeRepository("overflow-attempt");
        repository.CreateSimpleProject();
        await using var host = NativeHosts.InMemory();
        await using var coordinator = new RefreshCoordinator(
            host, NativeHosts.Options(watcherBufferSize: 4096));
        var descriptor = NativeHosts.Descriptor(repository);
        await coordinator.RegisterRepositoryAsync(descriptor);
        await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id);

        for (var i = 0; i < 1500; i++)
        {
            repository.Write(
                $"Fixture.App/Gen/File{i}.cs",
                $"namespace Fixture.App.Gen; public sealed class File{i} {{ public int Id() => {i}; }}");
        }

        await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id, TimeSpan.FromSeconds(120));
        var snapshot = coordinator.GetSnapshot(descriptor.Id);
        output.WriteLine(
            $"overflow-attempt: overflowCount={snapshot.OverflowCount} hints={snapshot.HintCount} " +
            $"coalesced={snapshot.CoalescedHintCount} indexingRuns={snapshot.IndexingRunCount} " +
            $"watcher={snapshot.WatcherHealth}");
        Assert.True(snapshot.IsCurrent);
        Assert.True(snapshot.IndexingRunCount < 1500);
    }

    [Fact]
    public async Task MultipleRepositories_AreQualifiedIndependently()
    {
        using var first = new NativeRepository("multi-native-a");
        using var second = new NativeRepository("multi-native-b");
        first.CreateSimpleProject();
        second.CreateSimpleProject();
        await using var host = NativeHosts.InMemory();
        await using var coordinator = new RefreshCoordinator(host, NativeHosts.Options());
        var firstDescriptor = NativeHosts.Descriptor(first, "repo:native-a");
        var secondDescriptor = NativeHosts.Descriptor(second, "repo:native-b");
        await coordinator.RegisterRepositoryAsync(firstDescriptor);
        await coordinator.RegisterRepositoryAsync(secondDescriptor);
        await NativeWaits.WaitForCurrentAsync(coordinator, firstDescriptor.Id);
        await NativeWaits.WaitForCurrentAsync(coordinator, secondDescriptor.Id);
        var secondBaseline = coordinator.GetSnapshot(secondDescriptor.Id).PublicationChangedCount;
        var changed = coordinator.GetSnapshot(firstDescriptor.Id).PublicationChangedCount;

        first.Write("Fixture.App/Service.cs", Source("public int Value() => 42;"));
        await WaitForChangeAsync(coordinator, firstDescriptor.Id, changed, "first-repository");

        Assert.Equal(
            secondBaseline,
            coordinator.GetSnapshot(secondDescriptor.Id).PublicationChangedCount);
        Assert.True(coordinator.GetSnapshot(secondDescriptor.Id).IsCurrent);
    }

    private static async Task<long> WaitForChangeAsync(
        RefreshCoordinator coordinator,
        CodeRepositoryId repositoryId,
        long previous,
        string mutation)
    {
        var started = Stopwatch.StartNew();
        await NativeWaits.WaitUntilAsync(
            () =>
            {
                var snapshot = coordinator.GetSnapshot(repositoryId);
                return snapshot.IsCurrent && snapshot.PublicationChangedCount > previous;
            },
            TimeSpan.FromSeconds(45),
            () =>
            {
                var snapshot = coordinator.GetSnapshot(repositoryId);
                return $"{mutation}: state={snapshot.State} publications={snapshot.PublicationChangedCount} " +
                    $"current={snapshot.IsCurrent} watcher={snapshot.WatcherHealth}";
            });
        var snapshot = coordinator.GetSnapshot(repositoryId);
        return snapshot.PublicationChangedCount;
    }

    private static string Source(string body) => $$"""
        namespace Fixture.App;

        public sealed class Service
        {
            {{body}}
        }
        """;

    private static void Git(string workingDirectory, string arguments)
    {
        var startInfo = new ProcessStartInfo("git", arguments)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        using var process = Process.Start(startInfo) ??
            throw new InvalidOperationException("git could not be started.");
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(
            process.ExitCode == 0,
            $"git {arguments} failed with {process.ExitCode}: {stdout} {stderr}");
    }
}
