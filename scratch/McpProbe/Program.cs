using System.Diagnostics;
using System.Text;
using System.Text.Json;

// Independent MCP protocol client: speaks raw JSON-RPC 2.0 over stdio to the
// Andirit MCP server process. Shares no code with the server.

var serverDll = args[0];
var repoDir = Path.Combine(Path.GetTempPath(), "mcp-probe-" + Guid.NewGuid().ToString("N")[..8]);
Directory.CreateDirectory(repoDir);
File.WriteAllText(Path.Combine(repoDir, "Test.cs"),
    "namespace Test { public class MyClass { public void Method() {} } }");

var psi = new ProcessStartInfo
{
    FileName = "dotnet",
    RedirectStandardInput = true,
    RedirectStandardOutput = true,
    RedirectStandardError = true,
    UseShellExecute = false,
    CreateNoWindow = true
};
psi.ArgumentList.Add(serverDll);
psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__Location"] = repoDir;
psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId"] = "test:probe";
// Keep console logging off the protocol stream (stderr only).
psi.Environment["ANDIRIT_MCP_Logging__Console__LogToStandardErrorThreshold"] = "0";
psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

using var proc = Process.Start(psi)!;
var stderrTask = proc.StandardError.ReadToEndAsync();

var nextId = 0;
var failures = new List<string>();
var stdoutNoiseLines = 0;

async Task<JsonElement> SendAsync(string method, object? paramsObj, bool isNotification = false)
{
    var id = ++nextId;
    var json = isNotification
        ? JsonSerializer.Serialize(new { jsonrpc = "2.0", method, @params = paramsObj })
        : JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = paramsObj });
    await proc.StandardInput.WriteLineAsync(json);
    await proc.StandardInput.FlushAsync();

    if (isNotification) return default;

    while (true)
    {
        var readTask = proc.StandardOutput.ReadLineAsync();
        var completed = await Task.WhenAny(readTask, Task.Delay(TimeSpan.FromSeconds(60)));
        if (completed != readTask) throw new TimeoutException($"no response to {method} within 60s");
        var line = await readTask;
        if (line is null) throw new InvalidOperationException("server closed stdout");
        if (line.Length == 0 || !line.StartsWith('{')) { stdoutNoiseLines++; continue; } // non-protocol noise
        using var resp = JsonDocument.Parse(line);
        var root = resp.RootElement;
        if (root.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.Number && idEl.GetInt32() == id)
        {
            return root.Clone();
        }
    }
}

void Check(string name, bool condition, string detail = "")
{
    Console.WriteLine((condition ? "PASS" : "FAIL") + " " + name + (detail.Length > 0 ? " -- " + detail : ""));
    if (!condition) failures.Add(name + " " + detail);
}

// 1. initialize
var init = await SendAsync("initialize", new
{
    protocolVersion = "2024-11-05",
    capabilities = new { },
    clientInfo = new { name = "mcp-probe", version = "1.0" }
});
Check("initialize.result", init.TryGetProperty("result", out var initResult) && initResult.TryGetProperty("serverInfo", out _));

// 2. initialized notification
await SendAsync("notifications/initialized", new { }, isNotification: true);

// 3. tools/list -> expect 7 tools
var list = await SendAsync("tools/list", new { });
var tools = list.GetProperty("result").GetProperty("tools");
var toolNames = tools.EnumerateArray().Select(t => t.GetProperty("name").GetString()).ToArray();
Console.WriteLine("tools: " + string.Join(",", toolNames!));
Check("tools/list has 7 tools", toolNames!.Length == 7, string.Join(",", toolNames));
foreach (var expected in new[] { "explore", "impact", "navigate", "search", "inspect", "status", "refresh" })
{
    Check("tool present: " + expected, toolNames.Contains(expected));
}

// 4. tools/call explore on registered repo
var explore = await SendAsync("tools/call", new
{
    name = "explore",
    arguments = new { symbol = "Test.MyClass" }
});
var exploreResult = explore.GetProperty("result");
Check("explore not error", exploreResult.TryGetProperty("isError", out var e1) && !e1.GetBoolean());
var exploreText = exploreResult.GetProperty("content")[0].GetProperty("text").GetString()!;
using var exploreDoc = JsonDocument.Parse(exploreText);
Check("explore has freshness", exploreDoc.RootElement.TryGetProperty("freshness", out var fr) && fr.TryGetProperty("state", out var st) && st.ValueKind == JsonValueKind.String,
    exploreText);

// 5. explore with unknown repositoryId -> error envelope not_registered
var badRepo = await SendAsync("tools/call", new
{
    name = "explore",
    arguments = new { symbol = "Test.MyClass", repositoryId = "test:does-not-exist" }
});
var badRepoResult = badRepo.GetProperty("result");
Check("explore unknown repo isError", badRepoResult.TryGetProperty("isError", out var e2) && e2.GetBoolean(), badRepo.GetRawText());
var badRepoText = badRepoResult.GetProperty("content")[0].GetProperty("text").GetString()!;
using var badDoc = JsonDocument.Parse(badRepoText);
Check("explore unknown repo code=not_registered",
    badDoc.RootElement.GetProperty("error").GetProperty("code").GetString() == "not_registered", badRepoText);

// 6. refresh on unregistered repo -> not_registered
var badRefresh = await SendAsync("tools/call", new
{
    name = "refresh",
    arguments = new { repositoryId = "unregistered:repo", mode = "incremental", waitForCompletion = true, timeout = 30 }
});
var badRefreshText = badRefresh.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!;
using var badRefreshDoc = JsonDocument.Parse(badRefreshText);
Check("refresh unregistered code=not_registered",
    badRefresh.GetProperty("result").GetProperty("isError").GetBoolean() &&
    badRefreshDoc.RootElement.GetProperty("error").GetProperty("code").GetString() == "not_registered", badRefreshText);

// 7. unknown tool -> tool_not_found
var unknown = await SendAsync("tools/call", new { name = "no_such_tool", arguments = new { } });
var unknownText = unknown.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!;
using var unknownDoc = JsonDocument.Parse(unknownText);
Check("unknown tool code=tool_not_found",
    unknown.GetProperty("result").GetProperty("isError").GetBoolean() &&
    unknownDoc.RootElement.GetProperty("error").GetProperty("code").GetString() == "tool_not_found", unknownText);

// 8. refresh on registered repo -> success + publicationId starting with run:
var refresh = await SendAsync("tools/call", new
{
    name = "refresh",
    arguments = new { repositoryId = "test:probe", mode = "incremental", waitForCompletion = true, timeout = 60 }
});
var refreshResult = refresh.GetProperty("result");
Check("refresh not error", !refreshResult.GetProperty("isError").GetBoolean());
var refreshText = refreshResult.GetProperty("content")[0].GetProperty("text").GetString()!;
using var refreshDoc = JsonDocument.Parse(refreshText);
var pubId = refreshDoc.RootElement.GetProperty("publicationId").GetString();
Check("refresh publicationId run: prefix", pubId is not null && pubId.StartsWith("run:"), pubId ?? "null");

// 9. status tool
var status = await SendAsync("tools/call", new { name = "status", arguments = new { } });
var statusResult = status.GetProperty("result");
Check("status not error", !statusResult.GetProperty("isError").GetBoolean());

Check("stdout carries only protocol JSON", stdoutNoiseLines == 0, $"{stdoutNoiseLines} noise lines");

// clean shutdown: after stdin EOF the server should exit on its own
proc.StandardInput.Close();
var exited = proc.WaitForExit(15000);
Check("server exits cleanly on stdin EOF", exited, exited ? "" : "still running after 15s");
if (!exited) { try { proc.Kill(); } catch { } }

Console.WriteLine(failures.Count == 0 ? "ALL PROBE CHECKS PASSED" : $"PROBE FAILURES: {failures.Count}");
return failures.Count == 0 ? 0 : 1;
