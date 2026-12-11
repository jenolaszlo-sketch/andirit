using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Andirit.LanguageRegistry;

/// <summary>
/// Documentation validation and deterministic generation. Generated regions are
/// delimited by <c><!-- registry:begin NAME --></c> and
/// <c><!-- registry:end NAME --></c> markers with an embedded content hash;
/// content outside the markers is never rewritten by generation.
/// </summary>
internal static partial class Program
{
    private static readonly (string Path, string Region)[] ExpectedRegions = new[]
    {
        (ReadmePath, "common-matrix"),
        ("docs/languages/csharp.md", "feature-matrix"),
        ("docs/languages/typescript.md", "feature-matrix"),
        ("docs/languages/javascript.md", "feature-matrix"),
        ("docs/languages/elixir.md", "feature-matrix"),
        ("docs/languages/verse.md", "feature-matrix"),
    };

    private static readonly string[] LinkCheckedDocuments = new[]
    {
        ReadmePath,
        "docs/language-feature-matrix.md",
        "docs/verse-structural-profile.md",
        "docs/languages/README.md",
        "docs/languages/csharp.md",
        "docs/languages/typescript.md",
        "docs/languages/javascript.md",
        "docs/languages/elixir.md",
        "docs/languages/verse.md",
        "docs/languages/improvement-backlog.md",
        "docs/languages/competitive-differentiation.md",
        "docs/languages/verification-report.md",
    };

    private static void ValidateDocumentation(string root, RegistryModel registry, List<Diagnostic> diagnostics)
    {
        foreach (var (path, region) in ExpectedRegions)
        {
            var full = Path.Combine(root, Normalize(path));
            if (!File.Exists(full))
            {
                diagnostics.Add(new Diagnostic("DOC-MISSING-MARKER", "error", $"expected document '{path}' is missing"));
                continue;
            }

            var text = File.ReadAllText(full);
            var begins = BeginMarkerExpression.Matches(text).Where(m => m.Groups[1].Value == region).ToList();
            var ends = EndMarkerExpression.Matches(text).Where(m => m.Groups[1].Value == region).ToList();
            if (begins.Count == 0)
            {
                diagnostics.Add(new Diagnostic("DOC-MISSING-MARKER", "error", $"'{path}' has no generated region '{region}'"));
                continue;
            }

            if (begins.Count > 1 || ends.Count > 1)
            {
                diagnostics.Add(new Diagnostic("DOC-DUP-MARKER", "error", $"'{path}' has duplicate generated region markers for '{region}'"));
                continue;
            }

            var begin = begins[0];
            var end = ends[0];
            if (end.Index < begin.Index)
            {
                diagnostics.Add(new Diagnostic("DOC-DUP-MARKER", "error", $"'{path}' region '{region}' end marker precedes its begin marker"));
                continue;
            }

            var beginLineEnd = text.IndexOf('\n', begin.Index);
            var regionStart = beginLineEnd + 1;
            var regionEnd = end.Index;
            var hashIndex = text.IndexOf('\n', regionStart, Math.Max(0, regionEnd - regionStart));
            var regionText = text[regionStart..regionEnd].Trim('\r', '\n');
            var hashMatch = HashMarkerExpression.Match(regionText);
            var content = hashMatch.Success ? regionText[..hashMatch.Index].Trim('\r', '\n') : regionText;

            var expected = RenderRegion(registry, path, region);
            var normalizedContent = content.Replace("\r\n", "\n", StringComparison.Ordinal);
            var normalizedExpected = expected.Trim('\r', '\n').Replace("\r\n", "\n", StringComparison.Ordinal);
            if (!string.Equals(normalizedContent, normalizedExpected, StringComparison.Ordinal))
            {
                diagnostics.Add(new Diagnostic("DOC-STALE-REGION", "error", $"'{path}' generated region '{region}' is stale (content hash {DescribeHash(hashMatch, normalizedContent, normalizedExpected)})"));
            }

            if (!hashMatch.Success)
            {
                diagnostics.Add(new Diagnostic("DOC-MISSING-MARKER", "error", $"'{path}' generated region '{region}' lacks a registry:hash marker"));
            }
            else if (!string.Equals(hashMatch.Groups[1].Value, Sha256(normalizedExpected), StringComparison.Ordinal))
            {
                diagnostics.Add(new Diagnostic("DOC-STALE-REGION", "error", $"'{path}' generated region '{region}' hash does not match freshly generated content"));
            }
        }

        // README public matrix rows must match the common capability population.
        var readmePath = Path.Combine(root, ReadmePath);
        if (File.Exists(readmePath))
        {
            var text = File.ReadAllText(readmePath);
            var begin = BeginMarkerExpression.Match(text);
            var end = EndMarkerExpression.Match(text);
            if (begin.Success && end.Success)
            {
                var regionText = text[begin.Index..end.Index];
                var rows = Regex.Matches(regionText, @"(?m)^\| ([^|]+) \|")
                    .Select(m => m.Groups[1].Value.Trim())
                    .Where(v => v.Length > 0 && v != "Capability" && !v.StartsWith("-", StringComparison.Ordinal))
                    .ToList();
                var expectedNames = registry.CommonCapabilities?.Select(c => c.Name).ToList() ?? new List<string?>();
                if (rows.Count != expectedNames.Count)
                {
                    diagnostics.Add(new Diagnostic("DOC-MISSING-ROW", "error", $"README common matrix has {rows.Count} capability rows; the registry defines {expectedNames.Count}"));
                }
                else
                {
                    for (var i = 0; i < rows.Count; i++)
                    {
                        if (!string.Equals(rows[i], expectedNames[i], StringComparison.Ordinal))
                        {
                            diagnostics.Add(new Diagnostic("DOC-MISSING-ROW", "error", $"README common matrix row {i + 1} is '{rows[i]}'; registry order expects '{expectedNames[i]}'"));
                        }
                    }
                }
            }
        }

        // Catalogue and backlog cross-references (identity migration bindings).
        var cataloguePath = Path.Combine(root, Normalize(CataloguePath));
        if (File.Exists(cataloguePath))
        {
            var catalogue = File.ReadAllText(cataloguePath);
            foreach (var feature in registry.Features ?? new List<FeatureModel>())
            {
                if (string.Equals(feature.Origin, "language-feature-matrix", StringComparison.Ordinal)
                    && !catalogue.Contains($"`{feature.Id}`", StringComparison.Ordinal))
                {
                    diagnostics.Add(new Diagnostic("REL-BINDING-CATALOGUE", "error", $"feature '{feature.Id}' claims catalogue origin but the id does not appear in {CataloguePath} (obsolete or migrated identifier without a migration record)"));
                }
            }
        }
        else
        {
            diagnostics.Add(new Diagnostic("DOC-MISSING-MARKER", "error", $"catalogue document '{CataloguePath}' is missing"));
        }

        var backlogPath = Path.Combine(root, Normalize(BacklogPath));
        var competitivePath = Path.Combine(root, Normalize(CompetitivePath));
        var backlog = File.Exists(backlogPath) ? File.ReadAllText(backlogPath) : null;
        var competitive = File.Exists(competitivePath) ? File.ReadAllText(competitivePath) : null;
        foreach (var improvement in registry.Improvements ?? new List<ImprovementModel>())
        {
            var display = (improvement.Id ?? string.Empty).ToUpperInvariant();
            if (backlog is not null && !backlog.Contains(display, StringComparison.Ordinal))
            {
                diagnostics.Add(new Diagnostic("REL-BINDING-BACKLOG", "error", $"improvement '{improvement.Id}' has no '{display}' entry in {BacklogPath}"));
            }
        }

        foreach (var assessment in registry.CompetitiveAssessments ?? new List<CompetitiveAssessmentModel>())
        {
            var display = (assessment.Id ?? string.Empty).ToUpperInvariant();
            if (competitive is not null && !competitive.Contains(display, StringComparison.Ordinal))
            {
                diagnostics.Add(new Diagnostic("REL-BINDING-COMPETITIVE", "error", $"competitive assessment '{assessment.Id}' has no '{display}' entry in {CompetitivePath}"));
            }
        }

        // Release documentation: the baseline release must exist as a changelog heading.
        var changelog = Path.Combine(root, "CHANGELOG.md");
        if (File.Exists(changelog) && registry.Baseline?.Release is { Length: > 0 } release)
        {
            var text = File.ReadAllText(changelog);
            if (!text.Contains($"## {release}", StringComparison.Ordinal))
            {
                diagnostics.Add(new Diagnostic("DOC-MISSING-RELEASE", "error", $"baseline release '{release}' has no CHANGELOG.md heading"));
            }
        }

        // Local documentation link validation.
        foreach (var document in LinkCheckedDocuments)
        {
            var full = Path.Combine(root, Normalize(document));
            if (!File.Exists(full))
            {
                continue;
            }

            var directory = Path.GetDirectoryName(full)!;
            var text = File.ReadAllText(full);
            foreach (Match match in LinkExpression.Matches(text))
            {
                var target = match.Groups[1].Value;
                if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    || target.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                    || target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
                    || target.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                var hashIndex = target.IndexOf('#');
                var relative = hashIndex >= 0 ? target[..hashIndex] : target;
                if (relative.Length == 0)
                {
                    continue;
                }

                var resolved = Path.GetFullPath(Path.Combine(directory, Normalize(relative)));
                if (!File.Exists(resolved) && !Directory.Exists(resolved))
                {
                    diagnostics.Add(new Diagnostic("DOC-BROKEN-LINK", "error", $"'{document}' links to missing target '{relative}'"));
                }
            }
        }
    }

    private static string DescribeHash(Match hashMatch, string content, string expected)
    {
        if (!hashMatch.Success)
        {
            return "no hash marker";
        }

        var canonical = content.Replace("\r\n", "\n", StringComparison.Ordinal);
        var actual = Sha256(canonical);
        var wanted = Sha256(expected);
        return actual == wanted ? "hash recorded but content diverges" : $"hash {hashMatch.Groups[1].Value[..12]}…, recomputed {actual[..12]}…";
    }

    // ------------------------------------------------------------- generation

    private static int GenerateCommand(string root, bool checkOnly)
    {
        var diagnostics = new List<Diagnostic>();
        var registry = LoadRegistry(root, diagnostics);
        if (registry is null)
        {
            PrintDiagnostics(diagnostics);
            Console.Error.WriteLine("generate: registry could not be loaded");
            return 1;
        }

        var changed = 0;
        foreach (var (path, region) in ExpectedRegions)
        {
            var full = Path.Combine(root, Normalize(path));
            if (!File.Exists(full))
            {
                diagnostics.Add(new Diagnostic("DOC-MISSING-MARKER", "error", $"expected document '{path}' is missing"));
                continue;
            }

            var original = File.ReadAllText(full);
            var updated = ReplaceRegion(original, RenderRegion(registry, path, region), region);
            if (!string.Equals(original, updated, StringComparison.Ordinal))
            {
                if (checkOnly)
                {
                    diagnostics.Add(new Diagnostic("DOC-STALE-REGION", "error", $"'{path}' region '{region}' would change (drift detected)"));
                }
                else
                {
                    WriteText(full, updated);
                    changed++;
                }
            }
        }

        if (checkOnly)
        {
            PrintDiagnostics(diagnostics);
            var drift = diagnostics.Count(d => d.Severity == "error");
            Console.WriteLine($"generation-check: {drift} drifting regions (root {root})");
            return drift > 0 ? 1 : 0;
        }

        PrintDiagnostics(diagnostics);
        Console.WriteLine($"generation: {changed} region(s) updated (root {root})");
        return diagnostics.Count(d => d.Severity == "error") > 0 ? 1 : 0;
    }

    private static RegistryModel? LoadRegistry(string root, List<Diagnostic> diagnostics)
    {
        var registryPath = Path.Combine(root, Normalize(RegistryRelativePath));
        if (!File.Exists(registryPath))
        {
            diagnostics.Add(new Diagnostic("REG-STRUCTURE", "error", $"registry not found at {registryPath}"));
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<RegistryModel>(File.ReadAllText(registryPath), JsonOptions);
        }
        catch (JsonException exception)
        {
            diagnostics.Add(new Diagnostic("REG-STRUCTURE", "error", $"malformed registry JSON: {exception.Message}"));
            return null;
        }
    }

    private static string ReplaceRegion(string text, string content, string region)
    {
        var begin = BeginMarkerExpression.Match(text);
        var end = EndMarkerExpression.Match(text);
        if (!begin.Success || !end.Success || end.Index < begin.Index)
        {
            return text;
        }

        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var beginLineStart = text.LastIndexOf('\n', begin.Index) + 1;
        var beginLineEnd = text.IndexOf('\n', begin.Index);
        if (beginLineEnd < 0)
        {
            return text;
        }

        var beginLine = text[beginLineStart..beginLineEnd].TrimEnd('\r');
        var endLineEnd = text.IndexOf('\n', end.Index);
        var endLine = endLineEnd >= 0 ? text[end.Index..endLineEnd].TrimEnd('\r') : text[end.Index..];
        var canonicalContent = content.Replace("\r\n", "\n", StringComparison.Ordinal);
        var hash = $"<!-- registry:hash sha256:{Sha256(canonicalContent)} -->";
        var body = content.Length == 0 ? string.Empty : newline + canonicalContent.Replace("\n", newline, StringComparison.Ordinal);
        var prefix = text[..beginLineStart];
        var suffix = endLineEnd >= 0 ? text[(endLineEnd + 1)..] : string.Empty;
        var tail = suffix.Length > 0 ? newline + suffix : string.Empty;
        return prefix + beginLine + newline + body + newline + hash + newline + endLine + tail;
    }

    private static void WriteText(string path, string content)
    {
        var newline = File.ReadAllText(path).Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var normalized = content.Replace("\r\n", "\n").Replace("\n", newline);
        if (!normalized.EndsWith(newline, StringComparison.Ordinal))
        {
            normalized += newline;
        }

        File.WriteAllText(path, normalized);
    }

    private static string RenderRegion(RegistryModel registry, string path, string region)
    {
        // Rendered content is normalized to LF before hashing and writing so
        // that hashes and generated bytes are platform-independent
        // (AppendLine emits Environment.NewLine, which differs between Windows
        // and Linux). The file's own newline style is applied by ReplaceRegion.
        var rendered = region switch
        {
            "common-matrix" => RenderCommonMatrix(registry),
            "feature-matrix" => RenderFeatureMatrix(registry, LanguageIdForPath(path)),
            _ => throw new InvalidOperationException($"unknown generated region '{region}'"),
        };
        return rendered.Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    private static string LanguageIdForPath(string path) => Path.GetFileNameWithoutExtension(path);

    private static string RenderCommonMatrix(RegistryModel registry)
    {
        var languages = registry.Languages ?? new List<LanguageModel>();
        var builder = new StringBuilder();
        builder.Append("| Capability | ");
        builder.Append(string.Join(" | ", languages.Select(l => l.Name ?? l.Id ?? "?")));
        builder.AppendLine(" |");
        builder.Append("| --- | ");
        builder.Append(string.Join(" | ", languages.Select(_ => "---")));
        builder.AppendLine(" |");
        foreach (var common in registry.CommonCapabilities ?? new List<CommonCapabilityModel>())
        {
            builder.Append("| ");
            builder.Append(common.Name ?? common.Id ?? "?");
            foreach (var language in languages)
            {
                var cell = common.Cells?.FirstOrDefault(c => string.Equals(c.LanguageId, language.Id, StringComparison.Ordinal));
                builder.Append(" | ");
                builder.Append(RenderCell(cell));
            }

            builder.AppendLine(" |");
        }

        return builder.ToString().TrimEnd('\r', '\n');
    }

    private static string RenderCell(CellModel? cell)
    {
        if (cell is null)
        {
            return "U";
        }

        var parts = new List<string> { cell.Support ?? "U" };
        if (cell.Evidence is { Count: > 0 })
        {
            parts.Add(string.Join("+", cell.Evidence));
        }

        var rendered = string.Join(" · ", parts);
        if (!string.IsNullOrWhiteSpace(cell.Notes))
        {
            rendered += $" ({cell.Notes})";
        }

        return rendered;
    }

    private static string RenderFeatureMatrix(RegistryModel registry, string languageId)
    {
        var language = registry.Languages?.FirstOrDefault(l => string.Equals(l.Id, languageId, StringComparison.Ordinal));
        var builder = new StringBuilder();
        builder.AppendLine("**Common capabilities** (full legend and cross-language matrix: [README section B](../../README.md#b-common-language-capability-matrix)):");
        builder.AppendLine();
        builder.AppendLine("| Capability | Support | Evidence | Extent and limitations |");
        builder.AppendLine("| --- | --- | --- | --- |");
        foreach (var common in registry.CommonCapabilities ?? new List<CommonCapabilityModel>())
        {
            var cell = common.Cells?.FirstOrDefault(c => string.Equals(c.LanguageId, languageId, StringComparison.Ordinal));
            builder.AppendLine(RenderProfileRow($"{common.Name} (`{common.Id}`)", cell));
        }

        builder.AppendLine();
        builder.AppendLine("**Catalogue features**:");
        builder.AppendLine();
        builder.AppendLine("| Feature | Support | Evidence | Extent and limitations |");
        builder.AppendLine("| --- | --- | --- | --- |");
        foreach (var feature in registry.Features ?? new List<FeatureModel>())
        {
            var cell = feature.Cells?.FirstOrDefault(c => string.Equals(c.LanguageId, languageId, StringComparison.Ordinal));
            if (cell is null)
            {
                continue;
            }

            builder.AppendLine(RenderProfileRow($"{feature.Name} (`{feature.Id}`)", cell));
        }

        var extras = registry.LanguageCapabilities?.Where(c => string.Equals(c.LanguageId, languageId, StringComparison.Ordinal)).ToList() ?? new List<LanguageCapabilityModel>();
        if (extras.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("**Language-specific capabilities**:");
            builder.AppendLine();
            builder.AppendLine("| Capability | Support | Evidence | Extent and limitations |");
            builder.AppendLine("| --- | --- | --- | --- |");
            foreach (var capability in extras)
            {
                builder.AppendLine(RenderProfileRow($"{capability.Name} (`{capability.Id}`)", capability.Cells?.FirstOrDefault()));
            }
        }

        var notApplicable = registry.Features?
            .Where(f => f.NotApplicableLanguages?.Contains(languageId, StringComparer.Ordinal) == true)
            .Select(f => $"{f.Name} (`{f.Id}`)")
            .ToList() ?? new List<string>();
        if (notApplicable.Count > 0)
        {
            builder.AppendLine();
            builder.Append($"Not applicable to {language?.Name ?? languageId}: {string.Join("; ", notApplicable)}.");
            builder.AppendLine();
        }

        return builder.ToString().TrimEnd('\r', '\n');
    }

    private static string RenderProfileRow(string name, CellModel? cell)
    {
        var support = RenderSupport(cell?.Support);
        var evidence = cell?.Evidence is { Count: > 0 } qualities ? string.Join("+", qualities) : "—";
        var detail = cell?.Extent ?? string.Empty;
        if (cell?.Limitations is { Count: > 0 } limitations)
        {
            detail += detail.Length == 0 ? string.Empty : " ";
            detail += "Limitations: " + string.Join("; ", limitations) + ".";
        }

        if (string.IsNullOrWhiteSpace(detail))
        {
            detail = "—";
        }

        return $"| {name} | {support} | {evidence} | {detail} |";
    }

    private static string RenderSupport(string? support) => support switch
    {
        "S" => "S (supported within documented scope)",
        "P" => "P (partial)",
        "N" => "N (not implemented)",
        "C" => "C (context-dependent)",
        "NA" => "NA (not applicable)",
        "U" => "U (not assessed)",
        _ => "U (not assessed)",
    };
}
