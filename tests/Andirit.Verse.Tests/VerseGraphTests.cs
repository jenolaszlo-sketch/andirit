using System.Text;
using System.Text.Json;
using Andirit.LatticeDb;
using Andirit.Verse;

namespace Andirit.Verse.Tests;

public sealed class VerseGraphTests
{
    private static readonly CodeRepositoryId Repository = new("verse-developer-fixture");

    [Fact]
    public async Task OptInAndDocumentedGraphShapesUseNormalIndexer()
    {
        using var root = new Workspace();
        root.Write("Game/main.VERSE", Fixture("profile.verse"));
        root.Write("Game/Assets.digest.verse", "Forbidden():void = Invented()");
        await using (var defaultHost = new AndiritHostBuilder().Build())
        {
            var result = await Index(defaultHost, root, "default");
            Assert.Empty(result.PublishedState.Sources);
        }

        var store = new InMemoryCodeGraphStore();
        await using var host = new AndiritHostBuilder().UseStore(store).AddVerse().Build();
        var indexed = await Index(host, root, "active");
        Assert.Equal("Game/main.VERSE", Assert.Single(indexed.PublishedState.Sources).SourcePath);
        var graph = Assert.Single(await store.GetPublishedUnitsAsync(Repository));
        Assert.Equal(new[] { "Arena", "Counter", "Label", "Prize", "Read", "ScoreView", "Status", "Tick", "Total", "Trigger" },
            graph.Nodes.Where(node => node.SymbolId is not null).Select(node => node.Name).Order(StringComparer.Ordinal));
        var tick = graph.Nodes.Single(node => node.SymbolId is not null && node.Name == "Tick");
        var declaration = Assert.Single(graph.Declarations, declaration => declaration.SymbolId == tick.SymbolId);
        Assert.Equal(new CodeLocation("Game/main.VERSE", 7, 9, 7, 13), declaration.Location);
        Assert.Equal(new[] { "public", "transacts" },
            Assert.IsType<CodeTextListProperty>(tick.Properties["verse.written-specifiers"]).Values);
        var import = Assert.Single(graph.Edges, edge => edge.Kind == CodeEdgeKinds.Imports);
        Assert.Equal("/Lab.example/Devices", graph.Nodes.Single(node => node.Id == import.TargetId).Name);
        Assert.Equal(new CodeLocation("Game/main.VERSE", 2, 9, 2, 29), import.Evidence.Location);
        Assert.DoesNotContain(graph.Edges, edge => edge.Kind is var kind &&
            (kind == CodeEdgeKinds.Calls || kind == CodeEdgeKinds.References || kind == CodeEdgeKinds.ResolvesTo));
        Assert.All(graph.Edges, edge => Assert.Equal(EvidenceQuality.Structural, edge.Evidence.Quality));
        Assert.Empty(graph.Occurrences);
        var name = graph.Nodes.Single(node => node.Kind.Value == "verse-invocation-name" && node.Name == "Ping");
        var query = (await host.OpenLatestPublicationAsync(Repository))!;
        Assert.Single((await query.FindSymbolAsync("/Game::Arena.Counter.Tick")).Result.Candidates);
        var hits = (await query.GetNeighborhoodAsync(name.Id, [CodeEdgeKinds.InvokesName])).Result.Edges;
        Assert.Equal(2, hits.Count);
        Assert.Empty((await query.FindCallersAsync(name.Id)).Result.Edges);
        Assert.Empty((await query.FindReferencesAsync(name.Id)).Result.Edges);
        Assert.Contains(graph.Edges, edge => edge.Kind.Value == "verse-mentions-name" &&
            graph.Nodes.Single(node => node.Id == edge.TargetId).Name == "State");
        var next = graph.Edges.Single(edge => edge.Kind == CodeEdgeKinds.InvokesName &&
            graph.Nodes.Single(node => node.Id == edge.TargetId).Name == "Next");
        // The astral icon contributes two UTF-16 code units before the callee.
        Assert.Equal(new CodeLocation("Game/main.VERSE", 11, 30, 11, 34), next.Evidence.Location);
    }

    [Fact]
    public async Task UnsupportedRegionsAndFailableFormsDoNotLeakSites()
    {
        using var root = new Workspace();
        root.Write("active.verse", Fixture("opaque.verse"));
        var graph = await ReadClean(root);
        Assert.Equal(new[] { "Display", "Good", "Real" }, graph.Nodes
            .Where(node => node.Kind.Value == "verse-invocation-name").Select(node => node.Name).Order(StringComparer.Ordinal));
        Assert.Contains(graph.Nodes, node => node.Name == "Recovered" && node.Kind.Value == "verse-declaration-site");
        Assert.Contains(graph.Nodes, node => node.Name == "Trailing" && node.Kind.Value == "verse-declaration-site");
        Assert.DoesNotContain(graph.Nodes, node => node.Name == "FakeDeclaration");
        Assert.Contains(graph.Nodes, node => node.Name == "verse.incomplete-header");
        Assert.Contains(graph.Nodes, node => node.Name == "verse.syntax.opaque");
    }

    [Theory]
    [InlineData("F():void = Root.Run(Select(1))", "Run,Select")]
    [InlineData("F():void = Root.Run[1]", "")]
    [InlineData("F():void = Root.Run(Next(1),)", "Next,Run")]
    [InlineData("F():void = Root.Run(Next(1), 2 + 3)", "")]
    [InlineData("F():void = { Root.Run() }", "Run")]
    [InlineData("F():void = \"Ignored()\"", "")]
    [InlineData("F():void = Root.Run(Select(1)", "")]
    [InlineData("F():void = { Real() } Fake():void = Invented()", "Real")]
    [InlineData("F():void =\n\tGhost()\nNext():void = Live()", "Live")]
    public async Task InvocationArgumentsAndDamageAreGated(string text, string expected)
    {
        using var root = new Workspace();
        root.Write("active.verse", text);
        var graph = await ReadClean(root);
        Assert.Equal(expected, string.Join(',', graph.Nodes.Where(node => node.Kind.Value == "verse-invocation-name")
            .Select(node => node.Name).Order(StringComparer.Ordinal)));
    }

    [Fact]
    public async Task CleanAndIncrementalGraphsAgreeAcrossAdversarialRevisions()
    {
        using var root = new Workspace();
        root.Write("Core/a.verse", "Tick(Value:int):int = Value\nSwap():void = {}\n");
        root.Write("Core/b.verse", "Read():void = Tick(1)\n");
        var store = new InMemoryCodeGraphStore();
        await using var host = new AndiritHostBuilder().UseStore(store).AddVerse().Build();
        var first = await Index(host, root, "first");
        var originalGraph = Assert.Single(await store.GetPublishedUnitsAsync(Repository));
        var original = Symbol(originalGraph, "Tick");
        Assert.Equal(first.Publication, (await Index(host, root, "no-op")).Publication);
        var mutations = new Action[]
        {
            () => root.Write("Core/a.verse", "# trivia\nSwap():void = {}\nTick(\n    Value : int\n):int = Value\n"),
            () => { root.Remove("Core/a.verse"); root.Write("Core/moved.verse", "Tick(Value:int):int = Value\n"); },
            () => root.Write("Core/collide.verse", "Tick():void = {}\n"),
            () => root.Remove("Core/collide.verse"),
            () => root.Write("Core/moved.verse", "Tick(\n    Interrupted:int\n"),
            () => root.Write("Core/moved.verse", "Tick(Value:int):int = Value\n"),
            () => root.Write("Core/b.verse", "using { /Lab/New }\nRead():void = Tick(2)\n"),
            () => root.Write("Core/b.verse", "using { /Lab/Else }\nRead():void = Tick[2]\n"),
            () => { root.Remove("Core/moved.verse"); root.Write("Other/moved.verse", "Tick(Value:int):int = Value\n"); },
            () => root.Write("Other/moved.verse", "Tock(Value:int):int = Value\n")
        };
        for (var index = 0; index < mutations.Length; index++)
        {
            mutations[index]();
            await Index(host, root, "update-" + index);
            var incremental = Assert.Single(await store.GetPublishedUnitsAsync(Repository));
            Assert.Equal(Projection(await ReadClean(root)), Projection(incremental));
            if (index is 0 or 1 or 3 or 5 or 6 or 7)
                Assert.Equal(original, Symbol(incremental, "Tick"));
            if (index is 2 or 4)
                Assert.DoesNotContain(incremental.Nodes, node => node.Name == "Tick" && node.SymbolId is not null);
            if (index == 8)
                Assert.NotEqual(original, Symbol(incremental, "Tick"));
        }
        root.Remove("Core/b.verse");
        root.Remove("Other/moved.verse");
        await Index(host, root, "empty");
        Assert.Empty(await store.GetPublishedUnitsAsync(Repository));
    }

    [Fact]
    public async Task DurablePublicationReopensAndSurvivesFailedOrCancelledReplacement()
    {
        using var root = new Workspace();
        var database = Path.Combine(root.Scratch, "verse.db");
        root.Write("Main.verse", "Play():void = Start()\n");
        CodeGraphPublication accepted;
        await using (var first = new AndiritHostBuilder().UseLatticeStore(database).AddVerse().Build())
            accepted = (await Index(first, root, "publish")).Publication;
        await using (var reopened = new AndiritHostBuilder().UseLatticeStore(database).AddVerse().Build())
        {
            Assert.Equal(accepted, (await reopened.OpenLatestPublicationAsync(Repository))!.Publication);
            root.Write("Main.verse", new string('a', 1024 * 1024 + 1));
            await Assert.ThrowsAsync<InvalidOperationException>(() => Index(reopened, root, "too-large"));
            Assert.Equal(accepted, (await reopened.OpenLatestPublicationAsync(Repository))!.Publication);
            root.Write("Main.verse", "Play():void = Other()\n");
            using var cancel = new CancellationTokenSource();
            cancel.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Index(reopened, root, "cancel", cancel.Token));
            Assert.Equal(accepted, (await reopened.OpenLatestPublicationAsync(Repository))!.Publication);
            var next = await Index(reopened, root, "recover");
            Assert.NotEqual(accepted, next.Publication);
        }
        await using var final = new AndiritHostBuilder().UseLatticeStore(database).AddVerse().Build();
        var publication = (await final.OpenLatestPublicationAsync(Repository))!;
        var play = Assert.Single((await publication.FindSymbolAsync("/::Play")).Result.Candidates);
        var sites = (await publication.GetNeighborhoodAsync(play.Id, [CodeEdgeKinds.InvokesName])).Result;
        Assert.Single(sites.Edges);
        Assert.Contains(sites.Nodes, node => node.Name == "Other");
    }

    [Fact]
    public async Task UnsupportedEncodingRetainsFileEvidenceAndPartialIdentity()
    {
        using var root = new Workspace();
        root.Write("readable.verse", "Tick():int = 1");
        File.WriteAllBytes(Path.Combine(root.Directory, "unreadable.verse"), [0xff, 0x00, 0xff]);
        var graph = await ReadClean(root);
        Assert.Contains(graph.Nodes, node => node.Name == "verse.encoding.invalid");
        Assert.Contains(graph.Nodes, node => node.Name == "Tick" && node.SymbolId is null);
        Assert.Equal(2, graph.Nodes.Count(node => node.Kind == CodeNodeKinds.File));
    }

    [Fact]
    public async Task CancellationAfterStagingDoesNotReplaceAcceptedGraph()
    {
        using var root = new Workspace();
        using var cancel = new CancellationTokenSource();
        var plugin = new CancelAfterStagePlugin(cancel);
        var store = new InMemoryCodeGraphStore();
        root.Write("Main.verse", "Read():void = Earlier()\n");
        await using var host = new AndiritHostBuilder().UseStore(store).AddPlugin(plugin).Build();
        var old = await Index(host, root, "old");
        var oldGraph = Projection(Assert.Single(await store.GetPublishedUnitsAsync(Repository)));
        plugin.Armed = true;
        root.Write("Main.verse", "Read():void = Later()\n");
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Index(host, root, "cancel-at-stage", cancel.Token));
        Assert.True(plugin.Staged);
        Assert.Equal(oldGraph, Projection(Assert.Single(await store.GetPublishedUnitsAsync(Repository))));
        Assert.Equal(old.Publication, (await host.OpenLatestPublicationAsync(Repository))!.Publication);
        plugin.Armed = false;
        Assert.NotEqual(old.Publication, (await Index(host, root, "recover")).Publication);
    }

    [Fact]
    public async Task DuplicateModuleAndDirectoryDoNotShareSymbolIdentity()
    {
        using var root = new Workspace();
        root.Write("Main.verse", "Room := module { Tick():void = External() }\n");
        root.Write("Room/Direct.verse", "Tick():void = Local()\n");
        var graph = await ReadClean(root);
        Assert.Contains(graph.Nodes, node => node.Name == "Room" && node.Kind.Value == "verse-declaration-site");
        Assert.Contains(graph.Nodes, node => node.Name == "Tick" && node.Kind.Value == "verse-declaration-site");
        Assert.Contains(graph.Nodes, node => node.QualifiedName == "/Room::Tick" && node.SymbolId is not null);
    }

    [Theory]
    [InlineData("book-modules-01.verse", "Capacity,Item,Recipes,crafting,inventory,slot")]
    [InlineData("book-modules-02.verse", "BaseModule,ModuleFolder,Submodule,Value,submodule_class")]
    [InlineData("book-modules-04.verse", "Calculate,GetValue,Nested,Utilities,coordinate,data_class,data_interface,data_struct,positive_int,status")]
    public async Task LicensedExamplesHaveAccountableStructuralSites(string file, string expected)
    {
        using var root = new Workspace();
        root.Write("public.verse", Fixture(file));
        var graph = await ReadClean(root);
        var names = graph.Nodes.Where(node => node.SymbolId is not null || node.Kind.Value == "verse-declaration-site")
            .Select(node => node.Name).ToHashSet(StringComparer.Ordinal);
        Assert.All(expected.Split(','), name => Assert.Contains(name, names));
    }

    [Fact]
    public async Task IndentedCommentConsumesIndentedLinesUntilDedent()
    {
        using var root = new Workspace();
        root.Write("active.verse", "Envelope := class:\n    <#>\n        #>\n        Imaginary:int = 1\n    Real:int = 2\n");
        var graph = await ReadClean(root);
        Assert.DoesNotContain(graph.Nodes, node => node.Name == "Imaginary");
        Assert.DoesNotContain(graph.Edges, edge => edge.Kind == CodeEdgeKinds.InvokesName);
        var envelope = Assert.Single(graph.Nodes, node => node.Name == "Envelope" && node.SymbolId is not null);
        var real = Assert.Single(graph.Nodes, node => node.Name == "Real" && node.SymbolId is not null);
        Assert.Single(graph.Edges, edge => edge.Kind == CodeEdgeKinds.Contains &&
            edge.SourceId == envelope.Id && edge.TargetId == real.Id);
    }

    [Fact]
    public async Task IndentedCommentAtEndOfFilePublishesNoDependentFacts()
    {
        using var root = new Workspace();
        root.Write("active.verse", "X := class:\n    <#>\n        #>\n        Y:int\n");
        var graph = await ReadClean(root);
        Assert.DoesNotContain(graph.Nodes, node => node.Name == "Y");
        Assert.DoesNotContain(graph.Nodes, node => node.Kind.Value == "verse-invocation-name");
        Assert.Contains(graph.Nodes, node => node.Name == "verse.incomplete-body");
        Assert.Contains(graph.Nodes, node => node.Name == "X" && node.SymbolId is not null);
    }

    [Fact]
    public async Task DetachedParameterListDoesNotJoinDeclarationHeader()
    {
        using var root = new Workspace();
        root.Write("active.verse", "First\n():void = Phantom()\n");
        var graph = await ReadClean(root);
        Assert.DoesNotContain(graph.Nodes, node => node.Name == "First");
        Assert.DoesNotContain(graph.Nodes, node => node.Name == "Phantom");
        Assert.Contains(graph.Nodes, node => node.Name == "verse.syntax.unsupported");
    }

    [Fact]
    public async Task MultilineParameterListOnWrittenHeaderStillJoins()
    {
        using var root = new Workspace();
        root.Write("active.verse", "Update(\n    A:int\n):void = Emit(A)\n");
        var graph = await ReadClean(root);
        Assert.Contains(graph.Nodes, node => node.Name == "Update" && node.SymbolId is not null);
        Assert.Contains(graph.Nodes, node => node.Name == "Emit" && node.Kind.Value == "verse-invocation-name");
    }

    [Fact]
    public async Task DelimitedBlockCommentStillClosesAtTerminator()
    {
        using var root = new Workspace();
        root.Write("active.verse", "<# Outer()\n Never():void = End() #>\nReal():void = Live()\n");
        var graph = await ReadClean(root);
        Assert.DoesNotContain(graph.Nodes, node => node.Name == "Never");
        Assert.Contains(graph.Nodes, node => node.Name == "Real" && node.SymbolId is not null);
        Assert.Contains(graph.Nodes, node => node.Name == "Live" && node.Kind.Value == "verse-invocation-name");
    }

    [Fact]
    public async Task FieldInitializerInvocationAnchorsAtFile()
    {
        using var root = new Workspace();
        root.Write("active.verse", "Price:int = Compute()\n");
        var graph = await ReadClean(root);
        var invocation = Assert.Single(graph.Nodes, node => node.Kind.Value == "verse-invocation-name" && node.Name == "Compute");
        var field = Assert.Single(graph.Nodes, node => node.Name == "Price" && node.SymbolId is not null);
        var file = Assert.Single(graph.Nodes, node => node.Kind == CodeNodeKinds.File && node.Name == "active.verse");
        var edge = Assert.Single(graph.Edges, item => item.Kind == CodeEdgeKinds.InvokesName && item.TargetId == invocation.Id);
        Assert.Equal(file.Id, edge.SourceId);
        Assert.NotEqual(field.Id, edge.SourceId);
    }

    [Fact]
    public async Task CallableBodyInvocationStillAnchorsAtCallable()
    {
        using var root = new Workspace();
        root.Write("active.verse", "Run():void = Compute()\n");
        var graph = await ReadClean(root);
        var invocation = Assert.Single(graph.Nodes, node => node.Kind.Value == "verse-invocation-name" && node.Name == "Compute");
        var callable = Assert.Single(graph.Nodes, node => node.Name == "Run" && node.SymbolId is not null);
        var edge = Assert.Single(graph.Edges, item => item.Kind == CodeEdgeKinds.InvokesName && item.TargetId == invocation.Id);
        Assert.Equal(callable.Id, edge.SourceId);
    }

    [Fact]
    public async Task DurableReopenPreservesFileAnchoredFieldInvocation()
    {
        using var root = new Workspace();
        var database = Path.Combine(root.Scratch, "verse.db");
        root.Write("Main.verse", "Price:int = Compute()\n");
        CodeGraphPublication accepted;
        await using (var first = new AndiritHostBuilder().UseLatticeStore(database).AddVerse().Build())
            accepted = (await Index(first, root, "publish")).Publication;
        await using var reopened = new AndiritHostBuilder().UseLatticeStore(database).AddVerse().Build();
        Assert.Equal(accepted, (await reopened.OpenLatestPublicationAsync(Repository))!.Publication);
        var unit = Assert.Single(await reopened.Reader.GetPublishedUnitsAsync(Repository));
        var field = Assert.Single(unit.Nodes, node => node.Name == "Price" && node.SymbolId is not null);
        var invocation = Assert.Single(unit.Nodes, node => node.Kind.Value == "verse-invocation-name" && node.Name == "Compute");
        var file = Assert.Single(unit.Nodes, node => node.Kind == CodeNodeKinds.File && node.Name == "Main.verse");
        var edge = Assert.Single(unit.Edges, item => item.Kind == CodeEdgeKinds.InvokesName && item.TargetId == invocation.Id);
        Assert.Equal(file.Id, edge.SourceId);
        Assert.NotEqual(field.Id, edge.SourceId);
    }

    private static CodeSymbolId Symbol(CodeIndexUnitReplacement graph, string name) =>
        Assert.Single(graph.Nodes, node => node.Name == name && node.SymbolId is not null).SymbolId!;

    private static string Fixture(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    private static Task<CodeIndexingResult> Index(AndiritHost host, Workspace root, string run,
        CancellationToken token = default) => host.IndexRepositoryAsync(new(Repository, root.Directory),
        new CodeIndexRunId(run), cancellationToken: token).AsTask();

    private static async Task<CodeIndexUnitReplacement> ReadClean(Workspace root)
    {
        var store = new InMemoryCodeGraphStore();
        await using var host = new AndiritHostBuilder().UseStore(store).AddVerse().Build();
        await Index(host, root, "clean");
        return Assert.Single(await store.GetPublishedUnitsAsync(Repository));
    }

    private static string Projection(CodeIndexUnitReplacement unit) => JsonSerializer.Serialize(new
    {
        Nodes = unit.Nodes.OrderBy(node => node.Id.Value, StringComparer.Ordinal),
        Declarations = unit.Declarations.OrderBy(declaration => declaration.Id.Value, StringComparer.Ordinal),
        Edges = unit.Edges.OrderBy(edge => edge.Id.Value, StringComparer.Ordinal),
        unit.OccurrenceCoverage
    });

    private sealed class CancelAfterStagePlugin(CancellationTokenSource cancellation) : ICodeGraphPlugin
    {
        private readonly VerseCodeGraphPlugin _inner = new();
        public bool Armed { get; set; }
        public bool Staged { get; private set; }
        public CodePluginId Id => _inner.Id;
        public string Version => _inner.Version;
        public string Language => _inner.Language;
        public IReadOnlyCollection<string> FileExtensions => _inner.FileExtensions;
        public CodeGraphCapabilities Capabilities => _inner.Capabilities;
        public bool CanHandle(string path) => _inner.CanHandle(path);

        public async ValueTask<ICodeGraphExtractionSession> CreateSessionAsync(
            CodeGraphPluginContext context, CancellationToken cancellationToken = default)
        {
            var inner = await _inner.CreateSessionAsync(context, cancellationToken);
            return Armed ? new Session(inner, () =>
            {
                Staged = true;
                cancellation.Cancel();
            }) : inner;
        }

        private sealed class Session(ICodeGraphExtractionSession inner, Action cancel) : ICodeGraphExtractionSession
        {
            public ValueTask<CodeGraphExtractionResult> ExtractAsync(ICodeGraphSink sink, CancellationToken token = default) =>
                inner.ExtractAsync(new CancellingSink(sink, cancel), token);
            public ValueTask DisposeAsync() => inner.DisposeAsync();
        }

        private sealed class CancellingSink(ICodeGraphSink sink, Action cancel) : ICodeGraphSink
        {
            public CodeGraphBatchLimits Limits => sink.Limits;
            public async ValueTask WriteBatchAsync(CodeGraphBatch batch, CancellationToken token = default)
            {
                await sink.WriteBatchAsync(batch, token);
                if (batch.CompletesIndexUnit)
                {
                    cancel();
                    token.ThrowIfCancellationRequested();
                }
            }
        }
    }

    private sealed class Workspace : IDisposable
    {
        public string Scratch { get; } = System.IO.Directory.CreateTempSubdirectory("andirit-verse-test-").FullName;
        public string Directory { get; }
        public Workspace()
        {
            Directory = Path.Combine(Scratch, "project");
            System.IO.Directory.CreateDirectory(Directory);
        }
        public void Write(string path, string content)
        {
            var target = Path.Combine(Directory, path);
            System.IO.Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllText(target, content, new UTF8Encoding(false));
        }
        public void Remove(string path) => File.Delete(Path.Combine(Directory, path));
        public void Dispose() => System.IO.Directory.Delete(Scratch, recursive: true);
    }
}
