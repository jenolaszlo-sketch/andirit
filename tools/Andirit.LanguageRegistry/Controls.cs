using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Andirit.LanguageRegistry;

/// <summary>
/// Positive and negative control fixtures. Registry mutations are applied to an
/// in-memory JSON DOM and materialized in an isolated temporary root; the
/// canonical registry is never corrupted. Documentation controls operate on a
/// private copy of the documentation tree.
///
/// The expected outcomes below are the independent oracle for this suite: they
/// were authored from the validator contract, not derived from the validator
/// implementation.
/// </summary>
internal static partial class Program
{
    private static int ControlsCommand(string root)
    {
        var registryPath = Path.Combine(root, Normalize(RegistryRelativePath));
        if (!File.Exists(registryPath))
        {
            Console.Error.WriteLine($"controls: registry not found at {registryPath}");
            return 2;
        }

        var canonicalText = File.ReadAllText(registryPath);
        var results = new List<ControlResult>();
        var workRoot = Path.Combine(Path.GetTempPath(), "andirit-registry-controls", DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
        Directory.CreateDirectory(workRoot);

        try
        {
            RunPositiveControls(root, workRoot, canonicalText, results);
            RunNegativeControls(root, workRoot, canonicalText, results);
        }
        finally
        {
            try
            {
                Directory.Delete(workRoot, recursive: true);
            }
            catch (IOException)
            {
                // Best-effort cleanup; temp residue is not a commission artifact.
            }
        }

        Console.WriteLine();
        Console.WriteLine("control summary");
        Console.WriteLine("--------------");
        foreach (var result in results)
        {
            Console.WriteLine($"{(result.Passed ? "PASS" : "FAIL")}  {result.Id}  {result.Name}");
            if (!result.Passed)
            {
                Console.WriteLine($"      expected: {result.Expected}");
                Console.WriteLine($"      actual:   {result.Actual}");
            }
        }

        var failed = results.Count(r => !r.Passed);
        Console.WriteLine();
        Console.WriteLine($"controls: {results.Count - failed}/{results.Count} passed");
        return failed == 0 ? 0 : 1;
    }

    private sealed record ControlResult(string Id, string Name, bool Passed, string Expected, string Actual);

    private static void Record(List<ControlResult> results, string id, string name, bool passed, string expected, string actual)
    {
        results.Add(new ControlResult(id, name, passed, expected, actual));
    }

    private static void RunPositiveControls(string root, string workRoot, string canonicalText, List<ControlResult> results)
    {
        // PC-01: the canonical registry and documentation validate clean.
        var canonical = Validate(root, skipDocs: false);
        var errors = canonical.Where(d => d.Severity == "error").ToList();
        Record(results, "PC-01", "Canonical registry and documentation validate clean",
            errors.Count == 0,
            "0 errors",
            $"{errors.Count} errors: {string.Join("; ", errors.Take(4).Select(e => e.Code))}");

        // PC-02: a benign documentation-equivalent edit keeps the registry valid.
        // Registry invariants must hold; the generated documentation drift that
        // such an edit necessarily causes is the expected regeneration signal
        // and is exercised separately by NC-13 and PC-06.
        var benign = BenignMutation(canonicalText);
        var benignDiagnostics = ValidateInTree(root, workRoot, "pc-02", benign);
        var benignRegistryErrors = benignDiagnostics.Count(d => d.Severity == "error" && !d.Code.StartsWith("DOC-", StringComparison.Ordinal));
        Record(results, "PC-02", "Benign capability-text edit remains valid (registry invariants)",
            benignRegistryErrors == 0,
            "0 registry errors",
            Describe(benignDiagnostics));

        // PC-03: a purely structural full-support capability is not flagged as partial or upgraded.
        Record(results, "PC-03", "Structural-only full support is accepted without a partial/upgrade classification",
            canonical.All(d => d.Code is not ("CLS-UPGRADE" or "EVID-CLAIM-EXCEEDS")),
            "no CLS-UPGRADE and no EVID-CLAIM-EXCEEDS diagnostics",
            Describe(canonical));

        // PC-04: planned (not-implemented) capabilities with improvement references remain valid.
        var plannedCellFlags = canonical.Where(d => d.Code is "CLS-UPGRADE" or "EVID-CLAIM-EXCEEDS" or "REL-CELL-COVERAGE").ToList();
        Record(results, "PC-04", "Planned capability represented as not-implemented with an improvement reference stays valid",
            plannedCellFlags.Count == 0,
            "no classification, upgrade or coverage diagnostics",
            Describe(plannedCellFlags));

        // PC-05: an unpublished capability accurately marked unreleased remains valid.
        var unreleased = UnreleasedMutation(canonicalText);
        var unreleasedDiagnostics = ValidateInTree(root, workRoot, "pc-05", unreleased);
        Record(results, "PC-05", "Unpublished capability with an explicit unreleased marker and note is valid",
            unreleasedDiagnostics.Count(d => d.Severity == "error") == 0,
            "0 errors",
            Describe(unreleasedDiagnostics));

        // PC-06: documentation generation is deterministic and idempotent.
        var generated1 = GenerateToString(root);
        var generated2 = GenerateToString(root);
        var identical = generated1.Count == generated2.Count;
        foreach (var pair in generated1)
        {
            if (!generated2.TryGetValue(pair.Key, out var other) || !string.Equals(pair.Value, other, StringComparison.Ordinal))
            {
                identical = false;
                break;
            }
        }

        Record(results, "PC-06", "Generated documentation content is deterministic (idempotent)",
            identical,
            "identical output across runs",
            $"first run {generated1.Count} regions, second run {generated2.Count} regions, identical={identical}");

        // PC-07: declaring a language not applicable for a feature produces no false failure.
        var exception = LanguageExceptionMutation(canonicalText);
        var exceptionDiagnostics = ValidateInTree(root, workRoot, "pc-07", exception);
        var exceptionRegistryErrors = exceptionDiagnostics.Count(d => d.Severity == "error" && !d.Code.StartsWith("DOC-", StringComparison.Ordinal));
        Record(results, "PC-07", "Language-specific exception (not applicable) yields no false failure",
            exceptionRegistryErrors == 0,
            "0 registry errors",
            Describe(exceptionDiagnostics));

        // PC-08: historical qualification evidence at an older revision remains admissible.
        Record(results, "PC-08", "Historical evidence with an older revision and accepted-with-qualifications status is admissible",
            canonical.All(d => d.Code is not ("EVID-QUALIFICATION" or "EVID-FILE")),
            "no evidence-qualification or evidence-file errors for historical records",
            Describe(canonical));
    }

    private static void RunNegativeControls(string root, string workRoot, string canonicalText, List<ControlResult> results)
    {
        // All controls execute against one private documentation tree with the
        // canonical registry restored after each mutation. The canonical
        // repository is never modified.
        var docRoot = Path.Combine(workRoot, "docs-tree");
        CopyDocumentationTree(root, docRoot);
        var registryInTree = Path.Combine(docRoot, Normalize(RegistryRelativePath));

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-01", "Duplicate feature identifiers are rejected",
            "REG-DUPLICATE-ID",
            node =>
            {
                var features = node["features"]!.AsArray();
                features.Add(features[0]!.DeepClone());
            });

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-02", "Missing language references are rejected",
            "REF-LANGUAGE",
            node => FirstCell(node, c => c["languageId"]!.GetValue<string>() != "all")!["languageId"] = "nonexistent-language");

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-03", "Missing provider references are rejected",
            "REF-PROVIDER",
            node => node["languages"]![0]!["providerIds"]![0] = "nonexistent.provider");

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-04", "Unknown capability status values are rejected",
            "CLS-INVALID",
            node => FirstCell(node, _ => true)!["support"] = "SUPPORTED");

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-05", "Unknown evidence classifications are rejected",
            "CLS-INVALID",
            node => FirstCell(node, c => c["evidence"]!.AsArray().Count > 0)!["evidence"]!.AsArray()[0] = "Semantic");

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-06", "Broken capability relationships are rejected",
            "REF-CAPABILITY",
            node => node["commonCapabilities"]![0]!["relatedFeatures"]!.AsArray().Add("nonexistent.feature"));

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-07", "Missing referenced evidence files are rejected",
            "EVID-FILE",
            node => node["evidence"]![0]!["reference"] = "docs/does-not-exist-anywhere.md");

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-08", "An unsupported capability upgrade (support without implementation) is rejected",
            "CLS-UPGRADE",
            node => FirstCell(node, c => c["support"]!.GetValue<string>() == "N" && c["coverage"]!.GetValue<string>() == "not-implemented")!["support"] = "S");

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-09", "An unpublished capability presented as published is rejected",
            "LIFE-RELEASE",
            node => FirstCell(node, c => c["support"]!.GetValue<string>() is "S" or "P")!["release"] = "0.3.0-preview.1");

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-10", "A planned capability presented as implemented is rejected",
            "REL-CELL-COVERAGE",
            node => FirstCell(node, c => c["support"]!.GetValue<string>() == "N" && c["improvementRefs"] is not null)!["support"] = "P");

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-11", "A contradictory qualification status is rejected",
            "EVID-QUALIFICATION",
            node => FirstCell(node, c => c["evidenceRefs"] is not null)!["qualification"] = "not-assessed");

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-15", "An obsolete or reused identifier without a migration record is rejected",
            "REL-BINDING-CATALOGUE",
            node =>
            {
                var features = node["features"]!.AsArray();
                var target = features.FirstOrDefault(f => f!["origin"]!.GetValue<string>() == "language-feature-matrix")!;
                target!["id"] = "obsolete.reassigned-identity";
            });

        ControlRaw(results, docRoot, registryInTree, canonicalText, "nc-16", "A malformed registry structure is rejected",
            "REG-STRUCTURE",
            "{\n  \"schemaVersion\": \"1.0.0\",\n  \"registryVersion\": ");

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-20", "A claim labelled more strongly than its admitted evidence permits is rejected",
            "EVID-CLAIM-EXCEEDS",
            node => FirstCell(node, c => c["support"]!.GetValue<string>() == "S")!["qualification"] = "inspected");

        ControlRegistry(results, docRoot, registryInTree, canonicalText, "nc-21", "A missing or misleading release section is rejected",
            "DOC-MISSING-RELEASE",
            node => node["baseline"]!["release"] = "0.2.0-preview.99");

        // Documentation controls run against the same private documentation tree.
        RunDocumentationControls(docRoot, results);
    }

    private static void RunDocumentationControls(string docRoot, List<ControlResult> results)
    {

        // NC-12: missing required public matrix rows.
        DocumentControl(results, docRoot, "nc-12", "Missing required public capability matrix rows are rejected",
            "DOC-MISSING-ROW",
            text =>
            {
                var lines = text.Split('\n').ToList();
                var index = lines.FindIndex(l => l.Contains("| Declaration discovery |", StringComparison.Ordinal));
                lines.RemoveAt(index);
                return string.Join('\n', lines);
            }, ReadmePath);

        // NC-13: stale generated documentation.
        DocumentControl(results, docRoot, "nc-13", "Stale generated documentation is rejected",
            "DOC-STALE-REGION",
            text => text.Replace("| Source discovery |", "| Source discovery (edited) |", StringComparison.Ordinal),
            ReadmePath);

        // NC-14: broken local documentation links.
        DocumentControl(results, docRoot, "nc-14", "Broken local documentation links are rejected",
            "DOC-BROKEN-LINK",
            text => text + "\nA [broken reference](../nowhere/missing-file.md) outside any generated region.\n",
            "docs/languages/csharp.md");

        // NC-17: missing generated-section markers.
        DocumentControl(results, docRoot, "nc-17", "Missing generated-section markers are rejected",
            "DOC-MISSING-MARKER",
            text => System.Text.RegularExpressions.Regex.Replace(text, "<!--\\s*registry:(begin|end|hash)[^>]*-->\\s*", string.Empty),
            ReadmePath);

        // NC-18: duplicate generated-section markers.
        DocumentControl(results, docRoot, "nc-18", "Duplicate generated-section markers are rejected",
            "DOC-DUP-MARKER",
            text =>
            {
                var marker = "<!-- registry:begin common-matrix -->";
                var index = text.IndexOf(marker, StringComparison.Ordinal);
                return text.Insert(index, marker + "\n\n");
            }, ReadmePath);

        // NC-19: generation must preserve content outside the authorized region.
        var outsideText = "\nThis prose is outside any generated region and must survive generation unchanged.\n";
        var profilePath = "docs/languages/csharp.md";
        var original = File.ReadAllText(Path.Combine(docRoot, Normalize(profilePath)));
        File.WriteAllText(Path.Combine(docRoot, Normalize(profilePath)), original + outsideText);
        var generateExit = GenerateCommand(docRoot, checkOnly: false);
        var afterGeneration = File.ReadAllText(Path.Combine(docRoot, Normalize(profilePath)));
        var preserved = afterGeneration.EndsWith(outsideText.TrimEnd('\n') + "\n", StringComparison.Ordinal)
            || afterGeneration.Contains(outsideText.TrimEnd('\n'), StringComparison.Ordinal);
        var regionRegenerated = afterGeneration.Contains("<!-- registry:hash sha256:", StringComparison.Ordinal);
        Record(results, "NC-19", "Content outside the authorized generated region is preserved by generation",
            generateExit == 0 && preserved && regionRegenerated,
            "generation succeeds, outside content preserved verbatim, region regenerated with a hash",
            $"exit={generateExit}, preserved={preserved}, regionRegenerated={regionRegenerated}");
    }

    // ------------------------------------------------------------- helpers

    private static void ControlRegistry(
        List<ControlResult> results,
        string docRoot,
        string registryInTree,
        string canonicalText,
        string id,
        string name,
        string expectedCode,
        Action<JsonNode> mutation)
    {
        var mutated = ApplyMutation(canonicalText, mutation);
        File.WriteAllText(registryInTree, mutated);
        List<Diagnostic> diagnostics;
        try
        {
            diagnostics = Validate(docRoot, skipDocs: false);
        }
        finally
        {
            File.WriteAllText(registryInTree, canonicalText);
        }

        var hit = diagnostics.Any(d => d.Code == expectedCode && d.Severity == "error");
        Record(results, id.ToUpperInvariant(), name, hit, expectedCode, Describe(diagnostics));
    }

    private static void ControlRaw(
        List<ControlResult> results,
        string docRoot,
        string registryInTree,
        string canonicalText,
        string id,
        string name,
        string expectedCode,
        string registryJson)
    {
        File.WriteAllText(registryInTree, registryJson);
        List<Diagnostic> diagnostics;
        try
        {
            diagnostics = Validate(docRoot, skipDocs: false);
        }
        finally
        {
            File.WriteAllText(registryInTree, canonicalText);
        }

        var hit = diagnostics.Any(d => d.Code == expectedCode && d.Severity == "error");
        Record(results, id.ToUpperInvariant(), name, hit, expectedCode, Describe(diagnostics));
    }

    private static void DocumentControl(
        List<ControlResult> results,
        string docRoot,
        string id,
        string name,
        string expectedCode,
        Func<string, string> mutation,
        string documentPath)
    {
        var full = Path.Combine(docRoot, Normalize(documentPath));
        var original = File.ReadAllText(full);
        var mutated = mutation(original);
        var diagnostics = new List<Diagnostic>();
        try
        {
            File.WriteAllText(full, mutated);
            diagnostics = Validate(docRoot, skipDocs: false);
        }
        finally
        {
            File.WriteAllText(full, original);
        }

        var hit = diagnostics.Any(d => d.Code == expectedCode && d.Severity == "error");
        Record(results, id.ToUpperInvariant(), name, hit, expectedCode, Describe(diagnostics));
    }

    private static List<Diagnostic> ValidateInTree(string root, string workRoot, string id, string registryJson)
    {
        var docRoot = Path.Combine(workRoot, "docs-tree");
        if (!Directory.Exists(docRoot))
        {
            CopyDocumentationTree(root, docRoot);
        }

        var registryInTree = Path.Combine(docRoot, Normalize(RegistryRelativePath));
        File.WriteAllText(registryInTree, registryJson);
        return Validate(docRoot, skipDocs: false);
    }

    private static void CopyDocumentationTree(string sourceRoot, string targetRoot)
    {
        Directory.CreateDirectory(targetRoot);
        foreach (var file in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(sourceRoot, file);
            var segments = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (segments.Any(segment => segment is ".git" or "bin" or "obj"))
            {
                continue;
            }

            var target = Path.Combine(targetRoot, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
    }

    private static string ApplyMutation(string baseJson, Action<JsonNode> mutation)
    {
        var node = JsonNode.Parse(baseJson) ?? throw new InvalidOperationException("registry is not a JSON node");
        mutation(node);
        return node.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private static JsonObject? FirstCell(JsonNode node, Func<JsonObject, bool> predicate)
    {
        foreach (var feature in node["features"]!.AsArray())
        {
            foreach (var cell in feature!["cells"]!.AsArray())
            {
                var cellObject = (JsonObject)cell!;
                if (predicate(cellObject))
                {
                    return cellObject;
                }
            }
        }

        return null;
    }

    private static string BenignMutation(string baseJson)
    {
        var node = JsonNode.Parse(baseJson)!;
        var cell = node["features"]![0]!["cells"]![0]!;
        cell["extent"] = (cell["extent"]?.GetValue<string>() ?? string.Empty) + " (wording only)";
        return node.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private static string UnreleasedMutation(string baseJson)
    {
        var node = JsonNode.Parse(baseJson)!;
        var feature = node["features"]!.AsArray().FirstOrDefault(f => f!["cells"]!.AsArray().Any(c => c!["support"]!.GetValue<string>() == "N"))!;
        feature!["releaseStatus"] = "repository-current";
        foreach (var cell in feature["cells"]!.AsArray())
        {
            cell!["release"] = "repository-current-main";
            cell["notes"] = "Present on the commission branch only; not in the released package.";
        }

        return node.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private static string LanguageExceptionMutation(string baseJson)
    {
        var node = JsonNode.Parse(baseJson)!;
        var feature = node["features"]!.AsArray().First(f => f!["cells"]!.AsArray().Any(c => c!["languageId"]!.GetValue<string>() == "verse"))!;
        var cells = feature["cells"]!.AsArray();
        for (var i = cells.Count - 1; i >= 0; i--)
        {
            if (cells[i]!["languageId"]!.GetValue<string>() == "verse")
            {
                cells.RemoveAt(i);
            }
        }

        feature["notApplicableLanguages"]!.AsArray().Add("verse");
        return node.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private static Dictionary<string, string> GenerateToString(string root)
    {
        var registry = LoadRegistry(root, new List<Diagnostic>())!;
        var output = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (path, region) in ExpectedRegions)
        {
            output[$"{path}#{region}"] = RenderRegion(registry, path, region);
        }

        return output;
    }

    private static string Describe(List<Diagnostic> diagnostics)
    {
        if (diagnostics.Count == 0)
        {
            return "0 diagnostics";
        }

        var codes = diagnostics.GroupBy(d => d.Code).OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => $"{g.Key}×{g.Count()}");
        return string.Join(", ", codes);
    }
}
