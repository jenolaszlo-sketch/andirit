using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;

namespace Andirit;

/// <summary>
/// C15INT-01 S4 candidate seam: the smallest explicit target-compilation-context
/// reference-resolution boundary. Reference resolution is NOT dependency
/// acquisition, project evaluation, or runtime assembly loading; target reference
/// assemblies are never loaded into the host execution runtime.
///
/// Modes (visible via warning codes; never silently mixed):
/// - Legacy host TPA (default): unchanged predecessor behavior, reported as
///   csharp.reference-mode.host-tpa-legacy. Capability-limited: the binding
///   universe is the host runtime and carries no target-correctness claim.
/// - Explicit target: a preapproved inert manifest (file names + SHA-256) bound to
///   an admitted reference-pack directory. Fail-closed: missing/stale/conflicting/
///   untrusted inputs produce a bounded rejection and an incomplete universe;
///   there is NO silent host-TPA fallback in this mode.
///
/// Trust profile: preapproved immutable fixture contexts only (this commission's
/// qualified trust profile). Externally evaluated manifests (FSMPQ Strategy B
/// consumer delta) are HOLD pending separate policy qualification; nothing here
/// evaluates project files, runs restore, or activates analyzers/generators.
/// </summary>
internal static class TargetReferenceContext
{
    public const string ModeSettingKey = "andirit.referenceMode";
    public const string ManifestSettingKey = "andirit.targetReferenceManifestPath";
    public const string PackDirSettingKey = "andirit.targetReferencePackDir";
    public const string ExplicitMode = "explicit-target";

    public const string LegacyWarningCode = "csharp.reference-mode.host-tpa-legacy";
    public const string ExplicitWarningCode = "csharp.reference-mode.explicit-target";

    internal sealed record Resolution(
        IReadOnlyList<VerifiedMetadataReference> References,
        string ModeWarningCode,
        string? Rejection,
        string? ManifestDigest,
        string? TargetFramework);

    public static Resolution Resolve(
        IReadOnlyDictionary<string, string> settings,
        IReadOnlyList<VerifiedMetadataReference> legacyReferences)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(legacyReferences);

        var mode = settings.TryGetValue(ModeSettingKey, out var declared) ? declared : string.Empty;
        if (!string.Equals(mode, ExplicitMode, StringComparison.Ordinal))
        {
            return new Resolution(legacyReferences, LegacyWarningCode, null, null, null);
        }

        if (!settings.TryGetValue(ManifestSettingKey, out var manifestPath) ||
            string.IsNullOrWhiteSpace(manifestPath))
        {
            return new Resolution(
                Array.Empty<VerifiedMetadataReference>(), ExplicitWarningCode,
                "ExplicitTargetReferenceInvalid:manifest-path-missing", null, null);
        }

        if (!settings.TryGetValue(PackDirSettingKey, out var packDir) ||
            string.IsNullOrWhiteSpace(packDir) || !Directory.Exists(packDir))
        {
            return new Resolution(
                Array.Empty<VerifiedMetadataReference>(), ExplicitWarningCode,
                "ExplicitTargetReferenceInvalid:pack-directory-missing", null, null);
        }

        string manifestDigest;
        JsonDocument document;
        try
        {
            var bytes = File.ReadAllBytes(manifestPath);
            // Provenance digest binds the on-disk bytes exactly as they exist.
            manifestDigest = Convert.ToHexStringLower(SHA256.HashData(bytes));
            // Tolerate a UTF-8 BOM from inert manifest producers (the digest above
            // still covers the original bytes); the BOM is not JSON content.
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                var trimmed = new byte[bytes.Length - 3];
                Array.Copy(bytes, 3, trimmed, 0, trimmed.Length);
                bytes = trimmed;
            }
            document = JsonDocument.Parse(bytes);
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            return new Resolution(
                Array.Empty<VerifiedMetadataReference>(), ExplicitWarningCode,
                "ExplicitTargetReferenceInvalid:manifest-unreadable", null, null);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("entries", out var entries) ||
                entries.ValueKind != JsonValueKind.Array ||
                !root.TryGetProperty("targetFramework", out var tf) ||
                tf.ValueKind != JsonValueKind.String)
            {
                return new Resolution(
                    Array.Empty<VerifiedMetadataReference>(), ExplicitWarningCode,
                    "ExplicitTargetReferenceInvalid:manifest-shape", manifestDigest, null);
            }

            var targetFramework = tf.GetString()!;
            var byName = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in entries.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Object ||
                    !entry.TryGetProperty("file", out var fileElement) || fileElement.ValueKind != JsonValueKind.String ||
                    !entry.TryGetProperty("sha256", out var hashElement) || hashElement.ValueKind != JsonValueKind.String)
                {
                    return new Resolution(
                        Array.Empty<VerifiedMetadataReference>(), ExplicitWarningCode,
                        "ExplicitTargetReferenceInvalid:entry-shape", manifestDigest, targetFramework);
                }

                var name = fileElement.GetString()!;
                var digest = hashElement.GetString()!;
                if (string.IsNullOrWhiteSpace(name) || digest.Length != 64)
                {
                    return new Resolution(
                        Array.Empty<VerifiedMetadataReference>(), ExplicitWarningCode,
                        "ExplicitTargetReferenceInvalid:entry-shape", manifestDigest, targetFramework);
                }

                if (byName.TryGetValue(name, out var existing))
                {
                    if (!string.Equals(existing, digest, StringComparison.OrdinalIgnoreCase))
                    {
                        // Same identity, different bytes: never silently picked or deduped.
                        return new Resolution(
                            Array.Empty<VerifiedMetadataReference>(), ExplicitWarningCode,
                            "ExplicitTargetReferenceConflict:identity-with-different-bytes", manifestDigest, targetFramework);
                    }

                    // Byte-identical duplicate of the same logical reference: deterministic
                    // normalization (single entry; ordinal ordering applied below).
                    continue;
                }

                byName.Add(name, digest);
            }

            var references = new List<VerifiedMetadataReference>(byName.Count);
            foreach (var name in byName.Keys.OrderBy(x => x, StringComparer.Ordinal))
            {
                var expected = byName[name];
                var path = Path.Combine(packDir, name);
                if (!File.Exists(path))
                {
                    return new Resolution(
                        Array.Empty<VerifiedMetadataReference>(), ExplicitWarningCode,
                        "ExplicitTargetReferenceInvalid:entry-file-missing", manifestDigest, targetFramework);
                }

                var actual = Convert.ToHexStringLower(SHA256.HashData(File.OpenRead(path)));
                if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                {
                    // Stale digest / changed artifact bytes: conservative rejection.
                    return new Resolution(
                        Array.Empty<VerifiedMetadataReference>(), ExplicitWarningCode,
                        "ExplicitTargetReferenceInvalid:entry-digest-mismatch", manifestDigest, targetFramework);
                }

                try
                {
                    references.Add(VerifiedMetadataReference.Capture(path));
                }
                catch (Exception exception) when (exception is InvalidDataException or BadImageFormatException)
                {
                    return new Resolution(
                        Array.Empty<VerifiedMetadataReference>(), ExplicitWarningCode,
                        "ExplicitTargetReferenceInvalid:entry-capture-failed", manifestDigest, targetFramework);
                }
            }

            return new Resolution(
                references.ToImmutableArray(), ExplicitWarningCode, null, manifestDigest, targetFramework);
        }
    }
}
