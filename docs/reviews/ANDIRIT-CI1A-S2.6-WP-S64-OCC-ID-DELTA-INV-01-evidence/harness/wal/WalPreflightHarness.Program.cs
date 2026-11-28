using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LatticeDbSharp;

namespace InvHarness;

/// <summary>
/// Independent WAL-aware preflight investigation harness.
/// Builds engine-representable store fixtures, invokes the production
/// compatibility preflight (via its private entry point, reflection),
/// attempts production writable opens, and records file-level hashes.
/// Nothing here modifies production source; it only observes.
/// </summary>
internal static class Program
{
    // Labels/values mirror Andirit.LatticeDb.LatticeCodeGraphStore exactly.
    private const string MetadataLabel = "HetuMetadata";
    private const string OccurrenceMetaLabel = "AndiritOccurrenceMeta";
    private const string OccurrenceUnitLabel = "AndiritOccurrenceUnit";
    private const string SchemaKey = "schema";
    private const int CurrentSchemaVersion = 2;
    private const int CurrentOccurrenceSchemaVersion = 3;
    private const string OccurrenceNamespace = "andirit-occurrence-facts/3";
    private const int Generation = 3;

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    private static int Main(string[] args)
    {
        var cmd = args.Length > 0 ? args[0] : "";
        try
        {
            return cmd switch
            {
                "env" => Env(),
                "inventory" => Inventory(args[1]),
                "write" => WriteBase(args[1], args[2]),
                "writer" => Writer(args[1], args[2], args[3]),
                "walcorrupt" => WalCorrupt(args[1], args[2]),
                "deletewal" => DeleteWal(args[1]),
                "preflight" => Preflight(args[1]),
                "openstore" => OpenStore(args[1]),
                "holdlock" => HoldLock(args[1], args[2]),
                "dumpstate" => DumpState(args[1], args[2]),
                "readpreflightpairs" => ReadPreflightPairs(args[1]),
                _ => Fail($"unknown command '{cmd}'"),
            };
        }
        catch (Exception exception)
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                command = cmd,
                harness_exception = exception.GetType().FullName + ": " + exception.Message,
            }, JsonOpts));
            return 2;
        }
    }

    private static int Fail(string message)
    {
        Console.WriteLine(JsonSerializer.Serialize(new { error = message }, JsonOpts));
        return 2;
    }

    private static int Env()
    {
        var optionsType = typeof(LatticeDatabaseOptions);
        var defaults = new LatticeDatabaseOptions();
        var props = optionsType.GetProperties()
            .Select(p => $"{p.Name}={p.GetValue(defaults)}")
            .ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            machine = Environment.MachineName,
            os = Environment.OSVersion.VersionString,
            process_arch = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
            dotnet = Environment.Version.ToString(),
            framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            native_library_env = Environment.GetEnvironmentVariable("LATTICEDBSHARP_NATIVE_LIBRARY"),
            lattice_native_version = SafeNativeVersion(),
            lattice_database_options_defaults = props,
            preflight_options = "Create=false, ReadOnly=true, EnableWal=false, Lock=true (default)",
            writable_default_options = "Create=true, ReadOnly=false, EnableWal=" + defaults.EnableWal + ", Lock=true (default)",
        }, JsonOpts));
        return 0;
    }

    private static string SafeNativeVersion()
    {
        try
        {
            using var db = LatticeDatabase.Open(":memory:");
            return "opened (version check requires API)";
        }
        catch (Exception exception)
        {
            return "open failed: " + exception.GetType().Name + ": " + exception.Message;
        }
    }

    private sealed class FileEntry(string path, long length, string sha256)
    {
        public string path { get; } = path;
        public long length { get; } = length;
        public string sha256 { get; } = sha256;
    }

    private static List<FileEntry> Snapshot(string dir)
    {
        var result = new List<FileEntry>();
        if (!Directory.Exists(dir))
        {
            return result;
        }

        foreach (var path in Directory.GetFiles(dir).OrderBy(p => p, StringComparer.Ordinal))
        {
            var info = new FileInfo(path);
            try
            {
                result.Add(new FileEntry(
                    Path.GetFileName(path),
                    info.Length,
                    Sha256(path)));
            }
            catch (IOException exception)
            {
                // Another process holds the file (engine lock): record that fact
                // instead of failing the measurement.
                result.Add(new FileEntry(
                    Path.GetFileName(path) + " [unreadable: " + exception.GetType().Name + "]",
                    info.Length,
                    "unavailable"));
            }
        }

        return result;
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static bool SameSnapshot(List<FileEntry> a, List<FileEntry> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var index = 0; index < a.Count; index++)
        {
            if (!string.Equals(a[index].path, b[index].path, StringComparison.Ordinal)
                || a[index].length != b[index].length
                || !string.Equals(a[index].sha256, b[index].sha256, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static int Inventory(string dir)
    {
        Console.WriteLine(JsonSerializer.Serialize(new { dir, files = Snapshot(dir) }, JsonOpts));
        return 0;
    }

    // Meta payload replicates the production PersistedOccurrenceMeta JSON shape
    // (default STJ options, PascalCase, enum-as-int) so the production loader
    // deserializes it exactly as it would a production row.
    private static string MetaPayload(int schema, string ns, int generation, string repositoryId = "repo/delta-inv")
    {
        var row = new StringBuilder();
        row.Append('{');
        row.Append("\"SchemaVersion\":").Append(schema);
        row.Append(",\"Namespace\":").Append(JsonEncoded(ns));
        row.Append(",\"RepositoryId\":").Append(JsonEncoded(repositoryId));
        row.Append(",\"PublicationIndexRunId\":").Append(JsonEncoded("run/1"));
        row.Append(",\"IndexIdentity\":").Append(JsonEncoded("index/1"));
        row.Append(",\"SnapshotIdentity\":null");
        row.Append(",\"IsConsistentSnapshot\":false");
        row.Append(",\"FactCount\":0");
        row.Append(",\"UnitCount\":1");
        row.Append(",\"PageCount\":1");
        row.Append(",\"AnalysisIncluded\":false");
        row.Append(",\"CoverageState\":0");
        row.Append(",\"ScopeId\":null");
        row.Append(",\"UniverseId\":null");
        row.Append(",\"CompleteCoverage\":false");
        row.Append(",\"RequiresAuthority\":false");
        row.Append(",\"IdentityGeneration\":").Append(generation);
        row.Append('}');
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(row.ToString()));
    }

    private static string JsonEncoded(string value) => JsonSerializer.Serialize(value);

    private static string UnitPayload(string repositoryId = "repo/delta-inv")
    {
        var row = new StringBuilder();
        row.Append('{');
        row.Append("\"RepositoryId\":").Append(JsonEncoded(repositoryId));
        row.Append(",\"PluginId\":").Append(JsonEncoded("inv-harness"));
        row.Append(",\"IndexUnitId\":").Append(JsonEncoded("unit/1"));
        row.Append(",\"AnalysisIncluded\":false");
        row.Append(",\"Facts\":[]");
        row.Append(",\"Coverage\":null");
        row.Append(",\"Authority\":null");
        row.Append(",\"RequiresAuthority\":false");
        row.Append(",\"AuthorityPublicationIndexRunId\":null");
        row.Append('}');
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(row.ToString()));
    }

    private static void UpsertRow(LatticeDatabase db, LatticeTransaction txn, string label, string key, string payload)
    {
        using (var del = db.Prepare($"MATCH (s:{label}) WHERE s.key = $key DELETE s"))
        {
            del.Bind("key", LatticeValue.From(key));
            using var result = del.Execute(txn);
            result.ReadAll();
        }

        using var create = db.Prepare($"CREATE (:{label} {{key: $k, payload: $p}})");
        create.Bind("k", LatticeValue.From(key));
        create.Bind("p", LatticeValue.From(payload));
        using (var createResult = create.Execute(txn))
        {
            createResult.ReadAll();
        }
    }

    private static void WriteHetuMetadata(LatticeDatabase db, LatticeTransaction txn, int schemaVersion)
    {
        using (var del = db.Prepare($"MATCH (s:{MetadataLabel}) WHERE s.key = $key DELETE s"))
        {
            del.Bind("key", LatticeValue.From(SchemaKey));
            using var result = del.Execute(txn);
            result.ReadAll();
        }

        using var create = db.Prepare($"CREATE (:{MetadataLabel} {{key: $k, schemaVersion: $v}})");
        create.Bind("k", LatticeValue.From(SchemaKey));
        create.Bind("v", LatticeValue.From((long)schemaVersion));
        using (var createResult = create.Execute(txn))
        {
            createResult.ReadAll();
        }
    }

    private static int WriteBase(string dir, string storeCase)
    {
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "store.lattice");
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        var wal = path + "-wal";
        if (File.Exists(wal))
        {
            File.Delete(wal);
        }

        using (var db = LatticeDatabase.Open(path, new LatticeDatabaseOptions { Create = true }))
        {
            using var txn = db.BeginWriteTransaction();
            WriteHetuMetadata(db, txn, CurrentSchemaVersion);
            switch (storeCase)
            {
                case "compat":
                    UpsertRow(db, txn, OccurrenceMetaLabel, "repo/delta-inv", MetaPayload(CurrentOccurrenceSchemaVersion, OccurrenceNamespace, Generation));
                    break;
                case "incompat-gen2":
                    UpsertRow(db, txn, OccurrenceMetaLabel, "repo/delta-inv", MetaPayload(CurrentOccurrenceSchemaVersion, OccurrenceNamespace, 2));
                    break;
                case "incompat-schema1":
                    UpsertRow(db, txn, OccurrenceMetaLabel, "repo/delta-inv", MetaPayload(1, OccurrenceNamespace, 1));
                    break;
                case "incompat-ns":
                    UpsertRow(db, txn, OccurrenceMetaLabel, "repo/delta-inv", MetaPayload(CurrentOccurrenceSchemaVersion, "andirit-occurrence-facts/2", Generation));
                    break;
                case "units-only":
                    UpsertRow(db, txn, OccurrenceUnitLabel, "repo/delta-inv\ninv-harness\nunit/1", UnitPayload());
                    break;
                case "empty":
                    break;
                default:
                    return Fail($"unknown store case '{storeCase}'");
            }

            txn.Commit();
        }

        Console.WriteLine(JsonSerializer.Serialize(new { dir, store_case = storeCase, files = Snapshot(dir) }, JsonOpts));
        return 0;
    }

    /// <summary>Child writer process: mutates a store then either dies abruptly
    /// (kill protocol) after a committed or uncommitted write.</summary>
    private static int Writer(string dir, string mode, string readyFile)
    {
        var path = Path.Combine(dir, "store.lattice");
        var filler = new string('x', 512);
        using var db = LatticeDatabase.Open(path, new LatticeDatabaseOptions { Create = false });
        switch (mode)
        {
            case "commit-incompat":
            {
                using var txn = db.BeginWriteTransaction();
                UpsertRow(db, txn, OccurrenceMetaLabel, "repo/delta-inv", MetaPayload(CurrentOccurrenceSchemaVersion, OccurrenceNamespace, 2));
                txn.Commit();
                break;
            }

            case "commit-compat":
            {
                using var txn = db.BeginWriteTransaction();
                UpsertRow(db, txn, OccurrenceMetaLabel, "repo/delta-inv", MetaPayload(CurrentOccurrenceSchemaVersion, OccurrenceNamespace, Generation));
                txn.Commit();
                break;
            }

            case "commit-schema1":
            {
                using var txn = db.BeginWriteTransaction();
                UpsertRow(db, txn, OccurrenceMetaLabel, "repo/delta-inv", MetaPayload(1, "andirit-occurrence-facts/1", 1));
                txn.Commit();
                break;
            }

            case "nocommit-incompat":
            {
                // Write more than one 4 KiB WAL frame without committing so the
                // frames reach disk, then die abruptly.
                using var txn = db.BeginWriteTransaction();
                for (var index = 0; index < 40; index++)
                {
                    UpsertRow(db, txn, OccurrenceMetaLabel, "repo/delta-inv\nfiller/" + index.ToString(CultureInfo.InvariantCulture), MetaPayload(CurrentOccurrenceSchemaVersion, OccurrenceNamespace, 2) + filler);
                }

                UpsertRow(db, txn, OccurrenceMetaLabel, "repo/delta-inv", MetaPayload(CurrentOccurrenceSchemaVersion, OccurrenceNamespace, 2));
                break;
            }

            default:
                return Fail($"unknown writer mode '{mode}'");
        }

        File.WriteAllText(readyFile, "ready");
        Thread.Sleep(Timeout.Infinite);
        return 0;
    }

    private static int WalCorrupt(string dir, string mode)
    {
        var path = Path.Combine(dir, "store.lattice");
        var wal = path + "-wal";
        switch (mode)
        {
            case "garbage":
                File.WriteAllBytes(wal, Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("This is not a LatticeDB write-ahead log. ", 64))));
                break;
            case "torn":
            {
                var bytes = File.ReadAllBytes(wal);
                // 4 KiB header + one full frame + half of the next: a hard kill
                // can leave exactly this shape.
                var length = 4096 + 4096 + 2048;
                if (bytes.Length > length)
                {
                    File.WriteAllBytes(wal, bytes.Take(length).ToArray());
                }

                break;
            }

            case "uuid":
            {
                var bytes = File.ReadAllBytes(wal);
                if (bytes.Length > 24)
                {
                    // The database UUID lives at a fixed offset in the WAL header.
                    bytes[20] ^= 0xff;
                    File.WriteAllBytes(wal, bytes);
                }

                break;
            }

            case "appendtorn":
            {
                using var stream = new FileStream(wal, FileMode.Append, FileAccess.Write);
                var torn = new byte[2048];
                Random.Shared.NextBytes(torn);
                stream.Write(torn);
                stream.Flush();
                break;
            }

            case "directory":
            File.Delete(wal);
                Directory.CreateDirectory(wal);
                break;
            default:
                return Fail($"unknown corrupt mode '{mode}'");
        }

        Console.WriteLine(JsonSerializer.Serialize(new { dir, corrupt_mode = mode, files = Snapshot(dir) }, JsonOpts));
        return 0;
    }

    private static int DeleteWal(string dir)
    {
        var wal = Path.Combine(dir, "store.lattice") + "-wal";
        if (File.Exists(wal))
        {
            File.Delete(wal);
        }

        Console.WriteLine(JsonSerializer.Serialize(new { dir, deleted_wal = true, files = Snapshot(dir) }, JsonOpts));
        return 0;
    }

    private static int Preflight(string dir)
    {
        var path = Path.Combine(dir, "store.lattice");
        var before = Snapshot(dir);
        string outcome;
        string? detail = null;
        try
        {
            var method = typeof(Andirit.LatticeCodeGraphStore).GetMethod(
                "PreflightOccurrenceCompatibilityCore",
                BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException("preflight entry point not found");
            method.Invoke(null, [path]);
            outcome = "accepted";
        }
        catch (TargetInvocationException wrapper) when (wrapper.InnerException is not null)
        {
            outcome = "refused";
            detail = wrapper.InnerException.GetType().FullName + ": " + wrapper.InnerException.Message;
        }

        var after = Snapshot(dir);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            dir,
            operation = "preflight (production PreflightOccurrenceCompatibilityCore, ReadOnly=true EnableWal=false)",
            outcome,
            detail,
            files_unchanged = SameSnapshot(before, after),
            files_before = before,
            files_after = after,
        }, JsonOpts));
        return 0;
    }

    private static int OpenStore(string dir)
    {
        var before = Snapshot(dir);
        string outcome;
        string? detail = null;
        try
        {
            using var store = new Andirit.LatticeCodeGraphStore(Path.Combine(dir, "store.lattice"));
            outcome = "opened";
            detail = store.CheckHealthAsync().GetAwaiter().GetResult().Status.ToString();
        }
        catch (Exception exception)
        {
            var root = exception is AggregateException aggregate && aggregate.InnerException is not null
                ? aggregate.InnerException
                : exception;
            outcome = "failed";
            detail = root.GetType().FullName + ": " + root.Message;
        }

        var after = Snapshot(dir);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            dir,
            operation = "writable open (production LatticeCodeGraphStore constructor)",
            outcome,
            detail,
            files_unchanged = SameSnapshot(before, after),
            files_before = before,
            files_after = after,
        }, JsonOpts));
        return 0;
    }

    private static int DumpState(string dir, string mode)
    {
        var path = Path.Combine(dir, "store.lattice");
        var before = Snapshot(dir);
        var metas = new List<Dictionary<string, string>>();
        var unitCount = 0;
        string? schema = null;
        try
        {
            var options = mode switch
            {
                "checkpointed" => new LatticeDatabaseOptions { Create = false, ReadOnly = true },
                "readonly-waltrue" => new LatticeDatabaseOptions { Create = false, ReadOnly = true, EnableWal = true },
                _ => new LatticeDatabaseOptions { Create = false },
            };
            using var db = LatticeDatabase.Open(path, options);
            using var txn = db.BeginReadTransaction();
            using (var query = db.Prepare($"MATCH (s:{OccurrenceMetaLabel}) RETURN s.key, s.payload"))
            {
                using var result = query.Execute(txn);
                foreach (var row in result.ReadAll())
                {
                    var key = row.GetValue(0).AsString();
                    var payload = row.GetValue(1).AsString();
                    var json = JsonDocument.Parse(Convert.FromBase64String(payload)).RootElement;
                    metas.Add(new Dictionary<string, string>
                    {
                        ["key"] = key,
                        ["SchemaVersion"] = json.GetProperty("SchemaVersion").ToString(),
                        ["Namespace"] = json.GetProperty("Namespace").GetString() ?? "",
                        ["RepositoryId"] = json.GetProperty("RepositoryId").GetString() ?? "",
                        ["IdentityGeneration"] = json.GetProperty("IdentityGeneration").ToString(),
                    });
                }
            }

            using (var query = db.Prepare($"MATCH (s:{OccurrenceUnitLabel}) RETURN count(s)"))
            {
                using var result = query.Execute(txn);
                var rows = result.ReadAll();
                unitCount = rows.Count == 0 ? 0 : (int)rows[0].GetValue(0).AsInt64();
            }

            using (var query = db.Prepare($"MATCH (s:{MetadataLabel}) WHERE s.key = $key RETURN s.schemaVersion"))
            {
                query.Bind("key", LatticeValue.From(SchemaKey));
                using var result = query.Execute(txn);
                var rows = result.ReadAll();
                schema = rows.Count == 0 ? "absent" : rows[0].GetValue(0).AsInt64().ToString(CultureInfo.InvariantCulture);
            }

            txn.Commit();
        }
        catch (Exception exception)
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                dir,
                mode,
                dump_exception = exception.GetType().FullName + ": " + exception.Message,
                files_before = before,
                files_after = Snapshot(dir),
            }, JsonOpts));
            return 1;
        }

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            dir,
            mode,
            hetu_schema_version = schema,
            occurrence_metas = metas,
            occurrence_unit_count = unitCount,
            files_unchanged = SameSnapshot(before, Snapshot(dir)),
            files_before = before,
            files_after = Snapshot(dir),
        }, JsonOpts));
        return 0;
    }

    /// <summary>Child process that opens a store and holds it (simulating an
    /// intervening writer or a crashed writer), then never returns.</summary>
    private static int HoldLock(string dir, string readyFile)
    {
        var path = Path.Combine(dir, "store.lattice");
        using var db = LatticeDatabase.Open(path, new LatticeDatabaseOptions { Create = false });
        File.WriteAllText(readyFile, "ready");
        Thread.Sleep(Timeout.Infinite);
        return 0;
    }

    /// <summary>Exactly what the preflight reads, for cross-checking.</summary>
    private static int ReadPreflightPairs(string dir)
    {
        var path = Path.Combine(dir, "store.lattice");
        using var db = LatticeDatabase.Open(path, new LatticeDatabaseOptions { Create = false, ReadOnly = true, EnableWal = false });
        using var txn = db.BeginReadTransaction();
        var metas = new List<string>();
        var units = 0;
        using (var query = db.Prepare($"MATCH (s:{OccurrenceMetaLabel}) RETURN s.key, s.payload"))
        {
            using var result = query.Execute(txn);
            foreach (var row in result.ReadAll())
            {
                var payload = row.GetValue(1).AsString();
                var json = JsonDocument.Parse(Convert.FromBase64String(payload)).RootElement;
                metas.Add($"key={row.GetValue(0).AsString()} schema={json.GetProperty("SchemaVersion")} ns={json.GetProperty("Namespace")} gen={json.GetProperty("IdentityGeneration")}");
            }
        }

        using (var query = db.Prepare($"MATCH (s:{OccurrenceUnitLabel}) RETURN count(s)"))
        {
            using var result = query.Execute(txn);
            var rows = result.ReadAll();
            units = rows.Count == 0 ? 0 : (int)rows[0].GetValue(0).AsInt64();
        }

        txn.Commit();
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            dir,
            preflight_view_metas = metas,
            preflight_view_unit_count = units,
        }, JsonOpts));
        return 0;
    }
}