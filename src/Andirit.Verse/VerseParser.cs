namespace Andirit.Verse;

internal sealed class VerseParser(VerseSource source, List<VerseToken> tokens, CancellationToken cancellationToken)
{
    private static readonly HashSet<string> Control = new(StringComparer.Ordinal)
    {
        "if", "else", "then", "case", "for", "loop", "block", "return", "set", "var", "using",
        "sync", "race", "rush", "branch", "spawn", "option", "array", "map", "class", "interface",
        "struct", "enum", "module", "type", "tuple", "external", "break", "continue", "defer", "true", "false"
    };

    public void Parse()
    {
        if (source.Unavailable)
            source.UnknownScopes.Add(null);
        else
            ParseScope(0, tokens.Count, null, 0, 0);
    }

    private void ParseScope(int cursor, int end, VerseDeclaration? owner, int? indentation, int depth)
    {
        if (depth >= VerseLimits.Nesting)
        {
            Omit(cursor, end, "verse.limit.syntax-region", owner, true);
            return;
        }
        while (cursor < end)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var start = cursor;
            var shape = source.Indent(tokens[cursor].Line);
            if (!shape.Supported || (indentation is { } expected && shape.Width != expected))
            {
                cursor = SkipIsland(cursor, end);
                Omit(start, cursor, "verse.layout.unsupported", owner, true);
                continue;
            }
            if (Is(cursor, "using"))
                cursor = ReadImport(cursor, end, owner);
            else if (Is(cursor, "@") || Is(cursor, "("))
            {
                cursor = SkipIsland(cursor, end);
                Omit(start, cursor, "verse.syntax.unsupported", owner, true);
            }
            else if (owner?.Kind == "enum")
            {
                cursor = SkipIsland(cursor, end);
                // This profile neither indexes nor uses enum members as declarations.
                Omit(start, cursor, "verse.syntax.opaque", owner, false);
            }
            else
                cursor = ReadDeclaration(cursor, end, owner, depth);
            if (cursor <= start)
                throw new InvalidOperationException("Verse parser did not advance.");
            if (cursor < end && tokens[cursor].Line == tokens[cursor - 1].Line)
            {
                var next = LineEnd(cursor, end);
                Omit(cursor, next, "verse.syntax.unsupported", owner, true);
                cursor = next;
            }
        }
    }

    private int ReadImport(int start, int end, VerseDeclaration? owner)
    {
        var lineEnd = LineEnd(start, end);
        if (!Is(start + 1, "{") || start + 1 >= end)
        {
            Omit(start, lineEnd, "verse.syntax.unsupported", owner, true);
            return lineEnd;
        }
        var close = FindClose(start + 1, end, out var recovery);
        if (close < 0)
        {
            Omit(start, recovery, "verse.incomplete-header", owner, true);
            return recovery;
        }
        var path = source.Text[tokens[start + 1].Span.End..tokens[close].Span.Start].Trim();
        var trailing = close + 1 < end && tokens[close + 1].Line == tokens[close].Line;
        if (trailing || !ValidImportPath(path))
        {
            var next = trailing ? LineEnd(close + 1, end) : close + 1;
            Omit(start, next, "verse.syntax.unsupported", owner, true);
            return next;
        }
        var offset = tokens[start + 1].Span.End;
        while (offset < tokens[close].Span.Start && char.IsWhiteSpace(source.Text[offset]))
            offset++;
        var span = new VerseSpan(offset, offset + path.Length);
        source.Uses.Add(new("import", path, span, owner));
        source.Report("verse.import.unresolved", span);
        return close + 1;
    }

    private static bool ValidImportPath(string path)
    {
        if (path.Length < 2 || path.Length > VerseLimits.TokenCharacters || path[0] != '/')
            return false;
        return path[1..].Split('/').All(segment => segment.Length != 0 && segment is not "." and not ".." &&
            segment.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '_' or '-' or '.' or '@'));
    }

    private int ReadDeclaration(int start, int end, VerseDeclaration? owner, int depth)
    {
        var cursor = start;
        var mutable = Is(cursor, "var");
        if (mutable)
            cursor++;
        if (cursor >= end || !IsName(cursor))
            return Unsupported(start, end, owner);
        var nameToken = tokens[cursor++];
        var name = source.Slice(nameToken).ToString();
        var tags = ReadTags(ref cursor, end);

        if (cursor < end && Is(cursor, "(") && !mutable)
        {
            // The parameter list must begin on the written name's logical line.
            // A detached "(" is an interrupted declaration header and must not
            // receive the complete-header guarantee for an unadmitted continuation.
            if (tokens[cursor].Line != nameToken.Line)
                return Unsupported(start, end, owner);
            return ReadCallable(start, end, owner, cursor, nameToken, name, tags);
        }

        if (cursor < end && Is(cursor, ":=") && !mutable)
        {
            cursor++;
            var kind = cursor < end ? Text(cursor) : "";
            if (kind is "module" or "class" or "interface" or "struct" or "enum")
            {
                cursor++;
                tags.AddRange(ReadTags(ref cursor, end));
                return ReadContainer(start, end, owner, depth, cursor, nameToken, name, kind, tags);
            }
            if (kind is "type" or "tuple" or "array" or "map" or "?")
            {
                source.Declarations.Add(new VerseDeclaration("type-alias", name, nameToken.Span, owner, tags)
                { KeyEligible = false });
            }
            return Unsupported(start, end, owner);
        }

        if (cursor >= end || !Is(cursor++, ":") || cursor >= end ||
            tokens[cursor].Line != tokens[cursor - 1].Line)
            return Unsupported(start, end, owner);
        if (!ReadNameChain(ref cursor, end, out var type))
        {
            var next = SkipIsland(start, end);
            Omit(start, next, "verse.incomplete-header", owner, true);
            return next;
        }

        // A parametric definition or complex annotation is an opaque declaration region.
        if (cursor < end && tokens[cursor].Line == tokens[cursor - 1].Line && !Is(cursor, "="))
            return Unsupported(start, end, owner);
        var field = new VerseDeclaration("field", name, nameToken.Span, owner, tags)
        { Mutable = mutable, WrittenType = type.Written };
        source.Declarations.Add(field);
        AddTypeUse(type, field);
        if (cursor < end && Is(cursor, "="))
            return ReadBody(cursor, end, field);
        return cursor;
    }

    private int ReadContainer(int start, int end, VerseDeclaration? owner, int depth, int cursor,
        VerseToken nameToken, string name, string kind, List<string> tags)
    {
        if (cursor < end && Is(cursor, "("))
        {
            var close = FindClose(cursor, end, out var recovery);
            if (close < 0)
            {
                Omit(start, recovery, "verse.incomplete-header", owner, true);
                return recovery;
            }
            // Class bases are not authoritative. Other parameterized heads are out of scope.
            if (kind != "class")
                return Unsupported(start, end, owner);
            var index = cursor + 1;
            while (index < close)
            {
                if (!ReadNameChain(ref index, close, out _))
                    return Unsupported(start, end, owner);
                if (index < close && !Is(index++, ","))
                    return Unsupported(start, end, owner);
            }
            cursor = close + 1;
        }
        if (cursor >= end || (!Is(cursor, ":") && !Is(cursor, "{")))
            return Unsupported(start, end, owner);
        if (Is(cursor, ":") && cursor + 1 < end && tokens[cursor + 1].Line == tokens[cursor].Line)
            return Unsupported(start, end, owner);
        var declaration = new VerseDeclaration(kind, name, nameToken.Span, owner, tags);
        source.Declarations.Add(declaration);
        if (Is(cursor, "{"))
        {
            var close = FindClose(cursor, end, out var recovery);
            if (close < 0)
            {
                Omit(cursor, recovery, "verse.incomplete-body", declaration, true);
                source.UnknownScopes.Add(owner);
                return recovery;
            }
            ParseScope(cursor + 1, close, declaration, null, depth + 1);
            return close + 1;
        }
        var startBody = cursor + 1;
        var endBody = IndentedEnd(cursor, end);
        if (startBody == endBody)
            Omit(cursor, endBody, "verse.incomplete-body", declaration, true);
        else
            ParseScope(startBody, endBody, declaration, source.Indent(tokens[startBody].Line).Width, depth + 1);
        return endBody;
    }

    private int ReadCallable(int start, int end, VerseDeclaration? owner, int paren, VerseToken nameToken,
        string name, List<string> tags)
    {
        var close = FindClose(paren, end, out var recovery);
        if (close < 0)
        {
            Omit(start, recovery, "verse.incomplete-header", owner, true);
            return recovery;
        }
        var parameterTypes = new List<WrittenName>();
        var position = paren + 1;
        while (position < close)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var parameter = position;
            if (!IsName(position++) || position >= close || !Is(position++, ":") ||
                !ReadNameChain(ref position, close, out var type))
                return Unsupported(start, end, owner);
            if (!source.Indent(tokens[parameter].Line).Supported)
            {
                Omit(start, close + 1, "verse.layout.unsupported", owner, true);
                return SkipIsland(start, end);
            }
            parameterTypes.Add(type);
            if (position < close && !Is(position++, ","))
                return Unsupported(start, end, owner);
        }
        position = close + 1;
        tags.AddRange(ReadTags(ref position, end));
        if (position >= end || !Is(position++, ":") || !ReadNameChain(ref position, end, out var resultType))
            return Unsupported(start, end, owner);
        var body = position < end && Is(position, "=");
        if (!body && (owner?.Kind != "interface" ||
            (position < end && tokens[position].Line == tokens[position - 1].Line)))
            return Unsupported(start, end, owner);
        var writtenSignature = "(" + string.Join(",", parameterTypes.Select(item => item.Written)) + "):" + resultType.Written;
        if (writtenSignature.Length > 8192)
        {
            var next = SkipIsland(start, end);
            Omit(start, next, "verse.limit.syntax-region", owner, true);
            return next;
        }
        var declaration = new VerseDeclaration("callable", name, nameToken.Span, owner, tags)
        {
            WrittenType = resultType.Written,
            WrittenSignature = writtenSignature
        };
        source.Declarations.Add(declaration);
        foreach (var type in parameterTypes)
            AddTypeUse(type, declaration);
        AddTypeUse(resultType, declaration);
        return body ? ReadBody(position, end, declaration) : position;
    }

    private List<string> ReadTags(ref int index, int end)
    {
        var tags = new List<string>();
        while (tags.Count < 128 && index + 2 < end && Is(index, "<") && tokens[index + 1].Kind == VerseTokenKind.Identifier &&
            Is(index + 2, ">") && tokens[index].Line == tokens[index + 2].Line)
        {
            tags.Add(Text(index + 1));
            index += 3;
        }
        return tags;
    }

    private int ReadBody(int equals, int end, VerseDeclaration owner)
    {
        var start = equals + 1;
        if (start < end && Is(start, "{"))
        {
            var close = FindClose(start, end, out var recovery);
            if (close < 0)
            {
                Omit(start, recovery, "verse.incomplete-body", owner, false);
                source.UnknownScopes.Add(owner.Owner);
                return recovery;
            }
            ParseBody(start + 1, close, owner);
            return close + 1;
        }
        if (start < end && tokens[start].Line == tokens[equals].Line)
        {
            var next = StatementEnd(start, end);
            ParseBody(start, next, owner);
            return next;
        }
        var bodyEnd = IndentedEnd(equals, end);
        if (bodyEnd == start)
            Omit(equals, bodyEnd, "verse.incomplete-body", owner, false);
        else
            ParseBody(start, bodyEnd, owner);
        return bodyEnd;
    }

    private void ParseBody(int cursor, int end, VerseDeclaration owner)
    {
        var indentation = cursor < end ? source.Indent(tokens[cursor].Line).Width : 0;
        while (cursor < end)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var start = cursor;
            var shape = source.Indent(tokens[cursor].Line);
            if (!shape.Supported || shape.Width != indentation)
            {
                cursor = SkipIsland(cursor, end);
                Omit(start, cursor, "verse.layout.unsupported", owner, false);
                continue;
            }
            var stop = StatementEnd(cursor, end);
            var uses = new List<VerseUse>();
            if (ReadExpression(ref cursor, stop, owner, uses, 0) && cursor == stop)
                source.Uses.AddRange(uses);
            else
            {
                var opaqueEnd = Math.Max(stop, IndentedEnd(stop - 1, end));
                Omit(start, opaqueEnd, "verse.syntax.opaque", owner, false);
                stop = opaqueEnd;
            }
            cursor = stop;
        }
    }

    private bool ReadExpression(ref int cursor, int end, VerseDeclaration owner, List<VerseUse> uses, int depth)
    {
        if (cursor >= end || depth >= VerseLimits.Nesting)
            return false;
        if (tokens[cursor].Kind is VerseTokenKind.Integer or VerseTokenKind.String)
        {
            cursor++;
            return true;
        }
        if (!ReadNameChain(ref cursor, end, out var name))
            return false;
        if (cursor >= end || !Is(cursor, "("))
        {
            if (name.Qualifier is not null)
                uses.Add(new("member", name.Spelling, name.Span, owner, name.Qualifier));
            return true;
        }
        cursor++;
        while (cursor < end && !Is(cursor, ")"))
        {
            if (!ReadExpression(ref cursor, end, owner, uses, depth + 1))
                return false;
            if (cursor >= end)
                return false;
            if (Is(cursor, ")"))
                break;
            if (!Is(cursor++, ","))
                return false;
        }
        if (cursor >= end || !Is(cursor++, ")"))
            return false;
        uses.Add(new("invoke", name.Spelling, name.Span, owner, name.Qualifier));
        return true;
    }

    private readonly record struct WrittenName(string Written, string Spelling, VerseSpan Span, string? Qualifier);

    private bool ReadNameChain(ref int cursor, int end, out WrittenName name)
    {
        name = default;
        if (cursor >= end || !IsName(cursor))
            return false;
        var first = cursor++;
        var last = first;
        var written = Text(first);
        string? qualifier = null;
        while (cursor + 1 < end && Is(cursor, ".") && IsName(cursor + 1) &&
            tokens[cursor].Line == tokens[last].Line && tokens[cursor + 1].Line == tokens[last].Line)
        {
            qualifier = written;
            last = cursor + 1;
            written += "." + Text(last);
            cursor += 2;
            if (written.Length > VerseLimits.TokenCharacters)
                return false;
        }
        name = new(written, Text(last), tokens[last].Span, qualifier);
        return true;
    }

    private void AddTypeUse(WrittenName name, VerseDeclaration owner) =>
        source.Uses.Add(new("type", name.Spelling, name.Span, owner, name.Qualifier));

    private int Unsupported(int start, int end, VerseDeclaration? owner)
    {
        var next = SkipIsland(start, end);
        Omit(start, next, "verse.syntax.unsupported", owner, true);
        return next;
    }

    private void Omit(int start, int end, string code, VerseDeclaration? owner, bool unknownScope)
    {
        if (start < tokens.Count)
            source.Report(code, new(tokens[start].Span.Start, tokens[Math.Max(start, end - 1)].Span.End));
        if (unknownScope)
            source.UnknownScopes.Add(owner);
    }

    private int SkipIsland(int start, int end)
    {
        var statement = StatementEnd(start, end);
        return Math.Max(statement, IndentedEnd(statement - 1, end));
    }

    private int StatementEnd(int start, int end)
    {
        var cursor = start;
        var line = tokens[start].Line;
        while (cursor < end && tokens[cursor].Line == line)
        {
            if (Is(cursor, "(") || Is(cursor, "[") || Is(cursor, "{"))
            {
                var close = FindClose(cursor, end, out var recovery);
                if (close < 0)
                    return Math.Max(cursor + 1, recovery);
                line = tokens[close].Line;
                cursor = close + 1;
            }
            else
                cursor++;
        }
        return cursor;
    }

    private int LineEnd(int start, int end)
    {
        var cursor = start + 1;
        while (cursor < end && tokens[cursor].Line == tokens[start].Line)
        {
            if ((cursor & 255) == 0)
                cancellationToken.ThrowIfCancellationRequested();
            cursor++;
        }
        return cursor;
    }

    private int IndentedEnd(int marker, int end)
    {
        var start = marker + 1;
        var line = tokens[marker].Line;
        var indentation = source.Indent(line).Width;
        if (start >= end || tokens[start].Line == line)
            return start;
        var cursor = start;
        while (cursor < end && source.Indent(tokens[cursor].Line).Width > indentation)
        {
            cancellationToken.ThrowIfCancellationRequested();
            cursor = LineEnd(cursor, end);
        }
        return cursor;
    }

    private int FindClose(int start, int end, out int recovery)
    {
        Span<char> stack = stackalloc char[VerseLimits.Nesting];
        var count = 0;
        var opener = Text(start)[0];
        var originalLine = tokens[start].Line;
        var originalIndent = source.Indent(originalLine).Width;
        recovery = end;
        for (var i = start; i < end; i++)
        {
            if ((i & 255) == 0)
                cancellationToken.ThrowIfCancellationRequested();
            var atom = source.Slice(tokens[i]);
            var ch = atom.Length == 1 ? atom[0] : '\0';
            // A continuation can close at the owning indent, but an independent
            // sibling there is a trusted recovery boundary for parentheses/brackets.
            if (opener != '{' && i > start && tokens[i].Line != originalLine &&
                source.Indent(tokens[i].Line).Width <= originalIndent &&
                (i == start + 1 || tokens[i - 1].Line < tokens[i].Line) &&
                ch is not ')' and not ']')
            {
                recovery = i;
                return -1;
            }
            if (ch is '(' or '[' or '{')
            {
                if (count == stack.Length)
                {
                    source.Report("verse.limit.syntax-region", new(tokens[start].Span.Start, tokens[i].Span.End));
                    return -1;
                }
                stack[count++] = ch switch { '(' => ')', '[' => ']', _ => '}' };
            }
            else if (ch is ')' or ']' or '}')
            {
                if (count == 0 || stack[--count] != ch)
                {
                    // Continuing after a crossed delimiter could promote a body
                    // token as a sibling. This region has no reliable closing bound.
                    return -1;
                }
                if (count == 0)
                {
                    recovery = i + 1;
                    return i;
                }
            }
        }
        return -1;
    }

    private bool IsName(int cursor) => tokens[cursor].Kind == VerseTokenKind.Identifier && !Control.Contains(Text(cursor));
    private bool Is(int cursor, string text) => cursor < tokens.Count && source.Slice(tokens[cursor]).SequenceEqual(text);
    private string Text(int cursor) => source.Slice(tokens[cursor]).ToString();
}
