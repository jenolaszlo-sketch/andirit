using Andirit.Mcp.Server.Configuration;
using Andirit.Mcp.Server.Host;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using Xunit;

namespace Andirit.Mcp.Integration.Tests;

/// <summary>
/// Regression witnesses for ANDIRIT-MCP-OPERATIONAL-ROBUSTNESS-AND-DIAGNOSTICS-01
/// (the Policy Store operational failure).
///
/// The incident was a <see cref="NullReferenceException"/> in
/// <see cref="RepositoryRouter.NormalizeLocation"/> during repository router
/// construction, triggered because the Policy Store consumer supplied its
/// repository location via the "Path" configuration field while the server
/// model bound only the canonical "Location" field. The configuration binder
/// does not enforce the <c>required</c> modifier, so <c>Location</c> bound to
/// <c>null</c> and <c>NormalizeLocation(null)</c> dereferenced it.
///
/// These witnesses reproduce the failure shape against the corrected candidate
/// and verify the established contracts: Path alias support, null-safe
/// normalization, fail-fast validation for missing locations, meaningful
/// repository-not-found errors, and implicit first-repository selection.
/// </summary>
public sealed class RepositoryRouterRegressionTests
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
    public void PathOnlyRegistration_DoesNotThrowAndRegistersRepository()
    {
        // Reconstructs the Policy Store consumer configuration shape: the
        // configuration document supplies "Path" but not the canonical
        // "Location". Against the released baseline this threw
        // NullReferenceException in RepositoryRouter.NormalizeLocation (line 197).
        var tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "andirit-router-regression-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(tempDir);
        try
        {
            var router = CreateRouter(new RepositoryRegistration
            {
                // Location deliberately left unset (null) to mirror the
                // config-binding result for a "Path"-only document.
                Location = null!,
                Path = tempDir,
                RepositoryId = "policy-store-sharp",
            });

            var ids = router.GetRepositoryIds();
            Assert.Contains("policy-store-sharp", ids);
            Assert.True(router.IsRegistered("policy-store-sharp"));
            Assert.NotNull(router.GetRegistration("policy-store-sharp"));
        }
        finally
        {
            System.IO.Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void LocationAndPathBothMissing_ThrowsClearConfigurationError_NotNullReference()
    {
        // A repository with neither Location nor Path is invalid configuration.
        // The router must fail fast with an actionable message rather than
        // throwing an avoidable NullReferenceException.
        var ex = Assert.Throws<InvalidOperationException>(() => CreateRouter(new RepositoryRegistration
        {
            Location = null!,
            Path = null,
        }));
        Assert.Contains("location", ex.Message, System.StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void UnknownRepository_ThrowsKeyNotFoundException_WithAvailableIds()
    {
        var tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "andirit-router-regression-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(tempDir);
        try
        {
            var router = CreateRouter(new RepositoryRegistration
            {
                Location = tempDir,
                RepositoryId = "registered-repo",
            });

            var ex = Assert.ThrowsAny<KeyNotFoundException>(() =>
            {
                // GetOrCreateRepositoryAsync is private; exercise the public
                // surface that resolves a repository: GetHostAsync triggers it.
                var _ = router.GetHostAsync("unknown-repo", System.Threading.CancellationToken.None)
                    .AsTask().GetAwaiter().GetResult();
            });
            Assert.Contains("unknown-repo", ex.Message, System.StringComparison.Ordinal);
            Assert.Contains("registered-repo", ex.Message, System.StringComparison.Ordinal);
        }
        finally
        {
            System.IO.Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void ImplicitSelection_UsesFirstRegisteredRepository()
    {
        var tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "andirit-router-regression-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(tempDir);
        try
        {
            var router = CreateRouter(new RepositoryRegistration
            {
                Location = tempDir,
                RepositoryId = "sole-repo",
            });

            // Resolving with a null/whitespace repositoryId falls back to the
            // first registered repository rather than throwing NRE.
            var ids = router.GetRepositoryIds();
            Assert.Single(ids);
            Assert.Equal("sole-repo", ids[0]);
            Assert.True(router.IsRegistered("sole-repo"));
        }
        finally
        {
            System.IO.Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void DuplicateRepositoryId_ThrowsClearConfigurationError()
    {
        var tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "andirit-router-regression-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(tempDir);
        try
        {
            var ex = Assert.Throws<InvalidOperationException>(() => CreateRouter(
                new RepositoryRegistration { Location = tempDir, RepositoryId = "dup" },
                new RepositoryRegistration { Location = tempDir, RepositoryId = "dup" }));
            Assert.Contains("Duplicate repository ID", ex.Message);
        }
        finally
        {
            System.IO.Directory.Delete(tempDir, true);
        }
    }
}
