using System.Diagnostics;
using System.Text.Json;
using Xunit;

namespace Andirit.Mcp.Integration.Tests;

/// <summary>
/// Startup regression witness for ANDIRIT-MCP-OPERATIONAL-ROBUSTNESS-AND-DIAGNOSTICS-01.
///
/// Reproduces the Policy Store operational failure: the consumer's
/// <c>appsettings.json</c> registers its repository via the <c>Path</c> field while
/// the released baseline model bound only the canonical <c>Location</c> field. The
/// configuration binder does not enforce <c>required</c>, so <c>Location</c> bound
/// to <c>null</c> and <c>RepositoryRouter.NormalizeLocation(null)</c> dereferenced
/// it, throwing <see cref="NullReferenceException"/> during server startup
/// (<c>McpServerHost.RegisterRepositoriesAsync</c> / <c>LazyRepository.InitializeAsync</c>).
///
/// This witness starts the real server DLL in a working directory carrying a
/// "Path"-only appsettings.json (mirroring the Policy Store configuration) and
/// verifies the server starts, completes MCP initialization, and answers `status`
/// — i.e. no startup crash and the repository resolves via the <c>Path</c> alias.
/// </summary>
public sealed class StartupRegressionWitness : IAsyncLifetime
{
    private Process _process = null!;
    private StreamWriter _stdin = null!;
    private StreamReader _stdout = null!;
    private string _cwd = null!;
    private int _nextId;

    public Task InitializeAsync()
    {
        var serverDll = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "src", "Andirit.Mcp.Server", "bin", "Release", "net10.0", "Andirit.Mcp.Server.dll"));
        Assert.True(File.Exists(serverDll), $"server assembly not found: {serverDll}");

        // Mirror the Policy Store consumer appsettings.json: the repository is
        // registered via "Path", not the canonical "Location".
        _cwd = Path.Combine(Path.GetTempPath(), "andirit-startup-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_cwd);
        File.WriteAllText(Path.Combine(_cwd, "appsettings.json"), """
        {
          "McpServer": {
            "Repositories": [
              { "Path": "POLICYSTORE_ROOT", "RepositoryId": "policy-store-sharp" }
            ],
            "Transport": "Stdio",
            "Storage": { "Mode": "InMemory" }
          }
        }
        """.Replace("POLICYSTORE_ROOT", _cwd.Replace("\\", "\\\\")));

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = serverDll,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = _cwd,
        };
        _process = Process.Start(psi) ?? throw new InvalidOperationException("failed to start server");
        _stdin = _process.StandardInput;
        _stdout = _process.StandardOutput;

        // Drain stderr so a blocked error stream cannot deadlock the transport.
        _ = Task.Run(() =>
        {
            try { while (!_process.StandardError.EndOfStream) { _ = _process.StandardError.ReadLine(); } } catch { }
        });

        // The test itself performs MCP initialization (and asserts on it); the
        // server process is now running and ready to accept requests.
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        try { _stdin?.Close(); } catch { }
        if (!_process.WaitForExit(10000)) _process.Kill();
        _process.Dispose();
    }

    private async Task<JsonElement> SendAsync(string method, object? parameters)
    {
        var id = ++_nextId;
        var payload = JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = parameters });
        await _stdin.WriteLineAsync(payload);
        await _stdin.FlushAsync();

        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < 20000)
        {
            string? line;
            try { line = await _stdout.ReadLineAsync(); } catch { break; }
            if (line == null) break;
            if (string.IsNullOrWhiteSpace(line)) continue;
            try
            {
                using var doc = JsonDocument.Parse(line);
                if (doc.RootElement.TryGetProperty("id", out var idProp) &&
                    idProp.ValueKind == JsonValueKind.Number &&
                    idProp.GetInt32() == id)
                {
                    return doc.RootElement.Clone();
                }
            }
            catch { }
        }
        throw new InvalidOperationException($"server did not respond to {method} (id {id})");
    }

    [Fact]
    public async Task PathAliasConfiguration_StartsServerAndAnswersStatus()
    {
        // MCP initialization must succeed: against the released baseline the
        // server terminated with NullReferenceException before accepting requests.
        var init = await SendAsync("initialize", new
        {
            protocolVersion = "2024-11-05",
            capabilities = new { },
            clientInfo = new { name = "startup-witness", version = "1.0.0" }
        });
        if (init.TryGetProperty("error", out var initErr))
        {
            var errText = init.TryGetProperty("error", out var e) ? e.GetProperty("message").GetString() : "<no message>";
            throw new InvalidOperationException($"initialize returned error: {errText}");
        }
        Assert.False(init.TryGetProperty("error", out _));
        Assert.Equal("andirit-mcp",
            init.GetProperty("result").GetProperty("serverInfo").GetProperty("name").GetString());

        // `status` must resolve the repository registered via the "Path" alias and
        // report it (even as Stale when the source graph is incomplete) rather
        // than crashing at startup.
        var status = await SendAsync("tools/call", new
        {
            name = "status",
            arguments = new { }
        });
        var payload = status.GetProperty("result");
        if (payload.TryGetProperty("isError", out var isErr) && isErr.GetBoolean())
        {
            var errText = payload.TryGetProperty("content", out var content) ? content[0].GetProperty("text").GetString() : "<no text>";
            throw new InvalidOperationException($"status returned error: {errText}");
        }
        // The tool payload is JSON text inside content[0].text.
        var contentText = payload.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var doc = JsonDocument.Parse(contentText);
        var repos = doc.RootElement.GetProperty("repositories");
        Assert.Equal(1, repos.GetArrayLength());
        Assert.Equal("policy-store-sharp", repos[0].GetProperty("repositoryId").GetString());

        // The resolved location must be the configured working directory, proving
        // the "Path" alias was honored instead of dereferencing a null Location.
        var location = repos[0].GetProperty("location").GetString()!;
        Assert.Equal(_cwd.Replace("\\", "/"), location.Replace("\\", "/"));
    }
}
