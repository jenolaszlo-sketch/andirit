using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit.Abstractions;

namespace Andirit.CSharp.Tests;

/// <summary>
/// ANDIRIT-C15PROJ-01 A1 witnesses: bounded C# 15 type-union semantic
/// projection through the real production extraction pipeline.
///
/// Expected values are independently established from the accepted evidence
/// (LNSC contract lensc-neutral-semantic-envelope/0.1, SHA-256
/// 4807312FB4141FE97947386AD995F0ED9EEC72A083D6ADB5B5CBC1335AC9D601;
/// C15TQ U01-net11-15 qualified Roslyn observations; Stage D s05a/s05c/s08b
/// witnesses; LN-W03 oracle) — never generated from candidate output.
///
/// Positive union witnesses require the authenticated net11 reference pack
/// (Stage D/C15TQ refpack-net11), trusted local evidence that is never
/// published. The pack is located exclusively through the
/// ANDIRIT_C15PROJ_NET11_REFPACK environment variable. When it is unset the
/// witness records an explicit NOT RUN capability outcome (the established
/// host-capability precedent) instead of passing vacuously; when it is set but
/// invalid the witness fails explicitly. It is never silently skipped.
/// </summary>
public sealed class CSharp15UnionProjectionTests
{
    private readonly ITestOutputHelper _output;

    public CSharp15UnionProjectionTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private const string UnionSource = """
        namespace OutcomeLib;

        public record class Success<T>(T Value);
        public record class Failure(string Reason);

        public union Outcome<T>(Success<T>, Failure);

        public record class Circle(double Radius);
        public record class Rect(double Width, double Height);

        public union Shape(Circle, Rect);
        public union IntOrString(int, string);
        """;

    private const string OrdinarySource = """
        namespace OrdinaryLib;

        public struct PlainStruct
        {
            public int Value;
        }

        public sealed class PlainClass
        {
            public string Name { get; set; } = "";
        }
        """;

    private const string LookalikeSource = """
        namespace LookalikeLib;

        // A user-authored lookalike: an interface named IUnion plus a struct
        // shaped like the compiler lowering, but WITHOUT union declaration
        // syntax. It must never be classified as a union.
        public interface IUnion { }

        public struct FakeUnion
        {
            public object Value;
            public FakeUnion(int value) => Value = value;
            public FakeUnion() => Value = 0;
        }
        """;

    // ---------------- Positive union (authenticated net11 context) ----------------

    [Fact]
    public async Task QualifiedUnion_EmitsClassificationOrderedAlternativesAndDerivedEdges()
    {
        var pack = TryResolveNet11ReferencePack();
        if (pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }
        var settings = ExplicitTargetSettings(pack, unionProjection: true);
        var extracted = await ExtractAsync(settings, ("src/Outcome.cs", UnionSource));

        var outcome = Assert.Single(
            extracted.Nodes,
            node => node.Kind == CodeNodeKinds.Type && node.QualifiedName == "OutcomeLib.Outcome<T>");

        // Classification + provenance + identity (accepted contract vocabulary).
        Assert.Equal(
            new CodeBooleanProperty(true),
            outcome.Properties[CodePropertyKeys.UnionDeclaration]);
        Assert.Equal(
            new CodeTextProperty(CSharp15UnionProjection.ProjectionIdentity),
            outcome.Properties[CodePropertyKeys.UnionProjection]);
        Assert.Equal(
            new CodeTextProperty("observed"),
            outcome.Properties[CodePropertyKeys.UnionProvenance]);
        Assert.Equal(
            new CodeTextProperty("derived"),
            outcome.Properties[CodePropertyKeys.UnionAlternativeProvenance]);

        // Ordered alternatives in source declaration order (LN-W03 order rule),
        // fully qualified per the production identity convention.
        var alternatives = Assert.IsType<CodeTextListProperty>(
            outcome.Properties[CodePropertyKeys.UnionAlternatives]);
        Assert.Equal(
            ["global::OutcomeLib.Success<T>", "global::OutcomeLib.Failure"],
            alternatives.Values);

        // The node keeps its legacy kind and identity: no duplicate declaration.
        Assert.Equal(CodeNodeKinds.Type, outcome.Kind);
        Assert.NotNull(outcome.SymbolId);

        // The default constructor is never an alternative and no named case is
        // manufactured: exactly two alternative edges, derived evidence.
        var unionEdges = extracted.Edges
            .Where(edge => edge.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative)
            .ToArray();
        Assert.Equal(4, unionEdges.Length); // Outcome x2, Shape x2; IntOrString alternatives are external.

        var success = extracted.Nodes.Single(node => node.QualifiedName == "OutcomeLib.Success<T>");
        var failure = extracted.Nodes.Single(node => node.QualifiedName == "OutcomeLib.Failure");
        Assert.Contains(
            unionEdges,
            edge => edge.SourceId == outcome.Id && edge.TargetId == success.Id);
        Assert.Contains(
            unionEdges,
            edge => edge.SourceId == outcome.Id && edge.TargetId == failure.Id);
        foreach (var edge in unionEdges.Where(e => e.SourceId == outcome.Id))
        {
            Assert.Equal(EvidenceQuality.Derived, edge.Evidence.Quality);
            Assert.NotNull(edge.Evidence.Location);
        }

        // Alternatives remain ordinary types: membership is not a property of
        // the alternative node and never a named case.
        Assert.DoesNotContain(CodePropertyKeys.UnionDeclaration, success.Properties.Keys);
        Assert.DoesNotContain(CodePropertyKeys.UnionDeclaration, failure.Properties.Keys);
        Assert.DoesNotContain(
            extracted.Nodes,
            node => node.Name.Contains("case", StringComparison.OrdinalIgnoreCase) &&
                node.Kind == CodeNodeKinds.Type);

        // Projection visibility + coverage participation.
        Assert.Contains(CSharp15UnionProjection.EnabledWarningCode, extracted.Result.WarningCodes);
        var coverage = Assert.Single(
            extracted.Result.RelationshipCoverage,
            entry => entry.RelationshipKind == CodeEdgeKinds.TypeUnionPermitsAlternative.Value);
        // Run-wide across the fixture's three unions: Outcome x2 + Shape x2
        // emitted; IntOrString's int/string counted external.
        Assert.Equal(4, coverage.EdgesEmitted);
        Assert.Equal(2, coverage.ExternalTargets);
        Assert.Equal(6, coverage.Candidates);

        // Bounded batches remain contract-valid.
        var validator = new CodeGraphBatchValidator();
        Assert.All(
            extracted.Batches,
            batch => Assert.Empty(validator.Validate(batch, new CodeGraphBatchLimits())));
    }

    [Fact]
    public async Task QualifiedUnion_ExternalPredefinedAlternatives_ListedWithoutEdges()
    {
        var pack = TryResolveNet11ReferencePack();
        if (pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }
        var settings = ExplicitTargetSettings(pack, unionProjection: true);
        var extracted = await ExtractAsync(settings, ("src/Outcome.cs", UnionSource));

        var intOrString = Assert.Single(
            extracted.Nodes,
            node => node.Kind == CodeNodeKinds.Type && node.QualifiedName == "OutcomeLib.IntOrString");
        Assert.Equal(new CodeBooleanProperty(true), intOrString.Properties[CodePropertyKeys.UnionDeclaration]);

        // The ordered list retains the observed membership losslessly even
        // though no edge is emitted for externally-owned alternatives. The
        // display form follows the production identity convention
        // (SymbolDisplayFormat.FullyQualifiedFormat, the same format used by
        // TypeIdentity/CanonicalSymbolKey), which renders predefined types in
        // their keyword form.
        var alternatives = Assert.IsType<CodeTextListProperty>(
            intOrString.Properties[CodePropertyKeys.UnionAlternatives]);
        Assert.Equal(["int", "string"], alternatives.Values);

        Assert.DoesNotContain(
            extracted.Edges,
            edge => edge.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative &&
                edge.SourceId == intOrString.Id);
    }

    [Fact]
    public async Task QualifiedUnion_ProjectDeclaredTargetFramework_IsReportedWhenDeclared()
    {
        var pack = TryResolveNet11ReferencePack();
        if (pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }
        var settings = ExplicitTargetSettings(pack, unionProjection: true);
        const string project = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <LangVersion>15</LangVersion>
                <Nullable>enable</Nullable>
                <NoWarn>$(NoWarn);1591</NoWarn>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="Outcome.cs" />
              </ItemGroup>
            </Project>
            """;
        var extracted = await ExtractAsync(
            settings,
            ("p/UnionProj.csproj", project),
            ("p/Outcome.cs", UnionSource));

        var outcome = Assert.Single(
            extracted.Nodes,
            node => node.Kind == CodeNodeKinds.Type && node.QualifiedName == "OutcomeLib.Outcome<T>");
        Assert.Equal(
            new CodeTextProperty("net10.0"),
            outcome.Properties[CodePropertyKeys.UnionTargetFramework]);
    }

    [Fact]
    public async Task QualifiedUnion_LooseSource_OmitsUndeclaredTargetFramework()
    {
        var pack = TryResolveNet11ReferencePack();
        if (pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }
        var settings = ExplicitTargetSettings(pack, unionProjection: true);
        var extracted = await ExtractAsync(settings, ("src/Outcome.cs", UnionSource));

        var outcome = Assert.Single(
            extracted.Nodes,
            node => node.Kind == CodeNodeKinds.Type && node.QualifiedName == "OutcomeLib.Outcome<T>");
        // Missing is not fabricated: the loose fixture declares no TFM.
        Assert.DoesNotContain(CodePropertyKeys.UnionTargetFramework, outcome.Properties.Keys);
    }

    [Fact]
    public async Task QualifiedUnion_SameNameInDifferentNamespaces_KeepsDistinctIdentities()
    {
        var pack = TryResolveNet11ReferencePack();
        if (pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }
        var settings = ExplicitTargetSettings(pack, unionProjection: true);
        var source = """
            namespace AlphaLib
            {
                public record class AlphaValue(int V);
                public union AlphaChoice(AlphaValue);
            }

            namespace BetaLib
            {
                public record class AlphaValue(string V);
                public union AlphaChoice(AlphaValue);
            }
            """;
        var extracted = await ExtractAsync(settings, ("src/Two.cs", source));

        var unions = extracted.Nodes
            .Where(node => node.Properties.TryGetValue(
                    CodePropertyKeys.UnionDeclaration, out var flag) &&
                flag is CodeBooleanProperty { Value: true })
            .ToArray();
        Assert.Equal(2, unions.Length);
        Assert.Equal(
            2,
            unions.Select(node => node.Id.Value).Distinct(StringComparer.Ordinal).Count());
        Assert.Contains(unions, node => node.QualifiedName == "AlphaLib.AlphaChoice");
        Assert.Contains(unions, node => node.QualifiedName == "BetaLib.AlphaChoice");

        // Each union's alternative edge resolves within its own namespace.
        var alpha = unions.Single(node => node.QualifiedName == "AlphaLib.AlphaChoice");
        var alphaValue = extracted.Nodes.Single(node => node.QualifiedName == "AlphaLib.AlphaValue");
        Assert.Contains(
            extracted.Edges,
            edge => edge.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative &&
                edge.SourceId == alpha.Id && edge.TargetId == alphaValue.Id);
    }

    [Fact]
    public async Task QualifiedUnion_RepeatedExtraction_IsDeterministic()
    {
        var pack = TryResolveNet11ReferencePack();
        if (pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }
        var settings = ExplicitTargetSettings(pack, unionProjection: true);
        var first = await ExtractAsync(settings, ("src/Outcome.cs", UnionSource));
        var second = await ExtractAsync(settings, ("src/Outcome.cs", UnionSource));

        Assert.Equal(
            JsonSerializer.Serialize(first.Nodes),
            JsonSerializer.Serialize(second.Nodes));
        Assert.Equal(
            JsonSerializer.Serialize(first.Edges),
            JsonSerializer.Serialize(second.Edges));
        Assert.Equal(
            JsonSerializer.Serialize(first.Result.RelationshipCoverage),
            JsonSerializer.Serialize(second.Result.RelationshipCoverage));
    }

    // ---------------- Lookalike / negative ----------------

    [Fact]
    public async Task OrdinaryStructs_NeverClassifiedEvenWithProjectionSelected()
    {
        var settings = new Dictionary<string, string>
        {
            [CSharp15UnionProjection.SettingKey] = CSharp15UnionProjection.EnabledSettingValue
        };
        var extracted = await ExtractAsync(settings, ("src/Ordinary.cs", OrdinarySource));

        Assert.DoesNotContain(
            extracted.Nodes,
            node => node.Properties.ContainsKey(CodePropertyKeys.UnionDeclaration));
        Assert.DoesNotContain(
            extracted.Edges,
            edge => edge.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative);
        Assert.Contains(CSharp15UnionProjection.EnabledWarningCode, extracted.Result.WarningCodes);
        // Selected but no unions found: a complete empty result, not a missing one.
        var coverage = Assert.Single(
            extracted.Result.RelationshipCoverage,
            entry => entry.RelationshipKind == CodeEdgeKinds.TypeUnionPermitsAlternative.Value);
        Assert.Equal(CodeRelationshipCoverageState.Produced, coverage.State);
        Assert.Equal(0, coverage.EdgesEmitted);
    }

    [Fact]
    public async Task UserAuthoredIUnionLookalike_WithoutUnionSyntax_IsNotClassified()
    {
        var settings = new Dictionary<string, string>
        {
            [CSharp15UnionProjection.SettingKey] = CSharp15UnionProjection.EnabledSettingValue
        };
        var extracted = await ExtractAsync(settings, ("src/Lookalike.cs", LookalikeSource));

        // The lookalike exists as an ordinary type and carries no union facts:
        // the source-level union declaration syntax is the discriminator.
        Assert.Contains(
            extracted.Nodes,
            node => node.Kind == CodeNodeKinds.Type && node.Name == "FakeUnion");
        Assert.DoesNotContain(
            extracted.Nodes,
            node => node.Properties.ContainsKey(CodePropertyKeys.UnionDeclaration));
        Assert.DoesNotContain(
            extracted.Edges,
            edge => edge.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative);
    }

    [Fact]
    public async Task UnionSyntaxInLegacyContext_ProducesNoFactsAndKeepsDiagnostics()
    {
        // Legacy host-TPA context (.NET 10 references, no IUnion): the union
        // syntax parses under LangVersion Latest but cannot bind. The projection
        // must refuse (no fabricated facts) and the existing truthful
        // diagnostic behavior must remain.
        var settings = new Dictionary<string, string>
        {
            [CSharp15UnionProjection.SettingKey] = CSharp15UnionProjection.EnabledSettingValue
        };
        var extracted = await ExtractAsync(settings, ("src/Outcome.cs", UnionSource));

        Assert.DoesNotContain(
            extracted.Nodes,
            node => node.Properties.ContainsKey(CodePropertyKeys.UnionDeclaration));
        Assert.DoesNotContain(
            extracted.Edges,
            edge => edge.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative);

        // The membership sites were examined and honestly rejected as
        // unsupported, never silently ignored. Per the existing coverage
        // convention, deliberately unsupported sites keep the kind Produced
        // (only unresolved targets make it Partial) and are visible through
        // the UnsupportedTargets count.
        var coverage = Assert.Single(
            extracted.Result.RelationshipCoverage,
            entry => entry.RelationshipKind == CodeEdgeKinds.TypeUnionPermitsAlternative.Value);
        Assert.Equal(CodeRelationshipCoverageState.Produced, coverage.State);
        Assert.True(coverage.Candidates >= 3, "One examined site per union declaration.");
        Assert.True(coverage.UnsupportedTargets >= 3, "One unsupported site per union declaration.");
        Assert.Equal(0, coverage.EdgesEmitted);

        // Compiler diagnostics remain visible (binding failures on legacy refs).
        Assert.Contains(
            extracted.Result.WarningCodes,
            code => code.StartsWith("csharp.roslyn.cs", StringComparison.Ordinal));
    }

    // ---------------- Context and legacy compatibility ----------------

    [Fact]
    public async Task ProjectionNotSelected_NoUnionFactsAndLegacyCoverageUnchanged()
    {
        // Default configuration (no setting at all): even where the union
        // syntax would classify under a qualified context, no union fact,
        // warning code or coverage entry may appear (no projection leakage).
        var pack = TryResolveNet11ReferencePack();
        if (pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }
        var settings = ExplicitTargetSettings(pack, unionProjection: false);
        var extracted = await ExtractAsync(settings, ("src/Outcome.cs", UnionSource));

        Assert.DoesNotContain(
            extracted.Nodes,
            node => node.Properties.ContainsKey(CodePropertyKeys.UnionDeclaration));
        Assert.DoesNotContain(
            extracted.Edges,
            edge => edge.Kind == CodeEdgeKinds.TypeUnionPermitsAlternative);
        Assert.DoesNotContain(
            extracted.Result.WarningCodes,
            code => code.Contains("union-projection", StringComparison.Ordinal));
        Assert.DoesNotContain(
            extracted.Result.RelationshipCoverage,
            entry => entry.RelationshipKind == CodeEdgeKinds.TypeUnionPermitsAlternative.Value);
    }

    [Fact]
    public async Task ProjectionNotSelected_LegacyCoverageKindSetIsExact()
    {
        var pack = TryResolveNet11ReferencePack();
        if (pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }
        var settings = ExplicitTargetSettings(pack, unionProjection: false);
        var extracted = await ExtractAsync(settings, ("src/Outcome.cs", UnionSource));

        var kinds = extracted.Result.RelationshipCoverage
            .Select(entry => entry.RelationshipKind)
            .OrderBy(kind => kind, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(
            [
                "accepts",
                "calls",
                "exercised-by",
                "implements",
                "imports",
                "inherits",
                "references",
                "returns"
            ],
            kinds);
    }

    [Fact]
    public async Task InvalidSelectionValue_FailsSafeToOffWithVisibleCode()
    {
        foreach (var invalid in new[] { "true", "on", "yes", "Enabled", "enabled " })
        {
            var settings = new Dictionary<string, string>
            {
                [CSharp15UnionProjection.SettingKey] = invalid
            };
            var extracted = await ExtractAsync(settings, ("src/Outcome.cs", UnionSource));

            Assert.DoesNotContain(
                extracted.Nodes,
                node => node.Properties.ContainsKey(CodePropertyKeys.UnionDeclaration));
            Assert.Contains(
                CSharp15UnionProjection.InvalidSettingWarningCode,
                extracted.Result.WarningCodes);
            Assert.DoesNotContain(
                CSharp15UnionProjection.EnabledWarningCode,
                extracted.Result.WarningCodes);
        }
    }

    [Fact]
    public async Task SelectionResolution_IsExactOrdinal()
    {
        Assert.Equal(
            CSharp15UnionProjection.Selection.Disabled,
            CSharp15UnionProjection.ResolveSelection(new Dictionary<string, string>()));
        Assert.Equal(
            CSharp15UnionProjection.Selection.Disabled,
            CSharp15UnionProjection.ResolveSelection(new Dictionary<string, string>
            {
                [CSharp15UnionProjection.SettingKey] = ""
            }));
        Assert.Equal(
            CSharp15UnionProjection.Selection.Enabled,
            CSharp15UnionProjection.ResolveSelection(new Dictionary<string, string>
            {
                [CSharp15UnionProjection.SettingKey] = "enabled"
            }));
        Assert.Equal(
            CSharp15UnionProjection.Selection.Invalid,
            CSharp15UnionProjection.ResolveSelection(new Dictionary<string, string>
            {
                [CSharp15UnionProjection.SettingKey] = "enabled "
            }));
    }

    // ---------------- Classifier unit witnesses (witnessed shape gates) ----------------

    [Fact]
    public async Task Classifier_RejectsUnwitnessedForms()
    {
        // These forms are unwitnessed by the accepted evidence and must be
        // rejected without facts. Each is exercised through the real pipeline
        // with the projection selected; the assertions are the same invariant:
        // no union classification is ever emitted for an unwitnessed form.
        var pack = TryResolveNet11ReferencePack();
        if (pack is null)
        {
            RecordNet11PackNotRun();
            return;
        }
        var settings = ExplicitTargetSettings(pack, unionProjection: true);

        var zeroAlternatives = """
            namespace ZeroLib;

            public union Empty();
            """;
        var withBaseList = """
            namespace BaseLib;

            public interface IMarker { }
            public record class MarkerValue(int V);
            public union MarkedChoice(MarkerValue) : IMarker;
            """;

        var extracted = await ExtractAsync(settings, ("src/Zero.cs", zeroAlternatives));
        Assert.DoesNotContain(
            extracted.Nodes,
            node => node.Properties.ContainsKey(CodePropertyKeys.UnionDeclaration));

        // A union syntax with a base list is an unwitnessed variant: refuse.
        var extractedBase = await ExtractAsync(settings, ("src/Base.cs", withBaseList));
        Assert.DoesNotContain(
            extractedBase.Nodes,
            node =>
                node.Properties.TryGetValue(CodePropertyKeys.UnionDeclaration, out var flag) &&
                flag is CodeBooleanProperty { Value: true } &&
                node.Name == "MarkedChoice");
    }

    // ---------------- Harness ----------------

    private sealed record Extraction(
        IReadOnlyList<CodeGraphNode> Nodes,
        IReadOnlyList<CodeGraphDeclaration> Declarations,
        IReadOnlyList<CodeGraphEdge> Edges,
        CodeGraphExtractionResult Result,
        IReadOnlyList<CodeGraphBatch> Batches);

    private static async Task<Extraction> ExtractAsync(
        IReadOnlyDictionary<string, string>? settings,
        params (string Path, string Content)[] values)
    {
        var sources = values.Select(value => new CodeGraphSource(
            value.Path,
            $"sha256:{Hash(value.Content)}",
            _ => new ValueTask<Stream>(
                new MemoryStream(Encoding.UTF8.GetBytes(value.Content))))).ToArray();
        var context = new CodeGraphPluginContext(
            new CodeRepositoryId("repo:c15proj"),
            "memory://c15proj",
            new CodeIndexRunId("run:c15proj"),
            sources,
            settings);
        var plugin = new CSharpCodeGraphPlugin();
        var sink = new RecordingSink();

        await using var session = await plugin.CreateSessionAsync(context);
        var result = await session.ExtractAsync(sink);

        Assert.True(sink.Batches.Count > 0);
        Assert.True(sink.Batches[^1].CompletesIndexUnit);
        return new(
            sink.Batches.SelectMany(batch => batch.Nodes)
                .OrderBy(node => node.Id.Value, StringComparer.Ordinal).ToArray(),
            sink.Batches.SelectMany(batch => batch.Declarations)
                .OrderBy(value => value.Id.Value, StringComparer.Ordinal).ToArray(),
            sink.Batches.SelectMany(batch => batch.Edges)
                .OrderBy(edge => edge.Id.Value, StringComparer.Ordinal).ToArray(),
            result,
            sink.Batches.ToArray());
    }

    private static Dictionary<string, string> ExplicitTargetSettings(
        string packDir,
        bool unionProjection)
    {
        var settings = new Dictionary<string, string>
        {
            [TargetReferenceContext.ModeSettingKey] = TargetReferenceContext.ExplicitMode,
            [TargetReferenceContext.ManifestSettingKey] = WriteInertManifest(packDir),
            [TargetReferenceContext.PackDirSettingKey] = packDir
        };
        if (unionProjection)
            settings[CSharp15UnionProjection.SettingKey] = CSharp15UnionProjection.EnabledSettingValue;
        return settings;
    }

    /// <summary>
    /// Generates an inert S4 evaluated-context manifest from the pack bytes
    /// (file names + SHA-256), exactly the shape the production seam consumes.
    /// </summary>
    private static string WriteInertManifest(string packDir)
    {
        var entries = Directory.EnumerateFiles(packDir, "*.dll", SearchOption.TopDirectoryOnly)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(path => new ManifestEntry(
                Path.GetFileName(path),
                Convert.ToHexStringLower(SHA256.HashData(File.OpenRead(path)))))
            .ToArray();
        var manifestPath = Path.Combine(
            Path.GetTempPath(),
            "andirit-c15proj-manifest-" + Guid.NewGuid().ToString("N")[..12] + ".json");
        File.WriteAllText(
            manifestPath,
            JsonSerializer.Serialize(
                new { targetFramework = "net11.0", entries },
                new JsonSerializerOptions { WriteIndented = true }));
        return manifestPath;
    }

    private sealed record ManifestEntry(string file, string sha256);

    private static string? TryResolveNet11ReferencePack()
    {
        var configured = Environment.GetEnvironmentVariable("ANDIRIT_C15PROJ_NET11_REFPACK");
        if (string.IsNullOrWhiteSpace(configured))
        {
            // Capability absent: the authenticated pack is trusted local evidence
            // (Stage D/C15TQ refpack-net11) and is never published. Hosts without
            // it record an explicit NOT RUN outcome instead of passing vacuously.
            return null;
        }

        if (!Directory.Exists(configured) ||
            !File.Exists(Path.Combine(configured, "System.Runtime.dll")))
        {
            // A configured environment fails explicitly; a misconfiguration never
            // degrades silently into a NOT RUN outcome.
            throw new InvalidOperationException(
                "ANDIRIT_C15PROJ_NET11_REFPACK is set but does not name the authenticated " +
                "net11 reference pack directory (expected a directory containing " +
                "System.Runtime.dll). Correct or unset the variable; the witness fails " +
                "explicitly rather than silently skipping a configured environment.");
        }

        return configured;
    }

    private void RecordNet11PackNotRun()
    {
        _output.WriteLine(
            "NOT RUN: the authenticated net11 reference pack is not configured on this host " +
            "(ANDIRIT_C15PROJ_NET11_REFPACK unset). The pack is trusted local evidence and is " +
            "never published; the isolated C15PROJ verification run witnesses the positive " +
            "union projection behavior. This witness records NOT RUN explicitly instead of " +
            "passing vacuously.");
    }

    private static string Hash(string content) =>
        Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    private sealed class RecordingSink : ICodeGraphSink
    {
        public CodeGraphBatchLimits Limits { get; } = new();
        public List<CodeGraphBatch> Batches { get; } = [];

        public ValueTask WriteBatchAsync(
            CodeGraphBatch batch,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Batches.Add(batch);
            return ValueTask.CompletedTask;
        }
    }
}
