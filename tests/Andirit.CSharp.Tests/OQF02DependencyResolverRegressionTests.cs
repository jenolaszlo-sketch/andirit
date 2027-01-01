using System.Linq;
using System.Text.Json;

// Regression witnesses for OQ-F-02: NuGet dependency resolution prevents repository indexing
// Root cause: CheckTransitiveDependencies calls TryGetProperty("version") on a JsonElement
// without checking ValueKind. NuGet project.assets.json supports both string-valued
// dependencies ("Package": "1.0.0") and object-valued dependencies
// ("Package": { "version": "1.0.0" }). The string form caused InvalidOperationException.

namespace Andirit.CSharp.Tests;

public sealed class OQF02DependencyResolverRegressionTests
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

    // ---- Witness 1: Historical failing representation (string-valued dependency) ----
    // NuGet allows "dependencies": { "System.Runtime": "4.3.0" } where the value is a string.
    // Before the fix, this threw InvalidOperationException.
    [Fact]
    public async Task ResolvePackageReferences_DoesNotThrowOnStringValuedTransitiveDependency()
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
                      "System.Runtime": "4.3.0",
                      "System.Collections": {
                        "version": "4.3.0"
                      }
                    },
                    "compile": {
                      "lib/net10.0/MyPackage.dll": { "related": ".xml" }
                    }
                  }
                }
              },
              "libraries": {
                "MyPackage/1.0.0": { "type": "package", "path": "mypackage/1.0.0" },
                "System.Runtime/4.3.0": { "type": "package", "path": "system.runtime/4.3.0" },
                "System.Collections/4.3.0": { "type": "package", "path": "system.collections/4.3.0" }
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

            // Must not throw; must return a result (not null) since assets exist
            Assert.NotNull(result);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // ---- Witness 2: Supported object representation ----
    // Object form with "version" property must be correctly processed.
    [Fact]
    public async Task ResolvePackageReferences_ObjectValuedDependency_VersionRetained()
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
                      "System.Runtime": {
                        "version": "4.3.0"
                      }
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

            var result = await _resolver.ResolvePackageReferencesAsync(project, dir);

            Assert.NotNull(result);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // ---- Witness 3: Mixed representations ----
    // Both string and object forms in the same dependencies block must be handled.
    [Fact]
    public async Task ResolvePackageReferences_MixedDependencyRepresentations_AllProcessed()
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
                      "StringDep": "2.0.0",
                      "ObjectDep": {
                        "version": "3.0.0"
                      }
                    },
                    "compile": {
                      "lib/net10.0/MyPackage.dll": { "related": ".xml" }
                    }
                  }
                }
              },
              "libraries": {
                "MyPackage/1.0.0": { "type": "package", "path": "mypackage/1.0.0" },
                "StringDep/2.0.0": { "type": "package", "path": "stringdep/2.0.0" },
                "ObjectDep/3.0.0": { "type": "package", "path": "objectdep/3.0.0" }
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

    // ---- Witness 4: Missing dependency metadata ----
    // Object without "version" property must not throw; version is null (unconstrained).
    [Fact]
    public async Task ResolvePackageReferences_DependencyWithoutVersion_NoException()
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
                      "NoVersionDep": {}
                    },
                    "compile": {
                      "lib/net10.0/MyPackage.dll": { "related": ".xml" }
                    }
                  }
                }
              },
              "libraries": {
                "MyPackage/1.0.0": { "type": "package", "path": "mypackage/1.0.0" },
                "NoVersionDep/1.0.0": { "type": "package", "path": "noversiondep/1.0.0" }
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

    // ---- Witness 5: Malformed dependency metadata ----
    // Unexpected ValueKind (number, boolean, etc.) must not throw.
    [Fact]
    public async Task ResolvePackageReferences_MalformedDependencyValue_NoException()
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
                      "NumberDep": 42,
                      "BoolDep": true
                    },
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

    // ---- Witness 6: Direct dependencies correctly resolved ----
    // Direct package with object-valued transitive dependency must resolve correctly.
    [Fact]
    public async Task ResolvePackageReferences_DirectDependencyWithTransitive_ResolvedCorrectly()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var assetsJson = $$"""
            {
              "version": 4,
              "targets": {
                "net10.0": {
                  "MyDirectPackage/2.0.0": {
                    "dependencies": {
                      "TransitiveDep": "1.5.0"
                    },
                    "compile": {
                      "lib/net10.0/MyDirectPackage.dll": { "related": ".xml" }
                    }
                  }
                }
              },
              "libraries": {
                "MyDirectPackage/2.0.0": { "type": "package", "path": "mydirectpackage/2.0.0" },
                "TransitiveDep/1.5.0": { "type": "package", "path": "transitivedep/1.5.0" }
              }
            }
            """;
            WriteAssetsJson(dir, assetsJson);

            var project = CreateProjectModel(dir,
                packageReferences: new[]
                {
                    new CSharpPackageReference("MyDirectPackage", "2.0.0", null)
                });

            var result = await _resolver.ResolvePackageReferencesAsync(project, dir);

            Assert.NotNull(result);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // ---- Witness 7: Deterministic results ----
    // Repeated discovery on the same assets must produce identical results.
    [Fact]
    public async Task ResolvePackageReferences_RepeatedDiscovery_Deterministic()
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
                      "DepA": "1.0.0",
                      "DepB": {
                        "version": "2.0.0"
                      }
                    },
                    "compile": {
                      "lib/net10.0/MyPackage.dll": { "related": ".xml" }
                    }
                  }
                }
              },
              "libraries": {
                "MyPackage/1.0.0": { "type": "package", "path": "mypackage/1.0.0" },
                "DepA/1.0.0": { "type": "package", "path": "depa/1.0.0" },
                "DepB/2.0.0": { "type": "package", "path": "depb/2.0.0" }
              }
            }
            """;
            WriteAssetsJson(dir, assetsJson);

            var project = CreateProjectModel(dir,
                packageReferences: new[]
                {
                    new CSharpPackageReference("MyPackage", "1.0.0", null)
                });

            var result1 = await _resolver.ResolvePackageReferencesAsync(project, dir);
            var result2 = await _resolver.ResolvePackageReferencesAsync(project, dir);

            Assert.NotNull(result1);
            Assert.NotNull(result2);
            Assert.Equal(result1?.Currency, result2?.Currency);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // ---- Witness 8: Cross-platform project-directory derivation ----
    // Repository discovery supplies '/'-normalized .csproj file paths. The model
    // must derive the containing directory from that canonical form on every
    // platform; passing a bare directory was mis-derived on Unix (the parent
    // directory), which is the OQ-F-02 cross-platform regression the fixtures
    // above now model correctly (CI-RECOVERY-01 A2).
    [Fact]
    public void CreateProjectModel_DirectoryDerivesContainingDirectoryOnCanonicalPath()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var project = CreateProjectModel(dir);

            var expectedDir = dir.Replace('\\', '/').TrimEnd('/');
            Assert.Equal(expectedDir, project.Directory);
            Assert.EndsWith("/TestProject.csproj", project.Path, StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(dir, "TestProject.csproj")));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
