using Andirit;
using Andirit.Mcp.Server.Configuration;
using Andirit.Mcp.Server.Host;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using Xunit;

namespace Andirit.Mcp.Integration.Tests;

/// <summary>
/// ANDIRIT-GSI-01: opt-in GremlinSharp InMemory backend selection at the MCP
/// server composition boundary. Default and existing configuration behaviour is
/// unchanged; invalid, unknown and held selections fail closed before provider
/// construction and never fall back.
/// </summary>
public sealed class GremlinBackendConfigurationTests
{
    private static RepositoryRouter CreateRouter(
        StorageOptions? storage = null,
        params RepositoryRegistration[] registrations)
    {
        var options = Options.Create(new McpServerOptions
        {
            Transport = TransportMode.Stdio,
            Repositories = registrations,
            Storage = storage ?? new StorageOptions(),
        });
        var logger = new LoggerFactory().CreateLogger<RepositoryRouter>();
        var activitySource = new ActivitySource("Andirit.Mcp.GremlinTest");
        return new RepositoryRouter(options, logger, activitySource);
    }

    [Fact]
    public async Task DefaultBackend_IsValidatedAndPreservesExistingBehaviour()
    {
        Assert.Equal(GraphStoreBackends.Default, GraphStoreBackendConfiguration.Validate(new StorageOptions()));
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-gremlin-default-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        try
        {
            await using var router = CreateRouter(
                new StorageOptions(),
                new RepositoryRegistration { Location = tempDir, RepositoryId = "default-repo" });
            Assert.True(router.IsRegistered("default-repo"));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Theory]
    [InlineData("NotABackend")]
    [InlineData("Memory")]
    [InlineData("Gremlin")]
    public void UnknownBackend_FailsClosedWithActionableDiagnostic(string backend)
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            CreateRouter(new StorageOptions { Backend = backend }));
        Assert.Contains("Unknown", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Default", exception.Message);
        Assert.Contains("GremlinInMemory", exception.Message);
        Assert.Contains("no fallback", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("Sqlite")]
    [InlineData("SQLite")]
    [InlineData("Hybrid")]
    [InlineData("SQLitePCL")]
    [InlineData("Wasm")]
    public void HeldBackend_FailsClosedWithSecurityHoldDiagnostic(string backend)
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            CreateRouter(new StorageOptions { Backend = backend }));
        Assert.Contains("security hold", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("no fallback", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GremlinInMemory_RejectsPersistentModeAndPersistentPaths()
    {
        var persistent = Assert.Throws<InvalidOperationException>(() =>
            CreateRouter(new StorageOptions
            {
                Backend = GraphStoreBackends.GremlinInMemory,
                Mode = StorageMode.Persistent,
                DatabaseRoot = Path.GetTempPath(),
            }));
        Assert.Contains("volatile", persistent.Message, StringComparison.OrdinalIgnoreCase);

        var root = Assert.Throws<InvalidOperationException>(() =>
            CreateRouter(new StorageOptions
            {
                Backend = GraphStoreBackends.GremlinInMemory,
                DatabaseRoot = Path.GetTempPath(),
            }));
        Assert.Contains("DatabaseRoot", root.Message);

        var repoPath = Assert.Throws<InvalidOperationException>(() =>
            CreateRouter(
                new StorageOptions { Backend = GraphStoreBackends.GremlinInMemory },
                new RepositoryRegistration
                {
                    Location = Path.GetTempPath(),
                    RepositoryId = "repo-with-path",
                    DatabasePath = Path.Combine(Path.GetTempPath(), "graph.ltdb"),
                }));
        Assert.Contains("DatabasePath", repoPath.Message);
    }

    [Fact]
    public void GremlinInMemory_AvailabilityMatchesBuild()
    {
#if ANDIRIT_GREMLIN
        Assert.True(GraphStoreBackendConfiguration.IsGremlinInMemoryAvailable);
        Assert.Equal(
            GraphStoreBackends.GremlinInMemory,
            GraphStoreBackendConfiguration.Validate(new StorageOptions
            {
                Backend = GraphStoreBackends.GremlinInMemory,
            }));
#else
        Assert.False(GraphStoreBackendConfiguration.IsGremlinInMemoryAvailable);
        var exception = Assert.Throws<InvalidOperationException>(() =>
            CreateRouter(new StorageOptions { Backend = GraphStoreBackends.GremlinInMemory }));
        Assert.Contains("does not include the GremlinSharp", exception.Message);
        Assert.Contains("GremlinSharpSourceRoot", exception.Message);
#endif
    }

#if ANDIRIT_GREMLIN
    [Fact]
    public async Task GremlinInMemory_SelectsAdapterAndReusesOneProviderPerRepositoryScope()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-gremlin-mcp-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Sample.cs"), """
            namespace Demo;

            public sealed class Sample
            {
                public int Value() => 1;
            }
            """);
        try
        {
            await using var router = CreateRouter(
                new StorageOptions
                {
                    Backend = GraphStoreBackends.GremlinInMemory,
                    Mode = StorageMode.InMemory,
                },
                new RepositoryRegistration
                {
                    Location = tempDir,
                    RepositoryId = "gremlin-repo",
                });

            var host1 = await router.GetHostAsync("gremlin-repo", CancellationToken.None);
            var host2 = await router.GetHostAsync("gremlin-repo", CancellationToken.None);
            Assert.Same(host1, host2);
            var store = Assert.IsType<Andirit.Gremlin.InMemory.GremlinInMemoryGraphStore>(host1.Reader);
            Assert.Same(store, host2.Reader);
            var provider = store.Provider;
            var health = await host1.CheckHealthAsync();
            Assert.True(health.IsReady);
            Assert.Equal("in-memory-adjacency", health.Store.StoreName);
            var coordinator = await router.GetRefreshCoordinatorAsync("gremlin-repo", CancellationToken.None);
            var refreshed = await coordinator.RefreshNowAsync(new CodeRepositoryId("gremlin-repo"));
            Assert.True(refreshed.IsCurrent);
            Assert.NotNull(refreshed.Publication);
            var lookup = await host1.Queries.ResolveSymbolsAsync(
                new CodeRepositoryId("gremlin-repo"),
                ["Demo.Sample"]);
            Assert.True(lookup.ContainsKey("Demo.Sample"));
            var health2 = await host1.CheckHealthAsync();
            Assert.True(health2.IsReady);
            Assert.Same(provider, store.Provider);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task AndiritHostFactory_GremlinInMemoryRoute_IsAvailable()
    {
        await using var host = AndiritHostFactory.CreateWithGremlinInMemoryStore();
        Assert.IsType<Andirit.Gremlin.InMemory.GremlinInMemoryGraphStore>(host.Reader);
        var health = await host.CheckHealthAsync();
        Assert.True(health.IsReady);
        Assert.Equal("in-memory-adjacency", health.Store.StoreName);
    }
#endif
}

