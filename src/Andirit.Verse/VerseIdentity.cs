using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Andirit.Verse;

internal static class VerseIdentity
{
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    public static string Key(string domain, params string[] fields)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Append(hash, domain);
        foreach (var field in fields)
            Append(hash, field);
        return domain + ":" + Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    private static void Append(IncrementalHash hash, string value)
    {
        var bytes = Utf8.GetBytes(value);
        Span<byte> size = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(size, (uint)bytes.Length);
        hash.AppendData(size);
        hash.AppendData(bytes);
    }

    public static string[] Owners(VerseDeclaration? owner)
    {
        var segments = new Stack<string>();
        while (owner is not null)
        {
            segments.Push(owner.Kind + ":" + owner.Name);
            owner = owner.Owner;
        }
        return segments.ToArray();
    }

    public static string Scope(string repo, string module, VerseDeclaration? owner)
    {
        var owners = Owners(owner);
        return Key("verse-scope-v1", [repo, module, Number(owners.Length), .. owners]);
    }

    public static CodeSymbolId Symbol(string repo, string module, VerseDeclaration declaration)
    {
        var owners = Owners(declaration.Owner);
        return new(Key("verse-symbol-v1",
            [repo, module, Number(owners.Length), .. owners, declaration.Kind, declaration.Name]));
    }

    public static string Site(string repo, string path, string written, string role, VerseSpan span) =>
        Key("verse-site-v1", repo, path, written, role, Number(span.Start), Number(span.End));
}
