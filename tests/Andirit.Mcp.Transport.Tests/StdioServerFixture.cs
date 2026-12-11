using System.Diagnostics;
using System.Text.Json;
using Xunit;

namespace Andirit.Mcp.Transport.Tests;

/// <summary>
/// Launches the real Andirit MCP server executable over stdio and speaks raw
/// JSON-RPC 2.0 to it. This client shares no serialization, dispatch, or tool
/// registration code with the server, so it qualifies the production transport
/// boundary independently of the in-process ToolRegistry path.
/// </summary>
public sealed class StdioServerFixture : IAsyncDisposable
{
    private readonly Process _process;
    private int _nextId;
    public int StdoutNoiseLines { get; private set; }
    public string RepositoryId { get; }
    public string RepositoryDir { get; }

    public StdioServerFixture()
    {
        RepositoryDir = Path.Combine(Path.GetTempPath(), "andirit-transport-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(RepositoryDir);
        File.WriteAllText(Path.Combine(RepositoryDir, "Test.cs"),
            "namespace Test { public class MyClass { public void Method() {} } }");
        RepositoryId = "test:transport";

        // Prefer the copy next to the test assembly: mutation runs (Stryker.NET)
        // inject the instrumented server dll there, and the launched process must
        // load that copy. Fall back to the server project's own build output.
        var localCopy = Path.Combine(AppContext.BaseDirectory, "Andirit.Mcp.Server.dll");
        var projectOutput = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "src", "Andirit.Mcp.Server", "bin", "Release", "net10.0", "Andirit.Mcp.Server.dll"));
        var serverDll = File.Exists(localCopy) ? localCopy : projectOutput;
        if (!File.Exists(serverDll))
        {
            throw new FileNotFoundException("Server assembly not found", serverDll);
        }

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
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__Location"] = RepositoryDir;
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId"] = RepositoryId;
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

        // Forward Stryker.NET mutant activation to the spawned server process.
        // Stryker instruments the server assembly with MutantControl.IsActive(id)
        // guards and activates one mutant inside the test-host process; the child
        // process must be told the same id through the env-var channel so the
        // instrumented code in the child activates the same mutant.
        var activeMutant = ReadActiveMutantId();
        if (activeMutant is int mutantId && mutantId >= 0)
        {
            psi.Environment["STRYKER_MUTANT_ID_CONTROL_VAR"] = "STRYKER_ACTIVE_MUTANT_ID";
            psi.Environment["STRYKER_ACTIVE_MUTANT_ID"] = mutantId.ToString();
        }

        _process = Process.Start(psi) ?? throw new InvalidOperationException("failed to start server");
    }

    public async Task<JsonElement> SendAsync(string method, object? parameters, bool isNotification = false)
    {
        var id = ++_nextId;
        var json = isNotification
            ? JsonSerializer.Serialize(new { jsonrpc = "2.0", method, @params = parameters })
            : JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = parameters });
        await _process.StandardInput.WriteLineAsync(json);
        await _process.StandardInput.FlushAsync();

        if (isNotification)
        {
            return default;
        }

        while (true)
        {
            var readTask = _process.StandardOutput.ReadLineAsync();
            var completed = await Task.WhenAny(readTask, Task.Delay(TimeSpan.FromSeconds(60)));
            Assert.True(completed == readTask, $"no response to {method} within 60s");
            var line = await readTask;
            Assert.NotNull(line);
            if (line.Length == 0 || !line.StartsWith('{'))
            {
                StdoutNoiseLines++;
                continue;
            }

            using var resp = JsonDocument.Parse(line);
            var root = resp.RootElement;
            if (root.TryGetProperty("id", out var idEl) &&
                idEl.ValueKind == JsonValueKind.Number && idEl.GetInt32() == id)
            {
                return root.Clone();
            }
        }
    }

    private static int? ReadActiveMutantId()
    {
        // Env-var channel first (VSTest runner sets these on the test host).
        var controlVar = Environment.GetEnvironmentVariable("STRYKER_MUTANT_ID_CONTROL_VAR");
        if (!string.IsNullOrEmpty(controlVar) &&
            int.TryParse(Environment.GetEnvironmentVariable(controlVar), out var envId))
        {
            return envId;
        }

        // In-proc channel: the instrumented MutantControl static in the loaded
        // server assembly holds the active mutant for this test-host process.
        try
        {
            var asm = typeof(Andirit.Mcp.Server.Host.McpServerHost).Assembly;
            Type[] types;
            try { types = asm.GetTypes(); }
            catch (System.Reflection.ReflectionTypeLoadException rtle) { types = rtle.Types.Where(t => t != null).ToArray()!; }
            var control = types.FirstOrDefault(t => t.Name == "MutantControl");
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic;
            var prop = control?.GetProperty("ActiveMutant", flags);
            var field = control?.GetField("ActiveMutant", flags);
            var raw = prop?.GetValue(null) ?? field?.GetValue(null);
            if (raw is int id)
            {
                return id;
            }
        }
        catch
        {
            // Not an instrumented assembly (normal run) — no mutant to forward.
        }

        return null;
    }

    public bool WaitForExit(int milliseconds) => _process.WaitForExit(milliseconds);

    public void CloseStdin() => _process.StandardInput.Close();

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!_process.HasExited)
            {
                _process.StandardInput.Close();
                if (!_process.WaitForExit(5000))
                {
                    _process.Kill();
                }
            }
        }
        catch
        {
            try { _process.Kill(); } catch { }
        }

        _process.Dispose();
        try { Directory.Delete(RepositoryDir, true); } catch { }
        await Task.CompletedTask;
    }
}
