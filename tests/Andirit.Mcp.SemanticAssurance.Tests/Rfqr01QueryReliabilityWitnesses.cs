using System.Text.Json;
using Andirit;
using Andirit.CSharp;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Tools.Registry;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Andirit.Mcp.SemanticAssurance.Tests;

/// <summary>
/// RFQR-01 / ACT-01 regression witnesses for the OPS-01/OPS-02/OPS-05 corrective
/// scope, exercised through the production SemanticService and tool registry:
/// <list type="bullet">
/// <item>OPS-01: a repository whose project carries benign MSBuild metadata
/// (a $(NoWarn) property append) reaches a truthful Current state; an actually
/// incomplete analysis reports a truthful "analysis-incomplete" refresh
/// outcome instead of "no-changes" and keeps require_current fail-closed.</item>
/// <item>OPS-02: inspect resolves type targets to their public surface; the
/// advertised legacy kind aliases (method, class) resolve onto the graph node
/// vocabulary; truncation metadata is internally consistent.</item>
/// <item>OPS-05: status/refresh expose reasonCode, analysisComplete and the
/// bounded analysisWarningCodes (including the refusal category code).</item>
/// </list>
/// </summary>
public sealed class Rfqr01QueryReliabilityWitnesses : IAsyncDisposable
{
    private const string GoodProject = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <NoWarn>$(NoWarn);1591</NoWarn>
          </PropertyGroup>
        </Project>
        """;

    private const string GoodSource = """
        namespace Demo.Math;

        public sealed class Calculator
        {
            public int Add(int left, int right) => left + right;
            public int AddMany(int a, int b) => Add(a, b);
            private int Secret() => 1;
        }

        public interface IAdder
        {
            int Add(int left, int right);
        }
        """;

    // An analyzed-input condition makes the verified universe incomplete
    // (the provider must refuse UnsupportedProjectEvaluation).
    private const string IncompleteProject = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup Condition="'$(Configuration)' == 'Debug'">
            <DefineConstants>DEBUG</DefineConstants>
          </PropertyGroup>
        </Project>
        """;

    private readonly IServiceProvider _sp;
    private readonly ToolRegistry _toolRegistry;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;

    public Rfqr01QueryReliabilityWitnesses()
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
            sp.GetRequiredService<ILoggerFactory>().CreateLogger("Andirit.Mcp.Rfqr01Test"));
        services.AddAndiritMcpTools();
        _sp = services.BuildServiceProvider();
        _toolRegistry = _sp.GetRequiredService<ToolRegistry>();
        _semantic = _sp.GetRequiredService<ISemanticService>();
        _host = _sp.GetRequiredService<AndiritHost>();
    }

    private async Task<(string Id, string Dir)> RegisterAsync(
        string id, string projectXml, string source)
    {
        var dir = Path.Combine(Path.GetTempPath(), "andirit-rfqr01-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "Demo.csproj"), projectXml);
        File.WriteAllText(Path.Combine(dir, "Demo.cs"), source);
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

    private static JsonElement InvokeSync(ToolRegistry registry, string tool, object args)
    {
        var element = JsonSerializer.SerializeToElement(args);
        var response = registry.InvokeAsync(tool, element, CancellationToken.None).AsTask().GetAwaiter().GetResult();
        Assert.False(response.IsError);
        var text = response.Content![0].Text!;
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    // ---------------- OPS-01 ----------------

    [Fact]
    public async Task BenignNoWarnProjectReachesTruthfulCurrent()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01-good", GoodProject, GoodSource);
        try
        {
            var snapshot = _semantic.GetSnapshot(id)!;
            Assert.Equal(RepositoryRefreshState.Current, snapshot.State);
            var result = await _semantic.SearchAsync(id, "Calculator", "symbol", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Contains(result.Results, r => r.QualifiedName == "Demo.Math.Calculator");
        }
        finally { await CleanupAsync(id, dir); }
    }

    [Fact]
    public async Task IncompleteAnalysisReportsAnalysisIncompleteOutcomeAndDiagnostics()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01-incomplete", IncompleteProject, "public class OnlyOne { }");
        try
        {
            var refresh = await _semantic.RefreshAsync(id, "full", true, 120, CancellationToken.None);
            Assert.True(refresh.Success);
            Assert.Equal("analysis-incomplete", refresh.Outcome);
            Assert.Equal(FreshnessState.Stale, refresh.Freshness.State);
            Assert.Equal("analysis_incomplete", refresh.Freshness.ReasonCode);
            Assert.False(refresh.Freshness.AnalysisComplete);
            Assert.NotNull(refresh.Freshness.AnalysisWarningCodes);
            Assert.Contains("csharp.provenance.incomplete", refresh.Freshness.AnalysisWarningCodes!);
            Assert.Contains("csharp.provenance.incomplete.unsupported-project-evaluation",
                refresh.Freshness.AnalysisWarningCodes!);

            var status = InvokeSync(_toolRegistry, "status", new { repositoryId = id });
            var freshness = status.GetProperty("repositories")[0].GetProperty("freshness");
            Assert.Equal("Stale", freshness.GetProperty("state").GetString());
            Assert.Equal("analysis_incomplete", freshness.GetProperty("reasonCode").GetString());
            Assert.False(freshness.GetProperty("analysisComplete").GetBoolean());
            Assert.StartsWith("published analysis is incomplete",
                freshness.GetProperty("reason").GetString());
            var codes = freshness.GetProperty("analysisWarningCodes").EnumerateArray()
                .Select(e => e.GetString()).ToArray();
            Assert.Contains("csharp.provenance.incomplete", codes);

            // Fail-closed freshness guarantee preserved: require_current stays
            // gated, allow_stale returns what is legitimately available.
            var gated = await _semantic.SearchAsync(id, "OnlyOne", "symbol", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Empty(gated.Results);
            Assert.Equal("freshness_not_met", gated.Truncation.TruncationReason);
            var stale = await _semantic.SearchAsync(id, "OnlyOne", "symbol", null, 20,
                FreshnessPolicy.AllowStale, null, CancellationToken.None);
            Assert.Contains(stale.Results, r => r.Name == "OnlyOne");
        }
        finally { await CleanupAsync(id, dir); }
    }

    // ---------------- OPS-02 inspect ----------------

    [Fact]
    public async Task InspectResolvesTypeTargetToPublicSurface()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01-inspect", GoodProject, GoodSource);
        try
        {
            var result = await _semantic.InspectAsync(id, "Demo.Math.Calculator", false, true,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);

            Assert.NotEmpty(result.Members);
            Assert.Contains(result.Members, m => m.Name == "Add" && m.Kind == "callable");
            Assert.Contains(result.Members, m => m.Name == "AddMany");
            Assert.DoesNotContain(result.Members, m => m.Name == "Secret");
            Assert.Contains("Demo.Math", result.PublicApi.Namespaces);
            Assert.False(result.Truncation.Truncated, result.Truncation.TruncationReason);

            // includePrivate=true must not be filtered to public members only.
            var withPrivate = await _semantic.InspectAsync(id, "Demo.Math.Calculator", true, true,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Contains(withPrivate.Members, m => m.Name == "Secret");
        }
        finally { await CleanupAsync(id, dir); }
    }

    [Fact]
    public async Task InspectUnknownTargetIsSymbolNotFoundNotNoPublicSurface()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01-inspect2", GoodProject, GoodSource);
        try
        {
            var result = await _semantic.InspectAsync(id, "Demo.Math.DoesNotExist", false, true,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Equal("symbol_not_found", result.Truncation.TruncationReason);
            Assert.False(result.Truncation.HasMore);
        }
        finally { await CleanupAsync(id, dir); }
    }

    // ---------------- OPS-02 member seed ----------------

    [Fact]
    public async Task ExploreResolvesMemberSeedWithoutSignature()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01-seed", GoodProject, GoodSource);
        try
        {
            var result = await _semantic.ExploreAsync(id, "Demo.Math.Calculator.Add", 1,
                false, false, false, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.True(result.Declarations.Count > 0);
            Assert.False(result.Symbol.Id.StartsWith("source:", StringComparison.Ordinal));
            Assert.Equal("Add", result.Symbol.Name);
        }
        finally { await CleanupAsync(id, dir); }
    }

    // ---------------- OPS-02 kind vocabulary ----------------

    [Fact]
    public async Task SearchKindAliasesResolveOntoGraphVocabulary()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01-kind", GoodProject, GoodSource);
        try
        {
            var byMethod = await _semantic.SearchAsync(id, "Add", "method", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            var byCallable = await _semantic.SearchAsync(id, "Add", "callable", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.NotEmpty(byMethod.Results);
            Assert.All(byMethod.Results, r => Assert.Equal("callable", r.Kind));
            Assert.Equal(
                byCallable.Results.Select(r => r.Id).OrderBy(x => x),
                byMethod.Results.Select(r => r.Id).OrderBy(x => x));

            var byClass = await _semantic.SearchAsync(id, "Calculator", "class", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.Contains(byClass.Results, r => r.QualifiedName == "Demo.Math.Calculator" && r.Kind == "type");
        }
        finally { await CleanupAsync(id, dir); }
    }

    // ---------------- OPS-02 truncation metadata ----------------

    [Fact]
    public async Task SearchTruncationMetadataIsConsistent()
    {
        var (id, dir) = await RegisterAsync("test:rfqr01-trunc", GoodProject, GoodSource);
        try
        {
            // "Add" matches Add, AddMany and IAdder.Add: more than one node.
            var limited = await _semantic.SearchAsync(id, "Add", "symbol", null, 1,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.True(limited.Truncation.Truncated);
            Assert.Equal("node_limit", limited.Truncation.TruncationReason);
            Assert.True(limited.Truncation.HasMore);
            Assert.Null(limited.Truncation.TotalCount);
            Assert.Equal(limited.Results.Count, limited.Truncation.ReturnedCount);
            Assert.True(limited.TotalCount > limited.Results.Count);

            var complete = await _semantic.SearchAsync(id, "Calculator", "symbol", null, 20,
                FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
            Assert.False(complete.Truncation.Truncated);
            Assert.False(complete.Truncation.HasMore);
            Assert.Equal(complete.Results.Count, complete.Truncation.TotalCount);
            Assert.Equal(complete.Results.Count, complete.TotalCount);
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
