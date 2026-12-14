// D-CC15 diagnostic probe (against the QUALIFIED installed tool payload):
// why does D:\projects\Andirit\src reconcile as Stale on the candidate build?
using Andirit;
using Andirit.Refresh;

var location = args.Length > 0 ? args[0] : @"D:\projects\Andirit\src";
var store = new InMemoryCodeGraphStore();
await using var host = new AndiritHostBuilder()
    .AddPlugin(new CSharpCodeGraphPlugin())
    .AddPlugin(new TreeSitterTypeScriptPlugin())
    .AddPlugin(new TreeSitterJavaScriptPlugin())
    .UseStore(store)
    .Build();
await using var coordinator = new RefreshCoordinator(host, timeProvider: TimeProvider.System);
var descriptor = new CodeRepositoryDescriptor(new CodeRepositoryId("probe:src-detail"), location);

var registered = await coordinator.RegisterRepositoryAsync(descriptor);
Console.WriteLine($"registered: state={registered.State} isCurrent={registered.IsCurrent}");
Console.WriteLine($"  detail={registered.Detail}");
var obs = registered.LastObservation;
Console.WriteLine($"  observation: status={obs?.Status} analysisComplete={obs?.AnalysisComplete}");

var result = await host.CheckFreshnessAsync(descriptor);
Console.WriteLine($"checkFreshness: status={result.Status} analysisComplete={result.AnalysisComplete}");

var indexState = await store.GetLatestIndexStateAsync(descriptor.Id);
Console.WriteLine($"published: analysisComplete={indexState?.AnalysisComplete}");
Console.WriteLine($"  warningCodes=[{string.Join(", ", indexState?.AnalysisWarningCodes ?? [])}]");
Console.WriteLine($"  sources={indexState?.Sources.Count}");

await coordinator.DisposeAsync();
