using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Andirit;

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
                ["reopen", var db, var outPath] => Reopen(db, outPath),
                ["compare", var ledger, var census, var report, .. var rest] => Compare(ledger, census, report, rest),
                _ => Fail("usage: types <db> | census <root> <db> <out> | reopen <db> <out> | compare <ledger> <census> <report>"),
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
        var context = new CodeGraphPluginContext(repository, null, run, sources);

        var analysis = CSharpCodeGraphPlugin.PrepareAnalysisAsync(context).GetAwaiter().GetResult();
        var refused = !analysis.Universe.IsComplete;
        var descriptorDigests = analysis.Projects
            .Where(project => project.Verified is not null)
            .Select(project => $"{project.Project.Path}#{project.Verified.Descriptor.DescriptorDigest}")
            .Order(StringComparer.Ordinal)
            .ToArray();

        object census;
        using (var store = new LatticeCodeGraphStore(database))
        {
            await_store(store.UpsertRepositoryAsync(new(repository)));
            await_store(store.StoreIndexRunAsync(
                new(repository, run, started, plugins: [plugin.Id])));
            await using (var sink = new CodeGraphIngestionSink(store))
            await using (var session = plugin.CreateSessionAsync(context).GetAwaiter().GetResult())
            {
                await session.ExtractAsync(sink);
                await sink.CompleteAsync();
            }

            await_store(store.CompleteIndexRunAsync(
                new(repository, run, started, CodeIndexRunStatus.Completed, started.AddSeconds(1), [plugin.Id]),
                new(repository, run, [])));
            census = DumpFacts(store, repository, "census", refused, descriptorDigests, analysis);
        }

        File.WriteAllText(outPath, JsonSerializer.Serialize(census, JsonOpts));
        Console.WriteLine($"census written: {outPath}");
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

        var nodeIssues = CompareRecords(ledgerNodes, censusNodes, nodeFields);
        var edgeIssues = CompareRecords(ledgerEdges, censusEdges, edgeFields);
        var qualityDeltas = CompareRecords(ledgerEdges, censusEdges, edgeQualityFields);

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
            ["node_ids_equal"] = ledgerNodes.Keys.OrderBy(k => k, StringComparer.Ordinal)
                .SequenceEqual(censusNodes.Keys.OrderBy(k => k, StringComparer.Ordinal)),
            ["edge_ids_equal"] = ledgerEdges.Keys.OrderBy(k => k, StringComparer.Ordinal)
                .SequenceEqual(censusEdges.Keys.OrderBy(k => k, StringComparer.Ordinal)),
            ["counts_equal"] = ledgerCounts.GetProperty("nodes").GetInt32() == censusCounts.GetProperty("nodes").GetInt32() &&
                ledgerCounts.GetProperty("edges").GetInt32() == censusCounts.GetProperty("edges").GetInt32(),
            ["by_kind_equal"] = byKindMatch,
            ["node_field_issues"] = nodeIssues,
            ["edge_field_issues"] = edgeIssues,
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
        report["ledger_comparison_pass"] = pass;
        File.WriteAllText(reportPath, JsonSerializer.Serialize(report, JsonOpts));
        Console.WriteLine($"compare written: {reportPath} (pass={pass})");
        return pass ? 0 : 1;
    }

    private static readonly string[] nodeFields =
        ["Category", "Canonical", "Kind", "Name", "QualifiedName"];

    private static readonly string[] edgeFields =
        ["Kind", "Source", "Target", "Path", "StartLine", "StartColumn", "EndLine", "EndColumn"];

    // Quality labels are reported as adjudication deltas: identity, endpoints and
    // location are the contract-bearing fields; a quality-label difference does
    // not by itself fail the ledger comparison (D3 known-delta rule).
    private static readonly string[] edgeQualityFields = ["Quality"];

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