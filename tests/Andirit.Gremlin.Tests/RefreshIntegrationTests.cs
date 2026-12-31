using Andirit;
using Andirit.CSharp;
using Andirit.Gremlin.InMemory;
using Andirit.Refresh;
using GremlinSharp;

namespace Andirit.Gremlin.Tests;

public sealed class RefreshIntegrationTests
{
    private static readonly CodeRepositoryId RepositoryId = new("repo:gremlin-tests");

    [Fact]
    public async Task InitialIndex_IncrementalEdit_CrossFile_NoOpAndRename_PreserveIdentityAndMatchOracle()
    {
        var fixture = CreateFixture();
        try
        {
            using var store = new GremlinInMemoryGraphStore();
            await using var host = new AndiritHostBuilder()
                .AddPlugin(new CSharpCodeGraphPlugin())
                .UseStore(store)
                .Build();
            await using var coordinator = new RefreshCoordinator(host, Options());
            var descriptor = new CodeRepositoryDescriptor(RepositoryId, fixture);

            var initial = await coordinator.RegisterRepositoryAsync(descriptor);
            Assert.True(initial.IsCurrent);
            Assert.Equal(RepositoryRefreshState.Current, initial.State);
            var initialPublication = Assert.IsType<CodeGraphPublication>(initial.Publication);
            var initialContent = Capture(store);
            var initialMap = ElementMap(store);
            var initialUnits = await store.GetPublishedUnitsAsync(RepositoryId);
            Assert.Equal(2, initialUnits.Count);
            Assert.True(initialContent.Nodes.Count > 20 && initialContent.Edges.Count > 20);
            await AssertOracleAsync(fixture, initialContent);

            var query = await store.FindNodesByQualifiedNameWithProvenanceAsync(
                RepositoryId, "Fixture.App.Calculator");
            Assert.NotNull(query);
            Assert.Equal(initialPublication, query!.Publication);
            Assert.NotEmpty(query.Result);
            Assert.All(query.Provenance, provenance => Assert.NotEmpty(provenance.Contributors));

            var helperNodeIds = initialContent.Nodes
                .Where(node => node.QualifiedName?.Contains("Helper", StringComparison.OrdinalIgnoreCase) ?? false)
                .Select(node => node.Id)
                .ToList();
            var helperIdSet = helperNodeIds.ToHashSet(StringComparer.Ordinal);
            var helperEdgeIds = initialContent.Edges
                .Where(edge => helperIdSet.Contains(edge.SourceId) && helperIdSet.Contains(edge.TargetId))
                .Select(edge => edge.Id)
                .ToList();
            Assert.NotEmpty(helperNodeIds);
            Assert.NotEmpty(helperEdgeIds);
            var multiplyId = FindNode(initialContent, "Multiply", "Calculator").Id;
            var calcAddId = FindNode(initialContent, "Add", "Fixture.App.Calculator").Id;
            var programMainId = FindNode(initialContent, "Main", "Program").Id;
            var initialTotalFacts = initialContent.Nodes.Count + initialContent.Declarations.Count + initialContent.Edges.Count;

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
            Assert.Equal(CodeFreshnessStatus.Stale, freshness.Status);
            Assert.Equal(2, freshness.ChangedCount);
            Assert.True(freshness.UnchangedCount >= 3);

            var edited = await coordinator.RefreshNowAsync(RepositoryId);
            Assert.True(edited.IsCurrent);
            Assert.NotEqual(initialPublication, edited.Publication);
            Assert.Equal(2, edited.PublicationChangedCount);
            var editMetrics = store.Store.LastCommitMetrics;
            var editEvents = store.Store.LastMutationEvents;
            var editedContent = Capture(store);
            var editedMap = ElementMap(store);

            Assert.True(editMetrics.NodesAdded > 0 && editMetrics.NodesDropped > 0);
            Assert.True(editMetrics.EdgesAdded > 0 && editMetrics.EdgesDropped > 0);
            Assert.True(editMetrics.TotalElementMutations < initialTotalFacts);
            Assert.DoesNotContain(editEvents, evt => evt.FactId is not null && helperNodeIds.Contains(evt.FactId));
            Assert.DoesNotContain(editEvents, evt => evt.FactId is not null && helperEdgeIds.Contains(evt.FactId));
            Assert.Null(FindNodeOrDefault(editedContent, "Multiply"));
            Assert.NotNull(FindNodeOrDefault(editedContent, "Power"));
            Assert.Null(await store.GetNodeAsync(RepositoryId, new CodeNodeId(multiplyId)));
            Assert.DoesNotContain(editedContent.Edges, edge => edge.Id == FindEdgeId(initialContent, programMainId, multiplyId));
            Assert.NotNull(FindEdgeTargetingName(editedContent, programMainId, "Power"));
            Assert.All(helperNodeIds, id =>
            {
                Assert.True(editedMap.ContainsKey("V:" + id));
                Assert.Equal(initialMap["V:" + id], editedMap["V:" + id]);
            });
            Assert.All(helperEdgeIds, id =>
            {
                Assert.True(editedMap.ContainsKey("E:" + id));
                Assert.Equal(initialMap["E:" + id], editedMap["E:" + id]);
            });
            Assert.Equal(initialMap["V:" + calcAddId], editedMap["V:" + calcAddId]);
            await AssertOracleAsync(fixture, editedContent);

            // Cross-file effect: referenced signature changes, consuming file untouched.
            var programBefore = editedContent.Nodes
                .Where(node => node.QualifiedName?.Contains("Program", StringComparison.OrdinalIgnoreCase) ?? false)
                .Select(node => node.Id)
                .ToArray();
            var oldAddId = FindNode(editedContent, "Add", "Calculator").Id;
            var programMain = FindNode(editedContent, "Main", "Program");
            var staleCrossEdge = FindEdgeId(editedContent, programMain.Id, oldAddId);
            File.WriteAllText(Path.Combine(fixture, "Fixture.App", "Calculator.cs"), """
                namespace Fixture.App;

                public sealed class Calculator
                {
                    public int Add(int a, int b, int c) => a + b + c;

                    public int Subtract(int a, int b) => a - b;

                    public int Power(int a, int b) => (int)Math.Pow(a, b);

                    public double Divide(double a, double b) => b != 0 ? a / b : double.NaN;
                }
                """);
            var crossFreshness = await host.CheckFreshnessAsync(descriptor);
            Assert.Equal(CodeFreshnessStatus.Stale, crossFreshness.Status);
            Assert.Equal(1, crossFreshness.ChangedCount);
            var cross = await coordinator.RefreshNowAsync(RepositoryId);
            Assert.True(cross.IsCurrent);
            var crossContent = Capture(store);
            var crossMap = ElementMap(store);
            var crossEvents = store.Store.LastMutationEvents;
            Assert.DoesNotContain(crossContent.Nodes, node => node.Id == oldAddId);
            Assert.DoesNotContain(crossContent.Edges, edge => edge.Id == staleCrossEdge);
            Assert.All(programBefore, id =>
            {
                Assert.True(crossMap.ContainsKey("V:" + id));
                Assert.Equal(editedMap["V:" + id], crossMap["V:" + id]);
                Assert.DoesNotContain(crossEvents, evt => evt.FactId == id);
            });
            await AssertOracleAsync(fixture, crossContent);

            // No-op refresh and idempotent completion.
            var tokenBeforeNoop = store.CurrentPublicationToken;
            var runCountBeforeNoop = cross.IndexingRunCount;
            var noop = await coordinator.RefreshNowAsync(RepositoryId);
            Assert.True(noop.IsCurrent);
            Assert.Equal(cross.Publication, noop.Publication);
            Assert.Equal(runCountBeforeNoop, noop.IndexingRunCount);
            Assert.Equal(tokenBeforeNoop, store.CurrentPublicationToken);
            var completedRun = await store.GetIndexRunAsync(RepositoryId, cross.Publication!.IndexRunId);
            var completedState = await store.GetLatestIndexStateAsync(RepositoryId);
            await store.CompleteIndexRunAsync(completedRun!, completedState!);
            Assert.Equal(GraphCommitMetrics.Empty, store.Store.LastCommitMetrics);
            Assert.Equal(tokenBeforeNoop, store.CurrentPublicationToken);
            AssertNoDuplicates(store);

            // Rename a source file with a cross-file dependency.
            var beforeRename = Capture(store);
            var beforeRenameMap = ElementMap(store);
            var widgetId = FindNode(beforeRename, "Widget", "Fixture.Lib").Id;
            var sizeNode = FindNode(beforeRename, "Size", "Fixture.Lib");
            var crossCallEdge = FindEdgeId(beforeRename, FindNode(beforeRename, "Main", "Program").Id, sizeNode.Id);
            File.Move(
                Path.Combine(fixture, "Fixture.Lib", "Widget.cs"),
                Path.Combine(fixture, "Fixture.Lib", "Instrument.cs"));
            var renamed = await coordinator.RefreshNowAsync(RepositoryId);
            Assert.True(renamed.IsCurrent);
            Assert.NotEqual(noop.Publication, renamed.Publication);
            var renameContent = Capture(store);
            var renameMap = ElementMap(store);
            Assert.Null(renameContent.Nodes.FirstOrDefault(node => node.Kind == "file" && node.Name == "Widget.cs"));
            Assert.NotNull(renameContent.Nodes.FirstOrDefault(node => node.Kind == "file" && node.Name == "Instrument.cs"));
            Assert.Contains(renameContent.Nodes, node => node.Id == widgetId);
            Assert.Equal(beforeRenameMap["V:" + widgetId], renameMap["V:" + widgetId]);
            Assert.Contains(renameContent.Edges, edge => edge.Id == crossCallEdge);
            Assert.Equal(beforeRenameMap["E:" + crossCallEdge], renameMap["E:" + crossCallEdge]);
            await AssertOracleAsync(fixture, renameContent);
        }
        finally
        {
            TryDelete(fixture);
        }
    }

    [Fact]
    public async Task FailureInsidePublicationUnit_IsAtomic_ReaderIsolated_AndRecovers()
    {
        var fixture = CreateFixture();
        try
        {
            using var store = new GremlinInMemoryGraphStore();
            await using var host = new AndiritHostBuilder()
                .AddPlugin(new CSharpCodeGraphPlugin())
                .UseStore(store)
                .Build();
            await using var coordinator = new RefreshCoordinator(host, Options());
            var descriptor = new CodeRepositoryDescriptor(RepositoryId, fixture);
            var initial = await coordinator.RegisterRepositoryAsync(descriptor);
            Assert.True(initial.IsCurrent);
            var beforePublication = initial.Publication!;
            var beforeContent = Capture(store);

            File.WriteAllText(Path.Combine(fixture, "Fixture.App", "Calculator.cs"), """
                namespace Fixture.App;

                public sealed class Calculator
                {
                    public int Add(int a, int b) => a + b;

                    public int Negate(int a) => -a;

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
                        var n = calc.Negate(3);
                        var power = calc.Power(2, 5);
                        var quotient = calc.Divide(20, 4);
                        var widget = new Widget();
                        var size = widget.Size();
                    }
                }
                """);

            var hooks = 0;
            var witnessOld = false;
            var witnessTokenStable = false;
            store.Store.MutationHook = evt =>
            {
                hooks++;
                if (hooks == 3)
                {
                    using var witness = store.Provider.OpenSnapshot();
                    var witnessPublication = store.GetLatestPublicationAsync(RepositoryId).GetAwaiter().GetResult();
                    var witnessContent = GraphContent.FromProviderSnapshot(witness, RepositoryId.Value);
                    witnessOld = witnessPublication == beforePublication &&
                        witnessContent.Nodes.All(node => node.Name != "Negate") &&
                        witnessContent.CanonicalJson() == beforeContent.CanonicalJson();
                    witnessTokenStable = witness.Token == store.CurrentPublicationToken;
                    throw new InvalidOperationException("deterministic failure after 3 applied mutations");
                }
            };
            var failed = await coordinator.RefreshNowAsync(RepositoryId);
            store.Store.MutationHook = null;
            Assert.False(failed.IsCurrent);
            Assert.True(failed.State is RepositoryRefreshState.Degraded or RepositoryRefreshState.Stale);
            Assert.NotNull(failed.LastFailure);
            Assert.Equal(1, failed.FailedRefreshCount);
            Assert.Equal(3, hooks);
            Assert.True(witnessOld);
            Assert.True(witnessTokenStable);

            await Assert.ThrowsAsync<RepositoryNotCurrentException>(async () =>
                await coordinator.OpenPublicationAsync(RepositoryId, PublicationAccessPolicy.RequireCurrent));
            var lastKnown = await coordinator.OpenPublicationAsync(RepositoryId, PublicationAccessPolicy.ReturnLastKnown);
            Assert.Equal(beforePublication, lastKnown.Publication);
            Assert.False(lastKnown.Freshness.IsCurrent);
            Assert.Equal(beforePublication, await store.GetLatestPublicationAsync(RepositoryId));
            Assert.Equal(beforePublication.IndexRunId, (await store.GetLatestIndexStateAsync(RepositoryId))?.IndexRunId);
            Assert.Equal(beforeContent.CanonicalJson(), Capture(store).CanonicalJson());

            var recovered = await coordinator.RefreshNowAsync(RepositoryId);
            Assert.True(recovered.IsCurrent);
            Assert.NotEqual(beforePublication, recovered.Publication);
            Assert.Equal(1, recovered.FailedRefreshCount);
            var recoveredContent = Capture(store);
            Assert.NotNull(FindNodeOrDefault(recoveredContent, "Negate"));
            Assert.Null(FindNodeOrDefault(recoveredContent, "Subtract"));
            Assert.True(store.Store.LastCommitMetrics.NodesAdded > 0);
            Assert.True(store.Store.LastCommitMetrics.NodesDropped > 0);
            await AssertOracleAsync(fixture, recoveredContent);
            AssertNoDuplicates(store);
        }
        finally
        {
            TryDelete(fixture);
        }
    }

    [Fact]
    public async Task CancellationInsidePublicationUnit_DoesNotPublish_AndRecovers()
    {
        var fixture = CreateFixture();
        try
        {
            using var store = new GremlinInMemoryGraphStore();
            await using var host = new AndiritHostBuilder()
                .AddPlugin(new CSharpCodeGraphPlugin())
                .UseStore(store)
                .Build();
            await using var coordinator = new RefreshCoordinator(host, Options());
            var descriptor = new CodeRepositoryDescriptor(RepositoryId, fixture);
            var initial = await coordinator.RegisterRepositoryAsync(descriptor);
            Assert.True(initial.IsCurrent);
            var beforePublication = initial.Publication!;
            var beforeContent = Capture(store);

            File.WriteAllText(Path.Combine(fixture, "Fixture.App", "Helper.cs"), """
                namespace Fixture.App;

                public sealed class Helper
                {
                    public int Add(int a, int b) => a + b;

                    public long Add(long a, long b) => a + b;

                    public double Add(double a, double b) => a + b;

                    public int Product(int a, int b) => a * b;
                }
                """);

            using var cts = new CancellationTokenSource();
            var hooks = 0;
            store.Store.MutationHook = _ =>
            {
                hooks++;
                if (hooks == 2) cts.Cancel();
            };
            var cancelRunId = new CodeIndexRunId($"run:cancel:{Guid.NewGuid():N}");
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
                await host.IndexRepositoryAsync(descriptor, cancelRunId, cancellationToken: cts.Token));
            store.Store.MutationHook = null;
            Assert.Equal(2, hooks);
            Assert.Equal(beforePublication, await store.GetLatestPublicationAsync(RepositoryId));
            Assert.Equal(beforeContent.CanonicalJson(), Capture(store).CanonicalJson());
            Assert.Equal(CodeIndexRunStatus.Cancelled, (await store.GetIndexRunAsync(RepositoryId, cancelRunId))?.Status);

            var recovered = await coordinator.RefreshNowAsync(RepositoryId);
            Assert.True(recovered.IsCurrent);
            Assert.NotEqual(beforePublication, recovered.Publication);
            var recoveredContent = Capture(store);
            Assert.NotNull(FindNodeOrDefault(recoveredContent, "Product"));
            await AssertOracleAsync(fixture, recoveredContent);
        }
        finally
        {
            TryDelete(fixture);
        }
    }

    private static RefreshCoordinatorOptions Options() => new()
    {
        Mode = RefreshMode.Manual,
        RefreshOnRegistration = true,
        WaitForRegistrationRefresh = true,
        MaxRetries = 0,
        RetryBaseDelay = TimeSpan.Zero,
        RetryMaxDelay = TimeSpan.Zero,
        DisposeDrainTimeout = TimeSpan.FromSeconds(5)
    };

    private static async Task AssertOracleAsync(string fixture, GraphSnapshot actual)
    {
        await using var oracleHost = new AndiritHostBuilder()
            .AddPlugin(new CSharpCodeGraphPlugin())
            .UseStore(new InMemoryCodeGraphStore())
            .Build();
        var oracleStore = (InMemoryCodeGraphStore)oracleHost.Reader;
        var descriptor = new CodeRepositoryDescriptor(new CodeRepositoryId("repo:oracle"), fixture);
        await oracleHost.IndexRepositoryAsync(descriptor, new CodeIndexRunId($"run:oracle:{Guid.NewGuid():N}"));
        var expected = GraphContent.FromUnits(await oracleStore.GetPublishedUnitsAsync(descriptor.Id));
        Assert.Equal(expected.CanonicalJson(), actual.CanonicalJson());
    }

    private static GraphSnapshot Capture(GremlinInMemoryGraphStore store)
    {
        using var snapshot = store.Provider.OpenSnapshot();
        return GraphContent.FromProviderSnapshot(snapshot, RepositoryId.Value);
    }

    private static Dictionary<string, object> ElementMap(GremlinInMemoryGraphStore store)
    {
        using var snapshot = store.Provider.OpenSnapshot();
        return GraphContent.ElementIdMap(snapshot, RepositoryId.Value);
    }

    private static void AssertNoDuplicates(GremlinInMemoryGraphStore store)
    {
        using var snapshot = store.Provider.OpenSnapshot();
        AssertNoDuplicateFacts(snapshot, "code-node");
        AssertNoDuplicateFacts(snapshot, "code-declaration");
        var edgeFacts = snapshot.Edges()
            .Where(edge => edge.Label.StartsWith("code-edge:", StringComparison.Ordinal) &&
                edge.GetProperty("repo") is string repo && repo == RepositoryId.Value)
            .Select(edge => edge.GetProperty("fact-id") as string)
            .Where(id => id is not null)
            .ToArray();
        Assert.Equal(edgeFacts.Length, edgeFacts.Distinct(StringComparer.Ordinal).Count());
        var grouped = snapshot.Edges()
            .Where(edge => edge.Label.StartsWith("code-edge:", StringComparison.Ordinal) &&
                edge.GetProperty("repo") is string repo && repo == RepositoryId.Value)
            .GroupBy(edge => $"{edge.Label}\u001f{edge.GetProperty("source-id")}\u001f{edge.GetProperty("target-id")}\u001f{edge.GetProperty("fact-id")}", StringComparer.Ordinal);
        Assert.All(grouped, group => Assert.Single(group));
    }

    private static void AssertNoDuplicateFacts(IGraphSession snapshot, string label)
    {
        var facts = snapshot.VerticesByLabel(label)
            .Where(vertex => vertex.GetProperty("repo") is string repo && repo == RepositoryId.Value)
            .Select(vertex => vertex.GetProperty("fact-id") as string)
            .Where(id => id is not null)
            .ToArray();
        Assert.Equal(facts.Length, facts.Distinct(StringComparer.Ordinal).Count());
    }

    private static NodeFact FindNode(GraphSnapshot content, string name, string? qualifiedContains = null)
    {
        var found = content.Nodes.FirstOrDefault(node =>
            node.Name == name &&
            (qualifiedContains is null ||
             (node.QualifiedName?.Contains(qualifiedContains, StringComparison.OrdinalIgnoreCase) ?? false)));
        if (found is null)
        {
            found = content.Nodes.FirstOrDefault(node =>
                (node.QualifiedName?.Contains(name, StringComparison.Ordinal) ?? false) &&
                (qualifiedContains is null ||
                 (node.QualifiedName?.Contains(qualifiedContains, StringComparison.OrdinalIgnoreCase) ?? false)));
        }
        return found ?? throw new InvalidOperationException($"Node '{name}' ({qualifiedContains}) not found.");
    }

    private static NodeFact? FindNodeOrDefault(GraphSnapshot content, string name) =>
        content.Nodes.FirstOrDefault(node =>
            node.Name == name ||
            (node.QualifiedName?.Contains(name, StringComparison.Ordinal) ?? false));

    private static string? FindEdgeId(GraphSnapshot content, string sourceId, string targetId) =>
        content.Edges.FirstOrDefault(edge => edge.SourceId == sourceId && edge.TargetId == targetId)?.Id;

    private static EdgeFact? FindEdgeTargetingName(GraphSnapshot content, string sourceId, string targetName)
    {
        var targetIds = content.Nodes
            .Where(node => node.Name == targetName ||
                (node.QualifiedName?.Contains(targetName, StringComparison.Ordinal) ?? false))
            .Select(node => node.Id)
            .ToHashSet(StringComparer.Ordinal);
        return content.Edges.FirstOrDefault(edge => edge.SourceId == sourceId && targetIds.Contains(edge.TargetId));
    }

    private static string CreateFixture()
    {
        var root = Path.Combine(Path.GetTempPath(), "andirit-gremlin-tests-" + Guid.NewGuid().ToString("N")[..8]);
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
        return root;
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        }
        catch
        {
            // Best-effort cleanup of the disposable test fixture only.
        }
    }
}

