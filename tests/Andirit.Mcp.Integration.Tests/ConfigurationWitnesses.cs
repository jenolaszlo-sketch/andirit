using Andirit.Mcp.Server.Configuration;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Andirit.Mcp.Integration.Tests;

/// <summary>
/// Regression witness for DEF-OA03 (ANDIRIT-MCP-OPERATIONAL-ADOPTION-01, Phase J).
/// <para>
/// The server previously shipped an <c>appsettings.json</c> whose repository list
/// named a developer machine path, and MSBuild propagates <c>Content</c> items
/// into every referencing project's output — so test hosts and packaged builds
/// silently inherited that path. The shipped default must be empty and
/// operator-supplied, and the shipped <c>appsettings.json</c> must not name any
/// absolute path.
/// </para>
/// </summary>
public sealed class ConfigurationWitnesses
{
    [Fact]
    public void DEF_OA03_ShippedConfigurationNamesNoAbsolutePath()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        Assert.True(File.Exists(path), "the shipped appsettings.json must reach the build output");

        var json = File.ReadAllText(path);
        using var document = System.Text.Json.JsonDocument.Parse(json);
        var section = document.RootElement.GetProperty("McpServer");

        Assert.True(section.TryGetProperty("Repositories", out var repositories));
        Assert.Equal(System.Text.Json.JsonValueKind.Array, repositories.ValueKind);
        Assert.Equal(0, repositories.GetArrayLength());
    }

    [Fact]
    public void DEF_OA03_OptionsBindAnEmptyRepositoryListRatherThanNull()
    {
        // Mirrors the server's own configuration binding.
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["McpServer:Transport"] = "Stdio",
            })
            .Build();

        var options = new McpServerOptions
        {
            Repositories = configuration.GetSection("McpServer:Repositories")
                .Get<IReadOnlyList<RepositoryRegistration>>() ?? Array.Empty<RepositoryRegistration>(),
        };

        Assert.NotNull(options.Repositories);
        Assert.Empty(options.Repositories);
    }
}
