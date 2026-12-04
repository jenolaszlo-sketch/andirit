using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Andirit;
using Andirit.LatticeDb;
using Andirit.Verse;

var repository = new CodeRepositoryId("verse-sample");
if (args is ["index", _] or ["index", _, _] or ["read", _])
{
    var started = Stopwatch.GetTimestamp();
    ICodeGraphStore store = args.Length == 3 || args[0] == "read"
        ? new LatticeCodeGraphStore(Path.GetFullPath(args[^1])) : new InMemoryCodeGraphStore();
    await using var host = new AndiritHostBuilder().UseStore(store).AddVerse().Build();
    CodeIndexingResult? report = null;
    if (args[0] == "index")
    {
        var source = Path.GetFullPath(args[1]);
        var run = new CodeIndexRunId(Guid.NewGuid().ToString("N"));
        report = await host.IndexRepositoryAsync(new(repository, source), run);
    }
    var view = await Capture(host, store, repository);
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        view.Hash,
        view.Graph,
        view.Publication,
        view.Queries,
        timings = report is null ? null : new
        {
            elapsedMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            report.Diagnostics.PlanningDuration,
            report.Diagnostics.ExtractionDuration,
            report.Diagnostics.PersistenceDuration,
            peakWorkingSetBytes = Process.GetCurrentProcess().PeakWorkingSet64
        }
    }));
    return 0;
}

if (args is ["compare", var before, var after])
{
    var a = await Snapshot(before, repository);
    var b = await Snapshot(after, repository);
    var aFiles = a.Graph.Nodes.Where(node => node.Kind == CodeNodeKinds.File).ToDictionary(node => node.Name);
    var bFiles = b.Graph.Nodes.Where(node => node.Kind == CodeNodeKinds.File).ToDictionary(node => node.Name);
    var aSites = a.Graph.Edges.Where(IsUse).ToDictionary(edge => edge.Id.Value, StringComparer.Ordinal);
    var bSites = b.Graph.Edges.Where(IsUse).ToDictionary(edge => edge.Id.Value, StringComparer.Ordinal);
    var aSymbols = a.Graph.Nodes.Where(node => node.SymbolId is not null).ToDictionary(node => node.SymbolId!.Value);
    var bSymbols = b.Graph.Nodes.Where(node => node.SymbolId is not null).ToDictionary(node => node.SymbolId!.Value);
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        before = new { a.Hash, a.Publication },
        after = new { b.Hash, b.Publication },
        sourceChanges = aFiles.Keys.Union(bFiles.Keys).Where(path =>
            !aFiles.TryGetValue(path, out var left) || !bFiles.TryGetValue(path, out var right) ||
            left.Properties[CodePropertyKeys.ContentHash] != right.Properties[CodePropertyKeys.ContentHash]).Order(StringComparer.Ordinal),
        added = bSites.Keys.Except(aSites.Keys).Order(StringComparer.Ordinal).Select(key => bSites[key]),
        removed = aSites.Keys.Except(bSites.Keys).Order(StringComparer.Ordinal).Select(key => aSites[key]),
        addedSymbols = bSymbols.Keys.Except(aSymbols.Keys).Order(StringComparer.Ordinal).Select(key => bSymbols[key].QualifiedName),
        removedSymbols = aSymbols.Keys.Except(bSymbols.Keys).Order(StringComparer.Ordinal).Select(key => aSymbols[key].QualifiedName),
        changedDeclarations = aSymbols.Keys.Intersect(bSymbols.Keys).Order(StringComparer.Ordinal).Where(key =>
            JsonSerializer.Serialize(aSymbols[key]) != JsonSerializer.Serialize(bSymbols[key]) ||
            JsonSerializer.Serialize(a.Graph.Declarations.Where(site => site.SymbolId.Value == key)) !=
            JsonSerializer.Serialize(b.Graph.Declarations.Where(site => site.SymbolId.Value == key))),
        coverage = "structural facts in supplied snapshots; absence does not prove semantic completeness"
    }));
    return 0;
}

Console.Error.WriteLine("Usage: index PROJECT [DATABASE] | read DATABASE | compare BEFORE AFTER");
return 2;

static bool IsUse(CodeGraphEdge edge) => edge.Kind == CodeEdgeKinds.InvokesName || edge.Kind == CodeEdgeKinds.Imports ||
    edge.Kind.Value == "verse-mentions-name";

static async Task<SnapshotResult> Snapshot(string root, CodeRepositoryId id)
{
    var store = new InMemoryCodeGraphStore();
    await using var host = new AndiritHostBuilder().UseStore(store).AddVerse().Build();
    await host.IndexRepositoryAsync(new(id, Path.GetFullPath(root)), new CodeIndexRunId("sample"));
    return await Capture(host, store, id);
}

static async Task<SnapshotResult> Capture(AndiritHost host, ICodeGraphStore store, CodeRepositoryId id)
{
    var view = await host.OpenLatestPublicationAsync(id) ?? throw new InvalidOperationException("No accepted publication.");
    var units = await store.GetPublishedUnitsAsync(id);
    var graph = new GraphRows(
        units.SelectMany(unit => unit.Nodes).OrderBy(node => node.Id.Value, StringComparer.Ordinal).ToArray(),
        units.SelectMany(unit => unit.Declarations).OrderBy(site => site.Id.Value, StringComparer.Ordinal).ToArray(),
        units.SelectMany(unit => unit.Edges).OrderBy(edge => edge.Id.Value, StringComparer.Ordinal).ToArray());
    var symbol = graph.Nodes.FirstOrDefault(node => node.SymbolId is not null && node.QualifiedName is not null);
    var seed = graph.Nodes.FirstOrDefault(node => node.Kind.Value == "verse-invocation-name");
    var import = graph.Nodes.FirstOrDefault(node => node.Kind.Value == "verse-import-path");
    var mention = graph.Nodes.FirstOrDefault(node => node.Kind.Value == "verse-mentioned-name");
    var output = new
    {
        symbol = symbol is null ? null : (await view.FindSymbolAsync(symbol.QualifiedName!)).Result,
        declarations = symbol is null ? null : (await view.FindDeclarationsAsync(symbol.SymbolId!)).Result,
        invocations = seed is null ? null : (await view.GetNeighborhoodAsync(seed.Id, [CodeEdgeKinds.InvokesName])).Result,
        imports = import is null ? null : (await view.GetNeighborhoodAsync(import.Id, [CodeEdgeKinds.Imports])).Result,
        mentions = mention is null ? null : (await view.GetNeighborhoodAsync(mention.Id, [new CodeEdgeKind("verse-mentions-name")])).Result,
        relevantFiles = graph.Edges.Where(IsUse).Select(edge => edge.Evidence.Location?.Path)
            .Concat(graph.Declarations.Select(site => site.Location.Path)).OfType<string>()
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(),
        diagnostics = graph.Nodes.Where(node => node.Kind.Value == "verse-diagnostic").ToArray()
    };
    if (view.Publication != await host.Reader.GetLatestPublicationAsync(id))
        throw new InvalidOperationException("Publication changed while capturing the structural graph.");
    var sha = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(graph))));
    return new(sha, graph, view.Publication, output);
}

internal sealed record GraphRows(CodeGraphNode[] Nodes, CodeGraphDeclaration[] Declarations, CodeGraphEdge[] Edges);
internal sealed record SnapshotResult(string Hash, GraphRows Graph, CodeGraphPublication Publication, object Queries);
