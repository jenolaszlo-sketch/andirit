using System.Diagnostics;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Andirit.Mcp.Transport.Tests;

/// <summary>
/// Zero-repository explicit-scope witnesses (independent review major M5 of
/// ANDIRIT-MCP-PERSISTENCE-AND-CONSISTENCY-CLOSURE-01).
/// <para>
/// The DEF-OA04 fix resolves an explicitly scoped request against its own
/// repository identity BEFORE the zero-repository guard. The existing
/// round-trip witness exercises that path with one repository registered, where
/// the old code also returned not_registered; these witnesses exercise the
/// zero-repository case, which only the corrected guard ordering serves
/// truthfully. Reverting the handler change makes the explicit-scope witness
/// fail with no_repositories instead of not_registered.
/// </para>
/// <para>
/// This class launches its own server instance with no repository registered
/// instead of sharing <see cref="StdioServerFixture"/>: an xUnit class fixture
/// may define only a single public constructor, so a zero-repository variant
/// cannot be expressed through that fixture.
/// </para>
/// </summary>
public sealed class ZeroScopeWitnesses : IAsyncLifetime
{
    private Process _process = null!;
    private int _nextId;

    public Task InitializeAsync()
    {
        var serverDll = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "src", "Andirit.Mcp.Server", "bin", "Release", "net10.0", "Andirit.Mcp.Server.dll"));
        Assert.True(File.Exists(serverDll), $"server assembly not found: {serverDll}");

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
        // No ANDIRIT_MCP_McpServer__Repositories__* variables: this server has
        // zero repositories registered.
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        _process = Process.Start(psi) ?? throw new InvalidOperationException("failed to start server");

        // MCP initialize handshake so the tool registry is available.
        _ = SendAsync("initialize", new
        {
            protocolVersion = "2024-11-05",
            capabilities = new { },
            clientInfo = new { name = "zero-scope-witness", version = "1.0.0" }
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
        var payload = JsonSerializer.Serialize(new
        {
            jsonrpc = "2.0",
            id,
            method,
            @params = parameters
        });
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
    public async Task ExplicitScope_WithNoRepositories_IsRefusedAsNotRegistered()
    {
        var response = await SendAsync("tools/call", new
        {
            name = "search",
            arguments = new { query = "MyClass", repositoryId = "test:none" }
        });

        var result = response.GetProperty("result");
        Assert.True(result.GetProperty("isError").GetBoolean());
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var doc = JsonDocument.Parse(text);
        Assert.Equal(
            "not_registered",
            doc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task UnscopedQuery_WithNoRepositories_ReportsNoRepositories()
    {
        var response = await SendAsync("tools/call", new
        {
            name = "search",
            arguments = new { query = "MyClass" }
        });

        var result = response.GetProperty("result");
        Assert.True(result.GetProperty("isError").GetBoolean());
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var doc = JsonDocument.Parse(text);
        Assert.Equal(
            "no_repositories",
            doc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }
}
