namespace Andirit.Verse;

internal sealed class VerseExtractionSession(VerseCodeGraphPlugin plugin, CodeGraphPluginContext context)
    : ICodeGraphExtractionSession
{
    public async ValueTask<CodeGraphExtractionResult> ExtractAsync(ICodeGraphSink sink,
        CancellationToken cancellationToken = default)
    {
        var sources = context.Sources.Where(source => plugin.CanHandle(source.Path))
            .OrderBy(source => source.Path, StringComparer.Ordinal).ToArray();
        if (sources.Length == 0)
            return new(obsoleteIndexUnits: context.PreviousIndexUnits);
        if (sources.Length > VerseLimits.Files)
            throw new InvalidOperationException("Verse project file limit exceeded.");
        ValidatePaths(sources, cancellationToken);

        var parsed = new List<VerseSource>(sources.Length);
        var totalBytes = 0;
        var totalTokens = 0;
        var buffer = new byte[32 * 1024];
        foreach (var source in sources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var opened = await source.OpenReadAsync(cancellationToken).ConfigureAwait(false);
            using var bytes = new MemoryStream();
            int read;
            while ((read = await opened.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) != 0)
            {
                totalBytes += read;
                if (totalBytes > VerseLimits.ProjectBytes || bytes.Length + read > VerseLimits.FileBytes)
                    throw new InvalidOperationException("Verse source byte limit exceeded.");
                bytes.Write(buffer, 0, read);
            }
            var file = new VerseSource(source.Path, bytes.ToArray(), cancellationToken);
            var tokens = new VerseLexer(file, cancellationToken).Read();
            totalTokens += tokens.Count;
            if (totalTokens > VerseLimits.TokensPerProject)
                throw new InvalidOperationException("Verse project token limit exceeded.");
            new VerseParser(file, tokens, cancellationToken).Parse();
            parsed.Add(file);
        }
        var unit = new CodeIndexUnitId(VerseIdentity.Key("verse-unit-v1", context.RepositoryId.Value));
        var origin = new CodeFactOrigin(context.RepositoryId, plugin.Id, plugin.Version, context.IndexRunId, unit);
        var graph = new VerseGraphProjection(context.RepositoryId, plugin, cancellationToken);
        graph.Build(parsed);
        await graph.WriteAsync(origin, sink, cancellationToken).ConfigureAwait(false);
        var coverage = graph.Coverage(parsed);
        return new(
            obsoleteIndexUnits: context.PreviousIndexUnits.Where(previous => previous != unit).ToArray(),
            sourcesExamined: sources.Length,
            sourcesContributingFacts: sources.Length,
            warningCodes: parsed.SelectMany(file => file.Diagnostics).Select(item => item.Code)
                .Distinct(StringComparer.Ordinal).Take(100).ToArray(),
            relationshipCoverage: coverage,
            indexUnitCoverage: [new CodeIndexUnitCoverage(unit, coverage)]);
    }

    private static void ValidatePaths(IEnumerable<CodeGraphSource> sources, CancellationToken token)
    {
        var spellings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var source in sources)
        {
            token.ThrowIfCancellationRequested();
            if (source.Path.Length > 1024)
                throw new InvalidOperationException("Verse source path exceeds the profile limit.");
            var prefix = "";
            foreach (var segment in source.Path.Split('/'))
            {
                var name = segment.Split('.')[0];
                if (segment.Length == 0 || segment.EndsWith('.') || segment.EndsWith(' ') ||
                    segment.Any(ch => ch < 32 || "<>:\"|?*\\".Contains(ch)) ||
                    name.Equals("CON", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("PRN", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("AUX", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("NUL", StringComparison.OrdinalIgnoreCase) ||
                    (name.Length == 4 && "123456789¹²³".Contains(name[3]) &&
                        (name.StartsWith("COM", StringComparison.OrdinalIgnoreCase) ||
                         name.StartsWith("LPT", StringComparison.OrdinalIgnoreCase))))
                    throw new InvalidOperationException("Verse source path is not portable.");
                prefix = prefix.Length == 0 ? segment : prefix + "/" + segment;
                if (spellings.TryGetValue(prefix, out var previous) && previous != prefix)
                    throw new InvalidOperationException("Verse source paths have an ordinal-ignore-case collision.");
                spellings[prefix] = prefix;
            }
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
