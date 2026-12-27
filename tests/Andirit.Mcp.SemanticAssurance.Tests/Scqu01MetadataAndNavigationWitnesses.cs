using System.Text.Json;
using Andirit;
using Andirit.CSharp;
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
/// SCQU-01 R2 source-backed witnesses for the remaining semantic contract:
/// F05 compiler-backed signature metadata, F07 inspect member shape
/// (return type, parameters, type parameters, modifiers), F09 type-level
/// callers/navigation and impact type/member boundary + testImpact rules,
/// plus F04/F06 wire preservation through the actual tool registry.
/// Expected values are derived by reading the fixture source below, not by
/// executing the code under test to produce them.
/// </summary>
public sealed class Scqu01MetadataAndNavigationWitnesses : IAsyncDisposable
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <Nullable>disable</Nullable>
            <NoWarn>$(NoWarn);1591</NoWarn>
          </PropertyGroup>
        </Project>
        """;

    private const string Source = """
        using System;

        namespace Demo.Meta;

        public sealed class FactAttribute : Attribute { }

        public sealed class Calculator
        {
            public Calculator() { }
            public int Add(int left, int right) => left + right;
            public void Reset() { }
            public T Echo<T>(T value) => value;
            public string Over(int count, string label) => label;
            public string Over(string label, int count) => label;
            public string Format(int count, string label = "x") => label;
            public int Value { get; set; }
            private int Secret() => 1;
            public void Ping() { }
        }

        public sealed class Gadget
        {
            public void Spin() { }
        }

        public sealed class CalculatorHolder
        {
            public Calculator Current { get; set; }
        }

        public sealed class Consumer
        {
            public int Run()
            {
                var c = new Calculator();
                c.Ping();
                return c.Add(1, 2);
            }

            public void ViaHolder(CalculatorHolder holder)
            {
                holder.Current.Add(4, 4);
            }

            public void Internal()
            {
                PingAgain();
            }

            private void PingAgain()
            {
                var c = new Calculator();
                c.Ping();
            }
        }

        public sealed class Unrelated
        {
            public void UseGadget()
            {
                var g = new Gadget();
                g.Spin();
            }
        }

        public sealed class Helper
        {
            public void CallHelper()
            {
                var c = new Calculator();
                c.Reset();
            }
        }

        public sealed class CalculatorTests
        {
            [Fact]
            public void DirectTest()
            {
                var c = new Calculator();
                c.Ping();
                c.Add(2, 3);
            }

            [Fact]
            public void DirectDuplicateCalls()
            {
                var c = new Calculator();
                c.Ping();
                c.Ping();
            }

            [Fact]
            public void TransitiveTest()
            {
                var h = new Helper();
                h.CallHelper();
            }

            [Fact]
            public void MemberOnlyTest()
            {
                CalculatorHolder holder = new CalculatorHolder();
                holder.Current.Ping();
            }

            [Fact]
            public void UnrelatedTest()
            {
                var g = new Gadget();
                g.Spin();
            }
        }
        """;

    private readonly IServiceProvider _sp;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;
    private readonly ToolRegistry _tools;
    private readonly string _repoId;
    private readonly string _dir;

    public Scqu01MetadataAndNavigationWitnesses()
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
            sp.GetRequiredService<ILoggerFactory>().CreateLogger("Andirit.Mcp.Scqu01R2Test"));
        services.AddAndiritMcpTools();
        _sp = services.BuildServiceProvider();
        _semantic = _sp.GetRequiredService<ISemanticService>();
        _host = _sp.GetRequiredService<AndiritHost>();
        _tools = _sp.GetRequiredService<ToolRegistry>();
        _repoId = "test:scqu01r2-" + Guid.NewGuid().ToString("N")[..8];
        _dir = Path.Combine(Path.GetTempPath(), "andirit-scqu01r2-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "Demo.csproj"), Project);
        File.WriteAllText(Path.Combine(_dir, "Demo.cs"), Source);
        _semantic.RegisterRepositoryAsync(
            new CodeRepositoryDescriptor(new CodeRepositoryId(_repoId), _dir, null), CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();
        _semantic.RefreshAsync(_repoId, "full", true, 120, CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();
    }

    private static JsonElement CallTool(ToolRegistry tools, string name, object args)
    {
        var response = tools.InvokeAsync(
            name, JsonSerializer.SerializeToElement(args), CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();
        Assert.False(response.IsError);
        return JsonSerializer.Deserialize<JsonElement>(response.Content![0].Text!);
    }

    // ---------------- F05 ----------------

    [Fact]
    public async Task SearchExposesCompilerBackedSignaturesAndOverloads()
    {
        var add = Assert.Single((await _semantic.SearchAsync(_repoId, "Add", "method", null, 20,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None)).Results);
        Assert.Equal("int Add(int left, int right)", add.Signature);
        Assert.Equal("Demo.Meta", add.Namespace);

        var echo = Assert.Single((await _semantic.SearchAsync(_repoId, "Echo", "method", null, 20,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None)).Results);
        Assert.Equal("T Echo<T>(T value)", echo.Signature);

        var overloads = (await _semantic.SearchAsync(_repoId, "Over", "method", null, 20,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None)).Results;
        Assert.Equal(2, overloads.Count);
        Assert.Equal(
            new[] { "string Over(int count, string label)", "string Over(string label, int count)" },
            overloads.Select(r => r.Signature).OrderBy(s => s, StringComparer.Ordinal).ToArray());

        var type = Assert.Single((await _semantic.SearchAsync(_repoId, "Calculator", "class", null, 20,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None)).Results, r => r.Name == "Calculator");
        Assert.Equal("class Calculator", type.Signature);
    }

    [Fact]
    public async Task SearchWireResponseCarriesSignatureRankingAndAnalyzedIdentity()
    {
        var first = CallTool(_tools, "search", new { query = "Over", kind = "method", limit = 20 });
        var second = CallTool(_tools, "search", new { query = "Over", kind = "method", limit = 20 });
        var lower = CallTool(_tools, "search", new { query = "over", kind = "method", limit = 20 });

        var firstResults = first.GetProperty("results");
        var secondResults = second.GetProperty("results");
        var lowerResults = lower.GetProperty("results");
        Assert.Equal(2, firstResults.GetArrayLength());
        Assert.All(firstResults.EnumerateArray(), r => Assert.False(string.IsNullOrWhiteSpace(r.GetProperty("signature").GetString())));
        Assert.Equal(
            firstResults.EnumerateArray().Select(r => r.GetProperty("id").GetString()).ToArray(),
            secondResults.EnumerateArray().Select(r => r.GetProperty("id").GetString()).ToArray());
        Assert.Equal(
            firstResults.EnumerateArray().Select(r => r.GetProperty("id").GetString()).ToArray(),
            lowerResults.EnumerateArray().Select(r => r.GetProperty("id").GetString()).ToArray());
        Assert.False(string.IsNullOrWhiteSpace(
            first.GetProperty("freshness").GetProperty("analyzedSnapshotIdentity").GetString()));

        var limited = CallTool(_tools, "search", new { query = "Over", kind = "method", limit = 1 });
        Assert.Equal(1, limited.GetProperty("results").GetArrayLength());
        Assert.True(limited.GetProperty("truncation").GetProperty("truncated").GetBoolean());
        Assert.True(limited.GetProperty("truncation").GetProperty("hasMore").GetBoolean());
        Assert.Equal(JsonValueKind.Null, limited.GetProperty("truncation").GetProperty("totalCount").ValueKind);

        var status = CallTool(_tools, "status", new { repositoryId = _repoId });
        var freshness = status.GetProperty("repositories")[0].GetProperty("freshness");
        Assert.False(string.IsNullOrWhiteSpace(freshness.GetProperty("analyzedSnapshotIdentity").GetString()));
        Assert.StartsWith("run:", status.GetProperty("repositories")[0].GetProperty("publicationId").GetString()!);
    }

    // ---------------- F04 preservation ----------------

    [Fact]
    public async Task UnchangedRefreshKeepsAnalyzedSnapshotIdentityAndPublication()
    {
        var before = await _semantic.SearchAsync(_repoId, "Add", "method", null, 20,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        var firstId = before.Freshness.AnalyzedSnapshotIdentity;
        Assert.False(string.IsNullOrWhiteSpace(firstId));
        var publicationBefore = _semantic.GetSnapshot(_repoId)!.Publication!.IndexRunId.Value;

        var refresh = await _semantic.RefreshAsync(_repoId, "incremental", true, 120, CancellationToken.None);
        Assert.True(refresh.Success);
        Assert.Equal("no-changes", refresh.Outcome);
        Assert.Equal(firstId, refresh.Freshness.AnalyzedSnapshotIdentity);
        Assert.Equal(publicationBefore, _semantic.GetSnapshot(_repoId)!.Publication!.IndexRunId.Value);

        var after = await _semantic.SearchAsync(_repoId, "Add", "method", null, 20,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Equal(firstId, after.Freshness.AnalyzedSnapshotIdentity);
    }

    [Fact]
    public async Task CancelledRefreshReportsFailureWithoutChangingPublicationIdentity()
    {
        var before = await _semantic.SearchAsync(_repoId, "Add", "method", null, 20,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        var firstId = before.Freshness.AnalyzedSnapshotIdentity;
        Assert.False(string.IsNullOrWhiteSpace(firstId));

        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        var refresh = await _semantic.RefreshAsync(
            _repoId, "full", true, 120, cancelled.Token);
        Assert.False(refresh.Success);

        // The failed/cancelled refresh reports no new publication identity and
        // the preserved publication keeps its analyzed snapshot identity.
        var after = await _semantic.SearchAsync(_repoId, "Add", "method", null, 20,
            FreshnessPolicy.AllowStale, null, CancellationToken.None);
        Assert.Equal(firstId, after.Freshness.AnalyzedSnapshotIdentity);
        Assert.Equal(
            _semantic.GetSnapshot(_repoId)!.Publication!.IndexRunId.Value,
            refresh.PublicationId ?? _semantic.GetSnapshot(_repoId)!.Publication!.IndexRunId.Value);
    }

    // ---------------- F07 ----------------

    [Fact]
    public async Task InspectExposesReturnTypeParametersAndTypeParameters()
    {
        var result = await _semantic.InspectAsync(_repoId, "Demo.Meta.Calculator", true, true,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        var members = result.Members;

        var add = Assert.Single(members, m => m.Name == "Add" && m.Kind == "callable");
        Assert.Equal("int Add(int left, int right)", add.Signature);
        Assert.Equal("int", add.ReturnType);
        Assert.Equal(new[] { "int left", "int right" }, add.Parameters);
        Assert.Empty(add.TypeParameters!);
        Assert.Contains("public", add.Modifiers, StringComparer.OrdinalIgnoreCase);

        var reset = Assert.Single(members, m => m.Name == "Reset" && m.Kind == "callable");
        Assert.Equal("void Reset()", reset.Signature);
        Assert.Equal("void", reset.ReturnType);
        Assert.NotNull(reset.Parameters);
        Assert.Empty(reset.Parameters!);
        Assert.Empty(reset.TypeParameters!);

        var echo = Assert.Single(members, m => m.Name == "Echo" && m.Kind == "callable");
        Assert.Equal("T Echo<T>(T value)", echo.Signature);
        Assert.Equal("T", echo.ReturnType);
        Assert.Equal(new[] { "T value" }, echo.Parameters);
        Assert.Equal(new[] { "T" }, echo.TypeParameters);

        var format = Assert.Single(members, m => m.Name == "Format" && m.Kind == "callable");
        Assert.Equal("string Format(int count, string label = \"x\")", format.Signature);
        Assert.Equal("string", format.ReturnType);
        Assert.Equal(new[] { "int count", "string label = \"x\"" }, format.Parameters);

        var constructor = Assert.Single(members, m => m.Kind == "callable" && m.Name == "Calculator");
        Assert.Equal("Calculator()", constructor.Signature);
        Assert.Null(constructor.ReturnType);
        Assert.NotNull(constructor.Parameters);
        Assert.Empty(constructor.Parameters!);
        Assert.Empty(constructor.TypeParameters!);

        var value = Assert.Single(members, m => m.Name == "Value" && m.Kind == "property");
        Assert.Equal("int Value { get; set; }", value.Signature);
        Assert.Null(value.ReturnType);
        Assert.Null(value.Parameters);
        Assert.Null(value.TypeParameters);

        var secret = Assert.Single(members, m => m.Name == "Secret" && m.Kind == "callable");
        Assert.Contains("private", secret.Modifiers, StringComparer.OrdinalIgnoreCase);
        Assert.Equal("int Secret()", secret.Signature);

        var overloads = members.Where(m => m.Name == "Over").Select(m => m.Signature).ToArray();
        Assert.Equal(2, overloads.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public async Task InspectPublicOnlyStillExcludesPrivateMember()
    {
        var result = await _semantic.InspectAsync(_repoId, "Demo.Meta.Calculator", false, true,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.DoesNotContain(result.Members, m => m.Name == "Secret");
        Assert.All(result.Members, m => Assert.Contains("public", m.Modifiers, StringComparer.OrdinalIgnoreCase));
    }

    // ---------------- F09 navigate / explore type-level callers ----------------

    [Fact]
    public async Task NavigateTypeCallersAggregatesResolvedMemberCallersWithLocations()
    {
        var depth1 = await _semantic.NavigateAsync(_repoId, "Demo.Meta.Calculator", "callers", 1,
            null, null, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);

        Assert.Contains(depth1.Nodes, n => n.QualifiedName == "Demo.Meta.Calculator" && n.Kind == "type");
        Assert.Contains(depth1.Nodes, n => n.Name == "Run" && n.QualifiedName!.StartsWith("Demo.Meta.Consumer", StringComparison.Ordinal));
        Assert.Contains(depth1.Nodes, n => n.Name == "CallHelper");
        Assert.Contains(depth1.Nodes, n => n.Name == "DirectTest");
        Assert.Contains(depth1.Nodes, n => n.Name == "DirectDuplicateCalls");
        Assert.DoesNotContain(depth1.Nodes, n => n.Name == "Unrelated" || n.Name == "UseGadget" || n.Name == "UnrelatedTest");
        Assert.DoesNotContain(depth1.Nodes, n => n.Name == "TransitiveTest");
        Assert.DoesNotContain(depth1.Nodes, n => n.Name == "Gadget");

        // Seed and caller declarations carry real source locations, not blank placeholders.
        var seed = Assert.Single(depth1.Nodes, n => n.QualifiedName == "Demo.Meta.Calculator");
        Assert.Equal("Demo.cs", seed.File);
        Assert.True(seed.Line > 0 && seed.Column > 0);
        var run = Assert.Single(depth1.Nodes, n => n.Name == "Run");
        Assert.Equal("Demo.cs", run.File);
        Assert.True(run.Line > 0 && run.Column > 0);

        // Edges are real Calls edges into members of the target type and remain
        // closed over the returned node set (no fabricated type-edge).
        Assert.NotEmpty(depth1.Edges);
        var nodeIds = depth1.Nodes.Select(n => n.Id).ToHashSet(StringComparer.Ordinal);
        Assert.All(depth1.Edges, e =>
        {
            Assert.Equal("calls", e.Kind);
            Assert.Contains(e.SourceId, nodeIds);
            Assert.Contains(e.TargetId, nodeIds);
        });
        Assert.Contains(depth1.Edges, e =>
            depth1.Nodes.First(n => n.Id == e.SourceId).Name == "Run" &&
            depth1.Nodes.First(n => n.Id == e.TargetId).Name == "Add");

        // A direct-only view must not claim completeness when transitive
        // callers exist beyond its bound.
        Assert.True(depth1.Truncation.Truncated);
        Assert.Equal("depth_limit", depth1.Truncation.TruncationReason);
        Assert.True(depth1.Truncation.HasMore);

        var depth2 = await _semantic.NavigateAsync(_repoId, "Demo.Meta.Calculator", "callers", 2,
            null, null, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Contains(depth2.Nodes, n => n.Name == "TransitiveTest");
        Assert.DoesNotContain(depth2.Nodes, n => n.Name == "UseGadget" || n.Name == "UnrelatedTest");
    }

    [Fact]
    public async Task NavigateDirectionAndUnrelatedTypeNegativeControls()
    {
        var callersOfConsumer = await _semantic.NavigateAsync(_repoId, "Demo.Meta.Consumer", "callers", 1,
            null, null, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.DoesNotContain(callersOfConsumer.Nodes, n => n.QualifiedName == "Demo.Meta.Calculator");
        Assert.DoesNotContain(callersOfConsumer.Nodes, n => n.Name == "Add");

        var calleesOfCalculator = await _semantic.NavigateAsync(_repoId, "Demo.Meta.Calculator", "callees", 2,
            null, null, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.DoesNotContain(calleesOfCalculator.Nodes, n => n.Name == "Run" || n.Name == "CallHelper");

        var gadgetCallers = await _semantic.NavigateAsync(_repoId, "Demo.Meta.Gadget", "callers", 1,
            null, null, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Contains(gadgetCallers.Nodes, n => n.Name == "UseGadget");
        Assert.Contains(gadgetCallers.Nodes, n => n.Name == "UnrelatedTest");
        Assert.DoesNotContain(gadgetCallers.Nodes, n => n.Name == "DirectTest" || n.Name == "Run" || n.Name == "CallHelper");
    }

    [Fact]
    public async Task ExploreTypeCallersAggregatesGenuineCallersOnly()
    {
        var result = await _semantic.ExploreAsync(_repoId, "Demo.Meta.Calculator", 1,
            false, true, false, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Equal("type", result.Symbol.Kind);
        Assert.Contains(result.Callers, c => c.Method == "Run");
        Assert.Contains(result.Callers, c => c.Method == "CallHelper");
        Assert.Contains(result.Callers, c => c.Method == "DirectTest");
        Assert.DoesNotContain(result.Callers, c => c.CallerId == result.Symbol.Id);
        Assert.DoesNotContain(result.Callers, c => c.Method == "UseGadget" || c.Method == "UnrelatedTest");
        Assert.Equal(result.Callers.Count, result.Callers.Select(c => c.CallerId).Distinct(StringComparer.Ordinal).Count());

        var method = await _semantic.ExploreAsync(_repoId, "Demo.Meta.Calculator.Add", 1,
            false, true, false, FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Contains(method.Callers, c => c.Method == "Run");
        Assert.DoesNotContain(method.Callers, c => c.CallerId == method.Symbol.Id);
        Assert.DoesNotContain(method.Callers, c => c.Method == "CallHelper");
    }

    // ---------------- F09 impact boundary and testImpact ----------------

    [Fact]
    public async Task ImpactTypeAggregatesMemberConsumersAndDirectTests()
    {
        var result = await _semantic.AnalyzeImpactAsync(_repoId, "Demo.Meta.Calculator", "modify", "direct", true,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Contains(result.DirectlyAffected, e => e.Name == "Run");
        Assert.Contains(result.DirectlyAffected, e => e.Name == "ViaHolder");
        Assert.Contains(result.DirectlyAffected, e => e.Name == "CallHelper");
        Assert.DoesNotContain(result.DirectlyAffected, e => e.Name == "UseGadget" || e.Name == "UnrelatedTest");
        Assert.DoesNotContain(result.DirectlyAffected, e => e.QualifiedName == "Demo.Meta.Calculator");
        Assert.DoesNotContain(result.DirectlyAffected, e => e.Name == "Add");
        Assert.Empty(result.TransitivelyAffected);

        Assert.Contains(result.TestImpact, t => t.TestName == "DirectTest");
        Assert.Contains(result.TestImpact, t => t.TestName == "DirectDuplicateCalls");
        Assert.Contains(result.TestImpact, t => t.TestName == "MemberOnlyTest");
        Assert.DoesNotContain(result.TestImpact, t => t.TestName == "UnrelatedTest");
        Assert.DoesNotContain(result.TestImpact, t => t.TestName == "TransitiveTest");
        Assert.DoesNotContain(result.TestImpact, t => t.TestName == "CallHelper" || t.TestName == "Run");
        Assert.Equal(result.TestImpact.Count, result.TestImpact.Select(t => t.TestId).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(1, result.TestImpact.Count(t => t.TestName == "DirectDuplicateCalls"));

        var noTests = await _semantic.AnalyzeImpactAsync(_repoId, "Demo.Meta.Calculator", "modify", "direct", false,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Empty(noTests.TestImpact);
        Assert.NotEmpty(noTests.DirectlyAffected);
    }

    [Fact]
    public async Task ImpactTransitiveAddsTransitiveEvidenceDistinctFromDirect()
    {
        var direct = await _semantic.AnalyzeImpactAsync(_repoId, "Demo.Meta.Calculator", "modify", "direct", true,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        var transitive = await _semantic.AnalyzeImpactAsync(_repoId, "Demo.Meta.Calculator", "modify", "transitive", true,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);

        Assert.DoesNotContain(direct.DirectlyAffected, e => e.Name == "TransitiveTest");
        Assert.DoesNotContain(direct.TransitivelyAffected, e => e.Name == "TransitiveTest");
        Assert.Contains(transitive.TransitivelyAffected, e => e.Name == "TransitiveTest");
        Assert.DoesNotContain(transitive.DirectlyAffected, e => e.Name == "TransitiveTest");
        Assert.DoesNotContain(transitive.TestImpact, t => t.TestName == "UnrelatedTest");
        Assert.DoesNotContain(transitive.TestImpact, t => t.TestName == "UseGadget");
        Assert.Contains(transitive.TestImpact, t => t.TestName == "DirectTest");
        Assert.Contains(transitive.TestImpact, t => t.TestName == "MemberOnlyTest");
        Assert.Contains(transitive.TestImpact, t => t.TestName == "TransitiveTest");
    }

    [Fact]
    public async Task ImpactMemberAndUnrelatedTypeBoundariesAreTruthful()
    {
        var memberImpact = await _semantic.AnalyzeImpactAsync(_repoId, "Demo.Meta.Calculator.Add", "modify", "direct", true,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Contains(memberImpact.TestImpact, t => t.TestName == "DirectTest");
        Assert.DoesNotContain(memberImpact.TestImpact, t => t.TestName == "DirectDuplicateCalls");
        Assert.DoesNotContain(memberImpact.TestImpact, t => t.TestName == "UnrelatedTest");

        var gadgetImpact = await _semantic.AnalyzeImpactAsync(_repoId, "Demo.Meta.Gadget", "modify", "direct", true,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        Assert.Contains(gadgetImpact.TestImpact, t => t.TestName == "UnrelatedTest");
        Assert.DoesNotContain(gadgetImpact.TestImpact, t => t.TestName == "DirectTest");
        Assert.DoesNotContain(gadgetImpact.TestImpact, t => t.TestName == "TransitiveTest");
        Assert.DoesNotContain(gadgetImpact.DirectlyAffected, e => e.Name == "Run" || e.Name == "CallHelper");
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

/// <summary>
/// F05 unsupported-language boundary: a Verse node has no compiler signature
/// metadata property; projection must report null rather than fabricate one,
/// while namespace semantics stay intact.
/// </summary>
public sealed class Scqu01UnsupportedMetadataWitnesses : IAsyncDisposable
{
    private const string Fixture = """
        Arena<public> := module:
            Counter := class:
                Tick<public>(Count:int):void = 0
        """;

    private readonly IServiceProvider _sp;
    private readonly ISemanticService _semantic;
    private readonly AndiritHost _host;
    private readonly string _repoId;
    private readonly string _dir;

    public Scqu01UnsupportedMetadataWitnesses()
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
        services.AddSingleton<ILogger>(sp =>
            sp.GetRequiredService<ILoggerFactory>().CreateLogger("Andirit.Mcp.Scqu01R2VerseTest"));
        _sp = services.BuildServiceProvider();
        _semantic = _sp.GetRequiredService<ISemanticService>();
        _host = _sp.GetRequiredService<AndiritHost>();
        _repoId = "test:scqu01r2v-" + Guid.NewGuid().ToString("N")[..8];
        _dir = Path.Combine(Path.GetTempPath(), "andirit-scqu01r2v-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "arena.verse"), Fixture);
        _semantic.RegisterRepositoryAsync(
            new CodeRepositoryDescriptor(new CodeRepositoryId(_repoId), _dir, null), CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();
        _semantic.RefreshAsync(_repoId, "full", true, 120, CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();
    }

    [Fact]
    public async Task VerseSearchReportsNamespaceAndNullUnsupportedSignature()
    {
        var result = await _semantic.SearchAsync(_repoId, "Counter", "symbol", null, 20,
            FreshnessPolicy.RequireCurrent, null, CancellationToken.None);
        var hit = Assert.Single(result.Results, r => r.Name == "Counter");
        Assert.Equal("/::Arena", hit.Namespace);
        Assert.Null(hit.Signature);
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
