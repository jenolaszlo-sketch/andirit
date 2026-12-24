using System.Linq;

// Regression witnesses for ANDIRIT-MCP-WINDOWS-OPERATIONAL-PATH-NORMALIZATION-REMEDIATION-01.
//
// Operational defect: indexing a real consumer repository (Policy Store) left the
// repository Uninitialized with reason "invalid-configuration" and blocked every
// repository-dependent MCP tool. The refresh coordinator classified an
// ArgumentException thrown while constructing CodeGraphExtractionResult as
// "invalid-configuration".
//
// Root cause: the C# NuGet dependency resolver emitted the declared/resolved
// package-mismatch diagnostic as a warning code that embedded the unbounded
// repository-relative project path
// ("csharp.nuget.declared-mismatch:{projectPath}"). Warning codes are a bounded
// contract (identifier form, at most 128 characters, enforced by
// CodeGraphExtractionResult). For a deeply nested project whose relative path is
// long enough, the embedded path pushed the code past 128 characters, the
// extraction-result constructor threw, and indexing failed before any graph was
// published. The defect was masked in earlier previews by an unrelated startup
// null-reference and was only observable once a repository combined a deep
// project path with a declared/resolved package mismatch.
//
// The witness below crosses the actual affected boundary: it drives the real
// resolver against a realistic deep project path and asserts that every warning
// code it produces satisfies the extraction-result contract.

namespace Andirit.CSharp.Tests;

public sealed class Wpnr01WarningCodeContractTests
{
    private readonly DefaultNuGetDependencyResolver _resolver = new();

    // A deeply nested repository-relative project path of the kind found in real
    // consumer repositories (experiment/evidence trees). 104 characters; with the
    // 31-character "csharp.nuget.declared-mismatch:" prefix this exceeds the
    // 128-character warning-code bound when the path is embedded.
    private const string DeepProjectPath =
        "research/POLICY-STORE-ARCH-01/experiments/PolicyStore.ArchExperiments/PolicyStore.ArchExperiments.csproj";

    private static CSharpProjectModel CreateProject(
        string projectPath,
        IEnumerable<CSharpPackageReference>? packageReferences = null) =>
        new(
            Path: projectPath,
            Name: System.IO.Path.GetFileNameWithoutExtension(projectPath),
            AssemblyName: System.IO.Path.GetFileNameWithoutExtension(projectPath),
            SourcePaths: Array.Empty<string>(),
            ProjectReferences: Array.Empty<string>(),
            PackageReferences: packageReferences?.ToList() ?? new List<CSharpPackageReference>(),
            TargetFramework: "net10.0",
            TargetFrameworks: null,
            LanguageVersion: "latest",
            Nullable: "enable",
            DefineConstants: Array.Empty<string>(),
            ImplicitUsings: true,
            WarningCodes: Array.Empty<string>());

    // Creates the restored-assets file at the location the resolver derives from
    // the project model (project.Directory resolved against the repository
    // location), mirroring how a real restore populates obj/project.assets.json.
    private static void WriteAssets(string basePath, string projectPath, string assetsJson)
    {
        var lastSlash = projectPath.LastIndexOf('/');
        var relativeDir = lastSlash >= 0 ? projectPath[..lastSlash] : string.Empty;
        var projectDir = string.IsNullOrEmpty(relativeDir)
            ? basePath
            : Path.Combine(basePath, relativeDir.Replace('/', Path.DirectorySeparatorChar));
        var objDir = Path.Combine(projectDir, "obj");
        Directory.CreateDirectory(objDir);
        File.WriteAllText(Path.Combine(objDir, "project.assets.json"), assetsJson);
    }

    // The declared package's assembly is intentionally absent from the local
    // NuGet cache, so the resolver cannot capture any compile reference and the
    // declared/resolved cross-validation reports a mismatch. This mirrors the
    // stale-restored-assets condition observed in the failing consumer repository.
    private const string AssetsJson = """
    {
      "version": 4,
      "targets": {
        "net10.0": {
          "MyPackage/1.0.0": {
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

    [Fact]
    public async Task Resolver_MismatchWarningCode_SatisfiesExtractionResultContract_ForDeepProjectPath()
    {
        var basePath = Path.Combine(Path.GetTempPath(), "wpnr01-" + Guid.NewGuid().ToString("N"));
        try
        {
            WriteAssets(basePath, DeepProjectPath, AssetsJson);
            var project = CreateProject(DeepProjectPath,
                new[] { new CSharpPackageReference("MyPackage", "1.0.0", null) });

            var result = await _resolver.ResolvePackageReferencesAsync(project, basePath);

            Assert.NotNull(result);

            // Primary boundary — the exact production failure point: the
            // extraction-result contract must accept every warning code the
            // resolver produces. Before the fix this construction threw
            // ArgumentException ("Warning codes cannot exceed 128 characters")
            // for the deep project path, which the refresh coordinator
            // misclassified as "invalid-configuration" and which left the
            // repository Uninitialized.
            var extraction = new CodeGraphExtractionResult(warningCodes: result.Warnings);
            Assert.NotEmpty(extraction.WarningCodes);

            // The declared/resolved mismatch must be reported for this project.
            var mismatch = result.Warnings
                .Where(w => w.StartsWith("csharp.nuget.declared-mismatch", StringComparison.Ordinal))
                .ToArray();
            Assert.NotEmpty(mismatch);

            // The mismatch warning code must not embed the unbounded project path.
            Assert.All(mismatch, code =>
                Assert.False(code.Contains(DeepProjectPath, StringComparison.Ordinal),
                    $"Mismatch warning code must not embed the project path: {code}"));

            // Every accepted warning code respects the 128-character bound.
            Assert.All(extraction.WarningCodes, code =>
                Assert.True(code.Length <= 128, $"Warning code exceeds 128 characters: {code.Length}"));
        }
        finally
        {
            if (Directory.Exists(basePath))
            {
                Directory.Delete(basePath, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Resolver_MismatchWarningCode_SatisfiesExtractionResultContract_ForShallowProjectPath()
    {
        // A shallow project path must keep working: the mismatch signal is a
        // stable category code independent of the project path depth.
        var basePath = Path.Combine(Path.GetTempPath(), "wpnr01-" + Guid.NewGuid().ToString("N"));
        try
        {
            const string shallowProjectPath = "samples/PolicyStore.Consumer/PolicyStore.Consumer.csproj";
            WriteAssets(basePath, shallowProjectPath, AssetsJson);
            var project = CreateProject(shallowProjectPath,
                new[] { new CSharpPackageReference("MyPackage", "1.0.0", null) });

            var result = await _resolver.ResolvePackageReferencesAsync(project, basePath);

            Assert.NotNull(result);
            Assert.Contains(result.Warnings,
                w => w.StartsWith("csharp.nuget.declared-mismatch", StringComparison.Ordinal));

            var extraction = new CodeGraphExtractionResult(warningCodes: result.Warnings);
            Assert.All(extraction.WarningCodes, code => Assert.True(code.Length <= 128));
        }
        finally
        {
            if (Directory.Exists(basePath))
            {
                Directory.Delete(basePath, recursive: true);
            }
        }
    }
}
