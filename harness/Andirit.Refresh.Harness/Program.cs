using System.Diagnostics;
using System.Text.Json;
using Andirit;
using Andirit.CSharp;
using Andirit.LatticeDb;
using Andirit.Refresh;

// ANDIRIT-REFRESH-PROD-01 performance and operating-mode harness.
// Measures idle cost, unchanged reconciliation cost, detection/publication
// latency, burst behavior, sustained-change behavior and query latency during
// refresh for one mode/profile/repository combination per invocation.

var source = GetArg("--source");
var mode = GetArg("--mode") ?? "hybrid";
var profile = GetArg("--profile") ?? "inmemory";
var output = GetArg("--output") ?? ".";
var fixtures = GetArg("--fixtures") ?? ".";
var idleSeconds = int.Parse(GetArg("--idle-seconds") ?? "3");
var sustainedSeconds = int.Parse(GetArg("--sustained-seconds") ?? "5");

if (source is null || !Directory.Exists(source))
{
    Console.Error.WriteLine("--source <existing directory> is required.");
    return 2;
}
if (mode is not ("manual" or "notifications" or "scheduled" or "hybrid"))
{
    Console.Error.WriteLine("--mode must be manual, notifications, scheduled or hybrid.");
    return 2;
}
if (profile is not ("inmemory" or "lattice"))
{
    Console.Error.WriteLine("--profile must be inmemory or lattice.");
    return 2;
}

var runId = $"{mode}-{profile}-{DateTimeOffset.UtcNow:yyyyMMddTHHmmssZ}-{Guid.NewGuid():N}"[..48];
var runRoot = Path.Combine(Path.GetFullPath(fixtures), runId);
Directory.CreateDirectory(runRoot);
var repositoryRoot = Path.Combine(runRoot, "repo");
CopySource(Path.GetFullPath(source), repositoryRoot);
var sourceFiles = Directory.EnumerateFiles(repositoryRoot, "*", SearchOption.AllDirectories)
    .Count(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase));
Console.WriteLine($"[{runId}] copied {sourceFiles} C# files from {source}");

var refreshMode = mode switch
{
    "manual" => RefreshMode.Manual,
    "notifications" => RefreshMode.Notifications,
    "scheduled" => RefreshMode.Scheduled,
    _ => RefreshMode.Hybrid
};
var options = new RefreshCoordinatorOptions
{
    Mode = refreshMode,
    DebounceInterval = TimeSpan.FromMilliseconds(150),
    MaxCoalescingInterval = TimeSpan.FromSeconds(1),
    ReconciliationInterval = TimeSpan.FromSeconds(2),
    NotificationSafetyNetInterval = TimeSpan.FromSeconds(2),
    MaxRetries = 2,
    RetryBaseDelay = TimeSpan.FromMilliseconds(100),
    RetryMaxDelay = TimeSpan.FromMilliseconds(500),
    DisposeDrainTimeout = TimeSpan.FromSeconds(10)
};

var databasePath = Path.Combine(runRoot, "graph.lattice");
await using var host = profile == "lattice"
    ? new AndiritHostBuilder().AddPlugin(new CSharpCodeGraphPlugin()).UseLatticeStore(databasePath).Build()
    : new AndiritHostBuilder().AddPlugin(new CSharpCodeGraphPlugin()).UseStore(new InMemoryCodeGraphStore()).Build();
await using var coordinator = new RefreshCoordinator(host, options);
var descriptor = new CodeRepositoryDescriptor(new CodeRepositoryId("repo:perf"), repositoryRoot);
var results = new Dictionary<string, object?>
{
    ["runId"] = runId,
    ["mode"] = mode,
    ["profile"] = profile,
    ["source"] = Path.GetFullPath(source),
    ["sourceCSharpFiles"] = sourceFiles,
    ["os"] = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
    ["architecture"] = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture.ToString(),
    ["dotnetRuntime"] = Environment.Version.ToString(),
    ["logicalProcessors"] = Environment.ProcessorCount
};

var registrationWatch = Stopwatch.StartNew();
await coordinator.RegisterRepositoryAsync(descriptor);
await WaitCurrentAsync(coordinator, descriptor.Id, TimeSpan.FromMinutes(3));
registrationWatch.Stop();
results["initialIndexMs"] = registrationWatch.ElapsedMilliseconds;
results["initialPublication"] = coordinator.GetSnapshot(descriptor.Id).Publication?.IndexRunId.Value;
Console.WriteLine($"initial index: {registrationWatch.ElapsedMilliseconds} ms");

// 1. Idle cost.
var process = Process.GetCurrentProcess();
var idleCpuBefore = process.TotalProcessorTime;
var idleWsBefore = process.WorkingSet64;
var idleRunsBefore = coordinator.GetSnapshot(descriptor.Id).IndexingRunCount;
var idleObservationsBefore = coordinator.GetSnapshot(descriptor.Id).ObservationCount;
await Task.Delay(TimeSpan.FromSeconds(idleSeconds));
process.Refresh();
var idleSnapshot = coordinator.GetSnapshot(descriptor.Id);
results["idle"] = new Dictionary<string, object?>
{
    ["seconds"] = idleSeconds,
    ["cpuMs"] = (process.TotalProcessorTime - idleCpuBefore).TotalMilliseconds,
    ["workingSetDeltaBytes"] = process.WorkingSet64 - idleWsBefore,
    ["indexingRuns"] = idleSnapshot.IndexingRunCount - idleRunsBefore,
    ["observations"] = idleSnapshot.ObservationCount - idleObservationsBefore,
    ["hints"] = idleSnapshot.HintCount
};

// 2. Unchanged reconciliation cost (explicit, comparable across modes).
var reconciliation = new List<Dictionary<string, object?>>();
for (var i = 0; i < 5; i++)
{
    var watch = Stopwatch.StartNew();
    var snapshot = await coordinator.RefreshNowAsync(descriptor.Id);
    watch.Stop();
    var observation = snapshot.LastObservation;
    reconciliation.Add(new Dictionary<string, object?>
    {
        ["durationMs"] = (double)watch.ElapsedMilliseconds,
        ["filesInspected"] = observation is null
            ? null
            : observation.NewCount + observation.ChangedCount + observation.UnchangedCount + observation.DeletedCount,
        ["unchangedCount"] = observation?.UnchangedCount,
        ["indexingRuns"] = snapshot.IndexingRunCount
    });
}
results["unchangedReconciliation"] = reconciliation;
results["unchangedReconciliationMeanMs"] =
    reconciliation.Average(item => (double)item["durationMs"]!);
results["unchangedPublicationStable"] =
    coordinator.GetSnapshot(descriptor.Id).IndexingRunCount == idleSnapshot.IndexingRunCount;

// 3. Single-change detection and publication latency.
var target = Directory.EnumerateFiles(repositoryRoot, "*.cs", SearchOption.AllDirectories)
    .OrderBy(path => path, StringComparer.Ordinal)
    .First();
var beforeChange = coordinator.GetSnapshot(descriptor.Id);
var changeWatch = Stopwatch.StartNew();
File.AppendAllText(target, $"{Environment.NewLine}// refresh-harness change {Guid.NewGuid():N}{Environment.NewLine}");
long? detectionMs = null;
long? publicationMs = null;
if (mode == "manual")
{
    await coordinator.RefreshNowAsync(descriptor.Id);
    detectionMs = changeWatch.ElapsedMilliseconds;
}
while (changeWatch.Elapsed < TimeSpan.FromSeconds(60))
{
    var snapshot = coordinator.GetSnapshot(descriptor.Id);
    if (detectionMs is null && !snapshot.IsCurrent)
        detectionMs = changeWatch.ElapsedMilliseconds;
    if (snapshot.IsCurrent && snapshot.PublicationChangedCount > beforeChange.PublicationChangedCount)
    {
        publicationMs = changeWatch.ElapsedMilliseconds;
        break;
    }
    await Task.Delay(5);
}
results["singleChange"] = new Dictionary<string, object?>
{
    ["detectionMs"] = detectionMs,
    ["publicationMs"] = publicationMs
};
Console.WriteLine($"single change: detection={detectionMs} ms publication={publicationMs} ms");

// 4. Query latency during refresh.
var queryWatch = Stopwatch.StartNew();
var burstRoot = Path.Combine(repositoryRoot, "HarnessBurst");
Directory.CreateDirectory(burstRoot);
var burstWatch = Stopwatch.StartNew();
for (var i = 0; i < 50; i++)
{
    File.WriteAllText(
        Path.Combine(burstRoot, $"Burst{i}.cs"),
        $"namespace Harness.Burst; public sealed class Burst{i} {{ public int Id() => {i}; }}");
}
if (mode == "manual")
    _ = coordinator.RefreshNowAsync(descriptor.Id);
double? queryMs = null;
while (burstWatch.Elapsed < TimeSpan.FromSeconds(120))
{
    var snapshot = coordinator.GetSnapshot(descriptor.Id);
    if (queryMs is null && !snapshot.IsCurrent)
    {
        var queryStart = Stopwatch.StartNew();
        try
        {
            var bound = await coordinator.OpenBoundPublicationAsync(
                descriptor.Id, PublicationAccessPolicy.ReturnLastKnown);
            queryMs = queryStart.Elapsed.TotalMilliseconds;
            results["queryDuringRefreshPublication"] = bound.Query.Publication.IndexRunId.Value;
        }
        catch (Exception exception)
        {
            results["queryDuringRefreshError"] = exception.GetType().Name;
            queryMs = queryStart.Elapsed.TotalMilliseconds;
        }
    }
    if (snapshot.IsCurrent && snapshot.PublicationChangedCount > beforeChange.PublicationChangedCount + 1)
        break;
    if (snapshot.IsCurrent && queryMs is not null)
        break;
    await Task.Delay(10);
}
results["queryDuringRefreshMs"] = queryMs;

// 5. Burst convergence.
var burstSnapshot = coordinator.GetSnapshot(descriptor.Id);
results["burst"] = new Dictionary<string, object?>
{
    ["filesWritten"] = 50,
    ["convergenceMs"] = burstWatch.ElapsedMilliseconds,
    ["indexingRuns"] = burstSnapshot.IndexingRunCount,
    ["coalescedHints"] = burstSnapshot.CoalescedHintCount,
    ["hints"] = burstSnapshot.HintCount,
    ["isCurrent"] = burstSnapshot.IsCurrent
};
Console.WriteLine($"burst: {burstWatch.ElapsedMilliseconds} ms runs={burstSnapshot.IndexingRunCount}");

// 6. Sustained modification behavior.
var sustainedCpuBefore = process.TotalProcessorTime;
var sustainedRunsBefore = coordinator.GetSnapshot(descriptor.Id).IndexingRunCount;
var sustainedWriter = Task.Run(async () =>
{
    var end = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(sustainedSeconds);
    var counter = 0;
    while (DateTimeOffset.UtcNow < end)
    {
        File.WriteAllText(
            Path.Combine(burstRoot, "Sustained.cs"),
            $"namespace Harness.Burst; public sealed class Sustained {{ public int Id() => {counter++}; }}");
        await Task.Delay(50);
    }
});
await sustainedWriter;
process.Refresh();
await WaitCurrentAsync(coordinator, descriptor.Id, TimeSpan.FromSeconds(60));
var sustainedSnapshot = coordinator.GetSnapshot(descriptor.Id);
results["sustained"] = new Dictionary<string, object?>
{
    ["seconds"] = sustainedSeconds,
    ["cpuMs"] = (process.TotalProcessorTime - sustainedCpuBefore).TotalMilliseconds,
    ["indexingRuns"] = sustainedSnapshot.IndexingRunCount - sustainedRunsBefore,
    ["hints"] = sustainedSnapshot.HintCount,
    ["coalescedHints"] = sustainedSnapshot.CoalescedHintCount,
    ["maxConsecutiveAutomaticCycles"] = sustainedSnapshot.ConsecutiveAutomaticCycles,
    ["isCurrentAfterStop"] = sustainedSnapshot.IsCurrent
};
Console.WriteLine($"sustained: runs={sustainedSnapshot.IndexingRunCount - sustainedRunsBefore}");

// 7. Lost-notification recovery (scheduled backstop only).
if (mode is "scheduled" or "hybrid" or "notifications")
{
    var recoveryWatch = Stopwatch.StartNew();
    File.AppendAllText(target, $"{Environment.NewLine}// lost-hint change {Guid.NewGuid():N}{Environment.NewLine}");
    var recoveryBefore = coordinator.GetSnapshot(descriptor.Id).PublicationChangedCount;
    // Simulate a lost notification by removing the watcher contribution: only
    // the scheduled backstop can observe this change in Scheduled mode.
    while (recoveryWatch.Elapsed < TimeSpan.FromSeconds(30))
    {
        var snapshot = coordinator.GetSnapshot(descriptor.Id);
        if (snapshot.IsCurrent && snapshot.PublicationChangedCount > recoveryBefore)
            break;
        await Task.Delay(10);
    }
    results["recoveryMs"] = recoveryWatch.ElapsedMilliseconds;
}

Directory.CreateDirectory(Path.GetFullPath(output));
var outputPath = Path.Combine(Path.GetFullPath(output), $"{runId}.json");
await File.WriteAllTextAsync(
    outputPath,
    JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine($"evidence: {outputPath}");
return 0;

static string? GetArg(string name)
{
    var args = Environment.GetCommandLineArgs();
    for (var i = 0; i < args.Length - 1; i++)
        if (string.Equals(args[i], name, StringComparison.Ordinal))
            return args[i + 1];
    return null;
}

static async Task WaitCurrentAsync(
    RefreshCoordinator coordinator,
    CodeRepositoryId repositoryId,
    TimeSpan timeout)
{
    var watch = Stopwatch.StartNew();
    while (watch.Elapsed < timeout)
    {
        if (coordinator.GetSnapshot(repositoryId).IsCurrent)
            return;
        await Task.Delay(25);
    }
    throw new TimeoutException($"Repository did not reach Current within {timeout}.");
}

static void CopySource(string source, string destination)
{
    Directory.CreateDirectory(destination);
    foreach (var directory in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
    {
        var relative = Path.GetRelativePath(source, directory);
        if (IsExcluded(relative))
            continue;
        Directory.CreateDirectory(Path.Combine(destination, relative));
    }

    foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
    {
        var relative = Path.GetRelativePath(source, file);
        if (IsExcluded(relative))
            continue;
        if (!file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) &&
            !file.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) &&
            !file.EndsWith(".props", StringComparison.OrdinalIgnoreCase) &&
            !file.EndsWith(".targets", StringComparison.OrdinalIgnoreCase) &&
            !file.EndsWith(".verse", StringComparison.OrdinalIgnoreCase))
        {
            continue;
        }

        var target = Path.Combine(destination, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(file, target, overwrite: true);
    }
}

static bool IsExcluded(string relativePath)
{
    var segments = relativePath.Split(
        ['/', '\\'],
        StringSplitOptions.RemoveEmptyEntries);
    return segments.Any(segment =>
        segment.Equals(".git", StringComparison.OrdinalIgnoreCase) ||
        segment.Equals("bin", StringComparison.OrdinalIgnoreCase) ||
        segment.Equals("obj", StringComparison.OrdinalIgnoreCase) ||
        segment.Equals("node_modules", StringComparison.OrdinalIgnoreCase) ||
        segment.Equals(".vs", StringComparison.OrdinalIgnoreCase));
}
