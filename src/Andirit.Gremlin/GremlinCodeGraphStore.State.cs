namespace Andirit.Gremlin;

internal readonly record struct RunKey(string RepositoryId, string RunId);

internal sealed class StagedRun
{
    public Dictionary<OwnerKey, CodeIndexUnitReplacement> Replacements { get; } = [];
    public HashSet<OwnerKey> Deletions { get; } = [];
}
