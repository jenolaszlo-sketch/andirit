using System.Diagnostics;
using System.Text.Json;
using Xunit;

namespace Andirit.Mcp.Transport.Tests;

/// <summary>
/// Permanent installed-package operational regression witness for
/// ANDIRIT-MCP-WINDOWS-OPERATIONAL-PATH-NORMALIZATION-REMEDIATION-01 (ORA01).
///
/// Builds a deterministic fixture that reproduces the production failure mechanism
/// — a deeply nested C# project repository-relative path combined with a
/// declared/resolved NuGet package mismatch — WITHOUT depending on the owner's
/// Policy Store layout, an uncontrolled remote NuGet outage, changing external
/// package availability, or any particular absolute repository path. The fixture
/// package identifier is intentionally nonexistent so the declared/resolved
/// divergence is reproducible on any machine with any NuGet cache state.
///
/// The fixture is exercised through the real Andirit MCP server executable over
/// the MCP stdio transport using an independent raw JSON-RPC 2.0 client that
/// shares no serialization, dispatch or tool-registration code with the server.
///
/// Failure mechanism under test (before the corrective change): the C# NuGet
/// resolver emitted <c>csharp.nuget.declared-mismatch:{projectPath}</c>, embedding
/// an unbounded repository-relative path into a warning code bounded to 128
/// characters by <c>CodeGraphExtractionResult</c>. For the deep path below the code
/// exceeded the bound, the extraction-result constructor threw ArgumentException,
/// the refresh coordinator classified it as <c>invalid-configuration</c>, and the
/// repository never initialized. After the corrective change the mismatch is a
/// stable category code and the repository initializes and publishes.
/// </summary>
public sealed class Wpnr01OperationalRegressionTests : IClassFixture<Wpnr01OperationalFixture>, IAsyncLifetime
{
    private readonly Wpnr01OperationalFixture _server;

    public Wpnr01OperationalRegressionTests(Wpnr01OperationalFixture server) => _server = server;

    public async Task InitializeAsync()
    {
        var init = await _server.SendAsync("initialize", new
        {
            protocolVersion = "2024-11-05",
            capabilities = new { },
            clientInfo = new { name = "wpnr01-operational-witness", version = "1.0" }
        });
        Assert.True(init.TryGetProperty("result", out var result));
        Assert.True(result.TryGetProperty("serverInfo", out _));
        await _server.SendAsync("notifications/initialized", new { }, isNotification: true);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>
    /// Core witness: a deep project path plus a declared/resolved NuGet mismatch
    /// must initialize the repository and establish a usable publication rather
    /// than failing with the warning-code contract violation. This is the exact
    /// production failure mechanism, now corrected.
    /// </summary>
    [Fact]
    public async Task DeepPathWithNuGetMismatch_InitializesAndPublishes_WithoutWarningCodeViolation()
    {
        // status triggers lazy initialization + the initial refresh cycle and
        // blocks until the cycle completes (the small fixture indexes in seconds).
        var status = await _server.SendAsync("tools/call", new
        {
            name = "status",
            arguments = new { repositoryId = Wpnr01OperationalFixture.RepositoryId, includeFreshness = true }
        });
        var result = status.GetProperty("result");
        Assert.False(result.GetProperty("isError").GetBoolean());
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var doc = JsonDocument.Parse(text);
        var repository = doc.RootElement.GetProperty("repositories")[0];

        Assert.Equal(Wpnr01OperationalFixture.RepositoryId, repository.GetProperty("repositoryId").GetString());

        // The defect signature must be absent: not Uninitialized-by-invalid-configuration.
        var freshness = repository.GetProperty("freshness");
        var state = freshness.GetProperty("state").GetString();
        var reason = freshness.TryGetProperty("reason", out var reasonEl) ? reasonEl.GetString() : string.Empty;
        Assert.NotEqual("Uninitialized", state);
        Assert.DoesNotContain("invalid-configuration", reason ?? string.Empty, StringComparison.Ordinal);

        // A usable graph publication exists.
        var publicationId = repository.TryGetProperty("publicationId", out var pubEl) ? pubEl.GetString() : null;
        Assert.False(string.IsNullOrWhiteSpace(publicationId));
    }

    /// <summary>
    /// The known fixture symbol must be discoverable through the published graph,
    /// proving the repository is not merely alive but semantically useful.
    /// </summary>
    [Fact]
    public async Task DeepPathWithNuGetMismatch_KnownFixtureSymbolIsDiscoverable()
    {
        var response = await _server.SendAsync("tools/call", new
        {
            name = "search",
            arguments = new
            {
                repositoryId = Wpnr01OperationalFixture.RepositoryId,
                query = Wpnr01OperationalFixture.KnownSymbol,
                freshnessPolicy = "allow_stale",
                limit = 20
            }
        });
        var result = response.GetProperty("result");
        Assert.False(result.GetProperty("isError").GetBoolean());
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var doc = JsonDocument.Parse(text);
        var results = doc.RootElement.GetProperty("results");
        Assert.True(results.GetArrayLength() > 0, "expected the known fixture symbol to be discoverable");
        var names = results.EnumerateArray()
            .Select(r => r.TryGetProperty("qualifiedName", out var q) ? q.GetString() : r.GetProperty("name").GetString())
            .ToArray();
        Assert.Contains(names, n => n!.Contains(Wpnr01OperationalFixture.KnownSymbol, StringComparison.Ordinal));
    }

    /// <summary>
    /// Boundary control: a second (incremental) refresh must remain stable and must
    /// not regress the repository into the warning-code failure. The mismatch
    /// warning category is stable across refreshes.
    /// </summary>
    [Fact]
    public async Task IncrementalRefresh_AfterInitialIndex_RemainsStable()
    {
        var response = await _server.SendAsync("tools/call", new
        {
            name = "refresh",
            arguments = new
            {
                repositoryId = Wpnr01OperationalFixture.RepositoryId,
                mode = "incremental",
                waitForCompletion = true,
                timeout = 60
            }
        });
        var result = response.GetProperty("result");
        Assert.False(result.GetProperty("isError").GetBoolean());
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var doc = JsonDocument.Parse(text);
        // A successful refresh reports success or a no-changes outcome; it must not
        // report the invalid-configuration failure that characterized the defect.
        Assert.DoesNotContain("invalid-configuration", text, StringComparison.Ordinal);
    }
}

/// <summary>
/// Launches the real Andirit MCP server executable over stdio against a
/// deterministic deep-path + NuGet-mismatch fixture, speaking raw JSON-RPC 2.0.
/// Mirrors <see cref="StdioServerFixture"/> (including Stryker.NET mutant
/// forwarding) but builds the production-failure fixture instead of a loose project.
/// </summary>
public sealed class Wpnr01OperationalFixture : IAsyncDisposable
{
    public const string RepositoryId = "test:wpnr01-operational";
    public const string KnownSymbol = "Wpnr01KnownSymbol";

    // Repository-relative project path; >98 characters so that reverting the
    // corrective change would push the embedded-path warning code past the
    // 128-character contract bound and reproduce the defect.
    public const string DeepProjectRelativePath =
        "research/Wpnr01-Deep-Path-Operational-Regression-Experiment/experiments/" +
        "Wpnr01.DeepPathExperiment/Wpnr01.DeepPathExperiment.csproj";

    private readonly Process _process;
    private int _nextId;

    public Wpnr01OperationalFixture()
    {
        var repoDir = Path.Combine(Path.GetTempPath(), "andirit-wpnr01-" + Guid.NewGuid().ToString("N")[..8]);
        RepositoryDir = repoDir;
        BuildFixture(repoDir);

        var localCopy = Path.Combine(AppContext.BaseDirectory, "Andirit.Mcp.Server.dll");
        var projectOutput = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "src", "Andirit.Mcp.Server", "bin", "Release", "net10.0", "Andirit.Mcp.Server.dll"));
        var serverDll = File.Exists(localCopy) ? localCopy : projectOutput;
        if (!File.Exists(serverDll))
        {
            throw new FileNotFoundException("Server assembly not found", serverDll);
        }

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add(serverDll);
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__Location"] = repoDir;
        psi.Environment["ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId"] = RepositoryId;
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

        var activeMutant = ReadActiveMutantId();
        if (activeMutant is int mutantId && mutantId >= 0)
        {
            psi.Environment["STRYKER_MUTANT_ID_CONTROL_VAR"] = "STRYKER_ACTIVE_MUTANT_ID";
            psi.Environment["STRYKER_ACTIVE_MUTANT_ID"] = mutantId.ToString();
        }

        _process = Process.Start(psi) ?? throw new InvalidOperationException("failed to start server");
    }

    public string RepositoryDir { get; }

    private static void BuildFixture(string repoDir)
    {
        // Deeply nested project directory mirroring the production trigger shape.
        var projectDir = repoDir;
        foreach (var segment in DeepProjectRelativePath.Split('/'))
        {
            projectDir = Path.Combine(projectDir, segment);
        }
        Directory.CreateDirectory(Path.Combine(projectDir, "obj"));

        File.WriteAllText(Path.Combine(projectDir, Path.GetFileName(DeepProjectRelativePath)), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <Nullable>enable</Nullable>
                <AssemblyName>Wpnr01.DeepPathExperiment</AssemblyName>
                <RootNamespace>Wpnr01.DeepPathExperiment</RootNamespace>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Wpnr01FixturePackage" Version="9.9.9" />
              </ItemGroup>
            </Project>
            """);

        // Valid C# source with a known discoverable symbol.
        File.WriteAllText(Path.Combine(projectDir, "KnownSymbol.cs"), """
            namespace Wpnr01.DeepPathExperiment;

            public sealed class Wpnr01KnownSymbol
            {
                public string Name { get; init; } = "wpnr01";
            }
            """);

        // Restored-assets manifest declaring the (nonexistent) fixture package with a
        // compile asset. The assembly is never present on disk for any NuGet cache
        // state, so the resolver's declared/resolved cross-validation diverges and the
        // mismatch diagnostic is emitted deterministically.
        File.WriteAllText(Path.Combine(projectDir, "obj", "project.assets.json"), """
            {
              "version": 4,
              "targets": {
                "net10.0": {
                  "Wpnr01FixturePackage/9.9.9": {
                    "compile": {
                      "lib/net10.0/Wpnr01FixturePackage.dll": { "related": ".xml" }
                    }
                  }
                }
              },
              "libraries": {
                "Wpnr01FixturePackage/9.9.9": { "type": "package", "path": "wpnr01fixturepackage/9.9.9" }
              }
            }
            """);
    }

    public async Task<JsonElement> SendAsync(string method, object? parameters, bool isNotification = false)
    {
        var id = ++_nextId;
        var json = isNotification
            ? JsonSerializer.Serialize(new { jsonrpc = "2.0", method, @params = parameters })
            : JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = parameters });
        await _process.StandardInput.WriteLineAsync(json);
        await _process.StandardInput.FlushAsync();

        if (isNotification)
        {
            return default;
        }

        while (true)
        {
            var readTask = _process.StandardOutput.ReadLineAsync();
            var completed = await Task.WhenAny(readTask, Task.Delay(TimeSpan.FromSeconds(120)));
            Assert.True(completed == readTask, $"no response to {method} within 120s");
            var line = await readTask;
            Assert.NotNull(line);
            if (line.Length == 0 || !line.StartsWith('{'))
            {
                continue;
            }

            using var resp = JsonDocument.Parse(line);
            var root = resp.RootElement;
            if (root.TryGetProperty("id", out var idEl) &&
                idEl.ValueKind == JsonValueKind.Number && idEl.GetInt32() == id)
            {
                return root.Clone();
            }
        }
    }

    private static int? ReadActiveMutantId()
    {
        var controlVar = Environment.GetEnvironmentVariable("STRYKER_MUTANT_ID_CONTROL_VAR");
        if (!string.IsNullOrEmpty(controlVar) &&
            int.TryParse(Environment.GetEnvironmentVariable(controlVar), out var envId))
        {
            return envId;
        }

        try
        {
            var asm = typeof(Andirit.Mcp.Server.Host.McpServerHost).Assembly;
            Type[] types;
            try { types = asm.GetTypes(); }
            catch (System.Reflection.ReflectionTypeLoadException rtle) { types = rtle.Types.Where(t => t != null).ToArray()!; }
            var control = types.FirstOrDefault(t => t.Name == "MutantControl");
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic;
            var prop = control?.GetProperty("ActiveMutant", flags);
            var field = control?.GetField("ActiveMutant", flags);
            var raw = prop?.GetValue(null) ?? field?.GetValue(null);
            if (raw is int id)
            {
                return id;
            }
        }
        catch
        {
            // Not an instrumented assembly (normal run) — no mutant to forward.
        }

        return null;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!_process.HasExited)
            {
                _process.StandardInput.Close();
                if (!_process.WaitForExit(5000))
                {
                    _process.Kill();
                }
            }
        }
        catch
        {
            try { _process.Kill(); } catch { }
        }

        _process.Dispose();
        try { Directory.Delete(RepositoryDir, true); } catch { }
        await Task.CompletedTask;
    }
}
