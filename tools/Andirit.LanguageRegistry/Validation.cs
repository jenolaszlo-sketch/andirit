using System.Text.Json;
using System.Text.RegularExpressions;

namespace Andirit.LanguageRegistry;

/// <summary>
/// Registry and documentation validation. Detects structural, identity,
/// relationship, evidence, lifecycle and documentation violations.
///
/// Limitation (documented in the validator contract): .NET ships no JSON Schema
/// validator, so the schema file is the human/machine-readable contract and this
/// validator enforces that contract programmatically. Structural checks here are
/// consistency checks, not semantic proof of capability behaviour.
/// </summary>
internal static partial class Program
{
    private static List<Diagnostic> Validate(string root, bool skipDocs)
    {
        var diagnostics = new List<Diagnostic>();
        var registryPath = Path.Combine(root, Normalize(RegistryRelativePath));
        if (!File.Exists(registryPath))
        {
            diagnostics.Add(new Diagnostic("REG-STRUCTURE", "error", $"registry not found at {registryPath}"));
            return diagnostics;
        }

        RegistryModel? registry;
        try
        {
            registry = JsonSerializer.Deserialize<RegistryModel>(File.ReadAllText(registryPath), JsonOptions);
        }
        catch (JsonException exception)
        {
            diagnostics.Add(new Diagnostic("REG-STRUCTURE", "error", $"malformed registry JSON: {exception.Message}"));
            return diagnostics;
        }

        if (registry is null)
        {
            diagnostics.Add(new Diagnostic("REG-STRUCTURE", "error", "registry deserialized to null"));
            return diagnostics;
        }

        var baseline = registry.Baseline;

        // --- versions and mandatory collections -------------------------------
        if (!string.Equals(registry.SchemaVersion, ExpectedSchemaVersion, StringComparison.Ordinal))
        {
            diagnostics.Add(new Diagnostic("REG-SCHEMA-VERSION", "error", $"unsupported schemaVersion '{registry.SchemaVersion ?? "<null>"}'; expected '{ExpectedSchemaVersion}'"));
        }

        if (registry.RegistryVersion is null || !Regex.IsMatch(registry.RegistryVersion, "^[0-9]+\\.[0-9]+\\.[0-9]+$"))
        {
            diagnostics.Add(new Diagnostic("REG-VERSION", "error", $"invalid registryVersion '{registry.RegistryVersion ?? "<null>"}'"));
        }

        if (baseline is null || string.IsNullOrWhiteSpace(baseline.Commit) || string.IsNullOrWhiteSpace(baseline.Release) || string.IsNullOrWhiteSpace(baseline.RecordedDate))
        {
            diagnostics.Add(new Diagnostic("REG-STRUCTURE", "error", "baseline requires commit, release and recordedDate"));
        }
        else if (!Regex.IsMatch(baseline.RecordedDate!, "^[0-9]{4}-[0-9]{2}-[0-9]{2}$"))
        {
            diagnostics.Add(new Diagnostic("REG-STRUCTURE", "error", $"baseline.recordedDate '{baseline.RecordedDate}' is not an ISO date"));
        }

        (string Name, object? Value)[] requiredCollections = new[]
        {
            ("languages", (object?)registry.Languages),
            ("providers", (object?)registry.Providers),
            ("commonCapabilities", (object?)registry.CommonCapabilities),
            ("features", (object?)registry.Features),
            ("languageCapabilities", (object?)registry.LanguageCapabilities),
            ("evidence", (object?)registry.Evidence),
            ("improvements", (object?)registry.Improvements),
            ("competitiveAssessments", (object?)registry.CompetitiveAssessments),
        };
        foreach (var (name, value) in requiredCollections)
        {
            if (value is null)
            {
                diagnostics.Add(new Diagnostic("REG-STRUCTURE", "error", $"missing mandatory collection '{name}'"));
            }
        }

        // --- identifier registry ------------------------------------------------
        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        void TrackId(string? id, string kind)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return;
            }

            if (IdentifierExpression.IsMatch(id))
            {
                if (!ids.TryAdd(id, kind))
                {
                    diagnostics.Add(new Diagnostic("REG-DUPLICATE-ID", "error", $"duplicate identifier '{id}' in {kind} (already used by {ids[id]})"));
                }
            }
        }

        var languages = new Dictionary<string, LanguageModel>(StringComparer.Ordinal);
        foreach (var language in registry.Languages ?? new List<LanguageModel>())
        {
            if (string.IsNullOrWhiteSpace(language.Id) || string.IsNullOrWhiteSpace(language.Name)
                || language.ProviderIds is null || language.ProviderIds.Count == 0
                || language.PackageIds is null || language.PackageIds.Count == 0
                || string.IsNullOrWhiteSpace(language.Approach) || language.Variants is null || language.Variants.Count == 0
                || string.IsNullOrWhiteSpace(language.ProfileDoc))
            {
                diagnostics.Add(new Diagnostic("REG-ATTR-MISSING", "error", $"language '{language.Id ?? "<null>"}' is missing mandatory attributes"));
            }

            if (!string.IsNullOrWhiteSpace(language.Id) && !LanguageIdExpression.IsMatch(language.Id!))
            {
                diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"language id '{language.Id}' violates the identifier convention"));
            }

            if (language.ProfileDoc is { Length: > 0 } profileDoc && !File.Exists(Path.Combine(root, Normalize(profileDoc))))
            {
                diagnostics.Add(new Diagnostic("EVID-FILE", "error", $"language '{language.Id}' references missing profile document '{profileDoc}'"));
            }

            TrackId(language.Id, "language");
            if (!string.IsNullOrWhiteSpace(language.Id))
            {
                languages[language.Id!] = language;
            }
        }

        var providers = new Dictionary<string, ProviderModel>(StringComparer.Ordinal);
        foreach (var provider in registry.Providers ?? new List<ProviderModel>())
        {
            if (string.IsNullOrWhiteSpace(provider.Id) || string.IsNullOrWhiteSpace(provider.LanguageId)
                || string.IsNullOrWhiteSpace(provider.PackageId) || string.IsNullOrWhiteSpace(provider.Technology)
                || provider.AdvertisedCapabilities is null || provider.AdvertisedCapabilities.Count == 0
                || string.IsNullOrWhiteSpace(provider.ExtractionProfile))
            {
                diagnostics.Add(new Diagnostic("REG-ATTR-MISSING", "error", $"provider '{provider.Id ?? "<null>"}' is missing mandatory attributes"));
            }

            foreach (var advertised in provider.AdvertisedCapabilities ?? new List<string>())
            {
                if (!AdvertisedCapabilities.Contains(advertised))
                {
                    diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"provider '{provider.Id}' advertises unknown capability '{advertised}'"));
                }
            }

            if (!Languages(provider.LanguageId) && !languages.ContainsKey(provider.LanguageId ?? string.Empty))
            {
                diagnostics.Add(new Diagnostic("REF-LANGUAGE", "error", $"provider '{provider.Id}' references unknown language '{provider.LanguageId}'"));
            }

            TrackId(provider.Id, "provider");
            if (!string.IsNullOrWhiteSpace(provider.Id))
            {
                providers[provider.Id!] = provider;
            }
        }

        foreach (var language in registry.Languages ?? new List<LanguageModel>())
        {
            foreach (var providerId in language.ProviderIds ?? new List<string>())
            {
                if (!providers.ContainsKey(providerId))
                {
                    diagnostics.Add(new Diagnostic("REF-PROVIDER", "error", $"language '{language.Id}' references unknown provider '{providerId}'"));
                }
            }
        }

        // --- common capabilities ------------------------------------------------
        var commonCapabilityIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var common in registry.CommonCapabilities ?? new List<CommonCapabilityModel>())
        {
            if (string.IsNullOrWhiteSpace(common.Id) || string.IsNullOrWhiteSpace(common.Name)
                || string.IsNullOrWhiteSpace(common.Definition) || string.IsNullOrWhiteSpace(common.Scope)
                || common.Cells is null || common.Cells.Count == 0)
            {
                diagnostics.Add(new Diagnostic("REG-ATTR-MISSING", "error", $"common capability '{common.Id ?? "<null>"}' is missing mandatory attributes"));
            }

            TrackId(common.Id, "common capability");
            if (!string.IsNullOrWhiteSpace(common.Id))
            {
                commonCapabilityIds.Add(common.Id!);
            }

            if (common.Cells is { Count: > 0 } cells && cells.Select(c => c.LanguageId).Distinct(StringComparer.Ordinal).Count() != cells.Count)
            {
                diagnostics.Add(new Diagnostic("REG-DUPLICATE-ID", "error", $"common capability '{common.Id}' has duplicate language cells"));
            }

            foreach (var cell in common.Cells ?? new List<CellModel>())
            {
                ValidateCell(cell, "common capability", common.Id, languages, baseline, diagnostics);
                ValidateCommonCellClassifications(cell, common.Id, diagnostics);
            }

            foreach (var featureId in common.RelatedFeatures ?? new List<string>())
            {
                if (registry.Features?.Any(f => string.Equals(f.Id, featureId, StringComparison.Ordinal)) != true)
                {
                    diagnostics.Add(new Diagnostic("REF-CAPABILITY", "error", $"common capability '{common.Id}' relates to unknown feature '{featureId}'"));
                }
            }
        }

        // --- catalogue features -------------------------------------------------
        var features = new Dictionary<string, FeatureModel>(StringComparer.Ordinal);
        foreach (var feature in registry.Features ?? new List<FeatureModel>())
        {
            if (string.IsNullOrWhiteSpace(feature.Id) || string.IsNullOrWhiteSpace(feature.Name)
                || string.IsNullOrWhiteSpace(feature.Definition) || string.IsNullOrWhiteSpace(feature.Origin)
                || feature.Cells is null || feature.NotApplicableLanguages is null)
            {
                diagnostics.Add(new Diagnostic("REG-ATTR-MISSING", "error", $"feature '{feature.Id ?? "<null>"}' is missing mandatory attributes"));
            }

            if (!string.IsNullOrWhiteSpace(feature.Origin) && !FeatureOrigins.Contains(feature.Origin!))
            {
                diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"feature '{feature.Id}' has unknown origin '{feature.Origin}'"));
            }

            if (feature.ReleaseStatus is { } releaseStatus && !ReleaseStatuses.Contains(releaseStatus))
            {
                diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"feature '{feature.Id}' has unknown releaseStatus '{releaseStatus}'"));
            }

            TrackId(feature.Id, "feature");
            if (!string.IsNullOrWhiteSpace(feature.Id))
            {
                features[feature.Id!] = feature;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var notApplicable = new HashSet<string>(feature.NotApplicableLanguages ?? new List<string>(), StringComparer.Ordinal);
            foreach (var cell in feature.Cells ?? new List<CellModel>())
            {
                ValidateCell(cell, "feature", feature.Id, languages, baseline, diagnostics);
                ValidateDerivedCellClassifications(cell, feature.Id, diagnostics);
                if (!seen.Add(cell.LanguageId ?? string.Empty))
                {
                    diagnostics.Add(new Diagnostic("REG-DUPLICATE-ID", "error", $"feature '{feature.Id}' has duplicate cells for language '{cell.LanguageId}'"));
                }

                if (notApplicable.Contains(cell.LanguageId ?? string.Empty))
                {
                    diagnostics.Add(new Diagnostic("REL-CELL-COVERAGE", "error", $"feature '{feature.Id}' lists '{cell.LanguageId}' as both a cell and not applicable"));
                }
            }

            if (feature.ReleaseStatus is { } status && !string.Equals(status, "published", StringComparison.Ordinal))
            {
                foreach (var cell in feature.Cells ?? new List<CellModel>())
                {
                    if (string.Equals(cell.Release, baseline?.Release, StringComparison.Ordinal))
                    {
                        diagnostics.Add(new Diagnostic("LIFE-UNPUBLISHED", "error", $"feature '{feature.Id}' is '{status}' but its '{cell.LanguageId}' cell claims release '{cell.Release}'"));
                    }
                }
            }

            foreach (var evidenceRef in feature.EvidenceRefs ?? new List<string>())
            {
                if (registry.Evidence?.All(e => !string.Equals(e.Id, evidenceRef, StringComparison.Ordinal)) != false)
                {
                    diagnostics.Add(new Diagnostic("REF-CAPABILITY", "error", $"feature '{feature.Id}' references unknown evidence '{evidenceRef}'"));
                }
            }

            foreach (var notApplicableLanguage in notApplicable)
            {
                if (!languages.ContainsKey(notApplicableLanguage))
                {
                    diagnostics.Add(new Diagnostic("REF-LANGUAGE", "error", $"feature '{feature.Id}' lists unknown not-applicable language '{notApplicableLanguage}'"));
                }
            }

            var unaccounted = languages.Keys.ToHashSet(StringComparer.Ordinal);
            unaccounted.ExceptWith(seen);
            unaccounted.ExceptWith(notApplicable);
            foreach (var missing in unaccounted)
            {
                diagnostics.Add(new Diagnostic("REL-CELL-COVERAGE", "error", $"feature '{feature.Id}' does not account for language '{missing}' (no cell and not declared not applicable)"));
            }
        }

        // --- language-specific capabilities ------------------------------------
        foreach (var capability in registry.LanguageCapabilities ?? new List<LanguageCapabilityModel>())
        {
            if (string.IsNullOrWhiteSpace(capability.Id) || string.IsNullOrWhiteSpace(capability.Name)
                || string.IsNullOrWhiteSpace(capability.Definition) || string.IsNullOrWhiteSpace(capability.LanguageId)
                || capability.Cells is null || capability.Cells.Count == 0)
            {
                diagnostics.Add(new Diagnostic("REG-ATTR-MISSING", "error", $"language capability '{capability.Id ?? "<null>"}' is missing mandatory attributes"));
            }

            if (capability.Cells is { Count: > 1 })
            {
                diagnostics.Add(new Diagnostic("REG-STRUCTURE", "error", $"language capability '{capability.Id}' must have exactly one cell"));
            }

            TrackId(capability.Id, "language capability");
            if (!Languages(capability.LanguageId) && !languages.ContainsKey(capability.LanguageId ?? string.Empty))
            {
                diagnostics.Add(new Diagnostic("REF-LANGUAGE", "error", $"language capability '{capability.Id}' references unknown language '{capability.LanguageId}'"));
            }

            foreach (var cell in capability.Cells ?? new List<CellModel>())
            {
                ValidateCell(cell, "language capability", capability.Id, languages, baseline, diagnostics);
                ValidateDerivedCellClassifications(cell, capability.Id, diagnostics);
                if (!string.Equals(cell.LanguageId, capability.LanguageId, StringComparison.Ordinal))
                {
                    diagnostics.Add(new Diagnostic("REF-LANGUAGE", "error", $"language capability '{capability.Id}' cell language '{cell.LanguageId}' differs from its language '{capability.LanguageId}'"));
                }
            }

            foreach (var related in capability.RelatedFeatures ?? new List<string>())
            {
                var known = registry.Features?.Any(f => string.Equals(f.Id, related, StringComparison.Ordinal)) == true
                    || registry.CommonCapabilities?.Any(c => string.Equals(c.Id, related, StringComparison.Ordinal)) == true;
                if (!known)
                {
                    diagnostics.Add(new Diagnostic("REF-CAPABILITY", "error", $"language capability '{capability.Id}' relates to unknown capability '{related}'"));
                }
            }
        }

        // --- evidence -----------------------------------------------------------
        var evidenceIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var evidence in registry.Evidence ?? new List<EvidenceModel>())
        {
            if (string.IsNullOrWhiteSpace(evidence.Id) || string.IsNullOrWhiteSpace(evidence.Type)
                || evidence.CapabilityRefs is null || evidence.CapabilityRefs.Count == 0
                || string.IsNullOrWhiteSpace(evidence.Reference) || string.IsNullOrWhiteSpace(evidence.Provenance))
            {
                diagnostics.Add(new Diagnostic("REG-ATTR-MISSING", "error", $"evidence '{evidence.Id ?? "<null>"}' is missing mandatory attributes"));
            }

            if (!string.IsNullOrWhiteSpace(evidence.Type) && !EvidenceTypes.Contains(evidence.Type!))
            {
                diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"evidence '{evidence.Id}' has unknown type '{evidence.Type}'"));
            }

            TrackId(evidence.Id, "evidence");
            if (!string.IsNullOrWhiteSpace(evidence.Id))
            {
                evidenceIds.Add(evidence.Id!);
            }

            foreach (var capabilityRef in evidence.CapabilityRefs ?? new List<string>())
            {
                if (!KnownCapability(registry, capabilityRef))
                {
                    diagnostics.Add(new Diagnostic("REF-CAPABILITY", "error", $"evidence '{evidence.Id}' references unknown capability '{capabilityRef}'"));
                }
            }

            foreach (var path in ExtractPaths(evidence.Reference))
            {
                if (!File.Exists(Path.Combine(root, Normalize(path))))
                {
                    diagnostics.Add(new Diagnostic("EVID-FILE", "error", $"evidence '{evidence.Id}' references missing file '{path}'"));
                }
            }
        }

        // --- improvements -------------------------------------------------------
        var improvementIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var improvement in registry.Improvements ?? new List<ImprovementModel>())
        {
            if (string.IsNullOrWhiteSpace(improvement.Id) || string.IsNullOrWhiteSpace(improvement.LanguageId)
                || improvement.CapabilityRefs is null || string.IsNullOrWhiteSpace(improvement.CurrentLimitation)
                || string.IsNullOrWhiteSpace(improvement.Objective) || string.IsNullOrWhiteSpace(improvement.Priority)
                || string.IsNullOrWhiteSpace(improvement.Complexity) || string.IsNullOrWhiteSpace(improvement.Disposition))
            {
                diagnostics.Add(new Diagnostic("REG-ATTR-MISSING", "error", $"improvement '{improvement.Id ?? "<null>"}' is missing mandatory attributes"));
            }

            if (!string.IsNullOrWhiteSpace(improvement.Priority) && !Priorities.Contains(improvement.Priority!))
            {
                diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"improvement '{improvement.Id}' has unknown priority '{improvement.Priority}'"));
            }

            if (!string.IsNullOrWhiteSpace(improvement.Complexity) && !Complexities.Contains(improvement.Complexity!))
            {
                diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"improvement '{improvement.Id}' has unknown complexity '{improvement.Complexity}'"));
            }

            if (!string.IsNullOrWhiteSpace(improvement.Disposition) && !ImprovementDispositions.Contains(improvement.Disposition!))
            {
                diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"improvement '{improvement.Id}' has unknown disposition '{improvement.Disposition}'"));
            }

            if (!Languages(improvement.LanguageId) && !languages.ContainsKey(improvement.LanguageId ?? string.Empty))
            {
                diagnostics.Add(new Diagnostic("REF-LANGUAGE", "error", $"improvement '{improvement.Id}' references unknown language '{improvement.LanguageId}'"));
            }

            TrackId(improvement.Id, "improvement");
            if (!string.IsNullOrWhiteSpace(improvement.Id))
            {
                improvementIds.Add(improvement.Id!);
            }

            if (improvement.CapabilityRefs is { Count: 0 } && !Regex.IsMatch(improvement.Id ?? string.Empty, "^li-all"))
            {
                diagnostics.Add(new Diagnostic("REL-ORPHAN-IMPROVEMENT", "error", $"improvement '{improvement.Id}' has no capability references (only registry-infrastructure items prefixed li-all may omit them)"));
            }

            foreach (var capabilityRef in improvement.CapabilityRefs ?? new List<string>())
            {
                if (!KnownCapability(registry, capabilityRef))
                {
                    diagnostics.Add(new Diagnostic("REF-CAPABILITY", "error", $"improvement '{improvement.Id}' references unknown capability '{capabilityRef}'"));
                }
            }

            foreach (var dependency in improvement.Dependencies ?? new List<string>())
            {
                if (!improvementIds.Contains(dependency))
                {
                    diagnostics.Add(new Diagnostic("REF-CAPABILITY", "error", $"improvement '{improvement.Id}' depends on unknown improvement '{dependency}'"));
                }
            }
        }

        foreach (var improvement in registry.Improvements ?? new List<ImprovementModel>())
        {
            foreach (var dependency in improvement.Dependencies ?? new List<string>())
            {
                var chain = new HashSet<string>(StringComparer.Ordinal) { improvement.Id ?? string.Empty };
                var model = registry.Improvements?.Find(i => string.Equals(i.Id, dependency, StringComparison.Ordinal));
                while (model is not null && model.Dependencies is { Count: > 0 })
                {
                    var next = model.Dependencies[0];
                    if (!chain.Add(next))
                    {
                        diagnostics.Add(new Diagnostic("REL-CYCLE", "error", $"improvement dependency cycle involving '{improvement.Id}' and '{next}'"));
                        break;
                    }

                    model = registry.Improvements?.FirstOrDefault(i => string.Equals(i.Id, next, StringComparison.Ordinal));
                }
            }
        }

        // --- competitive assessments -------------------------------------------
        foreach (var assessment in registry.CompetitiveAssessments ?? new List<CompetitiveAssessmentModel>())
        {
            if (string.IsNullOrWhiteSpace(assessment.Id) || string.IsNullOrWhiteSpace(assessment.Question)
                || assessment.CapabilityRefs is null || assessment.CapabilityRefs.Count == 0
                || string.IsNullOrWhiteSpace(assessment.Status))
            {
                diagnostics.Add(new Diagnostic("REG-ATTR-MISSING", "error", $"competitive assessment '{assessment.Id ?? "<null>"}' is missing mandatory attributes"));
            }

            if (!string.IsNullOrWhiteSpace(assessment.Status) && !AssessmentStatuses.Contains(assessment.Status!))
            {
                diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"competitive assessment '{assessment.Id}' has unknown status '{assessment.Status}'"));
            }

            TrackId(assessment.Id, "competitive assessment");
            foreach (var capabilityRef in assessment.CapabilityRefs ?? new List<string>())
            {
                if (!KnownCapability(registry, capabilityRef))
                {
                    diagnostics.Add(new Diagnostic("REF-CAPABILITY", "error", $"competitive assessment '{assessment.Id}' references unknown capability '{capabilityRef}'"));
                }
            }
        }

        // --- cross-collection cell references ----------------------------------
        foreach (var (cell, ownerKind, ownerId) in AllCells(registry))
        {
            foreach (var evidenceRef in cell.EvidenceRefs ?? new List<string>())
            {
                if (!evidenceIds.Contains(evidenceRef))
                {
                    diagnostics.Add(new Diagnostic("REF-CAPABILITY", "error", $"{ownerKind} '{ownerId}' cell '{cell.LanguageId}' references unknown evidence '{evidenceRef}'"));
                }
            }

            foreach (var improvementRef in cell.ImprovementRefs ?? new List<string>())
            {
                if (!improvementIds.Contains(improvementRef))
                {
                    diagnostics.Add(new Diagnostic("REF-CAPABILITY", "error", $"{ownerKind} '{ownerId}' cell '{cell.LanguageId}' references unknown improvement '{improvementRef}'"));
                }
            }
        }

        if (!skipDocs)
        {
            ValidateDocumentation(root, registry!, diagnostics);
        }

        return diagnostics;
    }

    private static bool Languages(string? id) => id is not null && AllLanguages.Contains(id);

    private static bool KnownCapability(RegistryModel registry, string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return false;
        }

        return registry.CommonCapabilities?.Any(c => string.Equals(c.Id, id, StringComparison.Ordinal)) == true
            || registry.Features?.Any(f => string.Equals(f.Id, id, StringComparison.Ordinal)) == true
            || registry.LanguageCapabilities?.Any(c => string.Equals(c.Id, id, StringComparison.Ordinal)) == true;
    }

    private static IEnumerable<(CellModel Cell, string OwnerKind, string OwnerId)> AllCells(RegistryModel registry)
    {
        foreach (var common in registry.CommonCapabilities ?? new List<CommonCapabilityModel>())
        {
            foreach (var cell in common.Cells ?? new List<CellModel>())
            {
                yield return (cell, "common capability", common.Id ?? "<null>");
            }
        }

        foreach (var feature in registry.Features ?? new List<FeatureModel>())
        {
            foreach (var cell in feature.Cells ?? new List<CellModel>())
            {
                yield return (cell, "feature", feature.Id ?? "<null>");
            }
        }

        foreach (var capability in registry.LanguageCapabilities ?? new List<LanguageCapabilityModel>())
        {
            foreach (var cell in capability.Cells ?? new List<CellModel>())
            {
                yield return (cell, "language capability", capability.Id ?? "<null>");
            }
        }
    }

    private static void ValidateCell(
        CellModel cell,
        string ownerKind,
        string? ownerId,
        Dictionary<string, LanguageModel> languages,
        BaselineModel? baseline,
        List<Diagnostic> diagnostics)
    {
        var label = $"{ownerKind} '{ownerId ?? "<null>"}' cell '{cell.LanguageId ?? "<null>"}'";

        if (cell.LanguageId is null || cell.Support is null || cell.Applicability is null || cell.Coverage is null
            || cell.Evidence is null || cell.Qualification is null)
        {
            diagnostics.Add(new Diagnostic("REG-ATTR-MISSING", "error", $"{label} is missing mandatory attributes (languageId, support, applicability, coverage, evidence, qualification)"));
            return;
        }

        if (!Languages(cell.LanguageId) && !languages.ContainsKey(cell.LanguageId!))
        {
            diagnostics.Add(new Diagnostic("REF-LANGUAGE", "error", $"{label} references unknown language"));
        }

        if (!Supports.Contains(cell.Support!))
        {
            diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"{label} has unknown support classification '{cell.Support}'"));
        }

        if (!Applicabilities.Contains(cell.Applicability!))
        {
            diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"{label} has unknown applicability '{cell.Applicability}'"));
        }

        if (!Coverages.Contains(cell.Coverage!))
        {
            diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"{label} has unknown coverage '{cell.Coverage}'"));
        }

        foreach (var quality in cell.Evidence ?? new List<string>())
        {
            if (!EvidenceQualities.Contains(quality))
            {
                diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"{label} has unknown evidence classification '{quality}'"));
            }
        }

        if (!Qualifications.Contains(cell.Qualification!))
        {
            diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"{label} has unknown qualification '{cell.Qualification}'"));
        }

        if ((cell.Evidence?.Count ?? 0) > 0 && cell.Support is "N" or "NA")
        {
            diagnostics.Add(new Diagnostic("CLS-UPGRADE", "error", $"{label} reports support '{cell.Support}' while carrying evidence; an unimplemented or not-applicable capability must not carry evidence"));
        }

        if (cell.Support == "S" && cell.Coverage == "not-implemented")
        {
            diagnostics.Add(new Diagnostic("CLS-UPGRADE", "error", $"{label} presents support S while coverage records not-implemented"));
        }

        if (cell.Support is "S" or "P" or "C" && string.IsNullOrWhiteSpace(cell.Extent))
        {
            diagnostics.Add(new Diagnostic("EXTENT-MISSING", "error", $"{label} with support '{cell.Support}' must state its extent"));
        }

        if (cell.Coverage == "verified" && (cell.Evidence?.Count ?? 0) == 0)
        {
            diagnostics.Add(new Diagnostic("EVID-CLAIM-EXCEEDS", "error", $"{label} claims verified coverage with no evidence classification"));
        }

        if (cell.Qualification is "independently-qualified" or "accepted-with-qualifications" && (cell.EvidenceRefs?.Count ?? 0) == 0)
        {
            diagnostics.Add(new Diagnostic("EVID-QUALIFICATION", "error", $"{label} claims qualification '{cell.Qualification}' without any evidence reference"));
        }

        if (cell.Qualification == "not-assessed" && (cell.EvidenceRefs?.Count ?? 0) > 0)
        {
            diagnostics.Add(new Diagnostic("EVID-QUALIFICATION", "error", $"{label} records not-assessed qualification while carrying evidence references"));
        }

        if (cell.Support == "S" && cell.Qualification is "inspected" or "not-assessed")
        {
            diagnostics.Add(new Diagnostic("EVID-CLAIM-EXCEEDS", "error", $"{label} presents full support with qualification '{cell.Qualification}' that its admitted evidence does not support"));
        }

        if (cell.Release is { Length: > 0 } release)
        {
            var isBaseline = string.Equals(release, baseline?.Release, StringComparison.Ordinal);
            var isExplicitlyUnreleased = release.StartsWith("unreleased", StringComparison.OrdinalIgnoreCase)
                || release.StartsWith("repository-current", StringComparison.OrdinalIgnoreCase);
            if (!isBaseline && !isExplicitlyUnreleased)
            {
                diagnostics.Add(new Diagnostic("LIFE-RELEASE", "error", $"{label} claims release '{release}' which is neither the baseline release nor an explicit unreleased/repository-current marker"));
            }

            if (isExplicitlyUnreleased && string.IsNullOrWhiteSpace(cell.Notes))
            {
                diagnostics.Add(new Diagnostic("LIFE-RELEASE", "error", $"{label} marks itself '{release}' without an explanatory note"));
            }
        }
    }

    private static void ValidateCommonCellClassifications(CellModel cell, string? ownerId, List<Diagnostic> diagnostics)
    {
        var label = $"common capability '{ownerId ?? "<null>"}' cell '{cell.LanguageId ?? "<null>"}'";
        if (cell.Support == "NA" && (cell.Applicability != "not-applicable" || cell.Coverage != "not-applicable"))
        {
            diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"{label} marks NA without not-applicable applicability and coverage"));
        }

        if (cell.Applicability == "not-applicable" && cell.Support != "NA")
        {
            diagnostics.Add(new Diagnostic("CLS-INVALID", "error", $"{label} marks a not-applicable capability with support '{cell.Support}'"));
        }
    }

    private static void ValidateDerivedCellClassifications(CellModel cell, string? ownerId, List<Diagnostic> diagnostics)
    {
        var label = $"capability '{ownerId ?? "<null>"}' cell '{cell.LanguageId ?? "<null>"}'";
        if (cell.Applicability == "not-applicable" && cell.Support != "NA")
        {
            diagnostics.Add(new Diagnostic("REL-CELL-COVERAGE", "error", $"{label} is not applicable but reports support '{cell.Support}' instead of NA"));
        }

        if (cell.Coverage == "not-applicable" && cell.Support != "NA")
        {
            diagnostics.Add(new Diagnostic("REL-CELL-COVERAGE", "error", $"{label} records not-applicable coverage but support '{cell.Support}' instead of NA"));
        }

        if (cell.Coverage == "not-implemented" && cell.Support is not ("N" or "C"))
        {
            diagnostics.Add(new Diagnostic("REL-CELL-COVERAGE", "error", $"{label} records not-implemented coverage but support '{cell.Support}'"));
        }

        if (cell.Coverage == "verified" && cell.Support is not ("S" or "C"))
        {
            diagnostics.Add(new Diagnostic("REL-CELL-COVERAGE", "error", $"{label} records verified coverage but support '{cell.Support}'"));
        }

        if (cell.Coverage == "partial" && cell.Support is not ("P" or "C"))
        {
            diagnostics.Add(new Diagnostic("REL-CELL-COVERAGE", "error", $"{label} records partial coverage but support '{cell.Support}'"));
        }

        if (cell.Support == "C" && cell.Applicability != "conditional")
        {
            diagnostics.Add(new Diagnostic("REL-CELL-COVERAGE", "error", $"{label} is context-dependent without conditional applicability"));
        }

        if (cell.Applicability == "conditional" && cell.Support is not ("C" or "N"))
        {
            diagnostics.Add(new Diagnostic("REL-CELL-COVERAGE", "error", $"{label} is conditional but reports support '{cell.Support}'"));
        }

        if (cell.Support == "U" && cell.Coverage != "not-assessed")
        {
            diagnostics.Add(new Diagnostic("REL-CELL-COVERAGE", "error", $"{label} records unassessed support without not-assessed coverage"));
        }
    }

    private static List<string> ExtractPaths(string? reference)
    {
        var paths = new List<string>();
        if (string.IsNullOrWhiteSpace(reference))
        {
            return paths;
        }

        foreach (var token in reference!.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var candidate = token;
            // Only whole, space-free path tokens are existence-checked; prose
            // references (branch identities, git tags, commentary) are recorded
            // in the provenance and revision fields instead.
            var looksLikePath = !candidate.Any(char.IsWhiteSpace)
                && (candidate.Contains('/', StringComparison.Ordinal)
                    || candidate.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
                    || candidate.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                    || candidate.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                    || candidate.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase));
            if (looksLikePath && !candidate.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                paths.Add(candidate);
            }
        }

        return paths;
    }
}
