using System.Diagnostics;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Andirit.Mcp.Transport.Tests;

/// <summary>
/// Regression witnesses for the final-release qualification commission
/// (R-01 numeric FreshnessPolicy ordinals and R-04 failed-initialization
/// visibility).
/// </summary>
public sealed class PolicyOrdinalWitnesses : IAsyncLifetime
{
    private Process _process = null!;
    private int _nextId;

    public Task InitializeAsync()
    {
        var serverDll = ServerAssembly.Path();
        var cwd = Path.Combine(Path.GetTempPath(), "andirit-policy-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(cwd);
        // Conflicting declarations make the graph legitimately Stale, so a
        // request that silently downgrades to allow_stale returns results while
        // require_current refuses with freshness_not_met.
        File.WriteAllText(Path.Combine(cwd, "One.cs"), "namespace Pol; public static class Dup { public const int V = 1; }");
        File.WriteAllText(Path.Combine(cwd, "Two.cs"), "namespace Pol; public static class Dup { public const int V = 2; }");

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
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__Location"] = cwd;
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId"] = "policy-repo";
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        _process = Process.Start(psi) ?? throw new InvalidOperationException("failed to start server");
        _ = SendAsync("initialize", new
        {
            protocolVersion = "2024-11-05",
            capabilities = new { },
            clientInfo = new { name = "policy-ordinal-witness", version = "1.0.0" }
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

    private async Task<JsonElement> CallToolAsync(string name, object arguments)
    {
        var response = await SendAsync("tools/call", new { name, arguments });
        var result = response.GetProperty("result");
        Assert.False(result.GetProperty("isError").GetBoolean(),
            $"tool {name} returned an error: {result.GetProperty("content")[0].GetProperty("text").GetString()}");
        return JsonSerializer.Deserialize<JsonElement>(
            result.GetProperty("content")[0].GetProperty("text").GetString()!);
    }

    private static string? TruncationReason(JsonElement payload)
    {
        return payload.TryGetProperty("truncation", out var truncation) &&
               truncation.TryGetProperty("truncationReason", out var reason)
            ? reason.GetString()
            : null;
    }

    private static object ArgumentsForTool(string tool, string? policy)
    {
        var baseArgs = new Dictionary<string, object?>
        {
            ["repositoryId"] = "policy-repo"
        };
        switch (tool)
        {
            case "search":
                baseArgs["query"] = "Pol.Dup";
                break;
            case "explore":
                baseArgs["symbol"] = "Pol.Dup";
                break;
            case "impact":
                baseArgs["target"] = "Pol.Dup";
                break;
            case "navigate":
                baseArgs["from"] = "Pol.Dup";
                baseArgs["direction"] = "callers";
                break;
            case "inspect":
                baseArgs["target"] = "Pol.Dup";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(tool));
        }
        if (policy is not null)
            baseArgs["freshnessPolicy"] = policy;
        return baseArgs;
    }

    [Theory]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("+1")]
    [InlineData(" 1 ")]
    [InlineData("0")]
    public async Task NumericFreshnessPolicy_IsConservativelyRejected_AcrossAllQueryTools(string numeric)
    {
        foreach (var tool in new[] { "search", "explore", "impact", "navigate", "inspect" })
        {
            var payload = await CallToolAsync(tool, ArgumentsForTool(tool, numeric));
            Assert.Equal("freshness_not_met", TruncationReason(payload));
            if (payload.TryGetProperty("results", out var results))
                Assert.Equal(0, results.GetArrayLength());
        }
    }

    [Fact]
    public async Task AbsentOrNullFreshnessPolicy_DefaultsConservativelyToRequireCurrent()
    {
        var absent = await CallToolAsync("search", ArgumentsForTool("search", null));
        Assert.Equal("freshness_not_met", TruncationReason(absent));

        var nullArg = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["repositoryId"] = "policy-repo",
            ["query"] = "Pol.Dup",
            ["freshnessPolicy"] = null
        });
        var response = await SendAsync("tools/call", new { name = "search", arguments = nullArg });
        var result = response.GetProperty("result");
        Assert.False(result.GetProperty("isError").GetBoolean());
        var payload = JsonSerializer.Deserialize<JsonElement>(
            result.GetProperty("content")[0].GetProperty("text").GetString()!);
        Assert.Equal("freshness_not_met", TruncationReason(payload));
    }

    [Theory]
    [InlineData("allow_stale")]
    [InlineData("ALLOW_STALE")]
    [InlineData("Allow_Stale")]
    [InlineData("allowstale")]
    [InlineData("AllowStale")]
    public async Task SupportedTextualPolicyValues_AreAcceptedCaseInsensitively_AndStillServeStaleData(string textual)
    {
        var payload = await CallToolAsync("search", ArgumentsForTool("search", textual));
        Assert.NotEqual("freshness_not_met", TruncationReason(payload));
        Assert.True(payload.GetProperty("totalCount").GetInt32() > 0,
            $"expected stale results for textual policy '{textual}'");
        Assert.Equal("Stale", payload.GetProperty("freshness").GetProperty("state").GetString());
    }

    [Theory]
    [InlineData("unknown_policy")]
    [InlineData("require-current")]
    [InlineData("")]
    [InlineData(" ")]
    public async Task UnsupportedTextualPolicyValues_DefaultConservativelyToRequireCurrent(string textual)
    {
        var payload = await CallToolAsync("search", ArgumentsForTool("search", textual));
        Assert.Equal("freshness_not_met", TruncationReason(payload));
    }
}

/// <summary>
/// R-04 witnesses: a repository whose lazy initialization fails must appear in
/// the operational status payload as Degraded with a truthful reason, must not
/// hide healthy repositories, must remain retryable, and must recover once the
/// initialization blocker is removed.
/// </summary>
public sealed class FailedInitStatusWitnesses : IAsyncLifetime
{
    private Process _process = null!;
    private int _nextId;
    private string _root = null!;
    private string _blocker = null!;

    public Task InitializeAsync()
    {
        var serverDll = ServerAssembly.Path();
        _root = Path.Combine(Path.GetTempPath(), "andirit-failedinit-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_root);
        var healthy = Path.Combine(_root, "healthy-repo");
        var broken = Path.Combine(_root, "broken-repo");
        Directory.CreateDirectory(healthy);
        Directory.CreateDirectory(broken);
        File.WriteAllText(Path.Combine(healthy, "Widget.cs"), "namespace Healthy; public static class Widget { public const int V = 1; }");
        File.WriteAllText(Path.Combine(broken, "Broken.cs"), "namespace Broken; public static class BrokenType { public const int V = 2; }");

        // A regular file standing where the database directory must be created:
        // LazyRepository.InitializeAsync fails deterministically for the second
        // repository while the first initializes normally.
        _blocker = Path.Combine(_root, "blocked-database-parent");
        File.WriteAllText(_blocker, "not a directory");
        var badDatabasePath = Path.Combine(_blocker, "sub", "graph.ltdb");

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = _root
        };
        psi.ArgumentList.Add(serverDll);
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__Location"] = healthy;
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId"] = "healthy-repo";
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__1__Location"] = broken;
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__1__RepositoryId"] = "broken-repo";
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__1__DatabasePath"] = badDatabasePath;
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        _process = Process.Start(psi) ?? throw new InvalidOperationException("failed to start server");
        _ = SendAsync("initialize", new
        {
            protocolVersion = "2024-11-05",
            capabilities = new { },
            clientInfo = new { name = "failed-init-witness", version = "1.0.0" }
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

    private async Task<JsonElement> CallToolAsync(string name, object arguments)
    {
        var response = await SendAsync("tools/call", new { name, arguments });
        var result = response.GetProperty("result");
        Assert.False(result.GetProperty("isError").GetBoolean(),
            $"tool {name} returned an error: {result.GetProperty("content")[0].GetProperty("text").GetString()}");
        return JsonSerializer.Deserialize<JsonElement>(
            result.GetProperty("content")[0].GetProperty("text").GetString()!);
    }

    private async Task<JsonElement> StatusAsync(string? repositoryId = null)
    {
        object args = repositoryId is null
            ? new { }
            : new { repositoryId };
        return await CallToolAsync("status", args);
    }

    private static JsonElement FindRepository(JsonElement status, string repositoryId)
    {
        foreach (var repo in status.GetProperty("repositories").EnumerateArray())
        {
            if (repo.GetProperty("repositoryId").GetString() == repositoryId)
                return repo;
        }
        throw new Xunit.Sdk.XunitException($"repository '{repositoryId}' omitted from status payload: {status}");
    }

    [Fact]
    public async Task FailedInitialization_IsSurfacedAsDegraded_Repeatedly_WithoutAffectingHealthyRepository()
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var all = await StatusAsync();
            Assert.Equal(2, all.GetProperty("totalRepositories").GetInt32());
            var healthy = FindRepository(all, "healthy-repo");
            var broken = FindRepository(all, "broken-repo");

            Assert.NotEqual("Degraded", healthy.GetProperty("freshness").GetProperty("state").GetString());
            Assert.Equal("Degraded", broken.GetProperty("freshness").GetProperty("state").GetString());
            var reason = broken.GetProperty("freshness").GetProperty("reason").GetString() ?? "";
            Assert.Contains("initialization failed", reason, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("disposed object", reason, StringComparison.OrdinalIgnoreCase);
            Assert.True(
                broken.TryGetProperty("publicationId", out var pid) && pid.ValueKind == JsonValueKind.Null,
                $"expected null publicationId for failed repository: {broken}");

            var explicitStatus = await StatusAsync("broken-repo");
            Assert.Equal(1, explicitStatus.GetProperty("totalRepositories").GetInt32());
            Assert.Equal(
                "Degraded",
                FindRepository(explicitStatus, "broken-repo").GetProperty("freshness").GetProperty("state").GetString());

            var healthySearch = await CallToolAsync("search", new
            {
                repositoryId = "healthy-repo",
                query = "Healthy.Widget",
                freshnessPolicy = "allow_stale"
            });
            Assert.True(healthySearch.GetProperty("totalCount").GetInt32() > 0);
        }
    }

    [Fact]
    public async Task FailedInitialization_RecoversAfterBlockerRemoved_OnSubsequentStatus()
    {
        var before = await StatusAsync();
        Assert.Equal(
            "Degraded",
            FindRepository(before, "broken-repo").GetProperty("freshness").GetProperty("state").GetString());

        // Remove the initialization blocker, then retry through status only.
        File.Delete(_blocker);
        Directory.CreateDirectory(_blocker);

        var after = await StatusAsync();
        Assert.Equal(2, after.GetProperty("totalRepositories").GetInt32());
        var recovered = FindRepository(after, "broken-repo");
        Assert.NotEqual("Degraded", recovered.GetProperty("freshness").GetProperty("state").GetString());
        Assert.False(string.IsNullOrEmpty(recovered.GetProperty("publicationId").GetString()));

        var query = await CallToolAsync("search", new
        {
            repositoryId = "broken-repo",
            query = "Broken.BrokenType",
            freshnessPolicy = "allow_stale"
        });
        Assert.True(query.GetProperty("totalCount").GetInt32() > 0);
        Assert.NotEqual("Degraded", FindRepository(after, "healthy-repo").GetProperty("freshness").GetProperty("state").GetString());
    }

    [Fact]
    public async Task InvalidPersistentStorageConfiguration_FailsStartupObservably()
    {
        // Persistent mode without DatabaseRoot is rejected by RepositoryRouter
        // at startup: the process must terminate non-zero rather than silently
        // omitting repositories.
        var cwd = Path.Combine(_root, "invalid-persistent");
        Directory.CreateDirectory(cwd);
        File.WriteAllText(Path.Combine(cwd, "App.cs"), "namespace App; public static class A { }");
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
        psi.ArgumentList.Add(ServerAssembly.Path());
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__Location"] = cwd;
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId"] = "invalid-storage";
        psi.Environment["ANDIRIT_MCP_McpServer__Storage__Mode"] = "Persistent";
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("failed to start server");
        var stderrTask = process.StandardError.ReadToEndAsync();
        try
        {
            process.StandardInput.WriteLine(JsonSerializer.Serialize(new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "initialize",
                @params = new
                {
                    protocolVersion = "2024-11-05",
                    capabilities = new { },
                    clientInfo = new { name = "invalid-storage-witness", version = "1.0.0" }
                }
            }));
            process.StandardInput.Flush();
        }
        catch
        {
            // process may already have exited
        }
        Assert.True(process.WaitForExit(15000), "server unexpectedly stayed alive with invalid persistent storage configuration");
        var stderr = await stderrTask;
        Assert.NotEqual(0, process.ExitCode);
        Assert.Contains("DatabaseRoot", stderr, StringComparison.OrdinalIgnoreCase);
    }
}

internal static class ServerAssembly
{
    public static string Path()
    {
        var serverDll = System.IO.Path.GetFullPath(System.IO.Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "src", "Andirit.Mcp.Server", "bin", "Release", "net10.0", "Andirit.Mcp.Server.dll"));
        Assert.True(File.Exists(serverDll), $"server assembly not found: {serverDll}");
        return serverDll;
    }
}
