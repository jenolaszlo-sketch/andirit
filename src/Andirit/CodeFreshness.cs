namespace Andirit;

/// <summary>Freshness of a published graph against live repository sources.</summary>
public enum CodeFreshnessStatus
{
    Unknown = 0,
    Fresh = 1,
    Stale = 2,
    SourceConflict = 3,

    /// <summary>
    /// Live sources match the published source state, but the published analysis is
    /// incomplete: at least one provider flagged its own coverage limits during the
    /// published run. The graph must not be certified as current in this state.
    /// </summary>
    IncompleteAnalysis = 4,
}

/// <summary>
/// The result of comparing live repository sources with the latest published
/// source state. Read-only: checking freshness never stages, publishes, or
/// otherwise mutates the graph.
/// </summary>
/// <param name="AnalysisComplete">
/// False when the published graph's analysis is incomplete (a provider reported
/// warning codes or a non-completed status for the published run). A false value
/// is authoritative regardless of the source-manifest comparison.
/// </param>
public sealed record CodeFreshnessResult(
    CodeFreshnessStatus Status,
    CodeGraphPublication? Publication,
    int NewCount,
    int ChangedCount,
    int UnchangedCount,
    int DeletedCount,
    bool AnalysisComplete = true,
    IReadOnlyList<string>? AnalysisWarningCodes = null);

/// <summary>
/// The documented convention that decides when a provider warning code limits
/// the analysis of its sources (DEF-H03-E).
/// </summary>
/// <remarks>
/// Providers report limitations through extraction warning codes. A code limits
/// the analysis when it carries one of the limiting tokens: the provider could
/// not fully analyze the sources (incomplete, unsupported, undecodable,
/// parse-error), was unavailable, or was replaced by a fallback provider with
/// reduced capabilities. Codes without a limiting token (for example
/// unresolved-relationship reports) describe an accurate-but-partial result
/// graph and do not block currency.
/// </remarks>
public static class CodeAnalysisCompleteness
{
    private static readonly string[] LimitingTokens =
    {
        "incomplete",
        "unsupported",
        "undecodable",
        "parse-error",
        "unavailable",
        "fallback",
    };

    /// <summary>Determines whether a provider warning code limits its analysis.</summary>
    public static bool LimitsAnalysis(string warningCode)
    {
        if (string.IsNullOrWhiteSpace(warningCode))
        {
            return false;
        }

        var code = warningCode.Trim();
        foreach (var token in LimitingTokens)
        {
            if (code.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
