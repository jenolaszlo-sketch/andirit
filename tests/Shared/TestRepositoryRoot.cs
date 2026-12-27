namespace Andirit.Mcp.Testing;

/// <summary>
/// Bounded qualification infrastructure: locates the canonical repository root
/// for test fixtures/corpus inputs. ANDIRIT_REPO_ROOT, when set, is mandatory
/// and validated; otherwise the historical upward discovery is retained.
/// </summary>
internal static class TestRepositoryRoot
{
    public const string Variable = "ANDIRIT_REPO_ROOT";

    public static string Resolve(Func<string, bool>? isValid = null)
    {
        isValid ??= directory => File.Exists(Path.Combine(directory, "Andirit.slnx"));
        var configured = Environment.GetEnvironmentVariable(Variable);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            var full = Path.GetFullPath(configured);
            if (!isValid(full))
                throw new InvalidOperationException(
                    $"Configured {Variable} is not a valid Andirit repository root: {full}");
            return full;
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (isValid(directory.FullName))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root not found.");
    }
}
