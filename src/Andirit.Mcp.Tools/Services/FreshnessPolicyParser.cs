namespace Andirit.Mcp.Tools.Services;

using Andirit.Mcp.Abstractions.Contracts;

/// <summary>
/// Canonical parser for the <c>freshnessPolicy</c> tool argument (R-01).
/// <para>
/// Contract: the documented textual policy values are <c>require_current</c>,
/// <c>allow_stale</c> and <c>reconcile</c>. They are matched
/// case-insensitively, surrounding whitespace is ignored, and the underscore-less
/// enum-style spelling (<c>RequireCurrent</c>, <c>AllowStale</c>,
/// <c>Reconcile</c>) is accepted as a textual compatibility alias.
/// </para>
/// <para>
/// Numeric strings (for example <c>"0"</c>, <c>"1"</c>, <c>"2"</c>) are
/// deliberately NOT accepted: CLR enum ordinal parsing would otherwise let a
/// malformed request silently lower the requirement to a more permissive
/// policy. Missing, null, empty, numeric, unknown and otherwise malformed
/// values all resolve conservatively to <see cref="FreshnessPolicy.RequireCurrent"/>.
/// </para>
/// </summary>
public static class FreshnessPolicyParser
{
    /// <summary>
    /// Parses a textual freshness policy without accepting numeric enum
    /// ordinals. Invalid values default conservatively to
    /// <see cref="FreshnessPolicy.RequireCurrent"/>.
    /// </summary>
    public static FreshnessPolicy Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return FreshnessPolicy.RequireCurrent;

        var normalized = value.Trim().Replace("_", string.Empty);
        if (normalized.Equals("requirecurrent", StringComparison.OrdinalIgnoreCase))
            return FreshnessPolicy.RequireCurrent;
        if (normalized.Equals("allowstale", StringComparison.OrdinalIgnoreCase))
            return FreshnessPolicy.AllowStale;
        if (normalized.Equals("reconcile", StringComparison.OrdinalIgnoreCase))
            return FreshnessPolicy.Reconcile;

        return FreshnessPolicy.RequireCurrent;
    }
}
