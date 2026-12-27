using Andirit;
using Andirit.CSharp;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Andirit.Mcp.SemanticAssurance.Tests;

/// <summary>
/// SCQU-01 source-backed witnesses: F01/F02 relationship seed projection
/// (no fabricated self caller / self implementation, genuine recursion kept),
/// F03 reference occurrence locations, F05 namespace derivation and F08
/// publicApi.types for a type target. Expected values are derived from the
/// hand-written fixture source below, not from graph output.
/// </summary>
public sealed class Scqu01RelationshipWitnesses : IAsyncDisposable
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <NoWarn>$(NoWarn);1591</NoWarn>
          </PropertyGroup>
        </Project>
        """;

    private const string Source = """
        namespace Demo.Rel;

        public sealed class SealedThing
        {
            public int Value() => 1;
            public int Recurse(int n) => n <= 0 ? 0 : Recurse(n - 1);
            public int SelfLoop(int n) => n <= 0 ? 0 : SelfLoop(n - 1);
        }

        public interface IWorker
        {
            int Work();
        }

        public sealed class Worker : IWorker
        {
            public int Work() => 2;
        }

        public class BaseThing { }

        public sealed class DerivedThing : BaseThing
        {
            public int Call()
            {
                var s = new SealedThing();
                return s.Value();
            }
        }
        """;

    private readonly IServiceProvider _sp;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;
    private readonly string _repoId;
    private readonly string _dir;

    public Scqu01RelationshipWitnesses()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton<AndiritHost>(sp =>
            new AndiritHostBuilder().AddPlugin(new CSharpCodeGraphPlugin()).Build());
        services.AddSingleton<IRefreshCoordinator>(sp =>
        {
            var host = sp.GetRequiredService<AndiritHost>();
            return new RefreshCoordinator(host, timeProvider: TimeProvider.System);
        });
        services.AddSingleton<ISemanticService, SemanticService>();
        services.AddSingleton<ILogger>(sp =>
            sp.GetRequiredService<ILoggerFactory>().CreateLogger("Andirit.Mcp.Scqu01Test"));
        _sp = services.BuildServiceProvider();
        _semantic = _sp.GetRequiredService<ISemanticService>();
        _host = _sp.GetRequiredService<AndiritHost>();
        _repoId = "test:scqu01-" + Guid.NewGuid().ToString("N")[..8];
        _dir = Path.Combine(Path.GetTempPath(), "andirit-scqu01-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "Demo.csproj"), Project);
        File.WriteAllText(Path.Combine(_dir, "Demo.cs"), Source);
        _semantic.RegisterRepositoryAsync(
            new CodeRepositoryDescriptor(new CodeRepositoryId(_repoId), _dir, null), CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();
        _semantic.RefreshAsync(_repoId, "full", true, 120, CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();
    }

    [Fact]
    public async Task SealedClassHasNoSelfImplementation()
    {
        var result = await _semantic.ExploreAsync(_repoId, "Demo.Rel.SealedThing", 1,
            false, false, true, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Equal("type", result.Symbol.Kind);
        Assert.Empty(result.Implementations);
        Assert.DoesNotContain(result.Implementations, i => i.Id == result.Symbol.Id);
    }

    [Fact]
    public async Task InterfaceReportsRealImplementerOnly()
    {
        var result = await _semantic.ExploreAsync(_repoId, "Demo.Rel.IWorker", 1,
            false, false, true, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Contains(result.Implementations, i => i.Name == "Worker");
        Assert.DoesNotContain(result.Implementations, i => i.Id == result.Symbol.Id);
    }

    [Fact]
    public async Task TypeWithNoCallersHasNoSelfCaller()
    {
        var result = await _semantic.ExploreAsync(_repoId, "Demo.Rel.SealedThing", 1,
            false, true, false, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.DoesNotContain(result.Callers, c => c.CallerId == result.Symbol.Id);
    }

    [Fact]
    public async Task RecursiveMethodRetainsGenuineSelfCaller()
    {
        var result = await _semantic.ExploreAsync(_repoId, "Demo.Rel.SealedThing.Recurse", 1,
            false, true, false, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Equal("Recurse", result.Symbol.Name);
        Assert.Contains(result.Callers, c => c.CallerId == result.Symbol.Id);
    }

    [Fact]
    public async Task NonRecursiveMethodReportsExternalCallerAndNoSelfCaller()
    {
        var result = await _semantic.ExploreAsync(_repoId, "Demo.Rel.SealedThing.Value", 1,
            false, true, false, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Contains(result.Callers, c => c.Method == "Call");
        Assert.DoesNotContain(result.Callers, c => c.CallerId == result.Symbol.Id);
    }

    [Fact]
    public async Task ReferencesCarryOccurrenceLocationsNotPlaceholders()
    {
        var result = await _semantic.ExploreAsync(_repoId, "Demo.Rel.SealedThing", 1,
            true, false, false, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.NotEmpty(result.References);
        Assert.All(result.References, r =>
        {
            Assert.False(string.IsNullOrWhiteSpace(r.File));
            Assert.True(r.Line > 0);
        });
    }

    [Fact]
    public async Task SearchReportsFullContainingNamespace()
    {
        var result = await _semantic.SearchAsync(_repoId, "SealedThing", "symbol", null, 20,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        var hit = Assert.Single(result.Results, r => r.Name == "SealedThing");
        Assert.Equal("Demo.Rel", hit.Namespace);
    }

    [Fact]
    public async Task InspectTypeTargetListsItselfInPublicApiTypes()
    {
        var result = await _semantic.InspectAsync(_repoId, "Demo.Rel.SealedThing", false, true,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Contains("SealedThing", result.PublicApi.Types);
        Assert.DoesNotContain(result.Members, m => m.Name == "Call");
    }

    [Fact]
    public async Task StatusAndQueriesExposeAnalyzedSnapshotIdentity()
    {
        var result = await _semantic.SearchAsync(_repoId, "SealedThing", "symbol", null, 20,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.False(string.IsNullOrWhiteSpace(result.Freshness.AnalyzedSnapshotIdentity));
        var first = result.Freshness.AnalyzedSnapshotIdentity;

        // A source change makes the live state stale (after the bounded
        // verification window), while the reported analyzed snapshot identity
        // remains the identity of the publication.
        await Task.Delay(400);
        File.AppendAllText(Path.Combine(_dir, "Demo.cs"), "\npublic sealed class AddedLater { }\n");
        var stale = await _semantic.SearchAsync(_repoId, "SealedThing", "symbol", null, 20,
            FreshnessPolicy.AllowStale, null, CancellationToken.None);
        Assert.Equal(FreshnessState.Stale, stale.Freshness.State);
        Assert.Equal(first, stale.Freshness.AnalyzedSnapshotIdentity);

        // Refresh publishes a new snapshot identity.
        await _semantic.RefreshAsync(_repoId, "full", true, 120, CancellationToken.None);
        var refreshed = await _semantic.SearchAsync(_repoId, "AddedLater", "symbol", null, 20,
            FreshnessPolicy.AllowStale, null, CancellationToken.None);
        Assert.NotEqual(first, refreshed.Freshness.AnalyzedSnapshotIdentity);
    }

    [Fact]
    public async Task SearchRanksExactNameBeforeSubstringMatches()
    {
        var result = await _semantic.SearchAsync(_repoId, "SealedThing", "symbol", null, 20,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.NotEmpty(result.Results);
        Assert.Equal("SealedThing", result.Results[0].Name);
        Assert.True(result.Results[0].Kind == "type" || result.Results[0].Kind == "file",
            $"unexpected exact-name result kind: {result.Results[0].Kind}");
    }

    [Fact]
    public async Task InspectMembersExposeAccessibilityModifiers()
    {
        var result = await _semantic.InspectAsync(_repoId, "Demo.Rel.SealedThing", false, true,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.All(result.Members, m => Assert.Contains("public", m.Modifiers, StringComparer.OrdinalIgnoreCase));
    }

    public async ValueTask DisposeAsync()
    {
        try { await _semantic.UnregisterRepositoryAsync(_repoId, CancellationToken.None); } catch { }
        try { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); } catch { }
        if (_semantic is IAsyncDisposable sd) await sd.DisposeAsync();
        if (_host is IAsyncDisposable hd) await hd.DisposeAsync();
        if (_sp is IDisposable d) d.Dispose();
    }
}
