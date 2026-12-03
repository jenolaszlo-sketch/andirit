using System.Security.Cryptography;
using System.Text;

namespace Andirit.Verse;

internal readonly record struct VerseSpan(int Start, int End);

internal enum VerseTokenKind
{
    Identifier,
    Integer,
    String,
    Punctuation,
    Unknown
}

internal readonly record struct VerseToken(VerseTokenKind Kind, VerseSpan Span, int Line);
internal sealed record VerseDiagnostic(string Code, VerseSpan Span);
internal sealed record VerseUse(string Role, string Spelling, VerseSpan Span, VerseDeclaration? Owner, string? Qualifier = null);

internal sealed class VerseDeclaration(
    string kind, string name, VerseSpan span, VerseDeclaration? owner, IReadOnlyList<string> tags)
{
    public string Kind { get; } = kind;
    public string Name { get; } = name;
    public VerseSpan Span { get; } = span;
    public VerseDeclaration? Owner { get; } = owner;
    public IReadOnlyList<string> Tags { get; } = tags;
    public bool Mutable { get; init; }
    public bool KeyEligible { get; init; } = true;
    public string? WrittenType { get; init; }
    public string? WrittenSignature { get; init; }
}

internal sealed class VerseSource
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private readonly List<int> _lineStarts = [0];
    private readonly List<(int Width, bool Supported)> _indents = [];

    public VerseSource(string path, byte[] bytes, CancellationToken token)
    {
        Path = path;
        var slash = path.LastIndexOf('/');
        ModulePath = slash < 0 ? "" : path[..slash];
        Hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        try
        {
            var decoded = Utf8.GetString(bytes);
            if (decoded.StartsWith('\uFEFF'))
                decoded = decoded[1..];
            Text = decoded.Replace("\r\n", "\n", StringComparison.Ordinal);
            if (Text.Contains('\r'))
            {
                Text = "";
                Unavailable = true;
                Report("verse.layout.unsupported", new(0, 0));
            }
        }
        catch (DecoderFallbackException)
        {
            Text = "";
            Unavailable = true;
            Report("verse.encoding.invalid", new(0, 0));
        }

        for (var i = 0; i < Text.Length; ++i)
        {
            if ((i & 4095) == 0)
                token.ThrowIfCancellationRequested();
            if (Text[i] == '\n')
                _lineStarts.Add(i + 1);
        }
        foreach (var start in _lineStarts)
        {
            token.ThrowIfCancellationRequested();
            var cursor = start;
            while (cursor < Text.Length && Text[cursor] == ' ')
                cursor++;
            _indents.Add((cursor - start, cursor == Text.Length || Text[cursor] != '\t'));
        }
    }

    public string Path { get; }
    public string ModulePath { get; }
    public string Hash { get; }
    public string Text { get; }
    public bool Unavailable { get; }
    public bool Partial => Unavailable || Diagnostics.Count != 0 || SuppressedDiagnostics != 0;
    public int SuppressedDiagnostics { get; private set; }
    public List<VerseDeclaration> Declarations { get; } = [];
    public List<VerseUse> Uses { get; } = [];
    public List<VerseDiagnostic> Diagnostics { get; } = [];
    public HashSet<VerseDeclaration?> UnknownScopes { get; } = [];
    public (int Width, bool Supported) Indent(int line) => _indents[line];
    public ReadOnlySpan<char> Slice(VerseToken token) => Text.AsSpan(token.Span.Start, token.Span.End - token.Span.Start);

    public void Report(string code, VerseSpan span)
    {
        if (Diagnostics.Count == VerseLimits.Diagnostics)
            SuppressedDiagnostics++;
        else
            Diagnostics.Add(new(code, span));
    }

    public CodeLocation Location(VerseSpan span)
    {
        var start = Line(span.Start);
        var end = Line(span.End);
        return new(Path, start + 1, span.Start - _lineStarts[start] + 1,
            end + 1, span.End - _lineStarts[end] + 1);
    }

    private int Line(int offset)
    {
        var index = _lineStarts.BinarySearch(offset);
        return index >= 0 ? index : ~index - 1;
    }
}

internal static class VerseLimits
{
    public const int Files = 1000;
    public const int FileBytes = 1024 * 1024;
    public const int ProjectBytes = 8 * 1024 * 1024;
    public const int Facts = 100_000;
    public const int Nesting = 128;
    public const int Diagnostics = 2048;
    public const int TokensPerFile = 150_000;
    public const int TokensPerProject = 600_000;
    public const int TokenCharacters = 1024;
}
