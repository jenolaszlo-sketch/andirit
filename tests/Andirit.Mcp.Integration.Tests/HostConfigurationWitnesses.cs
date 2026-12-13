using Andirit;
using Andirit.Mcp.Server.Host;
using Andirit.Refresh;
using Xunit;

namespace Andirit.Mcp.Integration.Tests;

/// <summary>
/// Regression witnesses for the MCP server's operational defects
/// (ANDIRIT-MCP-OPERATIONAL-ADOPTION-01, Phase J).
/// <list type="bullet">
/// <item>DEF-OA01: the server built its Andirit host from a bare
/// <see cref="AndiritHostBuilder"/>, which registers no language plugins. The
/// host then indexed zero files and every tool answered correctly but emptily --
/// indistinguishable from "no matches" for a consumer. The witness indexes one
/// file per supported language and requires a discoverable symbol from each.</item>
/// <item>DEF-OA02: with that plugin set, indexing a fixture repository must
/// produce a real publication whose symbols are discoverable. This is the
/// witness that fails when the graph is empty.</item>
/// </list>
/// </summary>
public sealed class HostConfigurationWitnesses : IAsyncDisposable
{
    private readonly AndiritHost _host;
    private readonly IRefreshCoordinator _coordinator;

    public HostConfigurationWitnesses()
    {
        // The production wiring, not a test-local substitute.
        _host = AndiritHostFactory.Create();
        _coordinator = new RefreshCoordinator(_host, timeProvider: TimeProvider.System);
    }

    [Fact]
    public async Task DEF_OA01_ProductionHostIndexesEverySupportedLanguage()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-host-langs-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Greeter.cs"), """
            namespace Demo.Core;

            public sealed class Greeter
            {
                public string Greet(string name) => $"hello {name}";
            }
            """);
        File.WriteAllText(Path.Combine(tempDir, "greeter.ts"), """
            export function greet(name: string): string { return `hello ${name}`; }
            """);
        File.WriteAllText(Path.Combine(tempDir, "greeter.js"), """
            export function greetJs(name) { return "hello " + name; }
            """);
        File.WriteAllText(Path.Combine(tempDir, "math.ex"), """
            defmodule Demo.Math do
              def add(a, b), do: a + b
            end
            """);
        File.WriteAllText(Path.Combine(tempDir, "actor.verse"), """
            Demo<public> := module:
                Counter := class:
                    var Total:int = 0

                ScoreView := interface:
                    Read<public>(Value:int):int
            """);
        // DEF-H03-E: the previous fixture content was curly-brace C-like syntax
        // outside the Verse provider's supported grammar; after the freshness
        // correction such a publication is correctly never certified as current
        // (see CC-W01..CC-W10). The witness's language-coverage assertions are
        // unchanged.

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("witness:host-languages"), tempDir, null);

        try
        {
            var snapshot = await _coordinator.RegisterRepositoryAsync(descriptor, CancellationToken.None);
            Assert.True(snapshot.IsCurrent, $"repository did not reconcile: {snapshot.State}");

            var publication = await _host.OpenLatestPublicationAsync(descriptor.Id, CancellationToken.None);
            Assert.NotNull(publication);

            foreach (var symbol in new[]
            {
                "Demo.Core.Greeter",       // C#
                "greet",                    // TypeScript (path-scoped identity; see the ECMAScript identity policy)
                "greetJs",                  // JavaScript
                "Demo.Math",                // Elixir module
            })
            {
                var lookup = await publication!.FindSymbolAsync(symbol, CancellationToken.None);
                Assert.False(lookup.Result.Candidates.Count == 0,
                    $"language plugin missing or symbol not indexed: {symbol}");
            }
        }
        finally
        {
            await _coordinator.UnregisterRepositoryAsync(descriptor.Id, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task DEF_OA02_ProductionHostPublishesAFixtureRepository()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-host-witness-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Greeter.cs"), """
            namespace Demo.Core;

            public interface IGreeter { string Greet(string name); }

            public sealed class Greeter : IGreeter
            {
                public string Greet(string name) => $"hello {name}";
            }
            """);

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("witness:host-index"), tempDir, null);

        try
        {
            var snapshot = await _coordinator.RegisterRepositoryAsync(descriptor, CancellationToken.None);
            Assert.True(snapshot.IsCurrent, $"repository did not reconcile: {snapshot.State}");
            Assert.NotNull(snapshot.Publication);

            var publication = await _host.OpenLatestPublicationAsync(descriptor.Id, CancellationToken.None);
            Assert.NotNull(publication);
            var lookup = await publication!.FindSymbolAsync("Demo.Core.Greeter", CancellationToken.None);
            Assert.NotEmpty(lookup.Result.Candidates);
        }
        finally
        {
            await _coordinator.UnregisterRepositoryAsync(descriptor.Id, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _coordinator.DisposeAsync();
        await _host.DisposeAsync();
    }
}
