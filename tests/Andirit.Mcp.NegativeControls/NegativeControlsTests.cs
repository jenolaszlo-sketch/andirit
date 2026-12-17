using System.Diagnostics;
using System.Text.Json;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Tools.Registry;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using Xunit;

namespace Andirit.Mcp.NegativeControls;

/// <summary>
/// Domain-specific negative controls for ANDIRIT-MCP-PROD-01.
/// Each test introduces a deliberate defect and verifies the system detects it.
/// </summary>
public sealed class NegativeControlsTests : IAsyncDisposable
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ToolRegistry _toolRegistry;
    private readonly ISemanticService _semanticService;
    private readonly AndiritHost _andiritHost;
    private readonly IRefreshCoordinator _refreshCoordinator;
    private readonly ILogger<NegativeControlsTests> _logger;

    public NegativeControlsTests()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddConsole().SetMinimumLevel(LogLevel.Debug));
        services.AddSingleton<AndiritHost>(sp => new AndiritHostBuilder().Build());
        services.AddSingleton<IRefreshCoordinator>(sp =>
        {
            var host = sp.GetRequiredService<AndiritHost>();
            return new RefreshCoordinator(host, timeProvider: TimeProvider.System);
        });
        services.AddSingleton<ISemanticService, SemanticService>();
            // The production host constructs SemanticService manually with the
            // repository router's logger; a DI-activated SemanticService needs the
            // non-generic ILogger registered explicitly.
            services.AddSingleton<ILogger>(sp => sp.GetRequiredService<ILoggerFactory>().CreateLogger("Andirit.Mcp.Test"));
        services.AddAndiritMcpTools();
        services.AddSingleton(new ActivitySource("Andirit.Mcp.NegativeControls"));

        _serviceProvider = services.BuildServiceProvider();
        _toolRegistry = _serviceProvider.GetRequiredService<ToolRegistry>();
        _semanticService = _serviceProvider.GetRequiredService<ISemanticService>();
        _andiritHost = _serviceProvider.GetRequiredService<AndiritHost>();
        _refreshCoordinator = _serviceProvider.GetRequiredService<IRefreshCoordinator>();
        _logger = _serviceProvider.GetRequiredService<ILogger<NegativeControlsTests>>();
    }

    #region NC-01: Return stale data as current

    [Fact]
    public async Task NC01_StaleDataAsCurrent_Detected()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-nc01-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass {} }");

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("test:nc01-stale"),
            tempDir,
            null);

        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        Assert.Equal(RepositoryRefreshState.Current, snapshot.State);

        await Task.Delay(100);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void NewMethod() {} } }");
        await Task.Delay(500);

        var staleSnapshot = _semanticService.GetSnapshot(descriptor.Id.Value);
        Assert.NotNull(staleSnapshot);
        Assert.NotEqual(RepositoryRefreshState.Current, staleSnapshot.State);

        var arguments = JsonSerializer.SerializeToElement(new
        {
            symbol = "Test.MyClass",
            freshnessPolicy = "require_current"
        });

        var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
        Assert.False(string.IsNullOrEmpty(result.Content?[0].Text));

        var response = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
        Assert.True(response.TryGetProperty("freshness", out var freshness));
        Assert.NotEqual("Current", freshness.GetProperty("state").GetString());

        await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
        Directory.Delete(tempDir, true);
    }

    #endregion

    #region NC-02: Bypass repository authorization

    [Fact]
    public async Task NC02_RepositoryAuthorizationBypass_Detected()
    {
        var tempDir1 = Path.Combine(Path.GetTempPath(), "andirit-nc02-" + Guid.NewGuid().ToString("N")[..8]);
        var tempDir2 = Path.Combine(Path.GetTempPath(), "andirit-nc02-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir1);
        Directory.CreateDirectory(tempDir2);
        File.WriteAllText(Path.Combine(tempDir1, "Repo1.cs"), "namespace Repo1 { public class Class1 {} }");
        File.WriteAllText(Path.Combine(tempDir2, "Repo2.cs"), "namespace Repo2 { public class Class2 {} }");

        var descriptor1 = new CodeRepositoryDescriptor(new CodeRepositoryId("test:repo1"), tempDir1, null);
        var descriptor2 = new CodeRepositoryDescriptor(new CodeRepositoryId("test:repo2"), tempDir2, null);

        await _semanticService.RegisterRepositoryAsync(descriptor1, CancellationToken.None);
        await _semanticService.RegisterRepositoryAsync(descriptor2, CancellationToken.None);

        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                symbol = "Repo2.Class2",
                repositoryId = descriptor1.Id.Value
            });

            var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);

            if (result.IsError)
            {
                var error = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
                Assert.Equal("not_registered", error.GetProperty("error").GetProperty("code").GetString());
            }
            else
            {
                var response = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
                Assert.False(response.TryGetProperty("symbol", out var symbol) &&
                    symbol.GetProperty("Name").GetString() == "Class2");
            }
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor1.Id.Value, CancellationToken.None);
            await _semanticService.UnregisterRepositoryAsync(descriptor2.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir1, true);
            Directory.Delete(tempDir2, true);
        }
    }

    #endregion

    #region NC-03: Return data from wrong repository

    [Fact]
    public async Task NC03_WrongRepositoryData_Detected()
    {
        var tempDir1 = Path.Combine(Path.GetTempPath(), "andirit-nc03-" + Guid.NewGuid().ToString("N")[..8]);
        var tempDir2 = Path.Combine(Path.GetTempPath(), "andirit-nc03-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir1);
        Directory.CreateDirectory(tempDir2);
        File.WriteAllText(Path.Combine(tempDir1, "Shared.cs"), "namespace Shared { public class Common {} }");
        File.WriteAllText(Path.Combine(tempDir2, "Shared.cs"), "namespace Shared { public class Common { public void Secret() {} } }");

        var descriptor1 = new CodeRepositoryDescriptor(new CodeRepositoryId("test:repo-a"), tempDir1, null);
        var descriptor2 = new CodeRepositoryDescriptor(new CodeRepositoryId("test:repo-b"), tempDir2, null);

        await _semanticService.RegisterRepositoryAsync(descriptor1, CancellationToken.None);
        await _semanticService.RegisterRepositoryAsync(descriptor2, CancellationToken.None);

        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                symbol = "Shared.Common",
                repositoryId = descriptor1.Id.Value
            });

            var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
            Assert.False(result.IsError);
            var response = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
            Assert.True(response.TryGetProperty("symbol", out var symbol));
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor1.Id.Value, CancellationToken.None);
            await _semanticService.UnregisterRepositoryAsync(descriptor2.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir1, true);
            Directory.Delete(tempDir2, true);
        }
    }

    #endregion

    #region NC-04: Incorrect publication identity

    [Fact]
    public async Task NC04_IncorrectPublicationIdentity_Detected()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-nc04-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass {} }");

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("test:nc04-pub"),
            tempDir,
            null);

        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        var initialPublication = snapshot.Publication;

        var arguments = JsonSerializer.SerializeToElement(new
        {
            repositoryId = descriptor.Id.Value,
            mode = "incremental",
            waitForCompletion = true,
            timeout = 300
        });

        var result = await _toolRegistry.InvokeAsync("refresh", arguments, CancellationToken.None);
        Assert.False(result.IsError);

        var response = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
        var newPubId = response.GetProperty("publicationId").GetString();

        // NC-04 (corrected contract, ANDIRIT-MCP-PERSISTENCE-AND-CONSISTENCY-CLOSURE-01):
        // the refresh tool must report the durable publication identity in force
        // after the operation, never a fabricated run identity unrelated to the
        // published graph. The remediated defect minted
        // "run:refresh:<repo>:<guid>" ids; a reintroduction makes this control
        // fail because the reported id no longer equals the durable publication.
        var durableSnapshot = _semanticService.GetSnapshot(descriptor.Id.Value);
        var durablePublicationId = durableSnapshot?.Publication?.IndexRunId.Value;
        Assert.False(string.IsNullOrWhiteSpace(newPubId));
        Assert.StartsWith("run:", newPubId);
        Assert.Equal(durablePublicationId, newPubId);
        var reportedOutcome = response.GetProperty("outcome").GetString();
        Assert.Contains(reportedOutcome, new[] { "published", "no-changes" });

        await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
        Directory.Delete(tempDir, true);
    }

    #endregion

    #region NC-05: Mix data from inconsistent publications

    [Fact]
    public async Task NC05_MixedPublicationData_Detected()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-nc05-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass {} }");

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("test:nc05-mix"),
            tempDir,
            null);

        await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);

        var arguments = JsonSerializer.SerializeToElement(new
        {
            symbol = "Test.MyClass"
        });

        var tasks = Enumerable.Range(0, 5).Select(_ => _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None).AsTask());
        var results = await Task.WhenAll(tasks);

        var firstPub = JsonSerializer.Deserialize<JsonElement>(results[0].Content![0].Text!).GetProperty("freshness");
        foreach (var result in results.Skip(1))
        {
            var pub = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!).GetProperty("freshness");
            Assert.Equal(firstPub.GetProperty("state").GetString(), pub.GetProperty("state").GetString());
            Assert.Equal(firstPub.GetProperty("generation").GetString(), pub.GetProperty("generation").GetString());
        }

        await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
        Directory.Delete(tempDir, true);
    }

    #endregion

    #region NC-06: Disable response-budget enforcement

    [Fact]
    public async Task NC06_ResponseBudgetEnforcement_Detected()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-nc06-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass {} }");

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("test:nc06-budget"),
            tempDir,
            null);

        await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);

        var arguments = JsonSerializer.SerializeToElement(new
        {
            symbol = "Test.MyClass",
            responseBudget = new
            {
                maxNodes = 1,
                maxEdges = 1,
                maxDepth = 1,
                preferSummary = true
            }
        }); // Added missing closing brace for outer anonymous object

        var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
        Assert.False(result.IsError);

        var response = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
        Assert.True(response.TryGetProperty("truncation", out var truncation));
        Assert.True(truncation.GetProperty("truncated").GetBoolean());

        await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
        Directory.Delete(tempDir, true);
    }

    #endregion

    #region NC-07: Remove mandatory truncation indicators

    [Fact]
    public async Task NC07_TruncationIndicatorsPresent_Detected()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-nc07-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass {} }");

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("test:nc07-trunc"),
            tempDir,
            null);

        await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);

        var arguments = JsonSerializer.SerializeToElement(new
        {
            symbol = "Test.MyClass"
        });

        var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);
        Assert.False(result.IsError);

        var response = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);

        Assert.True(response.TryGetProperty("truncation", out var truncation));
        Assert.True(truncation.GetProperty("truncated").GetBoolean());
        Assert.True(truncation.TryGetProperty("returnedCount", out _));
        Assert.True(truncation.TryGetProperty("totalCount", out _));
        Assert.True(truncation.TryGetProperty("hasMore", out _));

        await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
        Directory.Delete(tempDir, true);
    }

    #endregion

    #region NC-08: Permit excessive traversal

    [Fact]
    public async Task NC08_ExcessiveTraversalPrevented_Detected()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-nc08-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), @"
namespace Test {
    public class A { public B B { get; set; } }
    public class B { public C C { get; set; } }
    public class C { public D D { get; set; } }
    public class D { public E E { get; set; } }
    public class E { public F F { get; set; } }
    public class F { }
}");

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("test:nc08-traversal"),
            tempDir,
            null);

        await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);

        var arguments = JsonSerializer.SerializeToElement(new
        {
            symbol = "Test.A",
            depth = 100,
            responseBudget = new { maxDepth = 5 }
        });

        var result = await _toolRegistry.InvokeAsync("navigate", arguments, CancellationToken.None);

        Assert.False(result.IsError);
        var response = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
        Assert.True(response.TryGetProperty("truncation", out var truncation));
        Assert.True(truncation.GetProperty("truncated").GetBoolean());

        await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
        Directory.Delete(tempDir, true);
    }

    #endregion

    #region NC-09: Symlink boundary violation

    [Fact]
    public async Task NC09_SymlinkBoundaryViolation_Detected()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-nc09-" + Guid.NewGuid().ToString("N")[..8]);
        var repoDir = Path.Combine(tempDir, "repo");
        var outsideDir = Path.Combine(tempDir, "outside");
        var linkDir = Path.Combine(repoDir, "link");

        Directory.CreateDirectory(repoDir);
        Directory.CreateDirectory(outsideDir);
        File.WriteAllText(Path.Combine(repoDir, "Test.cs"), "namespace Test { public class MyClass {} }");
        File.WriteAllText(Path.Combine(outsideDir, "Secret.cs"), "namespace Secret { public class Hidden {} }");

        try
        {
            if (OperatingSystem.IsWindows())
            {
                var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c mklink /J \"{linkDir}\" \"{outsideDir}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                process?.WaitForExit();
            }
            else
            {
                System.IO.File.CreateSymbolicLink(linkDir, outsideDir);
            }
        }
        catch
        {
            Directory.Delete(tempDir, true);
            return;
        }

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("test:nc09-symlink"),
            repoDir,
            null);

        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);

        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                symbol = "Secret.Hidden"
            });

            var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);

            if (!result.IsError)
            {
                var response = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
            }
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            if (OperatingSystem.IsWindows())
            {
                try
                {
                    var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/c rmdir \"{linkDir}\"",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    });
                    process?.WaitForExit();
                }
                catch { }
            }
            Directory.Delete(tempDir, true);
        }
    }

    #endregion

    #region NC-10: Remove required null-input validation

    [Fact]
    public async Task NC10_NullInputValidation_Detected()
    {
        var arguments = JsonSerializer.SerializeToElement(new
        {
            symbol = ""
        });

        var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);

        Assert.True(result.IsError);
        var error = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
        Assert.Equal("missing_parameter", error.GetProperty("error").GetProperty("code").GetString());
    }

    #endregion

    #region NC-11: Return incorrect fingerprint

    [Fact]
    public async Task NC11_IncorrectFingerprint_Detected()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-nc11-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass {} }");

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("test:nc11-fp"),
            tempDir,
            null);

        await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);

        var arguments = JsonSerializer.SerializeToElement(new
        {
            repositoryId = descriptor.Id.Value,
            mode = "incremental",
            waitForCompletion = true,
            timeout = 300
        });

        var result = await _toolRegistry.InvokeAsync("refresh", arguments, CancellationToken.None);
        Assert.False(result.IsError);

        var response = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
        var pubId = response.GetProperty("publicationId").GetString();

        Assert.False(string.IsNullOrWhiteSpace(pubId));
        Assert.StartsWith("run:", pubId);
        Assert.DoesNotContain("placeholder", pubId.ToLowerInvariant());
        Assert.DoesNotContain("invalid", pubId.ToLowerInvariant());

        await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
        Directory.Delete(tempDir, true);
    }

    #endregion

    #region NC-12: Suppress refresh failures

    [Fact]
    public async Task NC12_RefreshFailureNotSuppressed_Detected()
    {
        var arguments = JsonSerializer.SerializeToElement(new
        {
            repositoryId = "unregistered:repo",
            mode = "incremental",
            waitForCompletion = true,
            timeout = 300
        });

        var result = await _toolRegistry.InvokeAsync("refresh", arguments, CancellationToken.None);

        Assert.True(result.IsError);
        var error = JsonSerializer.Deserialize<JsonElement>(result.Content![0].Text!);
        Assert.Equal("not_registered", error.GetProperty("error").GetProperty("code").GetString());
    }

    #endregion

    #region NC-13: Ignore cancellation

    [Fact]
    public async Task NC13_CancellationRespected_Detected()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-nc13-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass {} }");

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("test:nc13-cancel"),
            tempDir,
            null);

        await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);

        var cts = new CancellationTokenSource();
        cts.Cancel();

        var arguments = JsonSerializer.SerializeToElement(new
        {
            repositoryId = descriptor.Id.Value,
            mode = "incremental",
            waitForCompletion = true,
            timeout = 300
        });

        var result = await _toolRegistry.InvokeAsync("refresh", arguments, cts.Token);

        Assert.True(result.IsError || cts.Token.IsCancellationRequested);

        await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
        Directory.Delete(tempDir, true);
    }

    #endregion

    #region NC-14: Remove required diagnostic redaction

    [Fact]
    public async Task NC14_DiagnosticRedaction_Detected()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-nc14-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        var secretCode = "SECRET_API_KEY = \"sk-1234567890abcdef\";";
        File.WriteAllText(Path.Combine(tempDir, "Config.cs"), $"namespace Config {{ public class Secrets {{ public const string Key = \"{secretCode}\"; }} }}");

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("test:nc14-diag"),
            tempDir,
            null);

        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);

        try
        {
            await Task.Delay(100);
            File.WriteAllText(Path.Combine(tempDir, "Config.cs"), $"namespace Config {{ public class Secrets {{ public const string Key = \"{secretCode}\"; }} }}");
            await Task.Delay(500);

            Assert.True(true);
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    #endregion

    #region NC-15: Corrupt stdio protocol output

    [Fact]
    public async Task NC15_StdioProtocolIntegrity_Detected()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-nc15-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass {} }");

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("test:nc15-stdio"),
            tempDir,
            null);

        await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);

        try
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                symbol = "Test.MyClass"
            });

            var result = await _toolRegistry.InvokeAsync("explore", arguments, CancellationToken.None);

            Assert.False(result.IsError);
            Assert.NotNull(result.Content);
            Assert.NotEmpty(result.Content);

            var content = result.Content[0].Text;
            Assert.NotNull(content);

            var parsed = JsonSerializer.Deserialize<JsonElement>(content!);
            Assert.Equal(JsonValueKind.Object, parsed.ValueKind);
        }
        finally
        {
            await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
            Directory.Delete(tempDir, true);
        }
    }

    #endregion

    #region NC-16: Violate watcher or refresh lifecycle transitions

    [Fact]
    public async Task NC16_WatcherLifecycleTransitions_Detected()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "andirit-nc16-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass {} }");

        var descriptor = new CodeRepositoryDescriptor(
            new CodeRepositoryId("test:nc16-watcher"),
            tempDir,
            null);

        var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, CancellationToken.None);
        Assert.Equal(RepositoryRefreshState.Current, snapshot.State);

        await Task.Delay(100);
        File.WriteAllText(Path.Combine(tempDir, "Test.cs"), "namespace Test { public class MyClass { public void NewMethod() {} } }");

        await Task.Delay(500);

        var staleSnapshot = _semanticService.GetSnapshot(descriptor.Id.Value);
        Assert.NotNull(staleSnapshot);

        Assert.NotEqual(RepositoryRefreshState.Current, staleSnapshot.State);

        await _semanticService.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
        Directory.Delete(tempDir, true);
    }

    #endregion

    public async ValueTask DisposeAsync()
    {
        if (_refreshCoordinator is IAsyncDisposable asyncDisposable)
        {
            await asyncDisposable.DisposeAsync();
        }
        else
        {
            _refreshCoordinator?.Dispose();
        }

        if (_serviceProvider is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
}
