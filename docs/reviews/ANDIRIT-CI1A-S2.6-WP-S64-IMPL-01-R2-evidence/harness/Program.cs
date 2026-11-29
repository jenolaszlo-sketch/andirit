using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Andirit;
using Andirit.LatticeDb;

namespace D3Campaign;

/// <summary>
/// S6.4 D3-01/D3-02/D3-04 campaign harness (Category A slice): publishes a frozen
/// corpus through the production C# plugin into a durable LatticeDB store, dumps
/// the exact graph/occurrence census, reopens it in a fresh process, and compares
/// the census against the frozen independent-oracle ledgers by exact identity.
///
/// usage:
///   d3-campaign census  <corpus-root> <db-path> <census.json>
///   d3-campaign reopen  <db-path> <census.json>
///   d3-campaign compare <ledger.json> <census.json> <report.json> [--occurrence-oracle <oracle.json>] [--target <id>]
/// </summary>
internal static class Program
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    private static int Main(string[] args)
    {
        try
        {
            return args switch
            {
                ["types", var db] => Types(db),
                ["occurrences", var db, var root, var target, var outPath] => Occurrences(db, root, target, outPath),
                ["inspect-units", var db, var outPath] => InspectUnits(db, outPath),
                ["census", var root, var db, var outPath] => Census(root, db, outPath).GetAwaiter().GetResult(),
                ["census-mirror", var root, var db, var outPath] => CensusMirror(root, db, outPath).GetAwaiter().GetResult(),
                ["physical", var db, var outPath] => Physical(db, outPath),
                ["mirror-raw", var db] => MirrorRaw(db),
                ["publish-next", var db, var root, var runId, var changesPath, var outPath] =>
                    PublishNext(db, root, runId, changesPath, outPath).GetAwaiter().GetResult(),
                ["visibility", var db, var root, var stagedRoot, var outPath] => Visibility(db, root, stagedRoot, outPath).GetAwaiter().GetResult(),
                ["reopen", var db, var outPath] => Reopen(db, outPath),
                ["compare", var ledger, var census, var report, .. var rest] => Compare(ledger, census, report, rest),
                _ => Fail("usage: types <db> | census <root> <db> <out> | census-mirror <root> <db> <out> | "
                    + "physical <db> <out> | publish-next <db> <root> <run> <changes.json> <out> | "
                    + "visibility <db> <root> <out> | reopen <db> <out> | compare <ledger> <census> <report>"),
            };
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.ToString());
            return 2;
        }
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 2;
    }

    private static int Types(string dbPath)
    {
        using var store = new LatticeCodeGraphStore(Path.GetFullPath(dbPath));
        var repository = new CodeRepositoryId("review:s64:d3-c4");
        var innerField = typeof(LatticeCodeGraphStore).GetField("_inner", BindingFlags.NonPublic | BindingFlags.Instance);
        var inner = innerField!.GetValue(store)!;
        var method = inner.GetType().GetMethod("GetMaterializedFacts", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var facts = method.Invoke(inner, [repository])!;
        Console.WriteLine("inner type: " + inner.GetType().FullName);
        Console.WriteLine("facts type: " + facts.GetType().FullName);
        foreach (var property in facts.GetType().GetProperties())
        {
            Console.WriteLine($"  property: {property.Name} : {property.PropertyType.Name}");
        }

        Console.WriteLine("publications: " + (store.GetLatestPublicationAsync(repository).GetAwaiter().GetResult()?.IndexRunId.Value ?? "<null>"));
        return 0;
    }

    private static int Occurrences(string dbPath, string corpusRoot, string target, string outPath)
    {
        var repository = new CodeRepositoryId("review:s64:d3-c4");
        var run = new CodeIndexRunId("run:d3-baseline");
        var context = new CodeGraphPluginContext(repository, null, run, LoadSources(Path.GetFullPath(corpusRoot)));
        var analysis = CSharpCodeGraphPlugin.PrepareAnalysisAsync(context).GetAwaiter().GetResult();
        // The caller whose live compilation defines the occurrence query context
        // (same convention as the qualified production test).
        var caller = analysis.Projects
            .FirstOrDefault(project => project.Verified is not null &&
                project.Project.Path.EndsWith("Caller/Caller.csproj", StringComparison.Ordinal))
            ?.Verified
            ?? analysis.Projects.First(project => project.Verified is not null).Verified!;
        object dump;
        using (var store = new LatticeCodeGraphStore(Path.GetFullPath(dbPath)))
        {
            var result = store.FindOccurrencesAsync(VerifiedCSharpOccurrenceAuthority.Bind(
                new CodeOccurrenceQuery(repository, new CodeOccurrenceTargetId(target), maxResults: 1000),
                analysis.Universe, caller.Compilation))
                .GetAwaiter().GetResult();
            dump = new Dictionary<string, object?>
            {
                ["target"] = target,
                ["availability"] = result.Availability.ToString(),
                ["cardinality"] = result.Occurrences.Count,
                ["occurrence_ids"] = result.Occurrences
                    .Select(hit => hit.Id.Value)
                    .Order(StringComparer.Ordinal)
                    .ToArray(),
                ["contributor_units"] = result.Occurrences
                    .Select(hit => hit.SourceUnitId)
                    .Distinct(StringComparer.Ordinal)
                    .Order(StringComparer.Ordinal)
                    .ToArray(),
                ["published_units"] = store.GetPublishedUnitsAsync(repository).GetAwaiter().GetResult()
                    .Select(unit => new Dictionary<string, object?>
                    {
                        ["unit"] = unit.Origin.IndexUnitId.Value,
                        ["plugin"] = unit.Origin.PluginId.Value,
                        ["occurrences"] = unit.Occurrences.Count,
                        ["coverage"] = unit.OccurrenceCoverage?.State.ToString(),
                    })
                    .OrderBy(record => (string)record["unit"]!, StringComparer.Ordinal)
                    .ToArray(),
            };
        }

        File.WriteAllText(outPath, JsonSerializer.Serialize(dump, JsonOpts));
        Console.WriteLine($"occurrence dump written: {outPath}");
        return 0;
    }

    private static int InspectUnits(string dbPath, string outPath)
    {
        var path = Path.GetFullPath(dbPath);
        var rows = new List<Dictionary<string, object?>>();
        using (var database = LatticeDbSharp.LatticeDatabase.Open(path,
            new LatticeDbSharp.LatticeDatabaseOptions { Create = false, ReadOnly = true }))
        {
            using var txn = database.BeginReadTransaction();
            using (var query = database.Prepare("MATCH (s:AndiritOccurrenceUnit) RETURN s.key, s.payload"))
            {
                using var result = query.Execute(txn);
                foreach (var row in result.ReadAll())
                {
                    var key = row.GetValue(0).AsString();
                    var payload = row.GetValue(1).AsString();
                    var json = JsonDocument.Parse(Convert.FromBase64String(payload)).RootElement;
                    var facts = json.GetProperty("Facts").EnumerateArray().ToArray();
                    rows.Add(new Dictionary<string, object?>
                    {
                        ["key"] = key,
                        ["fact_count"] = facts.Length,
                        ["targets"] = facts.Select(fact => fact.GetProperty("TargetId").GetProperty("Value").GetString())
                            .Distinct(StringComparer.Ordinal)
                            .Order(StringComparer.Ordinal)
                            .ToArray(),
                    });
                }
            }

            txn.Commit();
        }

        File.WriteAllText(outPath, JsonSerializer.Serialize(rows.OrderBy(r => (string)r["key"]!, StringComparer.Ordinal), JsonOpts));
        Console.WriteLine($"unit inspection written: {outPath}");
        return 0;
    }

    // ---------------------------------------------------------------- census

    /// <summary>Explicit caller TFM for loose/synthetic sources (qualified convention).</summary>
    private static IReadOnlyDictionary<string, string> LooseSettings() =>
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["csharp.targetFramework"] = "net10.0",
        };

    private static async Task<int> Census(string corpusRoot, string dbPath, string outPath)
    {
        var root = Path.GetFullPath(corpusRoot);
        var database = Path.GetFullPath(dbPath);
        foreach (var sidecar in new[] { database, database + "-wal" })
        {
            if (File.Exists(sidecar))
            {
                File.Delete(sidecar);
            }
        }

        // The frozen D3 ledgers are repository-scoped: the descriptor identities embed
        // the repository id, so the campaign must use the S6.4 D3 convention.
        var repository = new CodeRepositoryId("review:s64:d3-c4");
        var plugin = new CSharpCodeGraphPlugin();
        var run = new CodeIndexRunId("run:d3-baseline");
        var started = new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
        var sources = LoadSources(root);
        // Explicit caller TFM for loose/synthetic sources (the qualified
        // FrameworkTestSettings convention); project-declared TFMs are unaffected.
        var settings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["csharp.targetFramework"] = "net10.0",
        };
        var context = new CodeGraphPluginContext(repository, null, run, sources, settings);

        var analysis = CSharpCodeGraphPlugin.PrepareAnalysisAsync(context).GetAwaiter().GetResult();
        var refused = !analysis.Universe.IsComplete;
        var descriptorDigests = DescriptorDigests(analysis);

        object census;
        using (var store = new LatticeCodeGraphStore(database))
        {
            await PublishAsync(store, repository, plugin, run, started, context);
            census = DumpFacts(store, repository, "census", refused, descriptorDigests, analysis);
        }

        File.WriteAllText(outPath, JsonSerializer.Serialize(census, JsonOpts));
        Console.WriteLine($"census written: {outPath}");
        return 0;
    }

    /// <summary>Shared production publication sequence (identical to the qualified test
    /// pattern, extended with the production host's obsolete-unit deletion staging).</summary>
    private static async Task PublishAsync(
        LatticeCodeGraphStore store, CodeRepositoryId repository, CSharpCodeGraphPlugin plugin,
        CodeIndexRunId run, DateTimeOffset started, CodeGraphPluginContext context)
    {
        await_store(store.UpsertRepositoryAsync(new(repository)));
        await_store(store.StoreIndexRunAsync(
            new(repository, run, started, plugins: [plugin.Id])));
        CodeGraphExtractionResult extraction;
        await using (var sink = new CodeGraphIngestionSink(store))
        await using (var session = plugin.CreateSessionAsync(context).GetAwaiter().GetResult())
        {
            extraction = await session.ExtractAsync(sink);
            await sink.CompleteAsync();
        }

        // Production host behavior (CodeIndexingLifecycle): stage a deletion for
        // every obsolete index unit before completing the run.
        foreach (var unitId in extraction.ObsoleteIndexUnits
                     .OrderBy(unit => unit.Value, StringComparer.Ordinal))
        {
            await_store(store.StageIndexUnitDeletionAsync(repository, run, plugin.Id, unitId));
        }

        await_store(store.CompleteIndexRunAsync(
            new(repository, run, started, CodeIndexRunStatus.Completed, started.AddSeconds(1), [plugin.Id]),
            new(repository, run, [])));
    }

    private static string[] DescriptorDigests(VerifiedCSharpAnalysis analysis) =>
        analysis.Projects
            .Where(project => project.Verified is not null)
            .Select(project => $"{project.Project.Path}#{project.Verified.Descriptor.DescriptorDigest}")
            .Order(StringComparer.Ordinal)
            .ToArray();

    /// <summary>D3-03: publish with the native mirror enabled and census physical rows.</summary>
    private static async Task<int> CensusMirror(string corpusRoot, string dbPath, string outPath)
    {
        var root = Path.GetFullPath(corpusRoot);
        var database = Path.GetFullPath(dbPath);
        foreach (var sidecar in new[] { database, database + "-wal" })
        {
            if (File.Exists(sidecar))
            {
                File.Delete(sidecar);
            }
        }

        var repository = new CodeRepositoryId("review:s64:d3-c4");
        var plugin = new CSharpCodeGraphPlugin();
        var run = new CodeIndexRunId("run:d3-mirror");
        var started = new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
        var sources = LoadSources(root);
        var context = new CodeGraphPluginContext(repository, null, run, sources, LooseSettings());
        var analysis = CSharpCodeGraphPlugin.PrepareAnalysisAsync(context).GetAwaiter().GetResult();

        object logical;
        using (var store = new LatticeCodeGraphStore(
            database, new LatticeDbStoreOptions { UseNativeTraversal = true }))
        {
            await PublishAsync(store, repository, plugin, run, started, context);
            logical = DumpFacts(store, repository, "census-mirror", !analysis.Universe.IsComplete,
                DescriptorDigests(analysis), analysis);
        }

        var physicalAfterPublish = PhysicalCensus(database);
        using (var store = new LatticeCodeGraphStore(
            database, new LatticeDbStoreOptions { UseNativeTraversal = true }))
        {
            // Reopen rebuilds the mirror from the authoritative command log.
        }

        var physicalAfterReopen = PhysicalCensus(database);

        var dump = new Dictionary<string, object?>
        {
            ["repository"] = repository.Value,
            ["logical"] = logical,
            ["physical_after_publish"] = physicalAfterPublish,
            ["physical_after_reopen"] = physicalAfterReopen,
        };
        File.WriteAllText(outPath, JsonSerializer.Serialize(dump, JsonOpts));
        Console.WriteLine($"mirror census written: {outPath}");
        return 0;
    }

    /// <summary>D3-05/06: a subsequent publication in the same store with change descriptors.</summary>
    private static async Task<int> PublishNext(string dbPath, string corpusRoot, string runId, string changesPath, string outPath)
    {
        var database = Path.GetFullPath(dbPath);
        var repository = new CodeRepositoryId("review:s64:d3-c4");
        var plugin = new CSharpCodeGraphPlugin();
        var run = new CodeIndexRunId(runId);
        var started = new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero).AddMinutes(5);
        var sources = LoadSources(Path.GetFullPath(corpusRoot));
        var changesSpec = JsonDocument.Parse(File.ReadAllText(changesPath)).RootElement;
        var changes = new List<CodeGraphSourceChange>();
        foreach (var deleted in changesSpec.GetProperty("deleted").EnumerateArray())
        {
            // previousHash is supplied explicitly: the file no longer exists in
            // the successor tree, and the hash belongs to the replaced tree.
            changes.Add(new CodeGraphSourceChange(
                deleted.GetProperty("path").GetString()!,
                CodeGraphSourceChangeKind.Deleted,
                deleted.GetProperty("previousHash").GetString()!,
                null));
        }

        foreach (var changed in changesSpec.GetProperty("changed").EnumerateArray())
        {
            changes.Add(new CodeGraphSourceChange(
                changed.GetProperty("path").GetString()!,
                CodeGraphSourceChangeKind.Changed,
                changed.GetProperty("previousHash").GetString()!,
                changed.GetProperty("currentHash").GetString()!));
        }

        var previousUnits = changesSpec.GetProperty("previousUnits").EnumerateArray()
            .Select(unit => new CodeIndexUnitId(unit.GetString()!))
            .ToArray();
        var context = new CodeGraphPluginContext(
            repository, null, run, sources, LooseSettings(), changes, previousUnits);
        var analysis = CSharpCodeGraphPlugin.PrepareAnalysisAsync(context).GetAwaiter().GetResult();

        object census;
        using (var store = new LatticeCodeGraphStore(
            database, new LatticeDbStoreOptions { UseNativeTraversal = true }))
        {
            var currentUnits = (await store.GetPublishedUnitsAsync(repository))
                .Select(unit => unit.Origin.IndexUnitId)
                .ToArray();
            await PublishAsync(store, repository, plugin, run, started, context);
            census = DumpFacts(store, repository, "publish-next", !analysis.Universe.IsComplete,
                DescriptorDigests(analysis), analysis);
        }

        File.WriteAllText(outPath, JsonSerializer.Serialize(census, JsonOpts));
        Console.WriteLine($"successor census written: {outPath}");
        return 0;
    }

    private static int MirrorRaw(string dbPath)
    {
        using var database = LatticeDbSharp.LatticeDatabase.Open(Path.GetFullPath(dbPath),
            new LatticeDbSharp.LatticeDatabaseOptions { Create = false, ReadOnly = true });
        using var txn = database.BeginReadTransaction();
        var nodes = database.GetNodesByLabel("HetuGraphNode");
        Console.WriteLine("HetuGraphNode count: " + nodes.Count);
        if (nodes.Count > 0)
        {
            var first = nodes[0];
            Console.WriteLine("first node id: " + first.Value);
            foreach (var key in new[] { "hetu_json", "key", "payload" })
            {
                if (txn.TryGetProperty(first, key, out var value))
                {
                    Console.WriteLine($"  property {key}: {value.AsString().Substring(0, Math.Min(120, value.AsString().Length))}");
                }
            }
        }

        using (var query = database.Prepare("MATCH (s:HetuMirror) RETURN s.key, s.payload"))
        {
            using var result = query.Execute(txn);
            var rows = result.ReadAll();
            Console.WriteLine("HetuMirror rows: " + rows.Count);
            foreach (var row in rows)
            {
                Console.WriteLine("  key=" + row.GetValue(0).AsString());
                var payload = row.GetValue(1).AsString();
                Console.WriteLine("  payload head: " + payload.Substring(0, Math.Min(200, payload.Length)));
            }
        }

        txn.Commit();
        return 0;
    }

    private static int Physical(string dbPath, string outPath)
    {
        File.WriteAllText(outPath, JsonSerializer.Serialize(PhysicalCensus(Path.GetFullPath(dbPath)), JsonOpts));
        Console.WriteLine($"physical census written: {outPath}");
        return 0;
    }

    /// <summary>
    /// Independent physical census of the native mirror: reads the physical rows
    /// and manifest directly from the store file with LatticeDbSharp, and never
    /// through the projection or a logical query that could filter duplicates.
    /// </summary>
    private static Dictionary<string, object?> PhysicalCensus(string dbPath)
    {
        var nodeLabel = "HetuGraphNode";
        var mirrorLabel = "HetuMirror";
        var jsonProperty = "hetu_json";
        var physicalNodes = new List<Dictionary<string, object?>>();
        var physicalEdges = new List<Dictionary<string, object?>>();
        var manifests = new List<Dictionary<string, object?>>();
        using (var database = LatticeDbSharp.LatticeDatabase.Open(dbPath,
            new LatticeDbSharp.LatticeDatabaseOptions { Create = false, ReadOnly = true }))
        {
            using var txn = database.BeginReadTransaction();
            foreach (var nodeId in database.GetNodesByLabel(nodeLabel))
            {
                string? logical = null;
                if (txn.TryGetProperty(nodeId, jsonProperty, out var value))
                {
                    // CodeNodeId/CodeEdgeId serialize as records with a Value member.
                    logical = JsonDocument.Parse(value.AsString()).RootElement
                        .GetProperty("Id").GetProperty("Value").GetString();
                }

                physicalNodes.Add(new Dictionary<string, object?>
                {
                    ["native_id"] = nodeId.Value,
                    ["logical_id"] = logical,
                });
                foreach (var edge in txn.GetOutgoingEdges(nodeId))
                {
                    string? edgeJson = null;
                    if (txn.TryGetEdgeProperty(edge.Id, jsonProperty, out var edgeValue))
                    {
                        edgeJson = JsonDocument.Parse(edgeValue.AsString())
                            .RootElement.GetProperty("Id").GetProperty("Value").GetString();
                    }

                    physicalEdges.Add(new Dictionary<string, object?>
                    {
                        ["native_id"] = edge.Id.Value,
                        ["source_native"] = edge.Source.Value,
                        ["target_native"] = edge.Target.Value,
                        ["type"] = edge.Type,
                        ["logical_id"] = edgeJson,
                    });
                }
            }

            using (var query = database.Prepare($"MATCH (s:{mirrorLabel}) RETURN s.key, s.payload"))
            {
                using var result = query.Execute(txn);
                foreach (var row in result.ReadAll())
                {
                    // The mirror manifest payload arrives as a JSON string containing the
                    // manifest JSON; handle both the quoted and bare forms.
                    // The mirror manifest payload follows the store's durable record convention:
// // base64(JSON string containing the manifest JSON). Decode defensively
                    // through any of the observed forms.
                    var raw = row.GetValue(1).AsString();
                    var manifestJson = raw.TrimStart();
                    if (!manifestJson.StartsWith("{", StringComparison.Ordinal) &&
                        !manifestJson.StartsWith("[", StringComparison.Ordinal))
                    {
                        if (manifestJson.StartsWith("\"", StringComparison.Ordinal))
                        {
                            manifestJson = JsonDocument.Parse(manifestJson).RootElement.GetString()!;
                        }
                        else
                        {
                            manifestJson = Encoding.UTF8.GetString(Convert.FromBase64String(manifestJson));
                            if (manifestJson.TrimStart().StartsWith("\"", StringComparison.Ordinal))
                            {
                                manifestJson = JsonDocument.Parse(manifestJson).RootElement.GetString()!;
                            }
                        }
                    }

                    var json = JsonDocument.Parse(manifestJson).RootElement;
                    manifests.Add(new Dictionary<string, object?>
                    {
                        ["key"] = row.GetValue(0).AsString(),
                        ["manifest_nodes"] = json.GetProperty("Nodes").EnumerateObject()
                            .ToDictionary(property => property.Name, property => property.Value.GetUInt64()),
                        ["manifest_edges"] = json.GetProperty("Edges").EnumerateObject()
                            .ToDictionary(property => property.Name, property => property.Value.GetUInt64()),
                    });
                }
            }

            txn.Commit();
        }

        // Physical census invariants.
        var nodeLogical = physicalNodes.Select(n => (string?)n["logical_id"]).Where(id => id is not null).ToArray();
        var edgeLogical = physicalEdges.Select(e => (string?)e["logical_id"]).Where(id => id is not null).ToArray();
        var manifestNodes = manifests.SelectMany(m => (Dictionary<string, ulong>)m["manifest_nodes"]!)
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        var manifestEdges = manifests.SelectMany(m => (Dictionary<string, ulong>)m["manifest_edges"]!)
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        var physicalNodeNative = physicalNodes.Select(n => (ulong)n["native_id"]!).ToHashSet();
        var duplicates = nodeLogical.GroupBy(id => id!, StringComparer.Ordinal).Where(g => g.Count() > 1)
            .Select(g => g.Key).ToArray()
            .Concat(edgeLogical.GroupBy(id => id!, StringComparer.Ordinal).Where(g => g.Count() > 1)
                .Select(g => g.Key)).ToArray();
        var orphanNodes = physicalNodes
            .Where(n => !manifestNodes.ContainsValue((ulong)n["native_id"]!))
            .Select(n => (ulong)n["native_id"]!).ToArray();
        var orphanEdges = physicalEdges
            .Where(e => !manifestEdges.ContainsValue(nativeOf(e)))
            .Select(e => nativeOf(e)).ToArray();
        var manifestMissingPhysical = manifestNodes.Keys.Where(id =>
            !nodeLogical.Contains(id, StringComparer.Ordinal)).ToArray()
            .Concat(manifestEdges.Keys.Where(id => !edgeLogical.Contains(id, StringComparer.Ordinal))).ToArray();
        var invalidEndpoints = physicalEdges
            .Where(e => !physicalNodeNative.Contains((ulong)e["source_native"]!) ||
                        !physicalNodeNative.Contains((ulong)e["target_native"]!))
            .Select(e => nativeOf(e)).ToArray();

        return new Dictionary<string, object?>
        {
            ["physical_node_count"] = physicalNodes.Count,
            ["physical_edge_count"] = physicalEdges.Count,
            ["manifest_count"] = manifests.Count,
            ["manifest_node_count"] = manifestNodes.Count,
            ["manifest_edge_count"] = manifestEdges.Count,
            ["physical_node_ids"] = nodeLogical.Order(StringComparer.Ordinal).ToArray(),
            ["physical_edge_ids"] = edgeLogical.Order(StringComparer.Ordinal).ToArray(),
            ["duplicate_logical_ids"] = duplicates.Order(StringComparer.Ordinal).ToArray(),
            ["orphan_physical_nodes"] = orphanNodes,
            ["orphan_physical_edges"] = orphanEdges,
            ["manifest_entries_without_physical_row"] = manifestMissingPhysical.Order(StringComparer.Ordinal).ToArray(),
            ["edges_with_invalid_endpoints"] = invalidEndpoints,
            ["manifests"] = manifests.Select(m => new Dictionary<string, object?>
            {
                ["key"] = m["key"],
                ["node_entries"] = ((Dictionary<string, ulong>)m["manifest_nodes"]!).Count,
                ["edge_entries"] = ((Dictionary<string, ulong>)m["manifest_edges"]!).Count,
            }).ToArray(),
        };
    }

    private static ulong nativeOf(Dictionary<string, object?> edge) => (ulong)edge["native_id"]!;

    /// <summary>D3-04: staged (unpublished) state must not be visible through public paths.</summary>
    private static async Task<int> Visibility(string dbPath, string baseRoot, string stagedRoot, string outPath)
    {
        var database = Path.GetFullPath(dbPath);
        foreach (var sidecar in new[] { database, database + "-wal" })
        {
            if (File.Exists(sidecar))
            {
                File.Delete(sidecar);
            }
        }

        var repository = new CodeRepositoryId("review:s64:d3-c4");
        var plugin = new CSharpCodeGraphPlugin();
        var run = new CodeIndexRunId("run:d3-visibility");
        var started = new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
        var settings = LooseSettings();
        var baseContext = new CodeGraphPluginContext(
            repository, null, new CodeIndexRunId("run:d3-visibility-base"),
            LoadSources(Path.GetFullPath(baseRoot)), settings);
        // The staged run carries DIFFERENT content (the variant tree), so the
        // invisibility control is discriminating rather than count-equal.
        var stagedContext = new CodeGraphPluginContext(
            repository, null, run, LoadSources(Path.GetFullPath(stagedRoot)), settings);

        using (var store = new LatticeCodeGraphStore(database))
        {
            await PublishAsync(store, repository, plugin,
                new CodeIndexRunId("run:d3-visibility-base"), started, baseContext);
        }

        // Stage the second run (Running) and extract its batches, then observe
        // public paths before the run is completed.
        string stagedPublication;
        string[] stagedNodeIds;
        string[] stagedEdgeIds;
        int stagedUnits;
        using (var store = new LatticeCodeGraphStore(database))
        {
            await_store(store.StoreIndexRunAsync(
                new(repository, run, started, plugins: [plugin.Id])));
            await using (var sink = new CodeGraphIngestionSink(store))
            await using (var session = plugin.CreateSessionAsync(stagedContext).GetAwaiter().GetResult())
            {
                await session.ExtractAsync(sink);
                await sink.CompleteAsync();
            }

            var staged = await store.GetPublishedUnitsAsync(repository);
            stagedUnits = staged.Count;
            stagedPublication = (await store.GetLatestPublicationAsync(repository))?.IndexRunId.Value ?? "<null>";
            stagedNodeIds = staged.SelectMany(unit => unit.Nodes).Select(node => node.Id.Value)
                .Order(StringComparer.Ordinal).ToArray();
            stagedEdgeIds = staged.SelectMany(unit => unit.Edges).Select(edge => edge.Id.Value)
                .Order(StringComparer.Ordinal).ToArray();
        }

        // Complete the staged run and observe again.
        string completedPublication;
        string[] completedNodeIds;
        string[] completedEdgeIds;
        using (var store = new LatticeCodeGraphStore(database))
        {
            await_store(store.CompleteIndexRunAsync(
                new(repository, run, started, CodeIndexRunStatus.Completed, started.AddSeconds(1), [plugin.Id]),
                new(repository, run, [])));
            var completed = await store.GetPublishedUnitsAsync(repository);
            completedPublication = (await store.GetLatestPublicationAsync(repository))?.IndexRunId.Value ?? "<null>";
            completedNodeIds = completed.SelectMany(unit => unit.Nodes).Select(node => node.Id.Value)
                .Order(StringComparer.Ordinal).ToArray();
            completedEdgeIds = completed.SelectMany(unit => unit.Edges).Select(edge => edge.Id.Value)
                .Order(StringComparer.Ordinal).ToArray();
        }

        var dump = new Dictionary<string, object?>
        {
            ["staged_run"] = run.Value,
            ["staged_publication_run"] = stagedPublication,
            ["staged_units"] = stagedUnits,
            ["staged_node_count"] = stagedNodeIds.Length,
            ["staged_edge_count"] = stagedEdgeIds.Length,
            ["staged_node_ids"] = stagedNodeIds,
            ["staged_edge_ids"] = stagedEdgeIds,
            ["completed_publication_run"] = completedPublication,
            ["completed_node_count"] = completedNodeIds.Length,
            ["completed_edge_count"] = completedEdgeIds.Length,
            ["completed_node_ids"] = completedNodeIds,
            ["completed_edge_ids"] = completedEdgeIds,
            ["completed_publication_is_staged_run"] = completedPublication == run.Value,
            ["staged_publication_is_base"] = stagedPublication == "run:d3-visibility-base",
            ["staged_and_completed_edge_sets_differ"] =
                !stagedEdgeIds.SequenceEqual(completedEdgeIds, StringComparer.Ordinal),
        };
        File.WriteAllText(outPath, JsonSerializer.Serialize(dump, JsonOpts));
        Console.WriteLine($"visibility probe written: {outPath}");
        return 0;
    }

    private static int Reopen(string dbPath, string outPath)
    {
        // Same repository scope as the publishing census.
        var repository = new CodeRepositoryId("review:s64:d3-c4");
        object census;
        using (var store = new LatticeCodeGraphStore(Path.GetFullPath(dbPath)))
        {
            census = DumpFacts(store, repository, "reopen", false, Array.Empty<string>(), null);
        }

        File.WriteAllText(outPath, JsonSerializer.Serialize(census, JsonOpts));
        Console.WriteLine($"reopen census written: {outPath}");
        return 0;
    }

    private static void await_store(ValueTask task) => task.GetAwaiter().GetResult();

    private static CodeGraphSource[] LoadSources(string root)
    {
        var files = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".cs", StringComparison.Ordinal) ||
                           path.EndsWith(".csproj", StringComparison.Ordinal))
            .OrderBy(path => Path.GetRelativePath(root, path), StringComparer.Ordinal)
            .ToArray();
        return files.Select(path =>
        {
            var bytes = File.ReadAllBytes(path);
            var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            return new CodeGraphSource(
                relative,
                "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes)),
                _ => ValueTask.FromResult<Stream>(new MemoryStream(bytes, writable: false)));
        }).ToArray();
    }

    private static object DumpFacts(
        LatticeCodeGraphStore store, CodeRepositoryId repository, string mode,
        bool refused, string[] descriptorDigests, object? analysis)
    {
        var inner = typeof(LatticeCodeGraphStore)
            .GetField("_inner", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(store)!;
        var facts = inner.GetType()
            .GetMethod("GetMaterializedFacts", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(inner, [repository])!;
        // ValueTuple element access is most reliable through ITuple.
        var tuple = (System.Runtime.CompilerServices.ITuple)facts;
        var nodes = (IReadOnlyDictionary<string, CodeGraphNode>)tuple[0]!;
        var edges = (IReadOnlyDictionary<string, CodeGraphEdge>)tuple[1]!;

        var publication = store.GetLatestPublicationAsync(repository).GetAwaiter().GetResult();
        // Comparator conventions (documented): the ledger's coarse Category groups
        // symbol kinds (type/callable/namespace/...) as "symbol" while file,
        // project and package keep their kind; the canonical key is a property on
        // symbol nodes and the relative qualified path on file/project nodes.
        static string Category(string kind) => kind switch
        {
            "file" or "project" or "package" => kind,
            _ => "symbol",
        };
        var nodeRecords = nodes.Values
            .Select(node => new Dictionary<string, object?>
            {
                ["Id"] = node.Id.Value,
                ["Category"] = Category(node.Kind.Value),
                ["Canonical"] = Text(node.Properties, "canonical-key") ?? node.QualifiedName,
                ["Kind"] = node.Kind.Value,
                ["Name"] = node.Name,
                ["QualifiedName"] = node.QualifiedName,
            })
            .OrderBy(record => (string)record["Id"]!, StringComparer.Ordinal)
            .ToArray();
        var edgeRecords = edges.Values
            .Select(edge => new Dictionary<string, object?>
            {
                ["Id"] = edge.Id.Value,
                ["Kind"] = edge.Kind.Value,
                ["Source"] = edge.SourceId.Value,
                ["Target"] = edge.TargetId.Value,
                ["Quality"] = edge.Evidence.Quality.ToString().ToLowerInvariant(),
                ["Discriminator"] = null,
                ["Path"] = edge.Evidence.Location?.Path,
                ["StartLine"] = edge.Evidence.Location?.StartLine,
                ["StartColumn"] = edge.Evidence.Location?.StartColumn,
                ["EndLine"] = edge.Evidence.Location?.EndLine,
                ["EndColumn"] = edge.Evidence.Location?.EndColumn,
            })
            .OrderBy(record => (string)record["Id"]!, StringComparer.Ordinal)
            .ToArray();
        var byKind = edges.Values.GroupBy(edge => edge.Kind.Value)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count());

        return new Dictionary<string, object?>
        {
            ["mode"] = mode,
            ["analysis_refused"] = refused,
            ["descriptor_digests"] = descriptorDigests,
            ["project_paths"] = analysis is null
                ? null
                : ProjectPaths(analysis),
            ["publication"] = publication is null
                ? null
                : new { run = publication.IndexRunId.Value, index = publication.IndexIdentity.Value },
            ["nodes"] = nodeRecords,
            ["edges"] = edgeRecords,
            ["counts"] = new Dictionary<string, object?>
            {
                ["nodes"] = nodes.Count,
                ["edges"] = edges.Count,
                ["byKind"] = byKind,
            },
        };
    }

    private static string[] ProjectPaths(object analysis)
    {
        var projects = (System.Collections.IEnumerable)analysis.GetType().GetProperty("Projects")!.GetValue(analysis)!;
        var paths = new List<string>();
        foreach (var project in projects)
        {
            var model = project.GetType().GetProperty("Project")!.GetValue(project)!;
            paths.Add((string)model.GetType().GetProperty("Path")!.GetValue(model)!);
        }

        return paths.Order(StringComparer.Ordinal).ToArray();
    }

    private static string? Text(IReadOnlyDictionary<string, CodePropertyValue> properties, string key) =>
        properties.TryGetValue(key, out var value) && value is CodeTextProperty text ? text.Value : null;

    // ---------------------------------------------------------------- compare

    private static int Compare(string ledgerPath, string censusPath, string reportPath, string[] rest)
    {
        var ledger = JsonDocument.Parse(File.ReadAllText(ledgerPath)).RootElement;
        var census = JsonDocument.Parse(File.ReadAllText(censusPath)).RootElement;

        var ledgerNodes = ledger.GetProperty("nodes").EnumerateArray()
            .ToDictionary(element => element.GetProperty("Id").GetString()!, StringComparer.Ordinal);
        var censusNodes = census.GetProperty("nodes").EnumerateArray()
            .ToDictionary(element => element.GetProperty("Id").GetString()!, StringComparer.Ordinal);
        var ledgerEdges = ledger.GetProperty("edges").EnumerateArray()
            .ToDictionary(element => element.GetProperty("Id").GetString()!, StringComparer.Ordinal);
        var censusEdges = census.GetProperty("edges").EnumerateArray()
            .ToDictionary(element => element.GetProperty("Id").GetString()!, StringComparer.Ordinal);

        // Contract-bearing fields per d3-case-matrix D3-02: exact ID sets, counts,
        // by-kind, and evidence (kind, source, target, location) per edge; node
        // identity fields (kind, canonical, qualified name, coarse category).
        // Advisory fields (node display name, edge evidence quality) are recorded
        // separately: they are not part of the required evidence tuple and show
        // documented record-convention differences between the oracle ledger and
        // production output.
        var nodeIssues = CompareRecords(ledgerNodes, censusNodes, nodeBlockingFields);
        var edgeIssues = CompareRecords(ledgerEdges, censusEdges, edgeBlockingFields);
        var nodeAdvisory = CompareRecords(ledgerNodes, censusNodes, nodeAdvisoryFields);
        var qualityDeltas = CompareRecords(ledgerEdges, censusEdges, edgeAdvisoryFields);

        var byKindMatch = true;
        var ledgerCounts = ledger.GetProperty("counts");
        var censusCounts = census.GetProperty("counts");
        var ledgerByKind = ledgerCounts.GetProperty("byKind").EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetInt32(), StringComparer.Ordinal);
        var censusByKind = censusCounts.GetProperty("byKind").EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetInt32(), StringComparer.Ordinal);
        if (!ledgerByKind.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .SequenceEqual(censusByKind.OrderBy(pair => pair.Key, StringComparer.Ordinal)))
        {
            byKindMatch = false;
        }

        var report = new Dictionary<string, object?>
        {
            ["ledger"] = ledgerPath,
            ["census"] = censusPath,
            // Contract measure for inputs whose documented compile scope differs
            // from the oracle's: every ledger record is present and every shared
            // record agrees on the contract-bearing fields (superset, no conflict).
            ["ledger_subset_match"] =
                !ledgerNodes.Keys.Any(id => !censusNodes.ContainsKey(id)) &&
                !ledgerEdges.Keys.Any(id => !censusEdges.ContainsKey(id)) &&
                nodeIssues.Length == 0 && edgeIssues.Length == 0 &&
                !census.GetProperty("analysis_refused").GetBoolean(),
            ["extra_node_count"] = censusNodes.Keys.Count(id => !ledgerNodes.ContainsKey(id)),
            ["extra_edge_count"] = censusEdges.Keys.Count(id => !ledgerEdges.ContainsKey(id)),
            ["node_ids_equal"] = ledgerNodes.Keys.OrderBy(k => k, StringComparer.Ordinal)
                .SequenceEqual(censusNodes.Keys.OrderBy(k => k, StringComparer.Ordinal)),
            ["edge_ids_equal"] = ledgerEdges.Keys.OrderBy(k => k, StringComparer.Ordinal)
                .SequenceEqual(censusEdges.Keys.OrderBy(k => k, StringComparer.Ordinal)),
            ["counts_equal"] = ledgerCounts.GetProperty("nodes").GetInt32() == censusCounts.GetProperty("nodes").GetInt32() &&
                ledgerCounts.GetProperty("edges").GetInt32() == censusCounts.GetProperty("edges").GetInt32(),
            ["by_kind_equal"] = byKindMatch,
            ["node_field_issues"] = nodeIssues,
            ["edge_field_issues"] = edgeIssues,
            ["node_name_advisory_deltas"] = nodeAdvisory,
            ["edge_quality_deltas"] = qualityDeltas,
            ["ledger_counts"] = new Dictionary<string, object?>
            {
                ["nodes"] = ledgerCounts.GetProperty("nodes").GetInt32(),
                ["edges"] = ledgerCounts.GetProperty("edges").GetInt32(),
            },
            ["census_counts"] = new Dictionary<string, object?>
            {
                ["nodes"] = censusCounts.GetProperty("nodes").GetInt32(),
                ["edges"] = censusCounts.GetProperty("edges").GetInt32(),
            },
            ["analysis_refused"] = census.GetProperty("analysis_refused").GetBoolean(),
            ["descriptor_digests"] = census.GetProperty("descriptor_digests").EnumerateArray()
                .Select(element => element.GetString()).ToArray(),
        };

        string? target = null;
        for (var index = 0; index < rest.Length - 1; index++)
        {
            if (rest[index] == "--target")
            {
                target = rest[index + 1];
            }
        }

        if (target is not null)
        {
            report["occurrence_target"] = target;
        }

        var pass = (bool)report["node_ids_equal"]! && (bool)report["edge_ids_equal"]! &&
            (bool)report["counts_equal"]! && (bool)report["by_kind_equal"]! &&
            nodeIssues.Length == 0 && edgeIssues.Length == 0 && !(bool)report["analysis_refused"]!;
        report["quality_delta_count"] = qualityDeltas.Length;
        report["quality_deltas_flagged_for_qualification"] = qualityDeltas.Length > 0;
        report["node_name_delta_count"] = nodeAdvisory.Length;
        report["advisory_delta_counts"] = new Dictionary<string, object?>
        {
            ["node_name"] = nodeAdvisory.Length,
            ["edge_quality"] = qualityDeltas.Length,
        };
        report["ledger_comparison_pass_subset"] = pass ||
            (report["ledger_subset_match"] as bool? ?? false);
        report["ledger_comparison_pass"] = pass;
        File.WriteAllText(reportPath, JsonSerializer.Serialize(report, JsonOpts));
        Console.WriteLine($"compare written: {reportPath} (pass={pass})");
        return pass ? 0 : 1;
    }

    private static readonly string[] nodeBlockingFields =
        ["Category", "Canonical", "Kind", "QualifiedName"];

    // Advisory: the ledger's project-node Name carries the assembly name while
    // production carries the project name (canonical and qualified names agree).
    private static readonly string[] nodeAdvisoryFields = ["Name"];

    private static readonly string[] edgeBlockingFields =
        ["Kind", "Source", "Target", "Path", "StartLine", "StartColumn", "EndLine", "EndColumn"];

    // Advisory: evidence-quality labels are not part of the D3-02 evidence tuple
    // and differ between documented conventions (WP-01 adjudication).
    private static readonly string[] edgeAdvisoryFields = ["Quality"];

    private static Dictionary<string, object?>[] CompareRecords(
        Dictionary<string, JsonElement> expected, Dictionary<string, JsonElement> actual, string[] fields)
    {
        var issues = new List<Dictionary<string, object?>>();
        foreach (var (id, element) in expected)
        {
            if (!actual.TryGetValue(id, out var produced))
            {
                issues.Add(new Dictionary<string, object?> { ["Id"] = id, ["issue"] = "missing in census" });
                continue;
            }

            foreach (var field in fields)
            {
                var expectedValue = Normalize(element.TryGetProperty(field, out var left) ? left : default);
                var actualValue = Normalize(produced.TryGetProperty(field, out var right) ? right : default);
                if (!string.Equals(expectedValue, actualValue, StringComparison.Ordinal))
                {
                    issues.Add(new Dictionary<string, object?>
                    {
                        ["Id"] = id,
                        ["field"] = field,
                        ["ledger"] = expectedValue,
                        ["census"] = actualValue,
                    });
                }
            }
        }

        foreach (var id in actual.Keys.Where(id => !expected.ContainsKey(id)).OrderBy(id => id, StringComparer.Ordinal))
        {
            issues.Add(new Dictionary<string, object?> { ["Id"] = id, ["issue"] = "unexpected in census" });
        }

        return issues.ToArray();
    }

    private static string? Normalize(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.GetRawText(),
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        _ => element.GetRawText(),
    };
}