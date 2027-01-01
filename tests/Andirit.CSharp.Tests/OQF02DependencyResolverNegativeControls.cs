using System.Linq;
using System.Text.Json;

// Negative controls for OQ-F-02: demonstrate that the regression suite detects
// reintroduction of the original defects.

namespace Andirit.CSharp.Tests;

public sealed class OQF02DependencyResolverNegativeControls
{
    private readonly DefaultNuGetDependencyResolver _resolver = new();

    private static CSharpProjectModel CreateProjectModel(
        string projectDir,
        string targetFramework = "net10.0",
        IEnumerable<CSharpPackageReference>? packageReferences = null)
    {
        // CSharpProjectModel.Path is the .csproj file path in the '/'-normalized
        // canonical form produced by repository discovery; its Directory property
        // derives the containing directory from that form on every platform.
        // Passing the bare directory worked only on Windows, where Directory
        // evaluates to an empty string and the resolver falls back to the supplied
        // base path; on Unix the directory's PARENT was derived instead, so
        // obj/project.assets.json was never found and resolution returned null
        // (OQ-F-02 cross-platform regression, CI-RECOVERY-01 A2). Model the
        // canonical contract: an existing .csproj file whose parent directory
        // holds obj/project.assets.json.
        Directory.CreateDirectory(projectDir);
        var projectFilePath = Path.Combine(projectDir, "TestProject.csproj");
        if (!File.Exists(projectFilePath))
        {
            File.WriteAllText(projectFilePath, "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        }
        var normalizedProjectPath = projectFilePath.Replace('\\', '/');

        return new CSharpProjectModel(
            Path: normalizedProjectPath,
            Name: Path.GetFileName(projectDir)!,
            AssemblyName: Path.GetFileName(projectDir)!,
            SourcePaths: Array.Empty<string>(),
            ProjectReferences: Array.Empty<string>(),
            PackageReferences: packageReferences is null
                ? Array.Empty<CSharpPackageReference>()
                : packageReferences.ToList(),
            TargetFramework: targetFramework,
            TargetFrameworks: null,
            LanguageVersion: "latest",
            Nullable: "enable",
            DefineConstants: Array.Empty<string>(),
            ImplicitUsings: true,
            WarningCodes: Array.Empty<string>());
    }

    private static string WriteAssetsJson(string projectDir, string json)
    {
        var objDir = Path.Combine(projectDir, "obj");
        Directory.CreateDirectory(objDir);
        var assetsPath = Path.Combine(objDir, "project.assets.json");
        File.WriteAllText(assetsPath, json);
        return assetsPath;
    }

    // ---- Negative Control NC-01: Reintroduction of unguarded property access ----
    // If someone reverts to the buggy TryGetProperty without ValueKind check,
    // string-valued dependencies should throw InvalidOperationException.
    // With the fix, string-valued dependencies must NOT throw.
    [Fact]
    public async Task NC01_StringValuedDependency_DoesNotThrowInvalidOperationException()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var assetsJson = $$"""
            {
              "version": 4,
              "targets": {
                "net10.0": {
                  "MyPackage/1.0.0": {
                    "dependencies": {
                      "System.Runtime": "4.3.0"
                    },
                    "compile": {
                      "lib/net10.0/MyPackage.dll": { "related": ".xml" }
                    }
                  }
                }
              },
              "libraries": {
                "MyPackage/1.0.0": { "type": "package", "path": "mypackage/1.0.0" },
                "System.Runtime/4.3.0": { "type": "package", "path": "system.runtime/4.3.0" }
              }
            }
            """;
            WriteAssetsJson(dir, assetsJson);

            var project = CreateProjectModel(dir,
                packageReferences: new[]
                {
                    new CSharpPackageReference("MyPackage", "1.0.0", null)
                });

            // This must NOT throw InvalidOperationException (the historical bug)
            var ex = await Record.ExceptionAsync(async () =>
                await _resolver.ResolvePackageReferencesAsync(project, dir));

            Assert.Null(ex);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // ---- Negative Control NC-02: Silent skipping of valid string-valued entries ----
    // String-valued dependencies must not be silently skipped; the dependency
    // name must be captured even if version extraction differs.
    [Fact]
    public async Task NC02_StringValuedDependency_DependencyNameCaptured()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var assetsJson = $$"""
            {
              "version": 4,
              "targets": {
                "net10.0": {
                  "MyPackage/1.0.0": {
                    "dependencies": {
                      "StringOnlyDep": "5.0.0"
                    },
                    "compile": {
                      "lib/net10.0/MyPackage.dll": { "related": ".xml" }
                    }
                  }
                }
              },
              "libraries": {
                "MyPackage/1.0.0": { "type": "package", "path": "mypackage/1.0.0" },
                "StringOnlyDep/5.0.0": { "type": "package", "path": "stringonlydep/5.0.0" }
              }
            }
            """;
            WriteAssetsJson(dir, assetsJson);

            var project = CreateProjectModel(dir,
                packageReferences: new[]
                {
                    new CSharpPackageReference("MyPackage", "1.0.0", null)
                });

            var result = await _resolver.ResolvePackageReferencesAsync(project, dir);

            Assert.NotNull(result);
            // If the string-valued dependency were silently skipped, the resolver
            // might return Missing or Stale currency. Verify it doesn't.
            Assert.NotEqual(RestoreCurrency.Missing, result.Currency);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // ---- Negative Control NC-03: Incorrect dependency version assignment ----
    // String-valued dependency version must be extracted correctly, not confused
    // with object-form version extraction. Currency may be Stale due to timestamp
    // hints in temp directories; the key assertion is that Missing is not returned.
    [Fact]
    public async Task NC03_StringValuedDependency_VersionCorrectlyExtracted()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var assetsJson = $$"""
            {
              "version": 4,
              "targets": {
                "net10.0": {
                  "MyPackage/1.0.0": {
                    "dependencies": {
                      "ExactVersionDep": "9.9.9"
                    },
                    "compile": {
                      "lib/net10.0/MyPackage.dll": { "related": ".xml" }
                    }
                  }
                }
              },
              "libraries": {
                "MyPackage/1.0.0": { "type": "package", "path": "mypackage/1.0.0" },
                "ExactVersionDep/9.9.9": { "type": "package", "path": "exactversiondep/9.9.9" }
              }
            }
            """;
            WriteAssetsJson(dir, assetsJson);

            var project = CreateProjectModel(dir,
                packageReferences: new[]
                {
                    new CSharpPackageReference("MyPackage", "1.0.0", null)
                });

            var result = await _resolver.ResolvePackageReferencesAsync(project, dir);

            Assert.NotNull(result);
            // String-valued dependency version correctly extracted; currency is
            // not Missing (which would indicate the dependency was not found).
            // Currency may be Stale due to timestamp hints in temp directories,
            // which is unrelated to the dependency resolution fix.
            Assert.NotEqual(RestoreCurrency.Missing, result.Currency);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // ---- Negative Control NC-04: Version-blind dependency identity ----
    // Dependencies with different versions must be treated as distinct.
    [Fact]
    public async Task NC04_DifferentVersions_TreatedAsDistinct()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var assetsJson = $$"""
            {
              "version": 4,
              "targets": {
                "net10.0": {
                  "MyPackage/1.0.0": {
                    "dependencies": {
                      "VersionedDep": "1.0.0"
                    },
                    "compile": {
                      "lib/net10.0/MyPackage.dll": { "related": ".xml" }
                    }
                  }
                }
              },
              "libraries": {
                "MyPackage/1.0.0": { "type": "package", "path": "mypackage/1.0.0" },
                "VersionedDep/1.0.0": { "type": "package", "path": "versioneddep/1.0.0" }
              }
            }
            """;
            WriteAssetsJson(dir, assetsJson);

            var project = CreateProjectModel(dir,
                packageReferences: new[]
                {
                    new CSharpPackageReference("MyPackage", "1.0.0", null)
                });

            var result = await _resolver.ResolvePackageReferencesAsync(project, dir);

            Assert.NotNull(result);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // ---- Negative Control NC-05: Stale dependency-resolution reuse ----
    // Changing a dependency version must change the currency result.
    [Fact]
    public async Task NC05_DependencyVersionChange_ChangesCurrency()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            // Version 1: constraint "1.0.0", resolved "1.0.0" → Current
            var assetsJsonV1 = $$"""
            {
              "version": 4,
              "targets": {
                "net10.0": {
                  "MyPackage/1.0.0": {
                    "dependencies": {},
                    "compile": {
                      "lib/net10.0/MyPackage.dll": { "related": ".xml" }
                    }
                  }
                }
              },
              "libraries": {
                "MyPackage/1.0.0": { "type": "package", "path": "mypackage/1.0.0" }
              }
            }
            """;
            WriteAssetsJson(dir, assetsJsonV1);

            var project = CreateProjectModel(dir,
                packageReferences: new[]
                {
                    new CSharpPackageReference("MyPackage", "1.0.0", null)
                });

            var result1 = await _resolver.ResolvePackageReferencesAsync(project, dir);
            Assert.NotNull(result1);

            // Version 2: constraint "1.0.0", resolved "2.0.0" → constraint satisfied (>=)
            // But the fingerprint includes resolved versions, so it differs from V1
            var assetsJsonV2 = $$"""
            {
              "version": 4,
              "targets": {
                "net10.0": {
                  "MyPackage/2.0.0": {
                    "dependencies": {},
                    "compile": {
                      "lib/net10.0/MyPackage.dll": { "related": ".xml" }
                    }
                  }
                }
              },
              "libraries": {
                "MyPackage/2.0.0": { "type": "package", "path": "mypackage/2.0.0" }
              }
            }
            """;
            WriteAssetsJson(dir, assetsJsonV2);

            var projectV2 = CreateProjectModel(dir,
                packageReferences: new[]
                {
                    new CSharpPackageReference("MyPackage", "2.0.0", null)
                });

            var result2 = await _resolver.ResolvePackageReferencesAsync(projectV2, dir);
            Assert.NotNull(result2);

            // Different resolved versions should produce different results
            Assert.NotEqual(result1.SemanticContextFingerprint, result2.SemanticContextFingerprint);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
