using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Andirit.LanguageRegistry;

/// <summary>
/// Engineering tooling for the Andirit language capability registry. Commands:
/// validate (read-only consistency validation), generate (deterministic
/// documentation generation, with --check drift detection), and controls
/// (positive/negative control fixtures).
///
/// This tool validates registry/documentation consistency and structural
/// invariants. It does not execute Andirit behaviour; a green result is not
/// evidence that a capability is semantically correct.
/// </summary>
internal static partial class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly HashSet<string> Supports = new(StringComparer.Ordinal) { "S", "P", "N", "C", "NA", "U" };
    private static readonly HashSet<string> Applicabilities = new(StringComparer.Ordinal) { "applicable", "conditional", "not-applicable", "undetermined" };
    private static readonly HashSet<string> Coverages = new(StringComparer.Ordinal) { "verified", "partial", "not-implemented", "not-applicable", "not-assessed" };
    private static readonly HashSet<string> EvidenceQualities = new(StringComparer.Ordinal) { "St", "R", "D", "I" };
    private static readonly HashSet<string> Qualifications = new(StringComparer.Ordinal)
    {
        "independently-qualified", "accepted-with-qualifications", "fixture-verified", "inspected", "negative-evidence", "not-assessed", "not-applicable",
    };
    private static readonly HashSet<string> EvidenceTypes = new(StringComparer.Ordinal)
    {
        "fixture-assertion", "source-inspection", "qualification-record", "owner-decision", "release-artifact", "implementation-record",
    };
    private static readonly HashSet<string> Priorities = new(StringComparer.Ordinal) { "tier-1", "tier-2", "tier-3", "tier-4", "tier-5" };
    private static readonly HashSet<string> Complexities = new(StringComparer.Ordinal) { "low", "medium", "high" };
    private static readonly HashSet<string> ImprovementDispositions = new(StringComparer.Ordinal)
    {
        "improvement-candidate", "planned-improvement", "deferred-pending-prerequisites", "requires-feasibility-investigation",
    };
    private static readonly HashSet<string> AssessmentStatuses = new(StringComparer.Ordinal)
    {
        "not-started", "planned", "in-progress", "evidence-admitted", "concluded",
    };
    private static readonly HashSet<string> AdvertisedCapabilities = new(StringComparer.Ordinal)
    {
        "Syntax", "Symbols", "Types", "References", "Calls", "Inheritance", "Imports", "Declarations", "Diagnostics",
    };
    private static readonly HashSet<string> FeatureOrigins = new(StringComparer.Ordinal) { "language-feature-matrix", "registry-extension" };
    private static readonly HashSet<string> ReleaseStatuses = new(StringComparer.Ordinal) { "published", "repository-current", "unreleased" };
    private static readonly HashSet<string> AllLanguages = new(StringComparer.Ordinal) { "all" };

    private static readonly Regex BeginMarkerExpression = new(@"<!--\s*registry:begin\s+([a-z][a-z0-9-]*)\s*-->", RegexOptions.Compiled);
    private static readonly Regex EndMarkerExpression = new(@"<!--\s*registry:end\s+([a-z][a-z0-9-]*)\s*-->", RegexOptions.Compiled);
    private static readonly Regex HashMarkerExpression = new(@"<!--\s*registry:hash\s+sha256:([0-9a-f]{64})\s*-->", RegexOptions.Compiled);
    private static readonly Regex LinkExpression = new(@"\]\(([^)\s]+)\)", RegexOptions.Compiled);
    private static readonly Regex IdentifierExpression = new("^[a-z][a-z0-9]*(?:[.-][a-z0-9-]+)+$", RegexOptions.Compiled);
    private static readonly Regex LanguageIdExpression = new("^[a-z][a-z0-9_-]*$", RegexOptions.Compiled);

    internal const string RegistryRelativePath = "docs/languages/capability-registry.json";
    internal const string CataloguePath = "docs/language-feature-matrix.md";
    internal const string BacklogPath = "docs/languages/improvement-backlog.md";
    internal const string CompetitivePath = "docs/languages/competitive-differentiation.md";
    internal const string ReadmePath = "README.md";
    internal const string ExpectedSchemaVersion = "1.0.0";

    private static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 2;
        }

        var command = args[0].ToLowerInvariant();
        var root = ".";
        var skipDocs = false;
        var checkOnly = false;
        for (var i = 1; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg.Equals("--root", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                root = args[++i];
            }
            else if (arg.Equals("--skip-docs", StringComparison.OrdinalIgnoreCase))
            {
                skipDocs = true;
            }
            else if (arg.Equals("--check", StringComparison.OrdinalIgnoreCase))
            {
                checkOnly = true;
            }
            else if (!arg.StartsWith("--", StringComparison.Ordinal) && Directory.Exists(arg))
            {
                root = arg;
            }
        }

        root = Path.GetFullPath(root);
        try
        {
            switch (command)
            {
                case "validate":
                    return ValidateCommand(root, skipDocs);
                case "generate":
                    return GenerateCommand(root, checkOnly);
                case "controls":
                    return ControlsCommand(root);
                default:
                    Console.Error.WriteLine($"Unknown command '{command}'.");
                    PrintUsage();
                    return 2;
            }
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"registry-tool error: {exception.Message}");
            return 2;
        }
    }

    private static void PrintUsage()
    {
        Console.WriteLine("""
            Andirit language registry tool

            Usage:
              validate [--root <repoRoot>] [--skip-docs]   Read-only registry and documentation validation.
              generate [--root <repoRoot>] [--check]      Regenerate registry-backed sections; --check detects drift only.
              controls [--root <repoRoot>]                Execute positive and negative control fixtures.

            Exit codes: 0 = clean, 1 = violations detected, 2 = usage or invocation error.
            """);
    }

    private static int ValidateCommand(string root, bool skipDocs)
    {
        var diagnostics = Validate(root, skipDocs);
        PrintDiagnostics(diagnostics);
        var errors = diagnostics.Count(d => d.Severity == "error");
        var warnings = diagnostics.Count(d => d.Severity == "warning");
        Console.WriteLine($"registry-validation: {errors} errors, {warnings} warnings (root {root})");
        return errors > 0 ? 1 : 0;
    }

    internal static void PrintDiagnostics(List<Diagnostic> diagnostics)
    {
        foreach (var diagnostic in diagnostics)
        {
            var stream = diagnostic.Severity == "error" ? Console.Error : Console.Out;
            stream.WriteLine($"{diagnostic.Severity}: {diagnostic.Code}: {diagnostic.Message}");
        }
    }

    internal static string Normalize(string path) => path.Replace('/', Path.DirectorySeparatorChar);

    internal static string Sha256(string content)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(content));
        var builder = new StringBuilder(bytes.Length * 2);
        foreach (var b in bytes)
        {
            builder.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }
}

internal sealed record Diagnostic(string Code, string Severity, string Message);
