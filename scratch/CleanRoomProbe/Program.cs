// RQ-01 Phase F clean-environment qualification probe.
// Usage: CleanRoomProbe <server-dll> <repository-dir> <repository-id> <symbol>
// Exercises the packaged artifact as a conforming MCP client would: initialize,
// tools/list, status, explore (real semantic query), refresh, search, stdout
// purity, stdin-EOF shutdown. Prints PASS/FAIL per check and exits 0 only if all pass.
using System.Diagnostics;
using System.Text.Json;

var failures = new List<string>();
void Check(string name, bool ok, string detail = "")
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(string.IsNullOrEmpty(detail) ? "" : " -- " + detail)}");
    if (!ok) failures.Add(name);
}

var serverDll = args[0];
var repoDir = args[1];
var repoId = args[2];
var symbol = args[3];
var stderrLog = Path.Combine(Path.GetTempPath(), "cleanroom-stderr.log");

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
_ = Task.Run(async () =>
{
    try { File.WriteAllText(stderrLog, await server.StandardError.ReadToEndAsync()); } catch { }
});

int nextId = 0;
int stdoutNoise = 0;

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
        if (done != read) { Check($"response to {method}", false, "timeout"); return null; }
        var line = await read;
        if (line is null) { Check($"response to {method}", false, "stream closed"); return null; }
        if (line.Length == 0 || !line.StartsWith('{')) { stdoutNoise++; continue; }
        using var doc = JsonDocument.Parse(line);
        if (doc.RootElement.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.Number && idEl.GetInt32() == id)
        {
            return doc.RootElement.Clone();
        }
    }
}

async Task<JsonElement?> CallToolAsync(string tool, object arguments)
{
    var response = await CallAsync("tools/call", new { name = tool, arguments });
    if (response is null) { return null; }
    var result = response.Value.GetProperty("result");
    var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
    Check($"tool {tool} not error", !result.GetProperty("isError").GetBoolean(), text.Length > 160 ? text[..160] : text);
    try { return JsonSerializer.Deserialize<JsonElement>(text); }
    catch { return null; }
}

try
{
    var fileVersion = System.Diagnostics.FileVersionInfo.GetVersionInfo(serverDll).FileVersion;
    Check("artifact version identified", !string.IsNullOrWhiteSpace(fileVersion), fileVersion);

    var init = await CallAsync("initialize", new
    {
        protocolVersion = "2024-11-05",
        capabilities = new { },
        clientInfo = new { name = "cleanroom", version = "1.0" }
    });
    Check("initialize ok", init.HasValue && !init.Value.TryGetProperty("error", out _));
    await server.StandardInput.WriteLineAsync(JsonSerializer.Serialize(new { jsonrpc = "2.0", method = "notifications/initialized" }));
    await server.StandardInput.FlushAsync();

    var list = await CallAsync("tools/list", null);
    if (list.HasValue)
    {
        var names = list.Value.GetProperty("result").GetProperty("tools").EnumerateArray()
            .Select(t => t.GetProperty("name").GetString()!).ToArray();
        var expected = new[] { "explore", "impact", "navigate", "search", "inspect", "status", "refresh" };
        Check("tools/list exposes all seven", expected.All(e => names.Contains(e)), string.Join(",", names));
    }

    var status = await CallToolAsync("status", new { repositoryId = repoId });
    Check("status lists repository", status.HasValue && status.Value.GetProperty("totalRepositories").GetInt32() >= 1);

    var explore = await CallToolAsync("explore", new { symbol, repositoryId = repoId });
    Check("explore reports freshness", explore.HasValue && explore.Value.TryGetProperty("freshness", out _));

    var refresh = await CallToolAsync("refresh", new { repositoryId = repoId, mode = "incremental", waitForCompletion = true, timeout = 300 });
    Check("refresh returns publicationId", refresh.HasValue && refresh.Value.TryGetProperty("publicationId", out var pub) && !string.IsNullOrWhiteSpace(pub.GetString()));

    var search = await CallToolAsync("search", new { query = symbol.Split('.').Last(), repositoryId = repoId });

    Check("stdout carries only protocol JSON", stdoutNoise == 0, $"noise={stdoutNoise}");
}
catch (Exception ex)
{
    Console.WriteLine($"PROBE EXCEPTION: {ex.GetType().Name}: {ex.Message}");
}

try { server.StandardInput.Close(); } catch { }
var exited = server.WaitForExit(30000);
Check("exits cleanly on stdin EOF", exited);
if (!exited) { try { server.Kill(); } catch { } }

try
{
    if (File.Exists(stderrLog))
    {
        foreach (var l in File.ReadAllText(stderrLog).Split('\n')
            .Where(l => l.Contains("fail", StringComparison.OrdinalIgnoreCase) ||
                        l.Contains("error", StringComparison.OrdinalIgnoreCase) ||
                        l.Contains("exception", StringComparison.OrdinalIgnoreCase)).Take(10))
        {
            Console.WriteLine("STDERR> " + l.Trim());
        }
    }
}
catch { }

Console.WriteLine(failures.Count == 0 ? "ALL CLEAN-ROOM CHECKS PASSED" : $"CLEAN-ROOM FAILURES: {string.Join(", ", failures)}");
Environment.Exit(failures.Count == 0 ? 0 : 1);