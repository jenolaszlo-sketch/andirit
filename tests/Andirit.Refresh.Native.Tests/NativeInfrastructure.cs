using System.Diagnostics;
using Andirit.CSharp;

namespace Andirit.Refresh.Native.Tests;

internal static class NativePaths
{
    public static string WorkspaceRoot { get; } =
        Andirit.Mcp.Testing.TestRepositoryRoot.Resolve();

    public static string FixtureRoot(string name) =>
        Path.Combine(WorkspaceRoot, "fixtures", "refresh-native", $"{name}-{Guid.NewGuid():N}");
}

internal sealed class NativeRepository : IDisposable
{
    public NativeRepository(string name)
    {
        Root = NativePaths.FixtureRoot(name);
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public string Write(string relativePath, string content)
    {
        var full = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
        return full;
    }

    public void Delete(string relativePath)
    {
        var full = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(full))
            File.Delete(full);
        else if (Directory.Exists(full))
            Directory.Delete(full, recursive: true);
    }

    public void Move(string fromRelative, string toRelative)
    {
        var from = Path.Combine(Root, fromRelative.Replace('/', Path.DirectorySeparatorChar));
        var to = Path.Combine(Root, toRelative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        File.Move(from, to, overwrite: true);
    }

    public void AtomicReplace(string relativePath, string content)
    {
        var full = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        var temporary = full + ".tmp-" + Guid.NewGuid().ToString("N");
        File.WriteAllText(temporary, content);
        File.Move(temporary, full, overwrite: true);
    }

    public void CreateSimpleProject(string body = "public int Value() => 1;")
    {
        Write("Fixture.App/Fixture.App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <EnableDefaultCompileItems>true</EnableDefaultCompileItems>
              </PropertyGroup>
            </Project>
            """);
        Write("Fixture.App/Service.cs", $$"""
            namespace Fixture.App;

            public sealed class Service
            {
                {{body}}
            }
            """);
    }

    public void Dispose()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                if (Directory.Exists(Root))
                    Directory.Delete(Root, recursive: true);
                return;
            }
            catch (IOException)
            {
                Thread.Sleep(100);
            }
            catch (UnauthorizedAccessException)
            {
                Thread.Sleep(100);
            }
        }
    }
}

internal static class NativeHosts
{
    public static AndiritHost InMemory() =>
        new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .UseStore(new InMemoryCodeGraphStore())
            .Build();

    public static CodeRepositoryDescriptor Descriptor(
        NativeRepository repository,
        string id = "repo:native") =>
        new(new CodeRepositoryId(id), repository.Root);

    public static RefreshCoordinatorOptions Options(int watcherBufferSize = 64 * 1024) =>
        new()
        {
            Mode = RefreshMode.Hybrid,
            DebounceInterval = TimeSpan.FromMilliseconds(100),
            MaxCoalescingInterval = TimeSpan.FromSeconds(1),
            ReconciliationInterval = TimeSpan.FromSeconds(1),
            NotificationSafetyNetInterval = TimeSpan.FromSeconds(1),
            MaxRetries = 2,
            RetryBaseDelay = TimeSpan.FromMilliseconds(100),
            RetryMaxDelay = TimeSpan.FromMilliseconds(500),
            DisposeDrainTimeout = TimeSpan.FromSeconds(5),
            WatcherInternalBufferSize = watcherBufferSize
        };
}

internal static class NativeWaits
{
    public static async Task WaitForCurrentAsync(
        RefreshCoordinator coordinator,
        CodeRepositoryId repositoryId,
        TimeSpan? timeout = null)
    {
        await WaitUntilAsync(
            () => coordinator.GetSnapshot(repositoryId).IsCurrent,
            timeout,
            () => Describe(coordinator.GetSnapshot(repositoryId)));
    }

    public static async Task WaitUntilAsync(
        Func<bool> condition,
        TimeSpan? timeout = null,
        Func<string>? describe = null)
    {
        var limit = timeout ?? TimeSpan.FromSeconds(30);
        var started = Stopwatch.StartNew();
        while (started.Elapsed < limit)
        {
            if (condition())
                return;
            await Task.Delay(50);
        }

        if (!condition())
        {
            throw new TimeoutException(
                $"Condition not satisfied within {limit.TotalSeconds}s. {describe?.Invoke()}");
        }
    }

    /// <summary>
    /// Waits until the repository's hint count stops changing for a bounded
    /// stability window, so a caller can record a baseline that is not
    /// polluted by still-delivering notification activity. Native delivery is
    /// asynchronous and platform-dependent (macOS FSEvents coalesces and can
    /// deliver seconds after the index first reaches Current). Fails with a
    /// TimeoutException if hints never settle within the overall bound; it
    /// never discards events to manufacture success.
    /// </summary>
    internal static async Task WaitForQuiescentHintsAsync(
        RefreshCoordinator coordinator,
        CodeRepositoryId repositoryId,
        TimeSpan? stabilityWindow = null,
        TimeSpan? maxWait = null)
    {
        var stableFor = stabilityWindow ?? TimeSpan.FromMilliseconds(750);
        var limit = maxWait ?? TimeSpan.FromSeconds(10);
        var overall = Stopwatch.StartNew();
        var stableSince = Stopwatch.StartNew();
        var lastCount = coordinator.GetSnapshot(repositoryId).HintCount;
        while (overall.Elapsed < limit)
        {
            await Task.Delay(50);
            var current = coordinator.GetSnapshot(repositoryId).HintCount;
            if (current != lastCount)
            {
                lastCount = current;
                stableSince.Restart();
            }
            else if (stableSince.Elapsed >= stableFor)
            {
                return;
            }
        }

        throw new TimeoutException(
            $"Watch hints did not reach quiescence within {limit.TotalSeconds}s " +
            $"(last hint count {lastCount}).");
    }

    private static string Describe(RepositoryFreshnessSnapshot snapshot) =>
        $"state={snapshot.State} known={snapshot.KnownFreshness} watcher={snapshot.WatcherHealth} " +
        $"pending={snapshot.PendingInvalidationCount} runs={snapshot.IndexingRunCount} " +
        $"failures={snapshot.FailedRefreshCount} detail={snapshot.Detail} " +
        $"lastFailure={snapshot.LastFailure?.Kind}:{snapshot.LastFailure?.Message}";
}
