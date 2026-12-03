namespace Andirit.Verse;

internal sealed class VerseLexer(VerseSource source, CancellationToken cancellationToken)
{
    private int _index;
    private int _line;
    private char Current => At(0);
    private char At(int offset) => _index + offset < source.Text.Length ? source.Text[_index + offset] : '\0';

    private void Advance()
    {
        if ((_index & 1023) == 0)
            cancellationToken.ThrowIfCancellationRequested();
        if (Current == '\n')
            _line++;
        _index++;
    }

    public List<VerseToken> Read()
    {
        var tokens = new List<VerseToken>();
        while (_index < source.Text.Length)
        {
            var start = _index;
            var line = _line;
            var current = Current;
            if (current is ' ' or '\t' or '\n')
            {
                Advance();
                continue;
            }
            if (current == '#')
            {
                while (_index < source.Text.Length && Current != '\n')
                    Advance();
                continue;
            }
            if (current == '<' && At(1) == '#')
            {
                if (!SkipBlockComment(start))
                {
                    source.UnknownScopes.Add(null);
                    tokens.Add(new(VerseTokenKind.Unknown, new(start, _index), line));
                    break;
                }
                continue;
            }
            VerseTokenKind kind;
            if (char.IsAsciiLetter(current) || current == '_')
            {
                do Advance(); while (char.IsAsciiLetterOrDigit(Current) || Current == '_');
                kind = VerseTokenKind.Identifier;
            }
            else if (char.IsAsciiDigit(current))
            {
                do Advance(); while (char.IsAsciiDigit(Current));
                kind = VerseTokenKind.Integer;
            }
            else if (current == '"')
            {
                kind = SkipString(start) ? VerseTokenKind.String : VerseTokenKind.Unknown;
            }
            else
            {
                kind = "()[]{}:;=,.<>/@-+*?!&|%".Contains(current)
                    ? VerseTokenKind.Punctuation : VerseTokenKind.Unknown;
                if (current == ':' && At(1) == '=')
                    Advance();
                Advance();
            }
            if (_index - start > VerseLimits.TokenCharacters)
            {
                source.Report("verse.limit.syntax-region", new(start, _index));
                kind = VerseTokenKind.Unknown;
            }
            if (tokens.Count >= VerseLimits.TokensPerFile)
                throw new InvalidOperationException("Verse token limit exceeded.");
            tokens.Add(new(kind, new(start, _index), line));
        }
        return tokens;
    }

    private bool SkipBlockComment(int start)
    {
        var depth = 1;
        Advance();
        Advance();
        while (_index < source.Text.Length)
        {
            if (Current == '<' && At(1) == '#')
            {
                if (++depth > VerseLimits.Nesting)
                {
                    source.Report("verse.limit.syntax-region", new(start, source.Text.Length));
                    return false;
                }
                Advance();
                Advance();
            }
            else if (Current == '#' && At(1) == '>')
            {
                Advance();
                Advance();
                if (--depth == 0)
                    return true;
            }
            else
                Advance();
        }
        source.Report("verse.incomplete-comment", new(start, _index));
        return false;
    }

    private bool SkipString(int start)
    {
        Advance();
        var interpolation = false;
        while (_index < source.Text.Length)
        {
            if (Current == '\\')
            {
                Advance();
                if (_index < source.Text.Length)
                    Advance();
                continue;
            }
            if (Current == '{')
            {
                interpolation = true;
                if (!SkipInterpolation(1))
                    break;
                continue;
            }
            if (Current == '"')
            {
                Advance();
                if (interpolation)
                    source.Report("verse.syntax.opaque", new(start, _index));
                return true;
            }
            if (Current == '\n')
                break;
            Advance();
        }
        // A broken string/interpolation has no proven reentry boundary.
        while (_index < source.Text.Length)
            Advance();
        source.UnknownScopes.Add(null);
        source.Report("verse.incomplete-string", new(start, _index));
        return false;
    }

    private bool SkipInterpolation(int depth)
    {
        Advance(); // Opening brace.
        if (depth > VerseLimits.Nesting)
            return false;
        while (_index < source.Text.Length && Current != '\n')
        {
            switch (Current)
            {
                case '{':
                    if (!SkipInterpolation(depth + 1))
                        return false;
                    break;
                case '}':
                    Advance();
                    return true;
                case '\\':
                    Advance();
                    if (_index < source.Text.Length)
                        Advance();
                    break;
                case '"':
                    // Nested string syntax is outside the profile; decline the boundary.
                    return false;
                case '#':
                case '<' when At(1) == '#':
                    return false;
                default:
                    Advance();
                    break;
            }
        }
        return false;
    }
}
