using System.Text.Json;
using Andirit;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Tools.Extensions;
using Andirit.Mcp.Tools.Registry;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Andirit.Verse;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Andirit.Mcp.SemanticWitness.Tests;

/// <summary>
/// Permanent semantic witnesses MW-H01..MW-H05 for ANDIRIT-MCP-HARDENING-02.
/// Each test pins one hardening behavior so that reintroducing the corresponding
/// defect (budget enforcement removed, freshness verification removed,
/// publication-id minting removed, enum string serialization removed,
/// cross-repository isolation removed) fails for the semantic reason, not by
/// accident. MW-H06 (tool registration/dispatch wiring) is pinned at the
/// transport level by Andirit.Mcp.Transport.Tests, which launches the real
/// server over stdio and asserts tools/list returns the 7 registered tools.
///
/// The host uses the structural Verse plugin so the published graph is real
/// and response-budget enforcement is observable (a plugin-less host produces
/// an empty graph in which budget paths are unreachable).
/// </summary>
public sealed class SemanticWitnessTests : IAsyncDisposable
{
    private const string VerseSource = """
        Arena<public> := module:
            Counter := class:
                var Total:int = 0
                Tick<public>(Count:int):void =
                    Route.Ping(Next(1))
            ScoreView := interface:
                Read(Value:int):int
            Prize := struct { Label:string }
        """;

    private readonly IServiceProvider _serviceProvider;
    private readonly ToolRegistry _toolRegistry;
    private readonly ISemanticService _semanticService;
    private readonly AndiritHost _andiritHost;

    public SemanticWitnessTests()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddConsole().SetMinimumLevel(LogLevel.Warning));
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
        _serviceProvider = services.BuildServiceProvider();
        _toolRegistry = _serviceProvider.GetRequiredService<ToolRegistry>();
        _semanticService = _serviceProvider.GetRequiredService<ISemanticService>();
        _andiritHost = _serviceProvider.GetRequiredService<AndiritHost>();
    }

    private static (string Dir, CodeRepositoryDescriptor Descriptor) CreateRepo(string id, string fileName, string content)
    {
        var dir = Path.Combine(Path.GetTempPath(), "andirit-wh-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, fileName), content);
        return (dir, new CodeRepositoryDescriptor(new CodeRepositoryId(id), dir, null));
    }

    /// <summary>
    /// MW-H01: response budget enforcement in navigate. A tight budget over a
    /// real graph must produce a truncated result; removing budget enforcement
    /// must make this fail (no truncation reported).
    /// </summary>
    [Fact]
    public async Task WH01_NavigateBudgetEnforced_TruncatedOnRealGraph()
    {
        var (dir, descriptor) = CreateRepo("test:wh01-budget", "main.verse", VerseSource);
        await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        await _semanticService.RefreshAsync(descriptor.Id.Value, "full", true, 120, CancellationToken.None);
        try
        {
            var repoId = descriptor.Id;
            var lookup = await _andiritHost.Queries.FindNodesByNamePatternAsync(repoId, "Arena", 10, CancellationToken.None);
            var arena = lookup.Candidates.First(c => c.Name == "Arena");
            var qualifiedName = arena.QualifiedName ?? arena.Name;

            var result = await _semanticService.NavigateAsync(
                repoId.Value, qualifiedName, "neighborhood", depth: 100,
                filterKind: null, filterNamespace: null,
                FreshnessPolicy.RequireCurrent,
                new ResponseBudget(MaxTokens: 10, MaxNodes: 1, MaxEdges: 1, MaxDepth: 1),
                CancellationToken.None);

            Assert.True(result.Truncation.Truncated,
                $"expected truncation with budget maxNodes=1/maxDepth=1 on a real graph, got reason={result.Truncation.TruncationReason}");
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(dir, true);
        }
    }

    /// <summary>
    /// MW-H02: freshness verification. After an unrefreshed source change the
    /// snapshot and explore response must stop claiming Current (fail-closed
    /// downgrade to Stale). Removing verification must make this fail.
    /// </summary>
    [Fact]
    public async Task WH02_FreshnessVerification_DowngradesToStaleAfterChange()
    {
        var (dir, descriptor) = CreateRepo("test:wh02-stale", "Test.cs",
            "namespace Test { public class MyClass {} }");
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        Assert.Equal(RepositoryRefreshState.Current, snapshot.State);
        try
        {
            await Task.Delay(100);
            File.WriteAllText(Path.Combine(dir, "Test.cs"),
                "namespace Test { public class MyClass { public void NewMethod() {} } }");
            await Task.Delay(600); // beyond the verification window (debounce interval)

            var staleSnapshot = _semanticService.GetSnapshot(descriptor.Id.Value);
            Assert.NotNull(staleSnapshot);
            Assert.NotEqual(RepositoryRefreshState.Current, staleSnapshot!.State);

            var arguments = JsonSerializer.SerializeToElement(new
            {
                symbol = "Test.MyClass",
                freshnessPolicy = "require_current"
            });
            var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
            var state = response.GetProperty("freshness").GetProperty("state").GetString();
            Assert.NotEqual("Current", state);
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(dir, true);
        }
    }

    /// <summary>
    /// MW-H03: refresh publication identity (corrected contract by
    /// ANDIRIT-MCP-PERSISTENCE-AND-CONSISTENCY-CLOSURE-01, finding M-03). The
    /// refresh tool must report the durable publication identity in force after
    /// the operation - never a minted run id unrelated to the published graph -
    /// and must state a truthful outcome. Reintroducing the fabricated identity
    /// must make this fail.
    /// </summary>
    [Fact]
    public async Task WH03_RefreshExecutionIdentity_MintedRunId()
    {
        var (dir, descriptor) = CreateRepo("test:wh03-pubid", "Test.cs",
            "namespace Test { public class MyClass {} }");
        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        
        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                repositoryId = descriptor.Id.Value,
                mode = "incremental",
                waitForCompletion = true,
                timeout = 300
            });
            var result = await _toolRegistry.InvokeAsync("refresh", arguments, CancellationToken.None);
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
            var pubId = response.GetProperty("publicationId").GetString();
            Assert.False(string.IsNullOrWhiteSpace(pubId));
            Assert.StartsWith("run:", pubId);
            // Corrected contract (ANDIRIT-MCP-PERSISTENCE-AND-CONSISTENCY-CLOSURE-01):
            // the reported identity must be the durable publication in force, not
            // a minted run id unrelated to the published graph. A reintroduced
            // fabricated identity makes this witness fail.
            var durableSnapshot = _semanticService.GetSnapshot(descriptor.Id.Value);
            Assert.Equal(durableSnapshot?.Publication?.IndexRunId.Value, pubId);
            var whOutcome = response.GetProperty("outcome").GetString();
            Assert.Contains(whOutcome, new[] { "published", "no-changes" });
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(dir, true);
        }
    }

    /// <summary>
    /// MW-H04: enum string serialization. Freshness state must serialize as a
    /// JSON string in MCP responses. Removing the JsonStringEnumConverter must
    /// make this fail (state becomes a number).
    /// </summary>
    [Fact]
    public void WH04_FreshnessStateSerializesAsString()
    {
        var freshness = new FreshnessInfo(FreshnessState.Stale, "gen:7", 1, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        var json = JsonSerializer.Serialize(new { freshness }, JsonSerialization.McpOptions);
        using var doc = JsonDocument.Parse(json);
        var state = doc.RootElement.GetProperty("freshness").GetProperty("state");
        Assert.Equal(JsonValueKind.String, state.ValueKind);
        Assert.Equal("Stale", state.GetString());
    }

    /// <summary>
    /// MW-H05: cross-repository isolation. A symbol that exists only in another
    /// registered repository must be rejected with not_registered when an
    /// explicit repository is requested. Removing the isolation check must make
    /// this fail (success response instead of an error).
    /// </summary>
    [Fact]
    public async Task WH05_CrossRepositorySymbol_RejectedAsNotRegistered()
    {
        var (dir1, descriptor1) = CreateRepo("test:wh05-repo-a", "Repo1.cs",
            "namespace Repo1 { public class Class1 {} }");
        var (dir2, descriptor2) = CreateRepo("test:wh05-repo-b", "Repo2.cs",
            "namespace Repo2 { public class Class2 {} }");
        await _semanticService.RegisterRepositoryAsync(descriptor1, CancellationToken.None);
        await _semanticService.RegisterRepositoryAsync(descriptor2, CancellationToken.None);
        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                symbol = "Repo2.Class2",
                repositoryId = descriptor1.Id.Value
            });
            var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
            Assert.True(result.IsError, "cross-repository symbol must be rejected");
            var error = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
            Assert.Equal("not_registered", error.GetProperty("error").GetProperty("code").GetString());
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor1.Id.Value, CancellationToken.None);
            await _semanticService.UnregisterRepositoryAsync(descriptor2.Id.Value, CancellationToken.None);
            Directory.Delete(dir1, true);
            Directory.Delete(dir2, true);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_semanticService is IAsyncDisposable asyncDisposable)
        {
            await asyncDisposable.DisposeAsync();
        }
        if (_andiritHost is IAsyncDisposable hostDisposable)
        {
            await hostDisposable.DisposeAsync();
        }
        if (_serviceProvider is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
}
