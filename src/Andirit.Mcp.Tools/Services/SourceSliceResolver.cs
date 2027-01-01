namespace Andirit.Mcp.Tools.Services;

using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;

/// <summary>Supported source-slice verification statuses.</summary>
internal enum SourceFileStatus
{
    Verified,
    ContentMismatch,
    Missing,
    UnsupportedLocator,
    UnsupportedSourceIdentity,
    UnsupportedEncoding,
    DeniedPath,
    FileTooLarge,
    BudgetExhausted,
    ReadFailed,
}

/// <summary>One decoded source line's content range, excluding its line break.</summary>
internal readonly record struct SourceLine(int Start, int End);

/// <summary>Result of one bounded, containment-checked, identity-verified source read.</summary>
internal sealed record SourceFileReadResult(
    SourceFileStatus Status,
    string? Reason,
    int BytesRead,
    string? Text,
    string? Encoding,
    string? ContentHash,
    IReadOnlyList<SourceLine>? Lines)
{
    public static SourceFileReadResult Failure(SourceFileStatus status, string reason, int bytesRead = 0) =>
        new(status, reason, bytesRead, null, null, null, null);
}

/// <summary>Result of converting a one-based line/column location to UTF-16 offsets.</summary>
internal sealed record SourceSpanMapping(
    bool Valid,
    string? Reason,
    int StartOffset,
    int EndOffset,
    int StartLine,
    int StartColumn,
    int EndLine,
    int EndColumn,
    bool Expanded);

/// <summary>
/// Bounded local source resolver for the opt-in composite context capability.
/// Reads only repository-contained C# source files from a registered repository,
/// verifies raw-byte SHA-256 identity against the publication manifest, decodes
/// using the accepted encoding contract, and maps Roslyn-compatible UTF-16 line/
/// column spans. Graph data, source paths and file contents are untrusted.
/// </summary>
internal static class SourceSliceResolver
{
    internal const string CoordinateSystem = "utf16-1-based-lines-columns-end-exclusive";
    internal const string SupportedLanguage = "csharp";
    internal const string SupportedCSharpPluginId = "penghou.hetu.csharp";
    internal const string SupportedExtension = ".cs";

    private static readonly HashSet<string> ReservedDeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>
    /// Reads one file under <paramref name="root"/> exactly once into a bounded
    /// buffer, verifies containment before and after opening the handle, hashes
    /// and decodes that same buffer, and returns the decoded text and line map.
    /// </summary>
    internal static async ValueTask<SourceFileReadResult> ReadVerifiedFileAsync(
        string root,
        string path,
        string language,
        string pluginId,
        string expectedSourceHash,
        int perFileLimit,
        int totalRemainingBytes,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!string.Equals(language, SupportedLanguage, StringComparison.Ordinal) ||
            !string.Equals(pluginId, SupportedCSharpPluginId, StringComparison.Ordinal))
        {
            return SourceFileReadResult.Failure(SourceFileStatus.UnsupportedLocator, "unsupported_locator");
        }

        if (!TryValidateRelativePath(path, out var segments, out var pathReason))
            return SourceFileReadResult.Failure(SourceFileStatus.DeniedPath, pathReason);

        if (!path.EndsWith(SupportedExtension, StringComparison.OrdinalIgnoreCase))
            return SourceFileReadResult.Failure(SourceFileStatus.UnsupportedLocator, "unsupported_source_extension");

        if (string.IsNullOrWhiteSpace(expectedSourceHash) ||
            !expectedSourceHash.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ||
            expectedSourceHash.Length != "sha256:".Length + 64)
        {
            return SourceFileReadResult.Failure(SourceFileStatus.UnsupportedSourceIdentity, "unsupported_source_hash");
        }

        if (perFileLimit < 1 || totalRemainingBytes < 1)
            return SourceFileReadResult.Failure(SourceFileStatus.BudgetExhausted, "read_budget_exhausted");

        string rootFull;
        try
        {
            rootFull = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return SourceFileReadResult.Failure(SourceFileStatus.DeniedPath, "invalid_repository_root");
        }

        if (string.IsNullOrEmpty(rootFull) || !Directory.Exists(rootFull))
            return SourceFileReadResult.Failure(SourceFileStatus.Missing, "repository_root_missing");

        string expectedFull;
        try
        {
            expectedFull = Path.GetFullPath(Path.Combine(
                rootFull,
                string.Join(Path.DirectorySeparatorChar, segments)));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return SourceFileReadResult.Failure(SourceFileStatus.DeniedPath, "invalid_relative_path");
        }

        if (!IsContained(rootFull, expectedFull))
            return SourceFileReadResult.Failure(SourceFileStatus.DeniedPath, "path_outside_root");

        if (!TryCheckSegments(rootFull, segments, out var segmentStatus, out var segmentReason))
            return SourceFileReadResult.Failure(segmentStatus, segmentReason);

        SafeFileHandle handle;
        try
        {
            // FileShare.Read denies concurrent writers/deleters on Windows while
            // the handle is open, and the handle is the exact object read below.
            handle = File.OpenHandle(
                expectedFull,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                FileOptions.None);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return SourceFileReadResult.Failure(SourceFileStatus.Missing, "file_missing");
        }
        catch (UnauthorizedAccessException)
        {
            return SourceFileReadResult.Failure(SourceFileStatus.DeniedPath, "access_denied");
        }
        catch (IOException)
        {
            return SourceFileReadResult.Failure(SourceFileStatus.ReadFailed, "open_failed");
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
        {
            return SourceFileReadResult.Failure(SourceFileStatus.DeniedPath, "invalid_path");
        }

        using (handle)
        {
            if (!TryResolveOpenedPath(handle, out var finalPath))
                return SourceFileReadResult.Failure(SourceFileStatus.DeniedPath, "opened_path_unverifiable");

            string finalFull;
            try
            {
                finalFull = Path.GetFullPath(finalPath);
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return SourceFileReadResult.Failure(SourceFileStatus.DeniedPath, "opened_path_invalid");
            }

            // The opened-handle final path is authoritative and fully resolves
            // symlink components. Canonicalize the expected root and path through
            // the same resolution so a legitimately symlinked repository root
            // (for example macOS /var -> /private/var) is not falsely denied,
            // while an opened path that escapes the canonical root (a swapped
            // symlink component or an external target) remains rejected. Fail
            // closed when canonicalization is not possible.
            string canonicalRoot;
            string canonicalExpected;
            try
            {
                canonicalRoot = ResolveRealPath(rootFull);
                canonicalExpected = ResolveRealPath(expectedFull);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException
                    or ArgumentException or NotSupportedException)
            {
                return SourceFileReadResult.Failure(SourceFileStatus.DeniedPath, "root_path_unverifiable");
            }

            if (!IsContained(canonicalRoot, finalFull) || !IsSamePath(finalFull, canonicalExpected))
                return SourceFileReadResult.Failure(SourceFileStatus.DeniedPath, "containment_final_path_mismatch");

            // Re-check the lexical path after acquiring the handle to narrow the
            // path-substitution window; the opened-handle final path above is the
            // authoritative containment check.
            if (!TryCheckSegments(rootFull, segments, out var recheckStatus, out var recheckReason))
                return SourceFileReadResult.Failure(recheckStatus, recheckReason);

            int allowed = Math.Min(perFileLimit, totalRemainingBytes);
            byte[] buffer = new byte[checked(allowed + 1)];
            int bytesRead = 0;
            try
            {
                while (bytesRead < buffer.Length)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    int read = RandomAccess.Read(
                        handle,
                        buffer.AsSpan(bytesRead, buffer.Length - bytesRead),
                        bytesRead);
                    if (read == 0)
                        break;
                    bytesRead += read;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (IOException)
            {
                return SourceFileReadResult.Failure(SourceFileStatus.ReadFailed, "read_failed", bytesRead);
            }
            catch (UnauthorizedAccessException)
            {
                return SourceFileReadResult.Failure(SourceFileStatus.DeniedPath, "read_denied", bytesRead);
            }

            if (bytesRead > perFileLimit)
                return SourceFileReadResult.Failure(SourceFileStatus.FileTooLarge, "file_byte_limit_exceeded", bytesRead);
            if (bytesRead > totalRemainingBytes)
                return SourceFileReadResult.Failure(SourceFileStatus.BudgetExhausted, "total_read_byte_limit_exceeded", bytesRead);

            var hash = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(buffer.AsSpan(0, bytesRead)));
            if (!string.Equals(hash, expectedSourceHash, StringComparison.OrdinalIgnoreCase))
                return SourceFileReadResult.Failure(SourceFileStatus.ContentMismatch, "content_hash_mismatch", bytesRead);

            if (!TryDecode(buffer.AsSpan(0, bytesRead), out var text, out var encoding, out var decodeReason))
                return SourceFileReadResult.Failure(SourceFileStatus.UnsupportedEncoding, decodeReason, bytesRead);

            var lines = BuildLines(text);
            return new SourceFileReadResult(
                SourceFileStatus.Verified,
                null,
                bytesRead,
                text,
                encoding,
                hash,
                lines);
        }
    }

    /// <summary>Converts a one-based, end-exclusive line/column range to UTF-16 offsets.</summary>
    internal static SourceSpanMapping MapSpan(
        string text,
        IReadOnlyList<SourceLine> lines,
        CodeLocation location,
        int neighbourLines)
    {
        if (location.StartLine < 1 || location.EndLine < 1 ||
            location.StartLine > lines.Count || location.EndLine > lines.Count ||
            location.EndLine < location.StartLine || location.StartColumn < 1 || location.EndColumn < 1)
        {
            return InvalidSpan("locator_line_out_of_range");
        }

        var startLine = lines[location.StartLine - 1];
        var endLine = lines[location.EndLine - 1];
        if (location.StartColumn > (startLine.End - startLine.Start) + 1 ||
            location.EndColumn > (endLine.End - endLine.Start) + 1)
        {
            return InvalidSpan("locator_column_out_of_range");
        }

        int startOffset = startLine.Start + location.StartColumn - 1;
        int endOffset = endLine.Start + location.EndColumn - 1;
        if (startOffset > endOffset ||
            !IsCharBoundary(text, startOffset) ||
            !IsCharBoundary(text, endOffset))
        {
            return InvalidSpan("locator_invalid_boundary");
        }

        if (neighbourLines <= 0)
        {
            return new SourceSpanMapping(
                true,
                null,
                startOffset,
                endOffset,
                location.StartLine,
                location.StartColumn,
                location.EndLine,
                location.EndColumn,
                false);
        }

        int expandedStartLine = Math.Max(1, location.StartLine - neighbourLines);
        int expandedEndLine = Math.Min(lines.Count, location.EndLine + neighbourLines);
        var expandedStart = lines[expandedStartLine - 1];
        var expandedEnd = lines[expandedEndLine - 1];
        int expandedStartOffset = expandedStart.Start;
        int expandedEndOffset = expandedEnd.End;
        if (!IsCharBoundary(text, expandedStartOffset) || !IsCharBoundary(text, expandedEndOffset))
            return InvalidSpan("expanded_locator_invalid_boundary");

        return new SourceSpanMapping(
            true,
            null,
            expandedStartOffset,
            expandedEndOffset,
            expandedStartLine,
            1,
            expandedEndLine,
            (expandedEnd.End - expandedEnd.Start) + 1,
            true);
    }

    private static SourceSpanMapping InvalidSpan(string reason) =>
        new(false, reason, 0, 0, 0, 0, 0, 0, false);

    internal static bool TryValidateRelativePath(
        string path,
        out string[] segments,
        out string reason)
    {
        segments = [];
        reason = "invalid_relative_path";
        if (string.IsNullOrWhiteSpace(path) || path.Length > 4096)
            return false;
        if (path.Any(char.IsControl) || path.Contains('\0'))
        {
            reason = "control_character";
            return false;
        }
        if (path.Contains('\\') || path.Contains(':') ||
            path.StartsWith('/') || Path.IsPathRooted(path))
        {
            reason = "rooted_or_disallowed_path";
            return false;
        }

        var raw = path.Split('/');
        if (raw.Length == 0)
            return false;
        var result = new List<string>(raw.Length);
        foreach (var segment in raw)
        {
            if (segment.Length == 0 || segment is "." or "..")
            {
                reason = "path_traversal_or_empty_segment";
                return false;
            }
            if (segment.EndsWith('.') || segment.EndsWith(' ') ||
                segment.IndexOfAny(['*', '?', '<', '>', '|', '"']) >= 0)
            {
                reason = "disallowed_segment";
                return false;
            }
            var baseName = segment.Split('.', 2)[0];
            if (ReservedDeviceNames.Contains(baseName))
            {
                reason = "reserved_device_name";
                return false;
            }
            result.Add(segment);
        }

        segments = result.ToArray();
        reason = string.Empty;
        return true;
    }

    private static bool IsContained(string rootFull, string candidateFull)
    {
        var relative = Path.GetRelativePath(rootFull, candidateFull);
        return relative != ".." &&
               !relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) &&
               !Path.IsPathRooted(relative);
    }

    private static StringComparison PathComparison =>
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

    private static bool IsSamePath(string left, string right) =>
        string.Equals(
            Path.TrimEndingDirectorySeparator(left),
            Path.TrimEndingDirectorySeparator(right),
            PathComparison);

    /// <summary>
    /// Bounded physical link substitutions for <see cref="ResolveRealPath"/>. A
    /// legitimate chain is short (typically one alias plus a few nesting levels);
    /// exceeding the bound means a pathological expansion or an unresolved cycle,
    /// which fails closed rather than hanging or accepting lexical input.
    /// </summary>
    private const int MaxPhysicalLinkSubstitutions = 16;

    /// <summary>
    /// Resolves every symlink component of an absolute path to its final physical
    /// target (Unix symlinks such as macOS /var -> /private/var, Windows junctions
    /// and symlinks) so a fully resolved opened-handle path can be compared against
    /// the repository root and expected file even when they are reached through
    /// symlinked path components. When a component is a link, its target is
    /// substituted and the ENTIRE resulting path is re-walked from the beginning,
    /// so a link target that itself traverses further alias components (for example
    /// a target recorded under the macOS /var alias) is canonicalized as well;
    /// earlier components are never skipped after an absolute target substitution.
    /// Non-link components are preserved unchanged. Repeated path states (cycles)
    /// and exhausted bounded expansion throw, and the caller fails closed.
    /// </summary>
    private static string ResolveRealPath(string fullPath)
    {
        var candidate = Path.TrimEndingDirectorySeparator(fullPath);
        var seen = new HashSet<string>(StringComparer.Ordinal) { candidate };
        int substitutions = 0;

        while (true)
        {
            var root = Path.GetPathRoot(candidate) ?? candidate;
            var segments = candidate[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);

            var current = root;
            bool substituted = false;
            for (int index = 0; index < segments.Length; index++)
            {
                var next = Path.Combine(current, segments[index]);
                string? target = null;
                try
                {
                    // One hop only; the outer loop re-walks the substituted target
                    // so multi-level chains, relative targets and nested aliases are
                    // all resolved under a single shared, finite expansion guard.
                    if (Directory.Exists(next))
                    {
                        target = Directory.ResolveLinkTarget(next, returnFinalTarget: false)?.FullName;
                    }
                    else if (File.Exists(next))
                    {
                        target = File.ResolveLinkTarget(next, returnFinalTarget: false)?.FullName;
                    }
                }
                catch (Exception exception) when (
                    exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                {
                    // A component whose link target cannot be resolved here keeps
                    // its lexical form. The authoritative post-open comparison then
                    // fails closed for a genuinely symlinked root (the resolved
                    // opened-handle path no longer matches the lexical expectation)
                    // instead of assuming anything about the unresolved component.
                    target = null;
                }

                if (target is null)
                {
                    current = next;
                    continue;
                }

                // Link targets are frequently relative to the containing directory;
                // combine them before re-walking so the remaining suffix order is
                // preserved exactly.
                if (!Path.IsPathRooted(target))
                {
                    target = Path.Combine(Path.GetDirectoryName(next) ?? root, target);
                }

                if (++substitutions > MaxPhysicalLinkSubstitutions)
                {
                    throw new IOException(
                        $"physical link resolution exceeded the bounded expansion guard ({MaxPhysicalLinkSubstitutions} substitutions)");
                }

                int remainder = segments.Length - index - 1;
                var nextCandidate = remainder == 0
                    ? target
                    : Path.Combine(target, string.Join(Path.DirectorySeparatorChar, segments[(index + 1)..]));
                nextCandidate = Path.TrimEndingDirectorySeparator(nextCandidate);
                if (!seen.Add(nextCandidate))
                {
                    throw new IOException("physical link resolution detected a repeated path state (cycle)");
                }

                candidate = nextCandidate;
                substituted = true;
                break;
            }

            if (!substituted)
            {
                return current;
            }
        }
    }

    private static bool TryCheckSegments(
        string rootFull,
        IReadOnlyList<string> segments,
        out SourceFileStatus status,
        out string reason)
    {
        status = SourceFileStatus.Missing;
        reason = "file_missing";
        string current = rootFull;
        for (int index = 0; index < segments.Count; index++)
        {
            current = Path.Combine(current, segments[index]);
            FileAttributes attributes;
            try
            {
                attributes = File.GetAttributes(current);
            }
            catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
            {
                status = SourceFileStatus.Missing;
                reason = "file_missing";
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                status = SourceFileStatus.DeniedPath;
                reason = "access_denied";
                return false;
            }
            catch (IOException)
            {
                status = SourceFileStatus.ReadFailed;
                reason = "attribute_check_failed";
                return false;
            }

            if (attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                status = SourceFileStatus.DeniedPath;
                reason = "reparse_point_rejected";
                return false;
            }

            bool isLast = index == segments.Count - 1;
            bool isDirectory = attributes.HasFlag(FileAttributes.Directory);
            if (isLast && isDirectory)
            {
                status = SourceFileStatus.DeniedPath;
                reason = "target_is_directory";
                return false;
            }
            if (!isLast && !isDirectory)
            {
                status = SourceFileStatus.Missing;
                reason = "file_missing";
                return false;
            }
        }

        return true;
    }

    private static bool TryResolveOpenedPath(SafeFileHandle handle, out string finalPath)
    {
        finalPath = string.Empty;
        if (OperatingSystem.IsWindows())
        {
            return TryGetWindowsFinalPath(handle, out finalPath);
        }
        if (OperatingSystem.IsLinux())
        {
            try
            {
                var fd = handle.DangerousGetHandle().ToInt64();
                var link = File.ResolveLinkTarget($"/proc/self/fd/{fd}", returnFinalTarget: true);
                if (link is null || string.IsNullOrWhiteSpace(link.FullName))
                    return false;
                finalPath = link.FullName;
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return false;
            }
        }
        if (OperatingSystem.IsMacOS())
        {
            return TryGetMacOpenedPath(handle, out finalPath);
        }

        // Unsupported platform: fail closed rather than assuming lexical containment.
        return false;
    }

    private static bool TryGetMacOpenedPath(SafeFileHandle handle, out string finalPath)
    {
        finalPath = string.Empty;
        try
        {
            // libproc proc_pidfdinfo(PROC_PIDFDVNODEPATHINFO) reports the vnode path
            // of an open file descriptor (the same kernel path resolution as the
            // Windows final path and the Linux /proc/self/fd target). It is a
            // fixed-signature C function. fcntl(F_GETPATH) is deliberately not used:
            // fcntl is variadic and the Apple arm64 ABI passes variadic arguments on
            // the stack, so a fixed-signature P/Invoke passes the output buffer in a
            // register the callee never reads; the callee then writes up to
            // MAXPATHLEN bytes through an arbitrary stack slot (wrong path or memory
            // corruption). See the A4 cause-to-fix evidence.
            var buffer = new byte[MacVnodePathInfoSize];
            int fd = handle.DangerousGetHandle().ToInt32();
            int written = ProcPidFdInfo(
                Environment.ProcessId,
                fd,
                MacProcPidFdVnodePathInfo,
                buffer,
                buffer.Length);
            if (written != MacVnodePathInfoSize)
                return false;
            if (!TryExtractMacVnodePath(buffer, out var macosPath))
                return false;
            finalPath = macosPath;
            return true;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or ArgumentException
                or DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    /// <summary>
    /// Extracts the NUL-terminated absolute path from a libproc
    /// <c>struct vnode_fdinfowithpath</c> (1200 bytes: 24-byte
    /// <c>proc_fileinfo</c> + 152-byte <c>vnode_info</c> + 1024-byte
    /// <c>vip_path</c> at offset 176). Any malformed, non-absolute, empty or
    /// non-UTF-8 payload fails closed.
    /// </summary>
    internal static bool TryExtractMacVnodePath(byte[]? buffer, out string path)
    {
        path = string.Empty;
        if (buffer is null || buffer.Length != MacVnodePathInfoSize)
            return false;
        int start = MacVnodePathOffset;
        int end = Array.IndexOf<byte>(buffer, (byte)0, start, MacPathMax);
        if (end <= start || buffer[start] != (byte)'/')
            return false;
        try
        {
            var candidate = new UTF8Encoding(false, true).GetString(buffer, start, end - start);
            if (candidate.Length == 0 || candidate[0] != '/')
                return false;
            path = candidate;
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    private static bool TryGetWindowsFinalPath(SafeFileHandle handle, out string finalPath)
    {
        finalPath = string.Empty;
        try
        {
            uint required = GetFinalPathNameByHandleW(handle, null, 0, 0);
            if (required == 0 || required > 32768)
                return false;
            var buffer = new char[required + 1];
            uint written = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Length, 0);
            if (written == 0 || written >= buffer.Length)
                return false;
            var value = new string(buffer, 0, (int)written);
            if (value.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase))
            {
                value = @"\\" + value[8..];
            }
            else if (value.StartsWith(@"\\?\", StringComparison.Ordinal))
            {
                value = value[4..];
            }
            finalPath = value;
            return true;
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(
        SafeFileHandle hFile,
        [Out] char[]? lpszFilePath,
        uint cchFilePath,
        uint dwFlags);

    // macOS libproc PROC_PIDFDVNODEPATHINFO. struct vnode_fdinfowithpath is
    // 1200 bytes on supported macOS releases (proc_info.h; ABI-stable since
    // 10.5) with vip_path (MAXPATHLEN = 1024) at offset 176.
    private const int MacProcPidFdVnodePathInfo = 2;
    private const int MacVnodePathInfoSize = 1200;
    private const int MacVnodePathOffset = 176;
    private const int MacPathMax = 1024;

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "proc_pidfdinfo", SetLastError = true)]
    private static extern int ProcPidFdInfo(
        int pid,
        int fd,
        int flavor,
        [Out] byte[] buffer,
        int bufferSize);

    private static bool TryDecode(
        ReadOnlySpan<byte> bytes,
        out string text,
        out string encodingName,
        out string reason)
    {
        text = string.Empty;
        encodingName = string.Empty;
        reason = string.Empty;

        Encoding encoding = new UTF8Encoding(false, true);
        int skip = 0;
        if (bytes.Length >= 4 && bytes[0] == 0xff && bytes[1] == 0xfe && bytes[2] == 0 && bytes[3] == 0)
        {
            encoding = new UTF32Encoding(false, true, true);
            skip = 4;
            encodingName = "utf-32:bom";
        }
        else if (bytes.Length >= 4 && bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 0xfe && bytes[3] == 0xff)
        {
            encoding = new UTF32Encoding(true, true, true);
            skip = 4;
            encodingName = "utf-32BE:bom";
        }
        else if (bytes.Length >= 2 && bytes[0] == 0xff && bytes[1] == 0xfe)
        {
            encoding = new UnicodeEncoding(false, true, true);
            skip = 2;
            encodingName = "utf-16:bom";
        }
        else if (bytes.Length >= 2 && bytes[0] == 0xfe && bytes[1] == 0xff)
        {
            encoding = new UnicodeEncoding(true, true, true);
            skip = 2;
            encodingName = "utf-16BE:bom";
        }
        else if (bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf)
        {
            skip = 3;
            encodingName = "utf-8:bom";
        }
        else
        {
            encodingName = "utf-8:no-bom";
        }

        try
        {
            text = encoding.GetString(bytes[skip..]);
            if (skip == 0 && text.Contains('\0'))
            {
                reason = "ambiguous_bomless_encoding";
                text = string.Empty;
                return false;
            }
        }
        catch (DecoderFallbackException)
        {
            reason = "invalid_encoding";
            text = string.Empty;
            return false;
        }

        return true;
    }

    /// <summary>
    /// Builds the exact Roslyn SourceText line map: CRLF, CR, LF, NEL (U+0085),
    /// LS (U+2028) and PS (U+2029) delimit lines; line content excludes breaks;
    /// a trailing break yields a final empty line.
    /// </summary>
    internal static IReadOnlyList<SourceLine> BuildLines(string text)
    {
        var lines = new List<SourceLine>();
        int lineStart = 0;
        for (int index = 0; index < text.Length;)
        {
            char c = text[index];
            if (c == '\r')
            {
                int length = index + 1 < text.Length && text[index + 1] == '\n' ? 2 : 1;
                lines.Add(new SourceLine(lineStart, index));
                index += length;
                lineStart = index;
            }
            else if (c is '\n' or '\u0085' or '\u2028' or '\u2029')
            {
                lines.Add(new SourceLine(lineStart, index));
                index++;
                lineStart = index;
            }
            else
            {
                index++;
            }
        }
        lines.Add(new SourceLine(lineStart, text.Length));
        return lines;
    }

    private static bool IsCharBoundary(string text, int offset)
    {
        if (offset < 0 || offset > text.Length)
            return false;
        if (offset > 0 && offset < text.Length &&
            char.IsHighSurrogate(text[offset - 1]) &&
            char.IsLowSurrogate(text[offset]))
        {
            return false;
        }
        return true;
    }
}
