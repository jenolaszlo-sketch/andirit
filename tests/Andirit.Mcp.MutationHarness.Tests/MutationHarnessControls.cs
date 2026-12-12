using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Andirit.Mcp.MutationHarness.Tests;

/// <summary>
/// Independent qualification of the out-of-process mutation activation bridge
/// (StdioServerFixture env-var forwarding). These controls run against the
/// ORDINARY Release server build (no Stryker instrumentation) and therefore
/// prove the production-boundary and isolation properties of the bridge:
/// a production artifact must contain no mutant-activation behavior, and the
/// bridge must not leak state between processes. The positive direction
/// (instrumented child actually executes the activated mutant) is proven by
/// the scoped Stryker smoke campaign recorded in D-H306.
///
/// The raw JSON-RPC client below is deliberately minimal and independent of
/// the server's serialization/dispatch code.
/// </summary>
public sealed class MutationHarnessControls
{
    private static string ServerDll =>
        Path.Combine(AppContext.BaseDirectory, "Andirit.Mcp.Server.dll");

    private static string MakeRepo()
    {
        var dir = Path.Combine(Path.GetTempPath(), "andirit-mh-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "Test.cs"),
            "namespace Test { public class MyClass { public void Method() {} } }");
        return dir;
    }

    private sealed class ServerProc : IAsyncDisposable
    {
        public Process Process = null!;
        public string RepoDir = null!;
        public int NextId;
        public bool ExitedCleanly;

        public static ServerProc Start(string repoDir, IDictionary<string, string>? extraEnv = null)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "dotnet",
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add(ServerDll);
            psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__Location"] = repoDir;
            psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId"] = "test:mh";
            psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
            if (extraEnv != null)
            {
                foreach (var kv in extraEnv) psi.Environment[kv.Key] = kv.Value;
            }
            var s = new ServerProc { Process = Process.Start(psi)!, RepoDir = repoDir };
            return s;
        }

        public async Task<JsonElement> CallAsync(string method, object? parameters = null)
        {
            var id = ++NextId;
            var json = JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = parameters });
            await Process.StandardInput.WriteLineAsync(json);
            await Process.StandardInput.FlushAsync();
            while (true)
            {
                var read = Process.StandardOutput.ReadLineAsync();
                var done = await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(60)));
                Assert.True(done == read, $"no response to {method}");
                var line = await read;
                Assert.NotNull(line);
                if (line.Length == 0 || !line.StartsWith('{')) continue;
                using var doc = JsonDocument.Parse(line);
                if (doc.RootElement.TryGetProperty("id", out var idEl) &&
                    idEl.ValueKind == JsonValueKind.Number && idEl.GetInt32() == id)
                {
                    return doc.RootElement.Clone();
                }
            }
        }

        public async Task InitializeAndListToolsAsync()
        {
            var init = await CallAsync("initialize", new
            {
                protocolVersion = "2024-11-05",
                capabilities = new { },
                clientInfo = new { name = "mh", version = "1.0" }
            });
            Assert.False(init.TryGetProperty("error", out _), "initialize returned an error envelope");
            await CallAsync("notifications/initialized");
            var list = await CallAsync("tools/list");
            Assert.False(list.TryGetProperty("error", out _), "tools/list returned an error envelope");
            var tools = list.GetProperty("result").GetProperty("tools");
            Assert.Equal(7, tools.GetArrayLength());
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                if (!Process.HasExited)
                {
                    Process.StandardInput.Close();
                    ExitedCleanly = Process.WaitForExit(5000);
                    if (!ExitedCleanly) Process.Kill();
                }
                else
                {
                    ExitedCleanly = true;
                }
            }
            catch { try { Process.Kill(); } catch { } }
            Process.Dispose();
            try { Directory.Delete(RepoDir, true); } catch { }
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task MH_NC_01_ProductionServerIgnoresStrykerMutantEnvVars()
    {
        // Negative control: if ordinary production artifacts contained mutation-activation
        // behavior, setting the activation channel to an unknown mutant id could change
        // behavior or break startup. It must be completely ignored.
        await using var server = ServerProc.Start(MakeRepo(), new Dictionary<string, string>
        {
            ["STRYKER_MUTANT_ID_CONTROL_VAR"] = "STRYKER_ACTIVE_MUTANT_ID",
            ["STRYKER_ACTIVE_MUTANT_ID"] = "999",
        });
        await server.InitializeAndListToolsAsync();
    }

    [Fact]
    public async Task MH_NC_02_ProductionServerIgnoresMalformedMutantEnvVars()
    {
        await using var server = ServerProc.Start(MakeRepo(), new Dictionary<string, string>
        {
            ["STRYKER_MUTANT_ID_CONTROL_VAR"] = "STRYKER_ACTIVE_MUTANT_ID",
            ["STRYKER_ACTIVE_MUTANT_ID"] = "not-a-number",
        });
        await server.InitializeAndListToolsAsync();
    }

    [Fact]
    public void MH_NC_03_ReleaseDllIsNotInstrumented()
    {
        // The exact dll the bridge launches must not contain Stryker's injected control type.
        var bytes = File.ReadAllBytes(ServerDll);
        var needle = Encoding.UTF8.GetBytes("MutantControl");
        var found = IndexOf(bytes, needle) >= 0;
        Assert.False(found, "server dll contains 'MutantControl' — instrumentation leaked into Release output");

        // And the loaded assembly in this (non-instrumented) test host has no such type.
        var asm = typeof(Andirit.Mcp.Server.Host.McpServerHost).Assembly;
        Type[] types;
        try { types = asm.GetTypes(); }
        catch (System.Reflection.ReflectionTypeLoadException rtle) { types = rtle.Types.Where(t => t != null).ToArray()!; }
        Assert.DoesNotContain(types, t => t.Name == "MutantControl");
    }

    [Fact]
    public async Task MH_NC_04_NoOrphanServerProcessesAfterDispose()
    {
        var repo = MakeRepo();
        var server = ServerProc.Start(repo);
        var pid = server.Process.Id;
        await server.InitializeAndListToolsAsync();
        await server.DisposeAsync();
        Assert.True(server.ExitedCleanly, "server did not exit on stdin EOF within 5s");
        await Task.Delay(500);
        // The spawned child must be gone: no stale server process may outlive the fixture.
        var stillAlive = false;
        try { using var p = Process.GetProcessById(pid); stillAlive = !p.HasExited; }
        catch (ArgumentException) { /* process gone — expected */ }
        Assert.False(stillAlive, $"orphaned server process pid={pid} still alive after DisposeAsync");
    }

    [Fact]
    public async Task MH_NC_05_ConcurrentChildrenWithDifferentMutantIdsAreIsolated()
    {
        // Two servers with different (bogus) activation values concurrently: env is
        // per-process by OS contract, so neither child can observe the other's value.
        var repoA = MakeRepo();
        var repoB = MakeRepo();
        await using var a = ServerProc.Start(repoA, new Dictionary<string, string>
        {
            ["STRYKER_MUTANT_ID_CONTROL_VAR"] = "STRYKER_ACTIVE_MUTANT_ID",
            ["STRYKER_ACTIVE_MUTANT_ID"] = "1",
        });
        await using var b = ServerProc.Start(repoB, new Dictionary<string, string>
        {
            ["STRYKER_MUTANT_ID_CONTROL_VAR"] = "STRYKER_ACTIVE_MUTANT_ID",
            ["STRYKER_ACTIVE_MUTANT_ID"] = "2",
        });
        await Task.WhenAll(a.InitializeAndListToolsAsync(), b.InitializeAndListToolsAsync());
    }

    [Fact]
    public async Task MH_PC_00_UnmutatedServerRetainsCorrectBehavior()
    {
        // Positive baseline: the unmutated production server serves initialize,
        // tool discovery and a real tool call against a registered repository.
        await using var server = ServerProc.Start(MakeRepo());
        await server.InitializeAndListToolsAsync();
        var explore = await server.CallAsync("tools/call", new
        {
            name = "explore",
            arguments = new { symbol = "Test.MyClass", repositoryId = "test:mh" }
        });
        Assert.False(explore.TryGetProperty("error", out _), "explore returned an error envelope");
        var result = explore.GetProperty("result");
        Assert.False(result.TryGetProperty("isError", out var isErr) && isErr.GetBoolean(),
            "explore reported isError=true on a fresh registered repository");
    }

    private static int IndexOf(byte[] haystack, byte[] needle)
    {
        for (var i = 0; i <= haystack.Length - needle.Length; i++)
        {
            var match = true;
            for (var j = 0; j < needle.Length; j++)
            {
                if (haystack[i + j] != needle[j]) { match = false; break; }
            }
            if (match) return i;
        }
        return -1;
    }
}
