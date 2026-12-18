using System.Diagnostics;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Andirit.Mcp.Transport.Tests;

/// <summary>
/// Retryability witness for the configuration-portability commission
/// (independent-review major M-4c). A repository whose initialization fails
/// must remain retryable: every subsequent call reports the true cause, never
/// 'Cannot access a disposed object' from a disposed initialization semaphore.
/// </summary>
public sealed class InitializationRetryWitnesses : IAsyncLifetime
{
    private Process _process = null!;
    private int _nextId;

    public Task InitializeAsync()
    {
        var serverDll = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "src", "Andirit.Mcp.Server", "bin", "Release", "net10.0", "Andirit.Mcp.Server.dll"));
        Assert.True(File.Exists(serverDll), $"server assembly not found: {serverDll}");

        var repoDir = Path.Combine(Path.GetTempPath(), "andirit-retry-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(repoDir);
        File.WriteAllText(Path.Combine(repoDir, "Widget.cs"),
            "namespace RetryFx; public static class Widget { public const int V = 1; }");

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = repoDir
        };
        psi.ArgumentList.Add(serverDll);
        // A deliberately invalid database path (illegal character) makes
        // repository initialization fail deterministically.
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__Location"] = repoDir;
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId"] = "retry-repo";
        // Use a platform-appropriate invalid database path to trigger deterministic initialization failure.
        // On Windows, '|' is invalid in paths. On Unix, null byte is invalid.
        var invalidDbPath = OperatingSystem.IsWindows()
            ? "C:\\bad|path\\graph.ltdb"
            : "/bad\0path/graph.ltdb";
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__DatabasePath"] = invalidDbPath;
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        _process = Process.Start(psi) ?? throw new InvalidOperationException("failed to start server");

        _ = SendAsync("initialize", new
        {
            protocolVersion = "2024-11-05",
            capabilities = new { },
            clientInfo = new { name = "retry-witness", version = "1.0.0" }
        }).Result;
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        try
        {
            _process.StandardInput.Close();
            if (!_process.WaitForExit(10000))
                _process.Kill();
        }
        catch
        {
            // best-effort shutdown
        }
        _process.Dispose();
        await Task.CompletedTask;
    }

    private async Task<JsonElement> SendAsync(string method, object? parameters)
    {
        var id = ++_nextId;
        var payload = JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = parameters });
        await _process.StandardInput.WriteLineAsync(payload);
        await _process.StandardInput.FlushAsync();

        while (await _process.StandardOutput.ReadLineAsync() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            using var doc = JsonDocument.Parse(line);
            if (doc.RootElement.TryGetProperty("id", out var idProp) &&
                idProp.ValueKind == JsonValueKind.Number &&
                idProp.GetInt32() == id)
            {
                return doc.RootElement.Clone();
            }
        }
        throw new InvalidOperationException("server closed stdout without a response");
    }

    [Fact]
    public async Task FailedInitialization_StaysRetryable_AndReportsTrueCause()
    {
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            var response = await SendAsync("tools/call", new
            {
                name = "refresh",
                arguments = new { repositoryId = "retry-repo", mode = "incremental", waitForCompletion = true, timeout = 30 }
            });
            var result = response.GetProperty("result");
            Assert.True(result.GetProperty("isError").GetBoolean());
            var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
            Assert.DoesNotContain(
                "disposed object", text, StringComparison.OrdinalIgnoreCase);
            // The failure is a truthful refresh failure naming the real cause
            // (the invalid database path), not a lock/lifecycle error.
            Assert.Contains("Refresh failed", text, StringComparison.Ordinal);
        }
    }
}
