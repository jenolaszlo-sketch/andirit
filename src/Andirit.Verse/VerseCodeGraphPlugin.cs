namespace Andirit.Verse;

/// <summary>Opt-in source-only indexing for the Andirit structural Verse V1 profile.</summary>
public sealed class VerseCodeGraphPlugin : ICodeGraphPlugin
{
    internal const string Profile = "verse-structural-v1";
    public CodePluginId Id { get; } = new("andirit.verse.structural");
    public string Version => "1.0.0";
    public string Language => "verse";
    public IReadOnlyCollection<string> FileExtensions { get; } = Array.AsReadOnly(new[] { ".verse" });
    public CodeGraphCapabilities Capabilities => CodeGraphCapabilities.Syntax | CodeGraphCapabilities.Symbols |
        CodeGraphCapabilities.Declarations | CodeGraphCapabilities.Imports | CodeGraphCapabilities.Diagnostics;

    public bool CanHandle(string path) => path.EndsWith(".verse", StringComparison.OrdinalIgnoreCase) &&
        !path.EndsWith(".digest.verse", StringComparison.OrdinalIgnoreCase);

    public ValueTask<ICodeGraphExtractionSession> CreateSessionAsync(
        CodeGraphPluginContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult<ICodeGraphExtractionSession>(new VerseExtractionSession(this, context));
    }
}

public static class AndiritHostBuilderExtensions
{
    /// <summary>Registers the structural Verse provider for an explicitly configured host.</summary>
    public static AndiritHostBuilder AddVerse(this AndiritHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddPlugin(new VerseCodeGraphPlugin());
    }
}
