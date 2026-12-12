// Timeout adjudication probe: spawns the built server over stdio with bounded
// waits and reports (a) whether initialize is answered and (b) whether the
// process exits on stdin EOF. Both are the deterministic behavioral witnesses
// behind Stryker's ambiguous Timeout classification.
using System.Diagnostics;
using System.Text.Json;

var serverDll = args.Length > 0 ? args[0] : throw new ArgumentException("server dll path required");
var repoDir = Path.Combine(Path.GetTempPath(), "andirit-adj-" + Guid.NewGuid().ToString("N")[..8]);
Directory.CreateDirectory(repoDir);
File.WriteAllText(Path.Combine(repoDir, "Test.cs"), "namespace Test { public class MyClass { public void Method() {} } }");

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
psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId"] = "test:adj";
psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

using var server = Process.Start(psi) ?? throw new InvalidOperationException("spawn failed");

// (a) initialize answered within 8s?
var init = JsonSerializer.Serialize(new
{
    jsonrpc = "2.0",
    id = 1,
    method = "initialize",
    @params = new
    {
        protocolVersion = "2024-11-05",
        capabilities = new { },
        clientInfo = new { name = "adj", version = "1.0" }
    }
});
await server.StandardInput.WriteLineAsync(init);
await server.StandardInput.FlushAsync();
var readTask = server.StandardOutput.ReadLineAsync();
var answered = await Task.WhenAny(readTask, Task.Delay(8000)) == readTask;
Console.WriteLine($"INITIALIZE_ANSWERED={answered}");
if (answered)
{
    Console.WriteLine($"INITIALIZE_LINE={(await readTask)?.Length ?? 0}");
}

// (b) exits on stdin EOF within 8s?
try { server.StandardInput.Close(); } catch { }
var exited = server.WaitForExit(8000);
Console.WriteLine($"EXITED_ON_EOF={exited}");
if (!exited)
{
    try { server.Kill(); } catch { }
}
try { Directory.Delete(repoDir, true); } catch { }
Console.WriteLine("PROBE_DONE");