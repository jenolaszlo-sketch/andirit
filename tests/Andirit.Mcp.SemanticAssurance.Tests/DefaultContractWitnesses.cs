using System.Text.Json;
using Andirit;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Tools.Registry;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Andirit.Verse;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Andirit.Mcp.SemanticAssurance.Tests;

/// <summary>
/// Tool default-contract and error-envelope witnesses (Phase H, D-H333/D-H334).
/// These pin the observable behavior when callers omit optional parameters or
/// omit required ones — the largest residual mutant class in the Tools
/// campaign (argument-default and envelope-code mutants).
/// </summary>
public sealed class DefaultContractWitnesses : IAsyncDisposable
{
    private const string Fixture = """
        Arena<public> := module:
            Counter := class:
                var Total:int = 0
                Tick<public>(Count:int):void =
                    Route.Ping(Next(1))
        """;

    private readonly IServiceProvider _sp;
    private readonly ToolRegistry _tools;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;
    private string _dir = null!;
    private string _id = null!;

    public DefaultContractWitnesses()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton<AndiritHost>(sp => new AndiritHostBuilder().AddVerse().Build());
        services.AddSingleton<IRefreshCoordinator>(sp =>
        {
            var host = sp.GetRequiredService<AndiritHost>();
            return new RefreshCoordinator(host, timeProvider: TimeProvider.System);
        });
        services.AddSingleton<ISemanticService, SemanticService>();
        // The production host constructs SemanticService manually with the
        // repository router's logger; a DI-activated SemanticService needs the
        // non-generic ILogger registered explicitly.
        services.AddSingleton<ILogger>(sp => sp.GetRequiredService<ILoggerFactory>().CreateLogger("Andirit.Mcp.Test"));
        services.AddAndiritMcpTools();
        _sp = services.BuildServiceProvider();
        _tools = _sp.GetRequiredService<ToolRegistry>();
        _semantic = _sp.GetRequiredService<ISemanticService>();
        _host = _sp.GetRequiredService<AndiritHost>();
    }

    private async Task RegisterAsync()
    {
        _id = "test:defaults";
        _dir = Path.Combine(Path.GetTempPath(), "andirit-df-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "arena.verse"), Fixture);
        await _semantic.RegisterRepositoryAsync(
            new CodeRepositoryDescriptor(new CodeRepositoryId(_id), _dir, null), CancellationToken.None);
    }

    private static (JsonElement Body, bool IsError) Call(ToolRegistry tools, string name, object args)
    {
        var r = tools.InvokeAsync(name, JsonSerializer.SerializeToElement(args), CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();
        return (JsonSerializer.Deserialize<JsonElement>(r.Content![0].Text!), r.IsError);
    }

    [Fact]
    public async Task SW_DF_01_ExploreWithSymbolOnly_UsesDocumentedDefaults()
    {
        await RegisterAsync();
        try
        {
            // depth defaults to 1, freshnessPolicy require_current, detail summary,
            // all include flags false: the call must succeed and report truncation.
            var (body, isError) = Call(_tools, "explore", new { symbol = "Arena.Counter" });
            Assert.False(isError);
            Assert.True(body.TryGetProperty("truncation", out _));
            Assert.True(body.TryGetProperty("freshness", out _));
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    [Fact]
    public async Task SW_DF_02_SearchWithoutLimit_HonorsDefaultLimitOf20()
    {
        await RegisterAsync();
        try
        {
            var (body, isError) = Call(_tools, "search", new { query = "Counter" });
            Assert.False(isError);
            Assert.True(body.GetProperty("results").GetArrayLength() <= 20,
                "search without an explicit limit must not exceed the documented default of 20");
            Assert.True(body.TryGetProperty("totalCount", out _));
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    [Fact]
    public async Task SW_DF_03_NavigateAcceptsSymbolAliasForFrom()
    {
        await RegisterAsync();
        try
        {
            var (viaFrom, e1) = Call(_tools, "navigate", new { from = "Arena.Counter" });
            var (viaSymbol, e2) = Call(_tools, "navigate", new { symbol = "Arena.Counter" });
            Assert.False(e1);
            Assert.False(e2);
            // both forms resolve the same start node
            var n1 = viaFrom.GetProperty("nodes");
            var n2 = viaSymbol.GetProperty("nodes");
            Assert.Equal(n1.GetArrayLength(), n2.GetArrayLength());
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    [Fact]
    public async Task SW_DF_04_StatusWithoutRepositoryId_ListsAllRepositories()
    {
        await RegisterAsync();
        try
        {
            var (body, isError) = Call(_tools, "status", new { });
            Assert.False(isError);
            Assert.True(body.GetProperty("totalRepositories").GetInt32() >= 1);
            foreach (var repo in body.GetProperty("repositories").EnumerateArray())
            {
                // includeFreshness defaults to true: freshness must be populated
                Assert.Equal(JsonValueKind.String, repo.GetProperty("freshness").GetProperty("state").ValueKind);
            }
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    [Fact]
    public async Task SW_DF_04b_StatusWithoutFreshness_DoesNotFabricateUninitializedFreshness()
    {
        await RegisterAsync();
        try
        {
            var (body, isError) = Call(_tools, "status", new { includeFreshness = false });
            Assert.False(isError);
            foreach (var repo in body.GetProperty("repositories").EnumerateArray())
            {
                if (repo.TryGetProperty("freshness", out var freshness))
                {
                    Assert.Equal(JsonValueKind.Null, freshness.ValueKind);
                }
            }
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    [Fact]
    public async Task SW_DF_05_RefreshDefaults_MintExecutionIdentityAndStayCurrent()
    {
        await RegisterAsync();
        try
        {
            var (body, isError) = Call(_tools, "refresh", new { repositoryId = _id });
            Assert.False(isError);
            Assert.StartsWith("run:", body.GetProperty("publicationId").GetString()!);
            Assert.Equal(RepositoryRefreshState.Current, _semantic.GetSnapshot(_id)!.State);
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    [Fact]
    public async Task SW_DF_06_MissingRequiredParameters_ReturnMissingParameterCode()
    {
        await RegisterAsync();
        try
        {
            foreach (var (tool, args) in new (string, object)[]
            {
                ("explore", new { }),
                ("search", new { }),
                ("impact", new { }),
                ("navigate", new { }),
                ("inspect", new { }),
                ("refresh", new { }),
            })
            {
                var (body, isError) = Call(_tools, tool, args);
                Assert.True(isError, $"{tool} without required parameters must be an error");
                Assert.Equal("missing_parameter", body.GetProperty("error").GetProperty("code").GetString());
            }
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    [Fact]
    public async Task SW_DF_08_InvalidFormatRepositoryId_FailsClosedWithErrorEnvelope()
    {
        await RegisterAsync();
        try
        {
            // Ids that violate the CodeRepositoryId contract (control characters,
            // padding) must never succeed and never return data — the fail-closed
            // property. Envelope code is execution_error today because each
            // handler validates the id itself (documented contract observation
            // DEV-05, D-H314); the isolation guarantee is that no tool treats an
            // invalid id as registered.
            foreach (var bad in new[] { "bad\u0001id", "  padded  " })
            {
                var (statusBody, statusError) = Call(_tools, "status", new { repositoryId = bad });
                Assert.True(statusError, $"an invalid-format repository id must be an error: {statusBody}");
                Assert.True(statusBody.TryGetProperty("error", out _));

                var (refreshBody, refreshError) = Call(_tools, "refresh", new { repositoryId = bad, mode = "incremental", waitForCompletion = false, timeout = 30 });
                Assert.True(refreshError, $"refresh for an invalid-format id must be an error: {refreshBody}");
                Assert.True(refreshBody.TryGetProperty("error", out _));
            }
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    [Fact]
    public async Task SW_DF_07_RefreshWithMinimumTimeout_ReturnsEnvelope()
    {
        await RegisterAsync();
        try
        {
            // schema minimum timeout (10s) must be honored without hanging or throwing
            var (body, isError) = Call(_tools, "refresh", new { repositoryId = _id, timeout = 10 });
            Assert.True(body.TryGetProperty("publicationId", out _) || body.TryGetProperty("error", out _));
        }
        finally { await _semantic.UnregisterRepositoryAsync(_id, CancellationToken.None); Directory.Delete(_dir, true); }
    }

    public async ValueTask DisposeAsync()
    {
        if (_semantic is IAsyncDisposable sd) await sd.DisposeAsync();
        if (_host is IAsyncDisposable hd) await hd.DisposeAsync();
        if (_sp is IDisposable d) d.Dispose();
    }
}
