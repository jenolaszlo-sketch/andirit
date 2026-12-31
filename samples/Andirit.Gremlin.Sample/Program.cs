using Andirit;
using Andirit.CSharp;
using Andirit.Gremlin.InMemory;
using Andirit.Refresh;

// ANDIRIT-GSI-01 owner demo: the real production RefreshCoordinator and
// CSharpCodeGraphPlugin over the provider-neutral GremlinSharp InMemory store.
// The InMemory reference backend is volatile (process-local) and is not a
// substitute for durable storage.

var workspace = Arg(args, "--workspace") ?? Path.Combine(
    Path.GetTempPath(), "andirit-gremlin-sample", Guid.NewGuid().ToString("N"));
var fixture = Path.Combine(workspace, "fixture");
Directory.CreateDirectory(fixture);
WriteFixture(fixture);

Console.WriteLine($"Runtime: {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
Console.WriteLine($"Workspace: {workspace}");

using var store = new GremlinInMemoryGraphStore();
await using var host = new AndiritHostBuilder()
    .AddPlugin(new CSharpCodeGraphPlugin())
    .UseStore(store)
    .Build();
var options = new RefreshCoordinatorOptions
{
    Mode = RefreshMode.Manual,
    RefreshOnRegistration = true,
    WaitForRegistrationRefresh = true,
    MaxRetries = 0,
    RetryBaseDelay = TimeSpan.Zero,
    RetryMaxDelay = TimeSpan.Zero,
    DisposeDrainTimeout = TimeSpan.FromSeconds(5)
};
await using var coordinator = new RefreshCoordinator(host, options);
var repositoryId = new CodeRepositoryId("repo:andirit-gremlin-sample");
var descriptor = new CodeRepositoryDescriptor(repositoryId, fixture);

var initial = await coordinator.RegisterRepositoryAsync(descriptor);
var initialUnits = await host.Reader.GetPublishedUnitsAsync(repositoryId);
var initialNodes = initialUnits.Sum(unit => unit.Nodes.Count);
var initialEdges = initialUnits.Sum(unit => unit.Edges.Count);
Console.WriteLine(
    $"Initial: state={initial.State} current={initial.IsCurrent} " +
    $"publication={initial.Publication?.IndexRunId.Value} units={initialUnits.Count} " +
    $"nodes={initialNodes} edges={initialEdges}");

var add = await host.Queries.ResolveSymbolsAsync(repositoryId, ["Fixture.App.Calculator"]);
Console.WriteLine($"Query Calculator: {string.Join(", ", add.Keys)}");

File.WriteAllText(Path.Combine(fixture, "Fixture.App", "Calculator.cs"), """
    namespace Fixture.App;

    public sealed class Calculator
    {
        public int Add(int a, int b) => a + b;

        public int Subtract(int a, int b) => a - b;

        public int Power(int a, int b) => (int)Math.Pow(a, b);

        public double Divide(double a, double b) => b != 0 ? a / b : double.NaN;
    }
    """);
File.WriteAllText(Path.Combine(fixture, "Fixture.App", "Program.cs"), """
    using Fixture.Lib;

    namespace Fixture.App;

    public sealed class Program
    {
        public static void Main()
        {
            var calc = new Calculator();
            var sum = calc.Add(1, 2);
            var diff = calc.Subtract(10, 3);
            var power = calc.Power(2, 5);
            var quotient = calc.Divide(20, 4);
            var helper = new Helper();
            var helperSum = helper.Add(1L, 2L);
            var widget = new Widget();
            var size = widget.Size();
        }
    }
    """);

var freshness = await host.CheckFreshnessAsync(descriptor);
var edited = await coordinator.RefreshNowAsync(repositoryId);
var metrics = store.Store.LastCommitMetrics;
Console.WriteLine(
    $"Freshness before refresh: status={freshness.Status} changed={freshness.ChangedCount} unchanged={freshness.UnchangedCount}");
Console.WriteLine(
    $"Edit refresh: state={edited.State} current={edited.IsCurrent} " +
    $"publication={edited.Publication?.IndexRunId.Value} " +
    $"mutations={metrics.TotalElementMutations} " +
    $"nodes=+{metrics.NodesAdded}/-{metrics.NodesDropped} edges=+{metrics.EdgesAdded}/-{metrics.EdgesDropped}");
var power = await store.FindNodesByNamePatternAsync(repositoryId, "Power");
var multiply = await store.FindNodesByNamePatternAsync(repositoryId, "Multiply");
Console.WriteLine($"Query Power={power.Candidates.Count} Multiply={multiply.Candidates.Count}");
Console.WriteLine($"Provider={store.Store.ProviderId} token={store.CurrentPublicationToken} sample complete.");
return 0;

static string? Arg(string[] arguments, string name)
{
    for (var index = 0; index + 1 < arguments.Length; index++)
        if (arguments[index] == name) return arguments[index + 1];
    return null;
}

static void WriteFixture(string root)
{
    Directory.CreateDirectory(Path.Combine(root, "Fixture.App"));
    Directory.CreateDirectory(Path.Combine(root, "Fixture.Lib"));
    File.WriteAllText(Path.Combine(root, "Fixture.App", "Fixture.App.csproj"), """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <EnableDefaultCompileItems>true</EnableDefaultCompileItems>
            <Nullable>enable</Nullable>
            <ImplicitUsings>enable</ImplicitUsings>
          </PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="..\Fixture.Lib\Fixture.Lib.csproj" />
          </ItemGroup>
        </Project>
        """);
    File.WriteAllText(Path.Combine(root, "Fixture.Lib", "Fixture.Lib.csproj"), """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <EnableDefaultCompileItems>true</EnableDefaultCompileItems>
            <Nullable>enable</Nullable>
            <ImplicitUsings>enable</ImplicitUsings>
          </PropertyGroup>
        </Project>
        """);
    File.WriteAllText(Path.Combine(root, "Fixture.App", "Calculator.cs"), """
        namespace Fixture.App;

        public sealed class Calculator
        {
            public int Add(int a, int b) => a + b;

            public int Subtract(int a, int b) => a - b;

            public int Multiply(int a, int b) => a * b;

            public double Divide(double a, double b) => b != 0 ? a / b : double.NaN;
        }
        """);
    File.WriteAllText(Path.Combine(root, "Fixture.App", "Helper.cs"), """
        namespace Fixture.App;

        public sealed class Helper
        {
            public int Add(int a, int b) => a + b;

            public long Add(long a, long b) => a + b;

            public double Add(double a, double b) => a + b;
        }
        """);
    File.WriteAllText(Path.Combine(root, "Fixture.App", "Program.cs"), """
        using Fixture.Lib;

        namespace Fixture.App;

        public sealed class Program
        {
            public static void Main()
            {
                var calc = new Calculator();
                var sum = calc.Add(1, 2);
                var diff = calc.Subtract(10, 3);
                var product = calc.Multiply(4, 5);
                var quotient = calc.Divide(20, 4);
                var helper = new Helper();
                var helperSum = helper.Add(1L, 2L);
                var widget = new Widget();
                var size = widget.Size();
            }
        }
        """);
    File.WriteAllText(Path.Combine(root, "Fixture.Lib", "Widget.cs"), """
        namespace Fixture.Lib;

        public sealed class Widget
        {
            public int Size() => 1;
        }
        """);
}
