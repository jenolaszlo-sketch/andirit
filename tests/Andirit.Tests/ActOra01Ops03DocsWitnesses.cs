using Xunit;

namespace Andirit.Tests;

public sealed class ActOra01Ops03DocsWitnesses
{
    [Fact]
    public void W_OPS03_01_README_HasNoStalePreviewVersionClaims()
    {
        var root = FindRoot();
        var text = File.ReadAllText(Path.Combine(root, "README.md"));
        Assert.DoesNotContain("0.2.0-preview.10", text);
        Assert.DoesNotContain("0.2.0-preview.11", text);
        Assert.Contains("0.2.0-preview.12", text);
    }

    private static string FindRoot()
    {
        var configured = Environment.GetEnvironmentVariable("ANDIRIT_REPO_ROOT");
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(Path.Combine(configured, "Andirit.slnx")))
            return Path.GetFullPath(configured);
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Andirit.slnx")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("repository root not found");
    }
}
