using System.Security.Cryptography;
using System.Reflection;
using System.Text;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Andirit;

public sealed partial class CSharpCodeGraphPlugin
{
    private sealed class Session(
        CodeGraphPluginContext context,
        CSharpCodeGraphPlugin plugin,
        INuGetDependencyResolver nuGetResolver) : ICodeGraphExtractionSession, IVerifiedCSharpSession
    {
        public VerifiedCSharpAnalysis? Provenance { get; private set; }
        public async ValueTask<CodeGraphExtractionResult> ExtractAsync(
            ICodeGraphSink sink,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(sink);
            Provenance = null;
            var analysis = await PrepareAnalysisAsync(context, nuGetResolver, cancellationToken).ConfigureAwait(false);
            var sourcesByPath = context.Sources.ToDictionary(source => source.Path, StringComparer.Ordinal);
            var projects = analysis.Projects.Select(p => p.Project).ToArray();
            var allDiagnostics = new List<Diagnostic>();
            var warningCodes = new HashSet<string>(StringComparer.Ordinal);
            warningCodes.UnionWith(analysis.DiscoveryWarnings);
            if (!analysis.Universe.IsComplete)
            {
                warningCodes.Add("csharp.provenance.incomplete");
                // OPS-05 diagnostics: bounded, path-free refusal category codes
                // explaining WHY the verified universe is incomplete. Codes keep
                // the "incomplete" token so the completeness contract retains
                // them in the published analysis warning codes.
                foreach (var refusal in analysis.Universe.Refusals)
                {
                    warningCodes.Add("csharp.provenance.incomplete." + RefusalCategory(refusal));
                }
                if (!analysis.Universe.MissingScopeUnits.IsEmpty)
                    warningCodes.Add("csharp.provenance.incomplete.missing-scope-unit");
            }
            var contributingSources = new HashSet<string>(StringComparer.Ordinal);
            var hasParseErrors = false;
            var runSymbols = new RunSymbols();
            // ANDIRIT-C15PROJ-01 A1: the union projection selection is an
            // explicit, visible analysis input. Only an analysis that ran with
            // the projection selected can carry the projection token, so a
            // non-projection snapshot can never masquerade as
            // projection-complete. An unrecognized explicit value fails safe
            // to OFF with a visible code (no silent activation).
            var unionProjectionSelection =
                CSharp15UnionProjection.ResolveSelection(context.Settings);
            if (unionProjectionSelection == CSharp15UnionProjection.Selection.Enabled)
            {
                warningCodes.Add(CSharp15UnionProjection.EnabledWarningCode);
            }
            else if (unionProjectionSelection == CSharp15UnionProjection.Selection.Invalid)
            {
                warningCodes.Add(CSharp15UnionProjection.InvalidSettingWarningCode);
            }
            var relationshipTotals = new Dictionary<string, RelationshipCounters>(
                StringComparer.Ordinal);
            var indexUnitCoverage = new List<CodeIndexUnitCoverage>();
            var missingScopeUnitCount = analysis.Universe.MissingScopeUnits.Length;
            // Coverage alone can describe a partially analyzed declared scope.
            // Preserve graph-only behavior if there is no usable source analysis
            // or the universe also has an unrelated provenance refusal.
            int? unreportedMissingUnits = missingScopeUnitCount > 0 &&
                analysis.Universe.Entries.Any(entry => !entry.Sources.IsEmpty) &&
                analysis.Universe.Refusals.All(reason => reason == "MissingDeclaredProject" ||
                    reason.StartsWith("MissingDeclaredProject:", StringComparison.Ordinal) ||
                    reason.StartsWith("MissingDeclaredSource:", StringComparison.Ordinal))
                ? missingScopeUnitCount
                : null;
            foreach (var prepared in analysis.Projects)
            {
                var project = prepared.Project;
                var compilation = prepared.Compilation;
                var trees = compilation.SyntaxTrees.ToArray();
                if (trees.Any(tree => tree.GetDiagnostics(cancellationToken).Any(
                        diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)))
                {
                    hasParseErrors = true;
                }
                var availableCompilations = prepared.AvailableCompilations;
                var builder = new GraphBuilder(
                    context,
                    plugin,
                    project,
                    compilation,
                    availableCompilations,
                    runSymbols);
                builder.AddProject();
                foreach (var tree in trees)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var root = await tree.GetRootAsync(cancellationToken).ConfigureAwait(false);
                    var model = compilation.GetSemanticModel(tree, ignoreAccessibility: true);
                    var source = sourcesByPath[tree.FilePath];
                    builder.AddFile(source);
                    builder.AddDeclarations(source.Path, root, model, cancellationToken);
                }
                builder.AddRelationships(cancellationToken);
                // ANDIRIT-C15PROJ-01 A1: the union projection pass is inert
                // unless the repository explicitly selects it; with the
                // default configuration nothing new is produced here.
                builder.AddUnionProjectionFacts(cancellationToken);
                // WP-S23-3A: publish this project's real occurrence contribution
                // before the completing graph batch, so one replacement stages the
                // graph, facts, coverage and authority together.
                if (prepared.Verified is not null)
                {
                    await PublishOccurrencesAsync(
                        sink,
                        context.RepositoryId,
                        plugin.Id,
                        plugin.Version,
                        context.IndexRunId,
                        CSharpProjectDiscovery.IndexUnitId(project.Path),
                        analysis.Universe,
                        prepared.Verified,
                        unreportedMissingUnits,
                        cancellationToken).ConfigureAwait(false);
                    if (unreportedMissingUnits is not null)
                        unreportedMissingUnits = 0;
                }

                await builder.WriteAsync(sink, cancellationToken).ConfigureAwait(false);
                contributingSources.UnionWith(builder.ContributingSourcePaths);
                allDiagnostics.AddRange(compilation.GetDiagnostics(cancellationToken));
                warningCodes.UnionWith(project.WarningCodes);
                if (builder.ConflictingSymbols.Count > 0)
                {
                    // Duplicate declarations with conflicting facts limit the
                    // analysis: the graph must never be certified current while
                    // the ambiguity exists (DEF-H03-E fail-closed contract).
                    warningCodes.Add("csharp.symbol.conflict.incomplete-analysis");
                }
                foreach (var (kind, counters) in builder.Counters)
                {
                    var total = relationshipTotals.TryGetValue(
                        kind,
                        out var existing)
                        ? existing
                        : new RelationshipCounters();
                    total.EdgesEmitted += counters.EdgesEmitted;
                    total.UnresolvedTargets += counters.UnresolvedTargets;
                    total.Candidates += counters.Candidates;
                    total.InternalTargets += counters.InternalTargets;
                    total.CrossProjectTargets += counters.CrossProjectTargets;
                    total.ExternalTargets += counters.ExternalTargets;
                    total.AmbiguousTargets += counters.AmbiguousTargets;
                    total.UnsupportedTargets += counters.UnsupportedTargets;
                    relationshipTotals[kind] = total;
                }

                indexUnitCoverage.Add(new CodeIndexUnitCoverage(
                    new CodeIndexUnitId(CSharpProjectDiscovery.IndexUnitId(project.Path)),
                    BuildCoverage(
                        builder.Counters,
                        hasSources: trees.Length > 0,
                        unionProjectionSelected:
                            unionProjectionSelection == CSharp15UnionProjection.Selection.Enabled)));
            }

            var diagnostics = allDiagnostics
                .Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Warning or DiagnosticSeverity.Error)
                .ToArray();
            warningCodes.UnionWith(diagnostics
                .Select(diagnostic => $"csharp.roslyn.{diagnostic.Id.ToLowerInvariant()}")
                .Take(100));
            // Syntactically invalid trees cannot be certified complete: publish
            // the bounded parse-error limiting token so the freshness contract
            // correctly refuses Current for sources whose grammar could not be
            // fully parsed. Semantic unresolved-name diagnostics are reported
            // separately as unresolved relationships/coverage and do not by
            // themselves claim a parse failure.
            if (hasParseErrors)
                warningCodes.Add("csharp.roslyn.parse-error");
            var currentUnits = projects
                .Select(project => new CodeIndexUnitId(CSharpProjectDiscovery.IndexUnitId(project.Path)))
                .ToHashSet();
            var obsoleteUnits = context.Changes
                .Where(change =>
                    change.Kind == CodeGraphSourceChangeKind.Deleted &&
                    change.Path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                .Select(change => new CodeIndexUnitId(
                    CSharpProjectDiscovery.IndexUnitId(change.Path)))
                .Concat(context.PreviousIndexUnits.Where(unit => !currentUnits.Contains(unit)))
                .Distinct()
                .OrderBy(unit => unit.Value, StringComparer.Ordinal)
                .ToArray();
            cancellationToken.ThrowIfCancellationRequested();
            Provenance = analysis;

            var semanticContextFingerprints = analysis.Projects
                .Where(p => p.Verified is not null && p.Verified.SemanticContextFingerprint is not null)
                .ToDictionary(
                    p => p.Project.Path,
                    p => p.Verified!.SemanticContextFingerprint!,
                    StringComparer.Ordinal);

            return new CodeGraphExtractionResult(
                obsoleteUnits,
                sourcesExamined: context.Sources.Count,
                sourcesContributingFacts: contributingSources.Count,
                unresolvedRelationships: diagnostics.Count(diagnostic =>
                    diagnostic.Severity == DiagnosticSeverity.Error &&
                    UnresolvedDiagnosticIds.Contains(diagnostic.Id)),
                warningCodes: warningCodes.Order(StringComparer.Ordinal).Take(100).ToArray(),
                relationshipCoverage: BuildCoverage(
                    relationshipTotals,
                    hasSources: projects.Length > 0,
                    unionProjectionSelected:
                        unionProjectionSelection == CSharp15UnionProjection.Selection.Enabled),
                indexUnitCoverage: indexUnitCoverage,
                semanticContextFingerprints: semanticContextFingerprints);
        }

        private static IReadOnlyCollection<CodeRelationshipCoverage> BuildCoverage(
            IReadOnlyDictionary<string, RelationshipCounters> totals,
            bool hasSources,
            bool unionProjectionSelected)
        {
            var coverage = new List<CodeRelationshipCoverage>();
            var kinds = new List<CodeEdgeKind>
            {
                CodeEdgeKinds.Inherits,
                CodeEdgeKinds.Implements,
                CodeEdgeKinds.Calls,
                CodeEdgeKinds.References,
                CodeEdgeKinds.Imports,
                CodeEdgeKinds.ExercisedBy
            };
            // ANDIRIT-C15PROJ-01 A1: the union relationship kind is reported
            // only when the projection is explicitly selected, so the default
            // coverage report stays byte-identical to the legacy contract.
            if (unionProjectionSelected)
                kinds.Add(CodeEdgeKinds.TypeUnionPermitsAlternative);

            foreach (var kind in kinds)
            {
                var counters = totals.TryGetValue(
                    kind.Value,
                    out var value)
                    ? value
                    : new RelationshipCounters();
                coverage.Add(ToCoverage(kind.Value, counters, hasSources));
            }

            // Return/parameter typing is deliberately not produced yet: the
            // cross-language meaning is not precise enough to publish without
            // guessing. The not-produced entries keep that decision visible.
            coverage.Add(new(
                CodeEdgeKinds.Returns.Value,
                CodeRelationshipCoverageState.NotProduced,
                0,
                0));
            coverage.Add(new(
                CodeEdgeKinds.Accepts.Value,
                CodeRelationshipCoverageState.NotProduced,
                0,
                0));
            return coverage;
        }

        private static CodeRelationshipCoverage ToCoverage(
            string kind,
            RelationshipCounters counters,
            bool hasSources)
        {
            // A scan that ran and found nothing is a complete empty result,
            // not a missing one. Only a unit without sources cannot claim
            // anything about its relationships.
            if (counters.Candidates == 0)
            {
                var empty = hasSources
                    ? CodeRelationshipCoverageState.Produced
                    : CodeRelationshipCoverageState.Unavailable;
                return new(kind, empty, 0, 0);
            }

            var state = counters.UnresolvedTargets > 0
                ? CodeRelationshipCoverageState.Partial
                : CodeRelationshipCoverageState.Produced;
            return new(
                kind,
                state,
                counters.EdgesEmitted,
                counters.UnresolvedTargets,
                counters.Candidates,
                counters.InternalTargets,
                counters.CrossProjectTargets,
                counters.ExternalTargets,
                counters.AmbiguousTargets,
                counters.UnsupportedTargets);
        }

        public ValueTask DisposeAsync()
        {
            Provenance = null;
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>
    /// Classifies a verified-universe refusal reason into a bounded, path-free
    /// diagnostic category (the prefix before ':'). Refusal detail keeps its
    /// existing per-project form in <c>Universe.Refusals</c>; the category is
    /// the privacy-safe code published in the analysis warning codes.
    /// </summary>
    internal static string RefusalCategory(string refusal)
    {
        var colon = refusal.IndexOf(':');
        var kind = colon >= 0 ? refusal[..colon] : refusal;
        return kind switch
        {
            "UnsupportedProjectEvaluation" => "unsupported-project-evaluation",
            "MissingDeclaredProject" => "missing-declared-project",
            "MissingDeclaredSource" => "missing-declared-source",
            "MissingOrCyclicProjectDependency" => "missing-or-cyclic-project-dependency",
            "UnsupportedLanguageVersion" => "unsupported-language-version",
            "UnsupportedNullableConfiguration" => "unsupported-nullable-configuration",
            "InvalidProjectXml" => "invalid-project-xml",
            "InvalidSolutionXml" => "invalid-solution-xml",
            "MissingRestoredAssets" => "missing-restored-assets",
            "StaleRestoredAssets" => "stale-restored-assets",
            "InconsistentRestoredAssets" => "inconsistent-restored-assets",
            "UnverifiableRestoredAssets" => "unverifiable-restored-assets",
            "UnsupportedRestoredAssets" => "unsupported-restored-assets",
            "ConflictingSourcePath" => "conflicting-source-path",
            _ => kind.Length > 0 && kind.All(c => char.IsLetterOrDigit(c) || c == '-')
                ? ToKebabCase(kind)
                : "other",
        };
    }

    private static string ToKebabCase(string value)
    {
        var builder = new StringBuilder(value.Length + 8);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (char.IsUpper(c))
            {
                if (i > 0) builder.Append('-');
                builder.Append(char.ToLowerInvariant(c));
            }
            else
            {
                builder.Append(c);
            }
        }
        return builder.ToString();
    }

    /// <summary>
    /// Symbols shared across every project in one extraction run. Registrations
    /// are keyed by canonical documentation ID for lookup, but every entry keeps
    /// its project provenance, definition fingerprint and declaration paths.
    /// Canonical IDs never establish target identity on their own.
    /// </summary>
    private sealed class RunSymbols
    {
        private readonly SortedDictionary<string, SortedDictionary<string, Registration>> _registrations =
            new(StringComparer.Ordinal);

        public void Register(
            string canonicalKey,
            string projectPath,
            CodeNodeId nodeId,
            string definitionFingerprint,
            string declarationPath)
        {
            if (!_registrations.TryGetValue(canonicalKey, out var byProject))
            {
                byProject = new(StringComparer.Ordinal);
                _registrations[canonicalKey] = byProject;
            }

            if (!byProject.TryGetValue(projectPath, out var registration))
            {
                registration = new Registration(nodeId, definitionFingerprint);
                byProject[projectPath] = registration;
            }
            else if (registration.NodeId != nodeId ||
                     !string.Equals(
                         registration.DefinitionFingerprint,
                         definitionFingerprint,
                         StringComparison.Ordinal))
            {
                registration.Conflicting = true;
            }

            registration.DeclarationPaths.Add(declarationPath);
        }

        public bool TryGet(
            string canonicalKey,
            string projectPath,
            string definitionFingerprint,
            out Registration registration)
        {
            registration = null!;
            return _registrations.TryGetValue(canonicalKey, out var byProject) &&
                byProject.TryGetValue(projectPath, out registration!) &&
                !registration.Conflicting &&
                string.Equals(
                    registration.DefinitionFingerprint,
                    definitionFingerprint,
                    StringComparison.Ordinal);
        }

        public bool HasDefinition(
            string canonicalKey,
            string projectPath,
            string definitionFingerprint) =>
            TryGet(canonicalKey, projectPath, definitionFingerprint, out _);

        public bool HasConflict(string canonicalKey, string projectPath) =>
            _registrations.TryGetValue(canonicalKey, out var byProject) &&
            byProject.TryGetValue(projectPath, out var registration) &&
            registration.Conflicting;

        public bool DeclaredIn(
            string canonicalKey,
            string projectPath,
            IReadOnlyCollection<string> paths,
            string definitionFingerprint)
        {
            if (!TryGet(canonicalKey, projectPath, definitionFingerprint, out var registration))
                return false;

            return paths.Any(path => registration.DeclarationPaths.Contains(path));
        }

        public int CountDistinctNodes(string canonicalKey) =>
            _registrations.TryGetValue(canonicalKey, out var byProject)
                ? byProject.Values
                    .Where(registration => !registration.Conflicting)
                    .Select(registration => registration.NodeId)
                    .Distinct()
                    .Count()
                : 0;

        public sealed class Registration(
            CodeNodeId nodeId,
            string definitionFingerprint)
        {
            public CodeNodeId NodeId { get; } = nodeId;
            public string DefinitionFingerprint { get; } = definitionFingerprint;
            public SortedSet<string> DeclarationPaths { get; } =
                new(CSharpProjectDiscovery.PathComparer);
            public bool Conflicting { get; set; }
        }
    }

    private sealed class RelationshipCounters
    {
        public int EdgesEmitted;
        public int UnresolvedTargets;
        public int Candidates;
        public int InternalTargets;
        public int CrossProjectTargets;
        public int ExternalTargets;
        public int AmbiguousTargets;
        public int UnsupportedTargets;
    }

    private static IReadOnlyList<CSharpProjectModel> OrderProjects(
        IReadOnlyList<CSharpProjectModel> projects,
        IReadOnlyDictionary<string, CSharpProjectModel> projectByPath,
        ISet<string> warningCodes)
    {
        var ordered = new List<CSharpProjectModel>();
        var visited = new HashSet<string>(CSharpProjectDiscovery.PathComparer);
        var visiting = new HashSet<string>(CSharpProjectDiscovery.PathComparer);

        void Visit(CSharpProjectModel project)
        {
            if (visited.Contains(project.Path))
                return;
            if (!visiting.Add(project.Path))
            {
                warningCodes.Add("csharp.project.reference-cycle");
                return;
            }
            foreach (var reference in project.ProjectReferences)
            {
                if (projectByPath.TryGetValue(reference, out var dependency))
                    Visit(dependency);
            }
            visiting.Remove(project.Path);
            visited.Add(project.Path);
            ordered.Add(project);
        }

        foreach (var project in projects.OrderBy(project => project.Path, StringComparer.Ordinal))
            Visit(project);
        return ordered;
    }

    // WP-S23-3A real-fact occurrence publication. The S2.2 verified extractor
    // already produces authority-gated `usage4` facts and the accepted authority
    // envelope; this wires that output into the existing batch/sink publication
    // path together with the internal authority handoff, without changing the
    // public graph-batch contract, the persisted schema, or the Option A identity
    // separation.
    //
    // The identifier/declaration/shape component digests remain caller-supplied
    // under the accepted S-01 qualification: the forms below are this plugin's
    // deterministic caller convention, not an independent canonicalization claim.
    private static string OccurrenceIdentifierDigest(IMethodSymbol method) =>
        CodeOccurrenceIdentity.ComputeIdentifierDigest([method.Name]);

    private static string OccurrenceDeclarationDigest(IMethodSymbol method) =>
        CodeOccurrenceIdentity.ComputeDeclarationDigest([CanonicalSymbolKey(Normalize(method))]);

    private static string OccurrenceShapeDigest(IMethodSymbol method)
    {
        var normalized = (IMethodSymbol)Normalize(method);
        return CodeOccurrenceIdentity.ComputeShapeDigest("method|" + normalized.Arity + "|" +
            string.Join(",", normalized.Parameters.Select(parameter => TypeIdentity(parameter.Type))));
    }

    private static string OccurrenceTargetDocumentId(IMethodSymbol method) =>
        method.GetDocumentationCommentId() ?? QualifiedName(method);

    // Publishes this source unit's real occurrence contribution, if any, through
    // the accepted sink. It writes an occurrence batch and registers the matching
    // authority envelope for the same origin; the completing graph batch then
    // stages one replacement carrying both. A sink that cannot carry authority
    // receives graph-only output, so occurrence facts are never published without
    // the association required to serve them.
    private static async ValueTask PublishOccurrencesAsync(
        ICodeGraphSink sink,
        CodeRepositoryId repositoryId,
        CodePluginId pluginId,
        string pluginVersion,
        CodeIndexRunId runId,
        string unitId,
        VerifiedCSharpUniverse universe,
        VerifiedCSharpCompilation source,
        int? missingDeclaredUnits,
        CancellationToken cancellationToken)
    {
        if (sink is not ICodeOccurrenceAuthoritySink authoritySink)
            return;

        var extraction = VerifiedCSharpOccurrenceExtractor.Extract(universe,
            new VerifiedOccurrenceExtractionRequest(repositoryId, pluginId, source,
                OccurrenceIdentifierDigest, OccurrenceDeclarationDigest, OccurrenceShapeDigest,
                OccurrenceTargetDocumentId, pluginVersion));
        var origin = new CodeFactOrigin(repositoryId, pluginId, pluginVersion, runId,
            new CodeIndexUnitId(unitId));
        if (extraction.Authority is null)
        {
            if (missingDeclaredUnits is not { } missing || !extraction.Facts.IsEmpty)
                return;

            // Partial units contribute disjoint membership counts. Assign all
            // missing units to the first verified unit so aggregation adds them
            // exactly once, while each scanned unit preserves its diagnostics.
            var observed = extraction.Coverage;
            var partial = new CodeOccurrenceCoverage(
                unsupportedCategories: observed.UnsupportedCategories,
                state: CodeRelationshipCoverageState.Partial,
                scopeId: observed.ScopeId,
                universeId: observed.UniverseId,
                declaredUnitCount: 1 + missing,
                verifiedUnitCount: 1,
                external: observed.External,
                ambiguous: observed.Ambiguous,
                unresolved: observed.Unresolved,
                unsupported: observed.Unsupported,
                conditionalInactive: observed.ConditionalInactive);
            await sink.WriteBatchAsync(new CodeGraphBatch(origin, occurrenceCoverage: partial), cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        await authoritySink.SetOccurrenceAuthorityAsync(origin, extraction.Authority, cancellationToken)
            .ConfigureAwait(false);
        await sink.WriteBatchAsync(new CodeGraphBatch(origin,
                occurrences: extraction.Facts,
                occurrenceCoverage: CodeOccurrenceAuthority.SourceContribution(extraction.Coverage)),
            cancellationToken).ConfigureAwait(false);
    }
}
