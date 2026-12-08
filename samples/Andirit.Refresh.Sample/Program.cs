using System.Diagnostics;
using Andirit;
using Andirit.CSharp;
using Andirit.Refresh;

// Andirit.Refresh sample:
//  1. opt into continuous indexing (Hybrid mode)
//  2. modify a source file
//  3. observe freshness transitions
//  4. obtain the updated graph publication
//  5. handle stale/degraded state explicitly
//  6. dispose the coordinator deterministically

var root = Path.Combine(
    Path.GetTempPath(),
    "andirit-refresh-sample",
    Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(Path.Combine(root, "Sample.App"));
File.WriteAllText(
    Path.Combine(root, "Sample.App", "Sample.App.csproj"),
    """
    <Project Sdk="Microsoft.NET.Sdk">
      <PropertyGroup>
        <TargetFramework>net10.0</TargetFramework>
        <EnableDefaultCompileItems>true</EnableDefaultCompileItems>
      </PropertyGroup>
    </Project>
    """);
var servicePath = Path.Combine(root, "Sample.App", "Service.cs");
File.WriteAllText(servicePath, Source("public int Value() => 1;"));

Console.WriteLine($"Sample repository: {root}");

await using var host = new AndiritHostBuilder()
    .AddPlugin(new CSharpCodeGraphPlugin())
    .UseStore(new InMemoryCodeGraphStore())
    .Build();

// Automatic refresh is explicit opt-in. The default mode would be Manual.
var options = new RefreshCoordinatorOptions
{
    Mode = RefreshMode.Hybrid,
    DebounceInterval = TimeSpan.FromMilliseconds(150),
    ReconciliationInterval = TimeSpan.FromSeconds(5),
    DiagnosticObserver = new ConsoleObserver()
};

await using var coordinator = new RefreshCoordinator(host, options);
var descriptor = new CodeRepositoryDescriptor(new CodeRepositoryId("sample:app"), root);

// 1. Start continuous indexing. Registration performs an authoritative
//    observation and the first publication.
var registered = await coordinator.RegisterRepositoryAsync(descriptor);
Print("after registration", registered);

// 2/3. Modify a source file and observe the freshness transition. The
//      notification is only a hint; the coordinator reconciles authoritatively.
File.WriteAllText(servicePath, Source("public int Value() => 42;"));
await WaitForCurrentAsync(coordinator, descriptor.Id);

// 4. Obtain the updated graph publication through the freshness policy.
var access = await coordinator.OpenBoundPublicationAsync(
    descriptor.Id,
    PublicationAccessPolicy.RequireCurrent);
Console.WriteLine(
    $"current publication run={access.Query.Publication.IndexRunId.Value} " +
    $"identity={access.Query.Publication.IndexIdentity.Value}");
var units = await host.Reader.GetPublishedUnitsAsync(descriptor.Id);
Console.WriteLine(
    $"published units={units.Count} nodes={units.Sum(unit => unit.Nodes.Count)}");

// 5. Handle degraded state explicitly. RequireCurrent refuses to hand out a
//    graph whose freshness cannot be established, while ReturnLastKnown still
//    returns the last good publication together with its freshness metadata.
var missingDescriptor = new CodeRepositoryDescriptor(
    new CodeRepositoryId("sample:missing"),
    Path.Combine(root, "does-not-exist"));
var missing = await coordinator.RegisterRepositoryAsync(missingDescriptor);
Print("unavailable repository", missing);
try
{
    await coordinator.OpenPublicationAsync(
        missingDescriptor.Id,
        PublicationAccessPolicy.RequireCurrent);
    Console.WriteLine("unexpected: a non-current graph was accepted");
}
catch (RepositoryNotCurrentException exception)
{
    Console.WriteLine(
        $"refused non-current graph: {exception.Snapshot.State} " +
        $"({exception.Snapshot.Detail})");
}

await coordinator.UnregisterRepositoryAsync(missingDescriptor.Id);
var lastKnown = await coordinator.OpenPublicationAsync(
    descriptor.Id,
    PublicationAccessPolicy.ReturnLastKnown);
Console.WriteLine(
    $"last-known publication returned with freshness={lastKnown.Freshness.State}");

// 6. Deterministic disposal: watchers are unsubscribed and no coordinator
//    background work survives.
await coordinator.DisposeAsync();
var health = coordinator.GetHealth();
Console.WriteLine(
    $"disposed={health.IsDisposed} registered={health.RegisteredRepositories} " +
    $"activeCycles={health.ActiveCycles}");
Console.WriteLine("sample complete.");
return 0;

static string Source(string body) => $$"""
    namespace Sample.App;

    public sealed class Service
    {
        {{body}}
    }
    """;

static void Print(string label, RepositoryFreshnessSnapshot snapshot)
{
    Console.WriteLine(
        $"{label}: state={snapshot.State} known={snapshot.KnownFreshness} " +
        $"watcher={snapshot.WatcherHealth} pending={snapshot.PendingInvalidationCount} " +
        $"runs={snapshot.IndexingRunCount} publicationChanges={snapshot.PublicationChangedCount}");
}

static async Task WaitForCurrentAsync(
    RefreshCoordinator coordinator,
    CodeRepositoryId repositoryId)
{
    var watch = Stopwatch.StartNew();
    while (watch.Elapsed < TimeSpan.FromSeconds(60))
    {
        var snapshot = coordinator.GetSnapshot(repositoryId);
        if (snapshot.IsCurrent)
        {
            Print("reconciled", snapshot);
            return;
        }

        await Task.Delay(50);
    }

    throw new TimeoutException("The sample repository did not become current.");
}

internal sealed class ConsoleObserver : IRefreshDiagnosticObserver
{
    public void OnEvent(RefreshDiagnosticEvent value)
    {
        if (value.Kind is RefreshDiagnosticKind.StateChanged
            or RefreshDiagnosticKind.CycleStarted
            or RefreshDiagnosticKind.CycleCompleted
            or RefreshDiagnosticKind.WatcherFailed
            or RefreshDiagnosticKind.RetryScheduled)
        {
            Console.WriteLine(
                $"  [{value.Kind}] state={value.State} detail={value.Detail}");
        }
    }
}


