using System.Text.Json;
using Xunit;

namespace Andirit.Mcp.MutationHarness.Tests;

/// <summary>
/// Stryker.NET configuration contract for Andirit's mutation qualification.
///
/// Defect this pins: both existing <c>stryker-config.json</c> files were written
/// with StrykerJS configuration keys. Stryker.NET 4.2.0 rejects the whole config
/// with "The allowed keys for the \"stryker-config\" object are { ... }" and
/// <c>"test-runner" was found in the config file</c>, so no Andirit component had
/// ever been mutation-tested. The hosted adoption run proved it: the engine
/// exited 1 with no report at all, and only the evidence-first classification
/// kept that from being recorded as a policy rejection.
///
/// The allowed key set below is the one the engine itself published when it
/// rejected the config; it is asserted verbatim so a new key cannot be added
/// without a deliberate, recorded decision.
/// </summary>
public sealed class StrykerConfigurationContractTests
{
    /// <summary>
    /// The allowed keys reported by Stryker.NET 4.2.0. Source: the engine's own
    /// rejection message from the hosted adoption run.
    /// </summary>
    private static readonly HashSet<string> AllowedKeys = new(StringComparer.Ordinal)
    {
        "additional-timeout",
        "baseline",
        "break-on-initial-test-failure",
        "concurrency",
        "configuration",
        "coverage-analysis",
        "dashboard-url",
        "disable-bail",
        "disable-mix-mutants",
        "ignore-methods",
        "ignore-mutations",
        "language-version",
        "mutate",
        "mutation-level",
        "project",
        "project-info",
        "report-file-name",
        "reporters",
        "since",
        "solution",
        "target-framework",
        "test-case-filter",
        "test-projects",
        "thresholds",
        "verbosity",
    };

    private static string RepositoryRoot
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, "src")) &&
                    Directory.Exists(Path.Combine(dir.FullName, "tests")))
                {
                    return dir.FullName;
                }
                dir = dir.Parent;
            }

            throw new InvalidOperationException(
                "repository root could not be located from the test output directory");
        }
    }

    private static string[] ConfigPaths => new[]
    {
        Path.Combine(RepositoryRoot, "src", "Andirit.Mcp.Server", "stryker-config.json"),
        Path.Combine(RepositoryRoot, "src", "Andirit.Mcp.Tools", "stryker-config.json"),
    };

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void StrykerConfiguration_UsesOnlyKeysTheEngineAccepts(int configIndex)
    {
        var path = ConfigPaths[configIndex];
        Assert.True(File.Exists(path),
            $"expected an Andirit Stryker.NET configuration at {path}");

        using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("stryker-config", out var inner),
            $"the configuration at {path} must be wrapped in a \"stryker-config\" object");

        var invalid = new List<string>();
        foreach (var property in inner.EnumerateObject())
        {
            if (!AllowedKeys.Contains(property.Name))
            {
                invalid.Add(property.Name);
            }
        }

        Assert.True(invalid.Count == 0,
            $"the configuration at {path} uses keys Stryker.NET 4.2.0 rejects: " +
            string.Join(", ", invalid));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void StrykerConfiguration_IsParseableJsonWithoutByteOrderMark(int configIndex)
    {
        var path = ConfigPaths[configIndex];
        Assert.True(File.Exists(path),
            $"expected an Andirit Stryker.NET configuration at {path}");

        var bytes = File.ReadAllBytes(path);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF,
            $"the configuration at {path} must not carry a UTF-8 byte order mark");

        using var doc = JsonDocument.Parse(bytes);
        Assert.True(doc.RootElement.ValueKind == JsonValueKind.Object,
            $"the configuration at {path} must parse as a JSON object");
    }

    [Fact]
    public void StrykerConfiguration_RetainsAndiritsExistingQualityPolicy()
    {
        // The adoption commission did not weaken Andirit's existing thresholds to
        // obtain a green first baseline. This test pins that the per-component
        // policy is still what Andirit set.
        using (var doc = JsonDocument.Parse(File.ReadAllBytes(ConfigPaths[0])))
        {
            var inner = doc.RootElement.GetProperty("stryker-config");
            var breakValue = inner.GetProperty("thresholds").GetProperty("break").GetInt32();
            Assert.Equal(50, breakValue);
        }

        using (var doc = JsonDocument.Parse(File.ReadAllBytes(ConfigPaths[1])))
        {
            var inner = doc.RootElement.GetProperty("stryker-config");
            var breakValue = inner.GetProperty("thresholds").GetProperty("break").GetInt32();
            Assert.Equal(0, breakValue);
        }
    }
}
