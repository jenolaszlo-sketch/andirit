using Andirit;
using Andirit.Gremlin;
using Andirit.Gremlin.InMemory;
using Andirit.Testing;
using GremlinSharp;

namespace Andirit.Gremlin.Tests;

public sealed class ProviderAndCompositionTests
{
    [Fact]
    public async Task GremlinStore_PassesProviderConformanceSuite()
    {
        var report = await CodeGraphStoreConformanceSuite.VerifyAsync(new Fixture());
        Assert.Contains("repository-manifest-round-trip", report.PassedChecks);
        Assert.Contains("published-query-provenance", report.PassedChecks);
        Assert.Contains("shared-fact-multiple-contributors", report.PassedChecks);
        Assert.Contains("name-pattern-bounded-deterministic", report.PassedChecks);
        Assert.Contains("bounded-deterministic-traversal", report.PassedChecks);
        Assert.Contains("traversal-relationship-kind-filter", report.PassedChecks);
        Assert.Contains("failed-replacement-atomic", report.PassedChecks);
        Assert.Contains("cancellation-atomic", report.PassedChecks);
        Assert.Contains("successful-source-state-round-trip", report.PassedChecks);
        Assert.Contains("failed-run-retains-source-state", report.PassedChecks);
        Assert.Contains("superseded-run-completion-conflicts", report.PassedChecks);
        Assert.Contains("fresh-run-completes-after-conflict", report.PassedChecks);
    }

    [Fact]
    public void AdapterAssembly_DependsOnlyOnNeutralContracts()
    {
        var referenced = typeof(GremlinCodeGraphStore).Assembly
            .GetReferencedAssemblies()
            .Select(name => name.Name ?? string.Empty)
            .ToArray();
        Assert.Contains("GremlinSharp.Providers.Abstractions", referenced);
        Assert.Contains("GremlinSharp.Core", referenced);
        Assert.DoesNotContain(referenced, name =>
            name.Contains("InMemory", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Hybrid", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void NonConsistentProvider_IsRejectedBeforeMutation()
    {
        var graph = new InMemoryGraph();
        var exception = Assert.Throws<GraphStoreCapabilityException>(
            () => new GremlinCodeGraphStore(new NonConsistentProvider(graph)));
        Assert.Equal("consistent-provider", exception.Capability);
        Assert.Empty(graph.OpenSession(readOnly: true).Vertices());
    }

    [Fact]
    public void WithheldAtomicBatch_IsRejectedBeforeMutation()
    {
        var graph = new InMemoryGraph();
        var exception = Assert.Throws<GraphStoreCapabilityException>(
            () => new GremlinCodeGraphStore(
                new CapabilityOverrideProvider(graph, nameof(ConsistencyCapabilities.AtomicBatch))));
        Assert.Equal("AtomicBatch", exception.Capability);
        Assert.Empty(graph.OpenSession(readOnly: true).Vertices());
    }

    [Fact]
    public async Task MissingExplicitCardinality_IsRejectedBeforeMutation()
    {
        var graph = new InMemoryGraph();
        var store = new GremlinCodeGraphStore(new CardinalityHidingProvider(graph));
        var exception = await Assert.ThrowsAsync<GraphStoreCapabilityException>(async () =>
            await store.UpsertRepositoryAsync(
                new CodeRepositoryManifest(new CodeRepositoryId("repo:denied"), "denied", "mem://denied")));
        Assert.Equal("explicit-property-cardinality", exception.Capability);
        Assert.Empty(graph.OpenSession(readOnly: true).Vertices());
    }

    [Fact]
    public async Task DefaultHost_StillUsesExistingInMemoryStore()
    {
        await using var host = new AndiritHostBuilder().Build();
        Assert.IsType<InMemoryCodeGraphStore>(host.Reader);
        var health = await host.CheckHealthAsync();
        Assert.True(health.IsReady);
    }

    [Fact]
    public async Task OptInHost_SelectsGremlinStore_ReusesProviderLifetime_AndDisposes()
    {
        var store = new GremlinInMemoryGraphStore();
        await using var host = new AndiritHostBuilder()
            .UseStore(store)
            .Build();
        Assert.Same(store, host.Reader);
        Assert.IsType<GremlinInMemoryGraphStore>(host.Reader);
        var provider = store.Provider;
        var tokenBefore = store.CurrentPublicationToken;
        var health = await host.CheckHealthAsync();
        Assert.True(health.IsReady);
        Assert.Equal("in-memory-adjacency", health.Store.StoreName);
        await host.IndexRepositoryAsync(
            new CodeRepositoryDescriptor(new CodeRepositoryId("repo:empty"), CreateFixture()),
            new CodeIndexRunId("run:empty"));
        Assert.Same(provider, store.Provider);
        Assert.NotEqual(tokenBefore, store.CurrentPublicationToken);
        await host.DisposeAsync();
        Assert.Throws<ObjectDisposedException>(() => store.Store.GetLatestPublicationAsync(
            new CodeRepositoryId("repo:empty")).AsTask().GetAwaiter().GetResult());
    }

    [Fact]
    public async Task UseGremlinInMemoryStoreExtension_CreatesOwnedOptInStore()
    {
        await using var host = new AndiritHostBuilder()
            .UseGremlinInMemoryStore()
            .Build();
        var reader = Assert.IsType<GremlinInMemoryGraphStore>(host.Reader);
        Assert.Same(reader, host.Reader);
        var health = await host.CheckHealthAsync();
        Assert.True(health.IsReady);
        Assert.Equal("in-memory-adjacency", health.Store.StoreName);
    }

    [Fact]
    public async Task InMemoryStore_IsVolatile_SecondHostDoesNotObserveFirstGraph()
    {
        var repositoryId = new CodeRepositoryId("repo:volatile");
        using (var first = new GremlinInMemoryGraphStore())
        {
            await first.UpsertRepositoryAsync(new CodeRepositoryManifest(repositoryId));
            Assert.NotNull(await first.GetRepositoryAsync(repositoryId));
        }
        using var second = new GremlinInMemoryGraphStore();
        Assert.Null(await second.GetRepositoryAsync(repositoryId));
    }

    private static string CreateFixture()
    {
        var root = Path.Combine(Path.GetTempPath(), "andirit-gremlin-empty-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);
        return root;
    }

    private sealed class Fixture : ICodeGraphStoreFixture
    {
        public ICodeGraphStore CreateStore() => new GremlinInMemoryGraphStore();
    }
}


