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
/// RFQR-01 pre-correction witnesses. These assertions use only APIs that exist
/// at the pre-correction baseline, so the same compiled test proves the defect
/// before the fix and the corrected behavior after it:
/// <list type="bullet">
/// <item>a project with a benign $(NoWarn) append reaches Current (baseline:
/// Stale with csharp.provenance.incomplete);</item>
/// <item>a refresh of an incomplete analysis does not report "no-changes"
/// (baseline: success=true outcome=no-changes);</item>
/// <item>inspect resolves a type target to its public surface (baseline:
/// no_public_surface);</item>
/// <item>search kind "method" resolves callable nodes (baseline: 0 results);
/// </item>
/// <item>truncation metadata is consistent (baseline: truncated=true with
/// totalCount equal to the returned count and hasMore=true).</item>
/// </list>
/// </summary>
public sealed class Rfqr01PreCorrectionWitnesses : IAsyncDisposable
{
    private const string BenignProject = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <NoWarn>$(NoWarn);1591</NoWarn>
          </PropertyGroup>
        </Project>
        """;

    private const string IncompleteProject = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup Condition="'$(Configuration)' == 'Debug'">
            <DefineConstants>DEBUG</DefineConstants>
          </PropertyGroup>
        </Project>
        """;

    private const string Source = """
        namespace Demo.Math;

        public sealed class Calculator
        {
            public int Add(int left, int right) => left + right;
            public int AddMany(int a, int b) => Add(a, b);
            private int Secret() => 1;
        }
        """;

    private readonly IServiceProvider _sp;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;

    public Rfqr01PreCorrectionWitnesses()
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
            sp.GetRequiredService<ILoggerFactory>().CreateLogger("Andirit.Mcp.Rfqr01Pre"));
        _sp = services.BuildServiceProvider();
        _semantic = _sp.GetRequiredService<ISemanticService>();
        _host = _sp.GetRequiredService<AndiritHost>();
    }

    private async Task<(string Id, string Dir)> RegisterAsync(string id, string projectXml)
    {
        var dir = Path.Combine(Path.GetTempPath(), "andirit-rfqr01pre-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "Demo.csproj"), projectXml);
        File.WriteAllText(Path.Combine(dir, "Demo.cs"), Source);
        var descriptor = new CodeRepositoryDescriptor(new CodeRepositoryId(id), dir, null);
        await _semantic.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        await _semantic.RefreshAsync(id, "full", true, 120, CancellationToken.None);
        return (id, dir);
    }

    private async Task CleanupAsync(string id, string dir)
    {
        await _semantic.UnregisterRepositoryAsync(id, CancellationToken.None);
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
    }

    [Fact]
    public async Task W01_BenignNoWarnProjectReachesCurrent()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01pre-w01", BenignProject);
        try
        {
            var snapshot = _semantic.GetSnapshot(id)!;
            Assert.Equal(RepositoryRefreshState.Current, snapshot.State);
        }
        finally { await CleanupAsync(id, dir); }
    }

    [Fact]
    public async Task W02_IncompleteAnalysisRefreshOutcomeIsNotNoChanges()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01pre-w02", IncompleteProject);
        try
        {
            var refresh = await _semantic.RefreshAsync(id, "full", true, 120, CancellationToken.None);
            Assert.Equal(FreshnessState.Stale, refresh.Freshness.State);
            Assert.NotEqual("no-changes", refresh.Outcome);
        }
        finally { await CleanupAsync(id, dir); }
    }

    [Fact]
    public async Task W03_InspectResolvesTypeTargetToPublicMembers()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01pre-w03", BenignProject);
        try
        {
            var result = await _semantic.InspectAsync(id, "Demo.Math.Calculator", false, true,
                FreshnessPolicy.AllowStale, null, CancellationToken.None);
            Assert.Contains(result.Members, m => m.Name == "Add");
            Assert.DoesNotContain(result.Members, m => m.Name == "Secret");
        }
        finally { await CleanupAsync(id, dir); }
    }

    [Fact]
    public async Task W04_SearchMethodAliasResolvesCallableNodes()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01pre-w04", BenignProject);
        try
        {
            var result = await _semantic.SearchAsync(id, "Add", "method", null, 20,
                FreshnessPolicy.AllowStale, null, CancellationToken.None);
            Assert.NotEmpty(result.Results);
            Assert.All(result.Results, r => Assert.Equal("callable", r.Kind));
        }
        finally { await CleanupAsync(id, dir); }
    }

    [Fact]
    public async Task W05_TruncationMetadataIsInternallyConsistent()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01pre-w05", BenignProject);
        try
        {
            var limited = await _semantic.SearchAsync(id, "Add", "symbol", null, 1,
                FreshnessPolicy.AllowStale, null, CancellationToken.None);
            Assert.True(limited.Truncation.Truncated);
            // A truncated result must not claim that the returned count is the
            // total available; totalCount is unknown (null) and hasMore is true.
            Assert.NotEqual(limited.Truncation.ReturnedCount, limited.Truncation.TotalCount);
        }
        finally { await CleanupAsync(id, dir); }
    }

    [Fact]
    public async Task W06_MemberSeedWithoutSignatureResolves()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01pre-w06", BenignProject);
        try
        {
            // A callable's stored qualified name includes its signature; the
            // agent-facing seed names the member without the signature.
            var result = await _semantic.ExploreAsync(id, "Demo.Math.Calculator.Add", 1,
                false, false, false, FreshnessPolicy.AllowStale, null, CancellationToken.None);
            Assert.True(result.Declarations.Count > 0,
                $"member seed did not resolve: id={result.Symbol.Id} truncation={result.Truncation.TruncationReason}");
            Assert.False(result.Symbol.Id.StartsWith("source:", StringComparison.Ordinal));
        }
        finally { await CleanupAsync(id, dir); }
    }

    public async ValueTask DisposeAsync()
    {
        if (_semantic is IAsyncDisposable sd) await sd.DisposeAsync();
        if (_host is IAsyncDisposable hd) await hd.DisposeAsync();
        if (_sp is IDisposable d) d.Dispose();
    }
}
