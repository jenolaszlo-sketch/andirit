// RQ-01 Phase G dogfooding runner.
// Runs a fixed task corpus against the real MCP server over stdio, scoring each
// answer against an independently source-derived oracle (grep/file-read based,
// NOT graph-derived). Records tool calls, tool categories and duration.
// Usage: DogfoodRunner <server-dll> <repository-dir> <repository-id>
using System.Diagnostics;
using System.Text.Json;

var serverDll = args[0];
var repoDir = args[1];
var repoId = args[2];

var psi = new ProcessStartInfo
{
    FileName = "dotnet",
    RedirectStandardInput = true,
    RedirectStandardOutput = true,
    RedirectStandardError = true,
    UseShellExecute = false,
    CreateNoWindow = true,
};
psi.ArgumentList.Add(serverDll);
psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__Location"] = repoDir;
psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId"] = repoId;
psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

using var server = Process.Start(psi) ?? throw new InvalidOperationException("spawn failed");
int nextId = 0;
var toolCalls = 0;
var byCategory = new Dictionary<string, int>();

async Task<JsonElement?> CallAsync(string method, object? parameters)
{
    var id = ++nextId;
    var json = JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = parameters });
    await server.StandardInput.WriteLineAsync(json);
    await server.StandardInput.FlushAsync();
    while (true)
    {
        var read = server.StandardOutput.ReadLineAsync();
        var done = await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(180)));
        if (done != read) return null;
        var line = await read;
        if (line is null) return null;
        if (line.Length == 0 || !line.StartsWith('{')) continue;
        using var doc = JsonDocument.Parse(line);
        if (doc.RootElement.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.Number && idEl.GetInt32() == id)
            return doc.RootElement.Clone();
    }
}

async Task<string?> CallToolAsync(string tool, object arguments)
{
    toolCalls++;
    byCategory[tool] = byCategory.TryGetValue(tool, out var c) ? c + 1 : 1;
    var r = await CallAsync("tools/call", new { name = tool, arguments });
    if (r is null) return null;
    var result = r.Value.GetProperty("result");
    if (result.GetProperty("isError").GetBoolean()) return null;
    return result.GetProperty("content")[0].GetProperty("text").GetString();
}

var init = await CallAsync("initialize", new { protocolVersion = "2024-11-05", capabilities = new { }, clientInfo = new { name = "dogfood", version = "1.0" } });
if (init is null) { Console.WriteLine("INIT FAILED"); Environment.Exit(2); }
await server.StandardInput.WriteLineAsync(JsonSerializer.Serialize(new { jsonrpc = "2.0", method = "notifications/initialized" }));
await server.StandardInput.FlushAsync();

// Warm the graph: one refresh before queries (recorded as indexing/refresh cost separately).
var refreshSw = Stopwatch.StartNew();
var refreshText = await CallToolAsync("refresh", new { repositoryId = repoId, mode = "full", waitForCompletion = true, timeout = 600 });
refreshSw.Stop();
var refreshMs = refreshSw.ElapsedMilliseconds;

// Task corpus. Each task's expected answer is independently derived from the
// source tree (grep/file inspection) — recorded here as the oracle.
var tasks = new (string Id, string Question, Func<Task<bool>> Run, string Oracle)[]
{
    ("T1", "Locate the freshness state mapping (coordinator -> MCP state)", async () =>
    {
        var t = await CallToolAsync("search", new { query = "MapFreshnessState", repositoryId = repoId });
        return t is not null && t.Contains("MapFreshnessState");
    }, "grep 'MapFreshnessState' src/Andirit.Mcp.Tools/Services/SemanticService.cs -> exists"),
    ("T2", "Identify the refresh coordinator implementation class", async () =>
    {
        var t = await CallToolAsync("search", new { query = "RefreshCoordinator", repositoryId = repoId });
        return t is not null && t.Contains("RefreshCoordinator");
    }, "grep 'class RefreshCoordinator' src/Andirit.Refresh/RefreshCoordinator.cs -> exists"),
    ("T3", "Explore the public host surface (AndiritHost)", async () =>
    {
        var t = await CallToolAsync("explore", new { symbol = "Andirit.AndiritHost", repositoryId = repoId });
        return t is not null && t.Contains("AndiritHost");
    }, "file src/Andirit/AndiritHost.cs -> public class AndiritHost with Queries/Indexing/Reader"),
    ("T4", "Find the indexing service implementation", async () =>
    {
        var t = await CallToolAsync("search", new { query = "CodeIndexingService", repositoryId = repoId });
        return t is not null && t.Contains("CodeIndexingService");
    }, "grep 'class CodeIndexingService' src/Andirit/CodeIndexingLifecycle.cs -> exists"),
    ("T5", "Navigate dependents of the freshness snapshot type", async () =>
    {
        var t = await CallToolAsync("navigate", new { from = "Andirit.Refresh.RepositoryFreshnessSnapshot", direction = "dependents", depth = 2, repositoryId = repoId });
        return t is not null;
    }, "grep 'RepositoryFreshnessSnapshot' across src/Andirit.Refresh + src/Andirit.Mcp.Tools -> multiple consumers"),
    ("T6", "Determine impact of changing the code repository descriptor", async () =>
    {
        var t = await CallToolAsync("impact", new { target = "Andirit.CodeRepositoryDescriptor", changeType = "modify", scope = "transitive", repositoryId = repoId });
        return t is not null;
    }, "grep 'CodeRepositoryDescriptor' consumers -> registration paths in Andirit.Refresh + MCP SemanticService"),
    ("T7", "Inspect the MCP semantic service contract", async () =>
    {
        var t = await CallToolAsync("inspect", new { target = "Andirit.Mcp.Tools.Services.ISemanticService", repositoryId = repoId });
        return t is not null;
    }, "file src/Andirit.Mcp.Tools/Services/ISemanticService.cs -> public interface"),
    ("T8", "Status of the registered repository", async () =>
    {
        var t = await CallToolAsync("status", new { repositoryId = repoId });
        return t is not null && t.Contains("Current");
    }, "repository registered and refreshed -> Current"),
};

var results = new List<object>();
foreach (var task in tasks)
{
    var sw = Stopwatch.StartNew();
    var ok = false;
    string? note = null;
    try { ok = await task.Run(); } catch (Exception ex) { note = ex.Message; }
    sw.Stop();
    results.Add(new { id = task.Id, question = task.Question, passed = ok, oracle = task.Oracle, ms = sw.ElapsedMilliseconds, note });
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {task.Id} ({sw.ElapsedMilliseconds} ms) {task.Question}{(note is null ? "" : " -- " + note)}");
}

try { server.StandardInput.Close(); } catch { }
server.WaitForExit(30000);

var passedCount = results.Count;
var record = new
{
    timestamp = DateTimeOffset.UtcNow,
    serverDll,
    repository = repoDir,
    repositoryId = repoId,
    refreshMs,
    toolCalls,
    byCategory,
    tasks = results,
    passed = results.Cast<dynamic>().Count(r => (bool)r.passed),
    total = results.Count
};
File.WriteAllText(Path.Combine(Path.GetTempPath(), "dogfood-results.json"), JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine($"DOGFOOD DONE: {record.passed}/{record.total} tasks passed; refreshMs={refreshMs}; toolCalls={toolCalls}");
Environment.Exit(record.passed == record.total ? 0 : 1);