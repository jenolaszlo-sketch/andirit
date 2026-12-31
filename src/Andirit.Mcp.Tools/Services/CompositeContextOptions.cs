namespace Andirit.Mcp.Tools.Services;

using Andirit.Mcp.Abstractions.Contracts;

/// <summary>Validates and clamps opt-in composite context options to server-side bounds.</summary>
internal static class CompositeContextOptionsNormalizer
{
    internal static readonly string[] SupportedRelationships =
    [
        "callers",
        "callees",
        "implementations",
        "references",
        "dependencies",
        "dependents",
        "tests",
    ];

    internal static bool TryNormalize(
        CompositeContextOptions? input,
        bool includeCallers,
        bool includeReferences,
        bool includeImplementations,
        out CompositeContextOptions normalized,
        out string? error)
    {
        input ??= new CompositeContextOptions();
        var relationships = new List<string>();
        if (input.Relationships is not null)
        {
            foreach (var raw in input.Relationships)
            {
                if (string.IsNullOrWhiteSpace(raw))
                {
                    normalized = input;
                    error = "Relationship kind cannot be empty.";
                    return false;
                }
                var kind = raw.Trim().ToLowerInvariant();
                if (!SupportedRelationships.Contains(kind, StringComparer.Ordinal))
                {
                    normalized = input;
                    error = $"Unsupported relationship kind '{raw}'. Supported kinds: {string.Join(", ", SupportedRelationships)}.";
                    return false;
                }
                if (!relationships.Contains(kind, StringComparer.Ordinal))
                    relationships.Add(kind);
            }
        }
        else
        {
            if (includeCallers)
                relationships.Add("callers");
            if (includeReferences)
                relationships.Add("references");
            if (includeImplementations)
                relationships.Add("implementations");
            if (relationships.Count == 0)
            {
                relationships.Add("callers");
                relationships.Add("callees");
            }
        }

        // Canonical order makes identical requests deterministic regardless of
        // the order in which a client lists the requested relationship families.
        relationships = SupportedRelationships
            .Where(kind => relationships.Contains(kind, StringComparer.Ordinal))
            .ToList();

        normalized = input with
        {
            Relationships = relationships,
            MaxFiles = Math.Clamp(input.MaxFiles, 1, 16),
            MaxSpans = Math.Clamp(input.MaxSpans, 0, 32),
            MaxBytesPerFile = Math.Clamp(input.MaxBytesPerFile, 256, 1_048_576),
            MaxTotalReadBytes = Math.Clamp(input.MaxTotalReadBytes, 256, 4_194_304),
            MaxResponseBytes = Math.Clamp(input.MaxResponseBytes, 2048, 262_144),
            MaxRelationships = Math.Clamp(input.MaxRelationships, 0, 200),
            NeighbourLines = Math.Clamp(input.NeighbourLines, 0, 5),
        };
        error = null;
        return true;
    }
}
