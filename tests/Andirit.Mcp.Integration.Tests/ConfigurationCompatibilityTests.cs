using Andirit.Mcp.Server.Configuration;
using Andirit.Mcp.Server.Host;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using Xunit;

namespace Andirit.Mcp.Integration.Tests;

/// <summary>
/// Phase A1 — Configuration compatibility for ANDIRIT-MCP-OPERATIONAL-HOTFIX-RELEASE-01.
///
/// Verifies:
/// - Canonical Location configuration registers and resolves.
/// - Legacy Path configuration registers and resolves (alias accepted).
/// - Both fields containing equivalent values resolve to the same repository.
/// - Both fields containing conflicting values resolve per documented precedence:
///   Location takes precedence over Path.
/// - Missing, null, empty and whitespace-only locations fail fast with an
///   actionable configuration error, never an avoidable NullReferenceException.
/// </summary>
public sealed class ConfigurationCompatibilityTests
{
    private static RepositoryRouter CreateRouter(params RepositoryRegistration[] registrations)
    {
        var options = Options.Create(new McpServerOptions
        {
            Transport = TransportMode.Stdio,
            Repositories = registrations,
        });
        var logger = new LoggerFactory().CreateLogger<RepositoryRouter>();
        var activitySource = new ActivitySource("Andirit.Mcp.Test");
        return new RepositoryRouter(options, logger, activitySource);
    }

    [Fact]
    public void CanonicalLocation_RegistersAndResolves()
    {
        var tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "andirit-cfg-loc-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(tempDir);
        try
        {
            var router = CreateRouter(new RepositoryRegistration
            {
                Location = tempDir,
                RepositoryId = "loc-repo",
            });

            Assert.Contains("loc-repo", router.GetRepositoryIds());
            Assert.True(router.IsRegistered("loc-repo"));
        }
        finally
        {
            System.IO.Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void LegacyPathAlias_RegistersAndResolves()
    {
        var tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "andirit-cfg-path-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(tempDir);
        try
        {
            var router = CreateRouter(new RepositoryRegistration
            {
                // Location left unset (null) to mirror config binding of a
                // Path-only document; Path is the accepted alias.
                Location = null!,
                Path = tempDir,
                RepositoryId = "path-repo",
            });

            Assert.Contains("path-repo", router.GetRepositoryIds());
            Assert.True(router.IsRegistered("path-repo"));
            Assert.NotNull(router.GetRegistration("path-repo"));
        }
        finally
        {
            System.IO.Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void BothFieldsEquivalent_ResolveToSameRepository()
    {
        var tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "andirit-cfg-equiv-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(tempDir);
        try
        {
            var router = CreateRouter(new RepositoryRegistration
            {
                Location = tempDir,
                Path = tempDir,
                RepositoryId = "equiv-repo",
            });

            Assert.Single(router.GetRepositoryIds());
            Assert.Equal("equiv-repo", router.GetRepositoryIds()[0]);
            Assert.True(router.IsRegistered("equiv-repo"));
        }
        finally
        {
            System.IO.Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void ConflictingValues_LocationTakesPrecedence()
    {
        var locDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "andirit-cfg-conflict-loc-" + System.Guid.NewGuid().ToString("N")[..8]);
        var pathDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "andirit-cfg-conflict-path-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(locDir);
        System.IO.Directory.CreateDirectory(pathDir);
        try
        {
            // Location takes precedence: generated repository ID derives from
            // Location, not Path. Only one repository is registered (the IDs
            // would collide otherwise, but the effective location is Location).
            var router = CreateRouter(new RepositoryRegistration
            {
                Location = locDir,
                Path = pathDir,
                RepositoryId = "precedence-repo",
            });

            Assert.Single(router.GetRepositoryIds());
            Assert.Equal("precedence-repo", router.GetRepositoryIds()[0]);
            var reg = router.GetRegistration("precedence-repo");
            Assert.NotNull(reg);
            Assert.Equal(locDir, reg.GetEffectiveLocation());
        }
        finally
        {
            System.IO.Directory.Delete(locDir, true);
            System.IO.Directory.Delete(pathDir, true);
        }
    }

    [Fact]
    public void MissingLocation_FailsFastWithActionableError_NotNullReference()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => CreateRouter(new RepositoryRegistration
        {
            Location = null!,
            Path = null,
        }));
        Assert.Contains("location", ex.Message, System.StringComparison.OrdinalIgnoreCase);
        Assert.Contains("McpServer:Repositories", ex.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NullEmptyWhitespaceLocation_FailsFastWithActionableError(string? location)
    {
        var ex = Assert.Throws<InvalidOperationException>(() => CreateRouter(new RepositoryRegistration
        {
            Location = location!,
        }));
        Assert.IsType<InvalidOperationException>(ex);
        Assert.Contains("location", ex.Message, System.StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EmptyPathOnly_FailsFastWithActionableError()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => CreateRouter(new RepositoryRegistration
        {
            Location = null!,
            Path = "   ",
        }));
        Assert.IsType<InvalidOperationException>(ex);
        Assert.Contains("location", ex.Message, System.StringComparison.OrdinalIgnoreCase);
    }
}
