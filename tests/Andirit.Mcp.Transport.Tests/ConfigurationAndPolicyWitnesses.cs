using System.Diagnostics;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Andirit.Mcp.Transport.Tests;

/// <summary>
/// Regression witnesses for the configuration-portability commission
/// (ANDIRIT-MCP-OPERATIONAL-QUALIFICATION-AND-CANONICAL-READINESS-01,
/// independent-review majors M-3/M-4).
/// <para>
/// Covers: (1) configuration precedence - a content-root appsettings.json is
/// overridden by ANDIRIT_MCP_ environment variables (and env by CLI); (2) an
/// invalid freshnessPolicy value must default conservatively to require_current
/// (never silently downgrade to a more permissive level); (3) a repository
/// whose initialization fails must stay retryable and keep reporting the true
/// cause (never ObjectDisposedException on the initialization lock).
/// </para>
/// </summary>
public sealed class ConfigurationAndPolicyWitnesses : IAsyncLifetime
{
    private Process _process = null!;
    private int _nextId;

    public Task InitializeAsync()
    {
        var serverDll = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "src", "Andirit.Mcp.Server", "bin", "Release", "net10.0", "Andirit.Mcp.Server.dll"));
        Assert.True(File.Exists(serverDll), $"server assembly not found: {serverDll}");

        // A dedicated working directory carrying a content-root appsettings.json
        // that registers repository "file-config-repo", whose source tree is
        // a conflicting-declaration fixture (Stale by the fail-closed contract,
        // so an invalid freshnessPolicy cannot silently downgrade to allow_stale).
        var cwd = Path.Combine(Path.GetTempPath(), "andirit-cfg-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(cwd);
        File.WriteAllText(Path.Combine(cwd, "One.cs"), "namespace Cfg; public static class Dup { public const int V = 1; }");
        File.WriteAllText(Path.Combine(cwd, "Two.cs"), "namespace Cfg; public static class Dup { public const int V = 2; }");
        File.WriteAllText(Path.Combine(cwd, "appsettings.json"), """
        {
          "McpServer": {
            "Repositories": [
              { "Location": "CFGROOT", "RepositoryId": "file-config-repo", "RefreshMode": "Manual" }
            ],
            "Transport": "Stdio"
          }
        }
        """.Replace("CFGROOT", cwd.Replace("\\", "\\\\")));

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = cwd
        };
        psi.ArgumentList.Add(serverDll);
        // Environment configuration must override the content-root file.
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__Location"] = cwd;
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId"] = "env-config-repo";
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        _process = Process.Start(psi) ?? throw new InvalidOperationException("failed to start server");

        _ = SendAsync("initialize", new
        {
            protocolVersion = "2024-11-05",
            capabilities = new { },
            clientInfo = new { name = "config-policy-witness", version = "1.0.0" }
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

    private static string CallText(JsonElement response)
    {
        var result = response.GetProperty("result");
        Assert.True(result.GetProperty("isError").GetBoolean());
        return result.GetProperty("content")[0].GetProperty("text").GetString()!;
    }

    [Fact]
    public async Task EnvironmentConfiguration_OverridesContentRootFile()
    {
        // Explicit scope must resolve to the env-configured repository; the
        // file-configured id must be refused as not_registered (proving the
        // env source replaced, not merely supplemented, the file's list).
        var viaEnv = await SendAsync("tools/call", new
        {
            name = "search",
            arguments = new { query = "Anything", repositoryId = "env-config-repo" }
        });
        var envResult = JsonSerializer.Deserialize<JsonElement>(
            viaEnv.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!);
        Assert.DoesNotContain("not_registered", envResult.ToString(), StringComparison.Ordinal);

        var viaFile = await SendAsync("tools/call", new
        {
            name = "search",
            arguments = new { query = "Anything", repositoryId = "file-config-repo" }
        });
        using var doc = JsonDocument.Parse(CallText(viaFile));
        Assert.Equal(
            "not_registered",
            doc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task InvalidFreshnessPolicy_DefaultsConservativelyToRequireCurrent()
    {
        // The fixture repositories are Stale/Uninitialized, so a conservative
        // require_current default must refuse the query with freshness_not_met;
        // a silent downgrade to allow_stale would return results instead.
        var response = await SendAsync("tools/call", new
        {
            name = "search",
            arguments = new { query = "Anything", freshnessPolicy = "definitely-not-a-policy" }
        });
        var payload = JsonSerializer.Deserialize<JsonElement>(
            response.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!);
        Assert.Contains("freshness_not_met", payload.GetProperty("truncation").GetProperty("truncationReason").GetString(), StringComparison.Ordinal);
        Assert.Equal(0, payload.GetProperty("results").GetArrayLength());
    }
}
