using System.Security.Cryptography;

namespace Andirit.Mcp.Testing;

/// <summary>
/// Bounded qualification infrastructure: resolves the MCP server assembly used
/// by transport/integration spawn witnesses. When ANDIRIT_MCP_SERVER_ASSEMBLY
/// and ANDIRIT_MCP_SERVER_SHA256 are present both are mandatory and verified
/// (fail closed on missing file, missing pair member, or digest mismatch); no
/// fallback to a default/global binary is permitted in that mode. Without the
/// pair the existing local-copy/default-output discovery is retained.
/// </summary>
internal static class TestServerAssembly
{
    public const string PathVariable = "ANDIRIT_MCP_SERVER_ASSEMBLY";
    public const string Sha256Variable = "ANDIRIT_MCP_SERVER_SHA256";
    public const string AttestationVariable = "ANDIRIT_MCP_SERVER_ATTESTATION";

    public static string Resolve()
    {
        var configuredPath = Environment.GetEnvironmentVariable(PathVariable);
        var configuredHash = Environment.GetEnvironmentVariable(Sha256Variable);
        var hasPath = !string.IsNullOrWhiteSpace(configuredPath);
        var hasHash = !string.IsNullOrWhiteSpace(configuredHash);
        if (hasPath || hasHash)
        {
            if (!hasPath || !hasHash)
                throw new InvalidOperationException(
                    "ANDIRIT_MCP_SERVER_ASSEMBLY and ANDIRIT_MCP_SERVER_SHA256 must be set together.");
            var fullPath = Path.GetFullPath(configuredPath!);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException("Configured MCP server assembly not found.", fullPath);
            var actualHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(fullPath)));
            var expectedHash = configuredHash!.Trim().ToUpperInvariant();
            if (!string.Equals(actualHash, expectedHash, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    $"Configured MCP server assembly SHA-256 mismatch: expected {expectedHash}, actual {actualHash}.");
            Attest(fullPath, actualHash);
            return fullPath;
        }

        var localCopy = Path.Combine(AppContext.BaseDirectory, "Andirit.Mcp.Server.dll");
        if (File.Exists(localCopy))
        {
            Attest(localCopy, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(localCopy))));
            return localCopy;
        }

        var projectOutput = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "src", "Andirit.Mcp.Server", "bin", "Release", "net10.0", "Andirit.Mcp.Server.dll"));
        if (!File.Exists(projectOutput))
            throw new FileNotFoundException("Server assembly not found", projectOutput);
        Attest(projectOutput, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(projectOutput))));
        return projectOutput;
    }

    private static void Attest(string path, string sha256)
    {
        var log = Environment.GetEnvironmentVariable(AttestationVariable);
        if (string.IsNullOrWhiteSpace(log))
            return;
        var line = $"{DateTimeOffset.UtcNow:o} hostPid={Environment.ProcessId} path={path} sha256={sha256}{Environment.NewLine}";
        for (var attempt = 0; attempt < 20; attempt++)
        {
            try
            {
                using var stream = new FileStream(log, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                using var writer = new StreamWriter(stream);
                writer.Write(line);
                return;
            }
            catch (IOException) when (attempt < 19)
            {
                Thread.Sleep(10);
            }
        }
    }
}
