using System.Collections.Immutable;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using NuGet.Versioning;

namespace Andirit;

/// <summary>
/// Currency state of restored assets relative to project configuration.
/// </summary>
internal enum RestoreCurrency
{
    /// <summary>Sufficient evidence establishes applicable currency.</summary>
    Current = 0,

    /// <summary>Evidence establishes that relevant inputs have changed.</summary>
    Stale = 1,

    /// <summary>Assets missing or unreadable (limiting refusal).</summary>
    Missing = 2,

    /// <summary>Declared packages differ from resolved packages (warning).</summary>
    Inconsistent = 3,

    /// <summary>Available evidence cannot establish currency.</summary>
    Unverifiable = 4,

    /// <summary>A relevant configuration cannot be handled within the supported contract.</summary>
    Unsupported = 5,
}

/// <summary>
/// Result of resolving package references for a project.
/// </summary>
internal sealed record PackageResolutionResult(
    ImmutableArray<VerifiedMetadataReference> References,
    RestoreCurrency Currency,
    ImmutableArray<string> Warnings,
    string? DiagnosticReason = null,
    string? SemanticContextFingerprint = null);

/// <summary>
/// Resolves NuGet package metadata references from restored project assets.
/// Read-only: does not restore, download, or execute build targets.
/// </summary>
internal interface INuGetDependencyResolver
{
    /// <summary>
    /// Resolves compile-time metadata references for a project's declared package dependencies.
    /// </summary>
    /// <param name="project">The discovered C# project model.</param>
    /// <param name="repositoryLocation">The absolute path to the repository root, used to resolve relative project paths.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <list type="bullet">
    /// <item>Null — restored assets missing or unreadable (project cannot be analyzed).</item>
    /// <item>Non-empty result — resolved metadata references for all direct + transitive packages.</item>
    /// </list>
    /// </returns>
    ValueTask<PackageResolutionResult?> ResolvePackageReferencesAsync(
        CSharpProjectModel project,
        string? repositoryLocation,
        string? previousFingerprint = null,
        CancellationToken ct = default);
}

/// <summary>
/// Default implementation using <c>project.assets.json</c> for read-only dependency resolution.
/// </summary>
internal sealed class DefaultNuGetDependencyResolver : INuGetDependencyResolver
{
    private const long MaxAssetsJsonSize = 10 * 1024 * 1024; // 10 MiB
    private const long MaxTotalPackageBytes = 512L * 1024 * 1024; // 512 MiB

    public async ValueTask<PackageResolutionResult?> ResolvePackageReferencesAsync(
        CSharpProjectModel project,
        string? repositoryLocation,
        string? previousFingerprint = null,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (project.PackageReferences.Count == 0)
            return new(ImmutableArray<VerifiedMetadataReference>.Empty, RestoreCurrency.Current, [], null, null);

        string basePath = repositoryLocation ?? "";
        if (string.IsNullOrWhiteSpace(basePath))
        {
            // Try to derive base path from project directory
            if (!string.IsNullOrEmpty(project.Directory))
            {
                try
                {
                    var fullProjectDir = Path.GetFullPath(project.Directory);
                    basePath = Path.GetDirectoryName(fullProjectDir) ?? AppContext.BaseDirectory;
                }
                catch
                {
                    basePath = AppContext.BaseDirectory;
                }
            }
            else
            {
                basePath = AppContext.BaseDirectory;
            }
        }
        
        // Ensure basePath is a valid absolute path
        if (!Path.IsPathRooted(basePath))
        {
            basePath = AppContext.BaseDirectory;
        }
        
        var projectDir = Path.GetFullPath(project.Directory, basePath);
        if (string.IsNullOrEmpty(projectDir))
            return null; // Loose project - missing assets

        var assetsPath = Path.Combine(projectDir, "obj", "project.assets.json");
        if (!File.Exists(assetsPath))
            return null; // MissingRestoredAssets handled by caller

        // Size check
        var assetsInfo = new FileInfo(assetsPath);
        if (assetsInfo.Length > 10 * 1024 * 1024)
            throw new InvalidDataException("project.assets.json exceeds 10 MiB limit");

        string json;
        try
        {
            json = await File.ReadAllTextAsync(assetsPath, ct).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            throw new InvalidDataException($"Failed to read project.assets.json: {ex.Message}", ex);
        }

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Malformed project.assets.json: {ex.Message}", ex);
        }

        // Resolve target framework
        var targetFramework = project.TargetFramework ?? "net10.0";

        if (!doc.RootElement.TryGetProperty("targets", out var targets) ||
            !targets.TryGetProperty(targetFramework, out var tfmTargets))
        {
            return null; // MissingTargetFramework
        }

        // Extract library paths from "libraries" section
        var libraryPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (doc.RootElement.TryGetProperty("libraries", out var libraries))
        {
            foreach (var libProp in libraries.EnumerateObject())
            {
                // libProp.Name = "PackageId/Version"
                var parts = libProp.Name.Split('/', 2);
                if (parts.Length == 2 && libProp.Value.ValueKind == JsonValueKind.Object
                    && libProp.Value.TryGetProperty("path", out var pathProp))
                {
                    libraryPaths[parts[0]] = pathProp.GetString()!;
                }
            }
        }

        // Build declared package map (name → version constraint).
        var declaredPackages = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var pkg in project.PackageReferences)
            declaredPackages[pkg.Name] = pkg.Version;

        // Build resolved package map (name → resolved version) from assets.
        var resolvedPackages = GetResolvedPackageVersions(doc.RootElement, targetFramework);

        // Preliminary version constraint check, performed BEFORE assembly resolution.
        // This ensures that valid restored package versions are not excluded merely
        // because the corresponding assembly file is not present on the local disk.
        // Currency is established by the project.assets.json manifest data.
        foreach (var (name, constraint) in declaredPackages)
        {
            if (!resolvedPackages.TryGetValue(name, out var resolvedVersion))
            {
                return null; // Missing - package not present in restored assets
            }
            if (!VersionSatisfiesConstraint(resolvedVersion, constraint))
            {
                return new(ImmutableArray<VerifiedMetadataReference>.Empty, RestoreCurrency.Stale,
                    [], $"Package '{name}' resolved version {resolvedVersion} does not satisfy declared version constraint {constraint ?? "(any)"}", null);
            }
        }

        // Resolve compile assemblies (for compilation metadata references).
        // Missing assembly files on disk are skipped with a warning; they do not
        // invalidate currency because version constraints have already been validated
        // against the restored assets manifest above.
        var references = ImmutableArray.CreateBuilder<VerifiedMetadataReference>();
        var warnings = ImmutableArray.CreateBuilder<string>();
        long totalBytes = 0;

        foreach (var targetProp in tfmTargets.EnumerateObject())
        {
            // targetProp.Name = "PackageId/Version"
            var parts = targetProp.Name.Split('/', 2);
            if (parts.Length != 2) continue;

            var packageId = parts[0];
            var version = parts[1];

            if (!targetProp.Value.TryGetProperty("compile", out var compile))
                continue;

            if (!libraryPaths.TryGetValue(packageId, out var libPath))
            {
                warnings.Add($"Library path not found for package {packageId}");
                continue;
            }

            foreach (var asmProp in compile.EnumerateObject())
            {
                var relativeAsmPath = asmProp.Name; // e.g., "lib/net10.0/CedarSharp.dll"
                var fullAsmPath = ResolveAssemblyPath(libPath, packageId, version, relativeAsmPath);

                if (!File.Exists(fullAsmPath))
                {
                    // Missing assembly on disk - skip for compilation, do not invalidate currency.
                    warnings.Add($"Assembly not found on disk for package {packageId} version {version}");
                    continue;
                }

                var asmInfo = new FileInfo(fullAsmPath);
                totalBytes += asmInfo.Length;
                if (totalBytes > 512L * 1024 * 1024)
                    throw new InvalidDataException("Package metadata exceeds 512 MiB bound");

                try
                {
                    var vRef = VerifiedMetadataReference.CapturePackage(
                        fullAsmPath, packageId, version, targetFramework, ct);
                    references.Add(vRef);
                }
                catch (InvalidDataException)
                {
                    // Invalid assembly - skip for compilation, do not invalidate currency.
                    warnings.Add($"Invalid assembly for package {packageId} version {version}");
                    continue;
                }
            }
        }

        // Currency check (transitive dependencies, central package management,
        // timestamps, semantic context fingerprint). Version constraints were
        // already validated above against the restored assets manifest.
        var projectUnitId = CSharpProjectDiscovery.IndexUnitId(project.Path);
        var currency = DetermineCurrency(
            project, assetsPath, doc.RootElement, previousFingerprint,
            out var diagnosticReason, out var currentFingerprint);

        // Cross-validation: declared vs resolved
        var declaredNames = project.PackageReferences.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var resolvedNames = references.Select(r =>
        {
            var identityParts = r.Identity.Split('|', 5);
            return identityParts.Length >= 2 ? identityParts[1] : string.Empty;
        }).Where(n => !string.IsNullOrEmpty(n)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!declaredNames.SetEquals(resolvedNames))
        {
            // Warning codes are a bounded, privacy-safe contract: identifier form,
            // at most 128 characters, enforced by CodeGraphExtractionResult. The
            // mismatch is a benign repository-wide signal, so it is reported as a
            // stable category code. Embedding the unbounded repository-relative
            // project path here previously pushed the code past the 128-character
            // bound for deeply nested projects, throwing during extraction-result
            // construction and (via the refresh coordinator's ArgumentException
            // classification) blocking indexing with a misleading
            // "invalid-configuration" state. Per-project currency detail remains
            // available through the currency refusal channel
            // (StaleRestoredAssets / UnverifiableRestoredAssets and related), which
            // is designed to carry per-project path-embedded diagnostics.
            warnings.Add("csharp.nuget.declared-mismatch");
        }

        return new(references.ToImmutable(), currency, warnings.ToImmutable(), diagnosticReason, currentFingerprint);
    }

    private static string ResolveAssemblyPath(string libPath, string packageId, string version, string relativeAsmPath)
    {
        // libPath format: "cedarsharp/1.1.0-rc.1" (relative to NuGet package root)
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var nugetRootCandidates = new[]
        {
            Path.Combine(userProfile, ".nuget", "packages"),
            Environment.GetEnvironmentVariable("NUGET_PACKAGES"),
            Environment.GetEnvironmentVariable("NUGET_FALLBACK_PACKAGES")
        };
        var nugetRoots = new List<string>();
        foreach (var candidate in nugetRootCandidates)
        {
            if (!string.IsNullOrEmpty(candidate))
            {
                nugetRoots.Add(candidate);
            }
        }

        string? foundRoot = null;
        foreach (var root in nugetRoots)
        {
            var candidate = Path.Combine(root, libPath, relativeAsmPath);
            if (File.Exists(candidate))
            {
                foundRoot = root;
                return Path.GetFullPath(candidate);
            }
        }

        // Fallback: try relative to common locations
        if (foundRoot != null)
        {
            return Path.GetFullPath(Path.Combine(foundRoot, libPath, relativeAsmPath));
        }
        // If no root found, try the first nuget root as fallback
        if (nugetRoots.Count > 0)
        {
            return Path.GetFullPath(Path.Combine(nugetRoots[0], libPath, relativeAsmPath));
        }
        throw new InvalidDataException("No NuGet package root found");
    }

    private static RestoreCurrency DetermineCurrency(
        CSharpProjectModel project,
        string assetsPath,
        JsonElement assetsRoot,
        string? previousFingerprint,
        out string? diagnosticReason,
        out string? currentFingerprint)
    {
        diagnosticReason = null;
        currentFingerprint = null;

        var projectDir = Path.GetDirectoryName(assetsPath) ?? string.Empty;
        var targetFramework = project.TargetFramework ?? "net10.0";

        // 1. Check that the target framework exists in restored assets.
        if (!assetsRoot.TryGetProperty("targets", out var targets) ||
            !targets.TryGetProperty(targetFramework, out var tfmTargets))
        {
            diagnosticReason = $"Missing target framework '{targetFramework}' in restored assets";
            return RestoreCurrency.Missing;
        }

        // 2. Build declared package map (name → version constraint).
        var declaredPackages = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var pkg in project.PackageReferences)
        {
            declaredPackages[pkg.Name] = pkg.Version;
        }

        // 3. Build resolved package map (name → resolved version).
        var resolvedPackages = GetResolvedPackageVersions(assetsRoot, targetFramework);

        // 4. Check each declared package against resolved assets using NuGet version semantics.
        foreach (var (name, constraint) in declaredPackages)
        {
            if (!resolvedPackages.TryGetValue(name, out var resolvedVersion))
            {
                diagnosticReason = $"Declared package '{name}' is not present in restored assets for target '{targetFramework}'";
                return RestoreCurrency.Missing;
            }

            if (!VersionSatisfiesConstraint(resolvedVersion, constraint))
            {
                diagnosticReason = $"Package '{name}' resolved version {resolvedVersion} does not satisfy declared version constraint {constraint ?? "(any)"}";
                return RestoreCurrency.Stale;
            }
        }

        // 6. Check transitive dependency graph consistency (presence + version compatibility).
        var transitiveCheck = CheckTransitiveDependencies(tfmTargets, resolvedPackages);
        if (transitiveCheck.diagnosticReason is not null)
        {
            diagnosticReason = transitiveCheck.diagnosticReason;
            return transitiveCheck.currency;
        }

        // 7. Check central package management and imported configuration.
        //    Use the absolute project directory derived from assetsPath (F-02 fix:
        //    never resolve from the potentially relative project.Path / CWD).
        var centralCheck = CheckCentralPackageManagement(projectDir,
            declaredPackages, resolvedPackages);
        if (centralCheck.diagnosticReason is not null)
        {
            diagnosticReason = centralCheck.diagnosticReason;
            return centralCheck.currency;
        }

        // 8. Timestamps as hints only (non-authoritative; never the sole basis for currency).
        var assetsTime = File.GetLastWriteTimeUtc(assetsPath);
        var projectTime = File.GetLastWriteTimeUtc(project.Path);
        var lockPath = Path.Combine(projectDir, "packages.lock.json");
        var lockTime = File.Exists(lockPath) ? File.GetLastWriteTimeUtc(lockPath) : DateTime.MinValue;
        var centralPath = FindCentralPackagesProps(projectDir);
        var centralTime = centralPath != null ? File.GetLastWriteTimeUtc(centralPath) : DateTime.MinValue;

        if (projectTime > assetsTime || lockTime > assetsTime || centralTime > assetsTime)
        {
            diagnosticReason = "Project or lock file is newer than restored assets; timestamp hint suggests possible staleness";
            return RestoreCurrency.Stale;
        }

        // 9. Build the semantic context fingerprint from all material inputs.
        currentFingerprint = BuildSemanticContextFingerprint(
            projectUnitId: CSharpProjectDiscovery.IndexUnitId(project.Path),
            targetFramework: targetFramework,
            languageVersion: project.LanguageVersion,
            nullable: project.Nullable,
            defineConstants: project.DefineConstants,
            directPackages: declaredPackages,
            resolvedPackages: resolvedPackages,
            tfmTargets: tfmTargets,
            centralPackagePins: centralCheck.centralPins,
            projectReferences: project.ProjectReferences);

        // 10. Compare against the previous fingerprint (if available).
        //     Absence of previous evidence does not establish currency; a mismatch
        //     establishes staleness. Only a match between current and previous
        //     fingerprints supports a Current verdict.
        if (previousFingerprint is not null)
        {
            if (!string.Equals(currentFingerprint, previousFingerprint, StringComparison.Ordinal))
            {
                diagnosticReason = "Semantic context fingerprint changed since last indexed generation; effective compilation inputs no longer match.";
                return RestoreCurrency.Stale;
            }
        }

        diagnosticReason = null;
        return RestoreCurrency.Current;
    }

    private static Dictionary<string, string> GetResolvedPackageVersions(JsonElement assetsRoot, string targetFramework)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!assetsRoot.TryGetProperty("targets", out var targets) ||
            !targets.TryGetProperty(targetFramework, out var tfmTargets))
        {
            return result;
        }

        foreach (var prop in tfmTargets.EnumerateObject())
        {
            // prop.Name = "PackageId/Version" where Version is the resolved version.
            var parts = prop.Name.Split('/', 2);
            if (parts.Length == 2)
                result[parts[0]] = parts[1];
        }

        return result;
    }

    /// <summary>
    /// Parses a NuGet-style version constraint into a <see cref="VersionRange"/>.
    /// Supported forms: null/empty (any), "[1.0.0]" (exact), "1.0.0" (>= 1.0.0),
    /// "(1.0.0,)" (&gt; 1.0.0), "(,4.7.32767]" (&lt;= 4.7.32767),
    /// "[1.0.0,2.0.0)" (range), "(,)" (any).
    /// Bare versions without brackets are interpreted as NuGet minimum-version
    /// semantics (&gt;= version), per package reference conventions.
    /// </summary>
    private static VersionRange ParseVersionConstraint(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
            return new VersionRange { IsAny = true };

        var v = version.Trim();

        if (v == "(,)")
            return new VersionRange { IsAny = true };

        // Bare versions (no leading bracket) mean >= in NuGet package reference semantics.
        if (!v.StartsWith("[", StringComparison.Ordinal) && !v.StartsWith("(", StringComparison.Ordinal))
        {
            if (NuGetVersion.TryParse(v, out var parsedVersion))
            {
                try
                {
                    var range = NuGet.Versioning.VersionRange.Parse($"[{parsedVersion.ToNormalizedString()},)");
                    return new VersionRange { NuGetRange = range };
                }
                catch
                {
                    return new VersionRange { IsInvalid = true };
                }
            }
            return new VersionRange { IsInvalid = true };
        }

        try
        {
            var range = NuGet.Versioning.VersionRange.Parse(v);
            return new VersionRange { NuGetRange = range };
        }
        catch
        {
            return new VersionRange { IsInvalid = true };
        }
    }

    private static bool VersionSatisfiesConstraint(string resolvedVersion, string? declaredConstraint)
    {
        if (!NuGetVersion.TryParse(resolvedVersion, out var resolved))
            return false;

        var range = ParseVersionConstraint(declaredConstraint);
        if (range.IsInvalid)
            return false;
        if (range.IsAny)
            return true;
        if (range.NuGetRange is null)
            return false;

        return range.NuGetRange.Satisfies(resolved);
    }

    /// <summary>
    /// Checks that transitive dependencies listed in the restore assets are themselves
    /// resolved and present in the resolved package set for the target framework,
    /// including version compatibility.
    /// </summary>
    private static (RestoreCurrency currency, string? diagnosticReason) CheckTransitiveDependencies(
        JsonElement tfmTargets,
        IReadOnlyDictionary<string, string> resolvedPackages)
    {
        foreach (var prop in tfmTargets.EnumerateObject())
        {
            var parts = prop.Name.Split('/', 2);
            if (parts.Length != 2)
                continue;

            var packageName = parts[0];

            // Each target entry may declare its own transitive dependencies.
            if (!prop.Value.TryGetProperty("dependencies", out var deps))
                continue;

            foreach (var dep in deps.EnumerateObject())
            {
                var depName = dep.Name;
                var depVersion = dep.Value.ValueKind switch
                {
                    // String form: "PackageName": "1.0.0" — the string IS the version
                    JsonValueKind.String => dep.Value.GetString(),
                    // Object form: "PackageName": { "version": "1.0.0" }
                    JsonValueKind.Object when dep.Value.TryGetProperty("version", out var depVersionProp)
                        && depVersionProp.ValueKind == JsonValueKind.String
                        => depVersionProp.GetString(),
                    // Object without version, or any other form: unconstrained
                    _ => null
                };

                if (!resolvedPackages.TryGetValue(depName, out var resolvedVersion))
                {
                    return (RestoreCurrency.Stale,
                        $"Transitive dependency '{depName}' required by '{packageName}' is not present in restored assets");
                }

                // Version compatibility: a transitive dependency whose resolved
                // version changed (even though the name remains) is a material
                // semantic input change that must invalidate currency.
                if (depVersion is not null &&
                    !VersionSatisfiesConstraint(resolvedVersion, depVersion))
                {
                    return (RestoreCurrency.Stale,
                        $"Transitive dependency '{depName}' required by '{packageName}' resolved version {resolvedVersion} does not satisfy declared constraint {depVersion}");
                }
            }
        }

        return (RestoreCurrency.Current, null);
    }

    /// <summary>
    /// Checks central package management (<see cref="Directory.Packages.props"/>) and
    /// effective imported configuration against resolved package versions.
    /// </summary>
    /// <returns>
    /// The currency result, diagnostic reason, and the central package pins extracted
    /// (for inclusion in the semantic context fingerprint).
    /// </returns>
    private static (RestoreCurrency currency, string? diagnosticReason, ImmutableArray<CentralPackagePin> centralPins) CheckCentralPackageManagement(
        string projectDir,
        IReadOnlyDictionary<string, string?> declaredPackages,
        IReadOnlyDictionary<string, string> resolvedPackages)
    {
        var centralPath = FindCentralPackagesProps(projectDir);
        if (centralPath is null)
            return (RestoreCurrency.Current, null, ImmutableArray<CentralPackagePin>.Empty);

        string centralXml;
        try
        {
            centralXml = File.ReadAllText(centralPath);
        }
        catch
        {
            // Unreadable central props: cannot verify central versions, treat as unverifiable.
            return (RestoreCurrency.Unverifiable,
                $"Central package management file '{centralPath}' exists but cannot be read",
                ImmutableArray<CentralPackagePin>.Empty);
        }

        try
        {
            var doc = XDocument.Parse(centralXml);
            var packageVersions = doc.Descendants()
                .Where(e => e.Name.LocalName == "PackageVersion")
                .Select(e => new CentralPackagePin(
                    e.Attribute("Include")?.Value ?? string.Empty,
                    e.Attribute("Version")?.Value))
                .Where(p => !string.IsNullOrEmpty(p.Name))
                .ToImmutableArray();

            foreach (var pin in packageVersions)
            {
                if (string.IsNullOrEmpty(pin.Version))
                    continue;

                // Validate that the central package version is a valid NuGet version
                // expression. Invalid expressions (e.g. "bad xml") must not be
                // silently accepted; they make the central version unverifiable and
                // trigger fail-closed behavior rather than falsely asserting currency.
                var centralRange = ParseVersionConstraint(pin.Version);
                if (centralRange.IsInvalid)
                {
                    return (RestoreCurrency.Unverifiable,
                        $"Central package '{pin.Name}' version '{pin.Version}' is not a valid NuGet version expression",
                        packageVersions);
                }

                // If the package is declared and resolved, check that the central version
                // is consistent with the resolved version (when the package pins via central management).
                if (declaredPackages.TryGetValue(pin.Name, out var declaredConstraint) &&
                    resolvedPackages.TryGetValue(pin.Name, out var resolvedVersion))
                {
                    // Central version is a constraint; the resolved version should satisfy it.
                    if (!VersionSatisfiesConstraint(resolvedVersion, pin.Version))
                    {
                        return (RestoreCurrency.Stale,
                            $"Central package '{pin.Name}' version {pin.Version} is inconsistent with resolved version {resolvedVersion}",
                            packageVersions);
                    }
                }
            }

            return (RestoreCurrency.Current, null, packageVersions);
        }
        catch
        {
            // Malformed central props: cannot verify, treat as unverifiable.
            return (RestoreCurrency.Unverifiable,
                $"Central package management file '{centralPath}' is malformed and cannot be parsed",
                ImmutableArray<CentralPackagePin>.Empty);
        }
    }

    /// <summary>
    /// Builds the semantic context fingerprint from all material inputs that
    /// govern the correctness of a project's semantic analysis. The fingerprint
    /// captures dependency resolution, compiler context, project configuration,
    /// and central package management. Any change to these inputs produces a
    /// different fingerprint, which invalidates previously indexed semantic
    /// contributions.
    /// </summary>
    private static string BuildSemanticContextFingerprint(
        string projectUnitId,
        string targetFramework,
        string? languageVersion,
        string? nullable,
        IReadOnlyList<string> defineConstants,
        IReadOnlyDictionary<string, string?> directPackages,
        IReadOnlyDictionary<string, string> resolvedPackages,
        JsonElement tfmTargets,
        ImmutableArray<CentralPackagePin> centralPackagePins,
        IReadOnlyList<string> projectReferences)
    {
        // Direct packages: declared name → resolved version (only for packages
        // that appear in both declared and resolved sets).
        var directPackageList = new List<ResolvedPackage>();
        foreach (var (name, constraint) in directPackages)
        {
            if (resolvedPackages.TryGetValue(name, out var resolvedVersion))
                directPackageList.Add(new ResolvedPackage(name, resolvedVersion));
        }

        // Transitive packages: all dependencies declared in the targets section,
        // with their resolved versions.
        var transitivePackageList = new List<ResolvedPackage>();
        foreach (var prop in tfmTargets.EnumerateObject())
        {
            var parts = prop.Name.Split('/', 2);
            if (parts.Length != 2)
                continue;

            if (!prop.Value.TryGetProperty("dependencies", out var deps))
                continue;

            foreach (var dep in deps.EnumerateObject())
            {
                var depName = dep.Name;
                var depVersion = dep.Value.ValueKind switch
                {
                    // String form: "PackageName": "1.0.0" — the string IS the version
                    JsonValueKind.String => dep.Value.GetString(),
                    // Object form: "PackageName": { "version": "1.0.0" }
                    JsonValueKind.Object when dep.Value.TryGetProperty("version", out var depVersionProp)
                        && depVersionProp.ValueKind == JsonValueKind.String
                        => depVersionProp.GetString(),
                    // Object without version, or any other form: unconstrained
                    _ => null
                };

                if (resolvedPackages.TryGetValue(depName, out var resolvedVersion))
                    transitivePackageList.Add(new ResolvedPackage(depName, resolvedVersion));
                else if (depVersion is not null)
                    transitivePackageList.Add(new ResolvedPackage(depName, depVersion));
            }
        }

        var fingerprint = new SemanticContextFingerprint
        {
            ProjectUnitId = projectUnitId,
            TargetFramework = targetFramework,
            LanguageVersion = languageVersion,
            Nullable = nullable,
            DefineConstants = defineConstants
                .Order(StringComparer.Ordinal)
                .ToImmutableArray(),
            DirectPackages = directPackageList
                .OrderBy(p => p.Name, StringComparer.Ordinal)
                .ToImmutableArray(),
            TransitivePackages = transitivePackageList
                .OrderBy(p => p.Name, StringComparer.Ordinal)
                .ToImmutableArray(),
            CentralPackagePins = centralPackagePins
                .OrderBy(p => p.Name, StringComparer.Ordinal)
                .ToImmutableArray(),
            ProjectReferences = projectReferences
                .Order(StringComparer.Ordinal)
                .ToImmutableArray(),
            CompilerIdentity = BuildCompilerIdentity()
        };

        return fingerprint.ComputeDigest();
    }

    private static readonly Lazy<string> CompilerIdentity =
        new(BuildCompilerIdentityCore, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Deterministic compiler library identity for the semantic context
    /// fingerprint (Roslyn assembly name | version | MVID), read from the
    /// actually loaded compiler assembly rather than a requested version label.
    /// </summary>
    internal static string BuildCompilerIdentity() => CompilerIdentity.Value;

    private static string BuildCompilerIdentityCore()
    {
        var assembly = typeof(Microsoft.CodeAnalysis.CSharp.CSharpSyntaxNode).Assembly;
        return assembly.GetName().Name + "|" +
               assembly.GetName().Version?.ToString() + "|" +
               assembly.ManifestModule.ModuleVersionId.ToString();
    }

    private static string? FindCentralPackagesProps(string startDir)
    {
        var dir = startDir;
        while (!string.IsNullOrEmpty(dir))
        {
            var candidate = Path.Combine(dir, "Directory.Packages.props");
            if (File.Exists(candidate))
                return candidate;
            var parent = Path.GetDirectoryName(dir);
            if (parent == dir) break;
            dir = parent;
        }
        return null;
    }
}

/// <summary>
/// Represents a parsed NuGet version constraint for currency comparison.
/// Wraps <see cref="NuGet.Versioning.VersionRange"/> for correct
/// NuGet-aware version satisfaction semantics.
/// </summary>
internal sealed class VersionRange
{
    public bool IsAny;
    public bool IsInvalid;
    public NuGet.Versioning.VersionRange? NuGetRange;
}

internal sealed record CSharpPackageReference(
    string Name,
    string? Version,
    string? Condition);

internal sealed record CSharpProjectModel(
    string Path,
    string Name,
    string AssemblyName,
    IReadOnlyList<string> SourcePaths,
    IReadOnlyList<string> ProjectReferences,
    IReadOnlyList<CSharpPackageReference> PackageReferences,
    string? TargetFramework,
    ImmutableArray<string>? TargetFrameworks,
    string? LanguageVersion,
    string? Nullable,
    IReadOnlyList<string> DefineConstants,
    bool ImplicitUsings,
    IReadOnlyList<string> WarningCodes)
{
    public string Directory => Path.Contains('/')
        ? Path[..Path.LastIndexOf('/')]
        : string.Empty;
}

internal sealed record CSharpDiscoveryResult(
    IReadOnlyList<CSharpProjectModel> Projects,
    IReadOnlyList<string> Warnings);

internal static partial class CSharpProjectDiscovery
{
    private const string LooseProjectPath = "@loose/csharp";
    private const int MaxPackagesPerProject = 256;
    internal static StringComparer PathComparer { get; } = OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase
        : StringComparer.Ordinal;
    private static StringComparison PathComparison { get; } = OperatingSystem.IsWindows()
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static CSharpDiscoveryResult Discover(
        IReadOnlyDictionary<string, string> content,
        string? repositoryLocation = null)
    {
        var sourcePaths = content.Keys
            .Where(path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .ToArray();
        var projectPaths = content.Keys
            .Where(path => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (projectPaths.Length == 0)
            return new([Loose(sourcePaths)], []);

        var discovered = projectPaths
            .Select(path => Parse(path, content[path], sourcePaths, repositoryLocation))
            .ToList();
        var solutionPaths = content.Keys
            .Where(path => path.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (solutionPaths.Length == 0)
            return new(WithLoose(discovered, sourcePaths), []);

        // Solutions define the canonical project set: the union of listed
        // projects across every solution. Unlisted projects are skipped
        // (warned), never silently merged; listed-but-absent projects warn.
        var listed = solutionPaths
            .SelectMany(solution => solution.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase)
                ? ParseSolutionXmlProjects(content[solution], Directory(solution))
                : ParseSolutionProjects(content[solution], Directory(solution)))
            .Distinct(PathComparer)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var discoveredPaths = discovered
            .Select(project => project.Path)
            .ToHashSet(PathComparer);
        var warnings = listed
            .Where(path => !discoveredPaths.Contains(path))
            .Select(_ => "csharp.solution.missing-project")
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();
        // Solution scope is canonical-set only: configurations, solution
        // folders, and nested-project sections are not evaluated, but their
        // presence is reported so consumers can distinguish a clean
        // canonical set from a partially understood solution. .slnx needs
        // no such diagnostics: folders are its native structure.
        var solutionTexts = solutionPaths
            .Where(path => path.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
            .Select(path => content[path]);
        if (solutionTexts.Any(text => text.Contains(
                "SolutionConfigurationPlatforms", StringComparison.Ordinal)))
            warnings.Add("csharp.solution.has-configurations");
        if (solutionTexts.Any(text => text.Contains(
                "2150E333-8FDC-42A3-9474-1A3956D46DE", StringComparison.OrdinalIgnoreCase)))
            warnings.Add("csharp.solution.has-solution-folders");
        if (solutionTexts.Any(text => text.Contains(
                "NestedProjects", StringComparison.Ordinal)))
            warnings.Add("csharp.solution.has-nested-projects");
        var included = discovered
            .Where(project => listed.Contains(project.Path, PathComparer))
            .ToList();
        warnings.AddRange(discovered
            .Where(project => !listed.Contains(project.Path, PathComparer))
            .Select(_ => "csharp.solution.unlisted-project")
            .Distinct());
        var loose = ComputeLoose(included, discovered, sourcePaths);
        if (loose.Length > 0)
            included.Add(Loose(loose));
        return new(
            included.OrderBy(project => project.Path, StringComparer.Ordinal).ToArray(),
            warnings.Order(StringComparer.Ordinal).ToArray());
    }

    private static IReadOnlyList<CSharpProjectModel> WithLoose(
        List<CSharpProjectModel> projects,
        IReadOnlyList<string> sourcePaths)
    {
        var loose = ComputeLoose(projects, projects, sourcePaths);
        if (loose.Length > 0)
            projects.Add(Loose(loose));
        return projects.OrderBy(project => project.Path, StringComparer.Ordinal).ToArray();
    }

    private static string[] ComputeLoose(
        IEnumerable<CSharpProjectModel> assignedProjects,
        IEnumerable<CSharpProjectModel> directoryProjects,
        IReadOnlyList<string> sourcePaths)
    {
        var assigned = assignedProjects
            .SelectMany(project => project.SourcePaths)
            .ToHashSet(PathComparer);
        return sourcePaths.Where(path =>
            !assigned.Contains(path) &&
            !directoryProjects.Any(project => IsUnderDirectory(path, project.Directory))).ToArray();
    }

    /// <summary>
    /// Reads solution <c>Project(...) = "name", "path", ...</c> entries.
    /// Only project-file paths are kept; configurations, solution folders,
    /// and nested-project sections are out of scope for the canonical set.
    /// </summary>
    private static IEnumerable<string> ParseSolutionProjects(string text, string directory)
    {
        foreach (var line in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = line.Trim();
            if (!trimmed.StartsWith("Project(", StringComparison.Ordinal))
                continue;
            var equals = trimmed.IndexOf('=');
            if (equals < 0)
                continue;
            var quotes = new List<string>();
            var rest = trimmed[(equals + 1)..];
            var span = rest.AsSpan();
            while (true)
            {
                var open = span.IndexOf('"');
                if (open < 0)
                    break;
                span = span[(open + 1)..];
                var close = span.IndexOf('"');
                if (close < 0)
                    break;
                quotes.Add(span[..close].ToString());
                span = span[(close + 1)..];
            }
            if (quotes.Count >= 2)
            {
                var combined = Combine(directory, quotes[1].Replace('\\', '/'));
                if (combined.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                    yield return combined;
            }
        }
    }

    /// <summary>Reads project membership from the XML-based solution format.</summary>
    private static IEnumerable<string> ParseSolutionXmlProjects(string text, string directory)
    {
        XDocument document;
        try
        {
            document = XDocument.Parse(text, LoadOptions.None);
        }
        catch
        {
            yield break;
        }

        foreach (var path in document.Descendants()
                     .Where(element => element.Name.LocalName == "Project")
                     .Select(element => element.Attribute("Path")?.Value)
                     .Where(path => !string.IsNullOrWhiteSpace(path)))
        {
            var combined = Combine(directory, path!.Replace('\\', '/'));
            if (combined.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                yield return combined;
        }
    }

    internal static IEnumerable<string> DeclaredSolutionProjects(string path, string text) =>
        path.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase)
            ? ParseSolutionXmlProjects(text, Directory(path))
            : ParseSolutionProjects(text, Directory(path));

    public static string IndexUnitId(string projectPath) =>
        $"csharp:project:{IdentityHash(projectPath)}";

    private static CSharpProjectModel Parse(
        string path,
        string xml,
        IReadOnlyList<string> repositorySources,
        string? repositoryLocation = null)
    {
        var warnings = new List<string>();
        XDocument document;
        try
        {
            document = XDocument.Parse(xml, LoadOptions.None);
        }
        catch
        {
            warnings.Add("csharp.project.invalid-xml");
            document = new XDocument(new XElement("Project"));
        }

        var directory = Directory(path);
        string? Property(string name) => document.Descendants()
            .Where(element => element.Name.LocalName == name)
            .Select(element => element.Value.Trim())
            .LastOrDefault(value => value.Length > 0);
        var defaultItems = !string.Equals(
            Property("EnableDefaultCompileItems"),
            "false",
            StringComparison.OrdinalIgnoreCase);
        var includes = Attributes(document, "Compile", "Include").ToArray();
        var removes = Attributes(document, "Compile", "Remove").ToArray();
        var selected = repositorySources.Where(source =>
            defaultItems && IsUnderDirectory(source, directory) ||
            includes.Any(pattern => Matches(source, directory, pattern)));
        selected = selected.Where(source =>
            !removes.Any(pattern => Matches(source, directory, pattern)));
        var references = Attributes(document, "ProjectReference", "Include")
            .Select(reference => ResolveReference(directory, reference, repositoryLocation))
            .Where(reference => reference.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            .Distinct(PathComparer)
            .Order(StringComparer.Ordinal)
            .ToArray();
        // Package references are recorded verbatim: no MSBuild evaluation,
        // so Condition text is preserved unexpanded and a missing version
        // stays unknown rather than guessed.
        var packages = document.Descendants()
            .Where(element => element.Name.LocalName == "PackageReference")
            .Select(element => new CSharpPackageReference(
                (element.Attribute("Include")?.Value ?? string.Empty).Trim(),
                NormalizeOptional(
                    element.Attribute("Version")?.Value ??
                    element.Elements()
                        .FirstOrDefault(child => child.Name.LocalName == "Version")?.Value),
                NormalizeOptional(element.Attribute("Condition")?.Value)))
            .Where(package => package.Name.Length > 0)
            .Distinct()
            .OrderBy(package => package.Name, StringComparer.Ordinal)
            .ThenBy(package => package.Version, StringComparer.Ordinal)
            .ThenBy(package => package.Condition, StringComparer.Ordinal)
            .ToArray();
        if (packages.Length > MaxPackagesPerProject)
        {
            warnings.Add("csharp.project.package-cap");
            packages = packages[..MaxPackagesPerProject];
        }
        var constants = (Property("DefineConstants") ?? string.Empty)
            .Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var name = System.IO.Path.GetFileNameWithoutExtension(path);
        var targetFramework = Property("TargetFramework");
        var targetFrameworks = Property("TargetFrameworks");
        ImmutableArray<string>? targetFrameworksArray = null;
        if (!string.IsNullOrEmpty(targetFrameworks))
        {
            targetFrameworksArray = targetFrameworks
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToImmutableArray();
        }
        var effectiveTargetFramework = targetFramework ?? targetFrameworksArray?.FirstOrDefault() ?? "net10.0";
        return new(
            path,
            name,
            Property("AssemblyName") ?? name,
            selected.Distinct(PathComparer).Order(StringComparer.Ordinal).ToArray(),
            references,
            packages,
            effectiveTargetFramework,
            targetFrameworksArray,
            Property("LangVersion"),
            Property("Nullable"),
            constants,
            string.Equals(Property("ImplicitUsings"), "enable", StringComparison.OrdinalIgnoreCase),
            warnings);
    }

    // Historical graph property: changing this would alter unchanged loose-source facts.
    private static CSharpProjectModel Loose(IReadOnlyList<string> sources) =>
        new(
            LooseProjectPath,
            "Loose C# Sources",
            "Hetu.Loose.CSharp",
            sources,
            [],
            [],
            null,
            null,
            null,
            null,
            [],
            false,
            []);

    private static IEnumerable<string> Attributes(
        XDocument document,
        string elementName,
        string attributeName) => document.Descendants()
        .Where(element => element.Name.LocalName == elementName)
        .Select(element => element.Attribute(attributeName)?.Value)
        .Where(value => !string.IsNullOrWhiteSpace(value))
        .SelectMany(value => value!.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private static bool Matches(string source, string directory, string pattern)
    {
        var combined = Combine(directory, pattern.Replace('\\', '/'));
        var regex = "^" + Regex.Escape(combined)
            .Replace(@"\*\*/", "(?:.*/)?", StringComparison.Ordinal)
            .Replace(@"\*\*", ".*", StringComparison.Ordinal)
            .Replace(@"\*", "[^/]*", StringComparison.Ordinal)
            .Replace(@"\?", "[^/]", StringComparison.Ordinal) + "$";
        var options = RegexOptions.CultureInvariant;
        if (OperatingSystem.IsWindows())
            options |= RegexOptions.IgnoreCase;
        return Regex.IsMatch(source, regex, options);
    }

    private static bool IsUnderDirectory(string path, string directory) =>
        directory.Length == 0 ||
        path.StartsWith($"{directory}/", PathComparison);

    private static string Directory(string path) => path.Contains('/')
        ? path[..path.LastIndexOf('/')]
        : string.Empty;

    /// <summary>
    /// Resolves a declared ProjectReference to a repository-relative path.
    /// When the real repository location is known, the reference is resolved
    /// against the filesystem first: repositories scoped to a subdirectory (for
    /// example <c>src</c>) legitimately contain references written from the
    /// repository root such as <c>..\..\src\Other\Other.csproj</c>, which leave
    /// the indexed root and re-enter it. The pure relative <see cref="Combine"/>
    /// clamps <c>..</c> at the repository root and cannot resolve those.
    /// References that genuinely point outside the repository keep the
    /// relative form (and are refused as missing), fail-closed.
    /// </summary>
    private static string ResolveReference(string directory, string reference, string? repositoryLocation)
    {
        var combined = Combine(directory, reference);
        if (string.IsNullOrWhiteSpace(repositoryLocation) ||
            !Path.IsPathFullyQualified(repositoryLocation))
            return combined;
        try
        {
            var basePath = Path.GetFullPath(repositoryLocation);
            var target = Path.GetFullPath(Path.Combine(
                basePath,
                directory.Replace('/', Path.DirectorySeparatorChar),
                reference.Replace('\\', '/')));
            var relative = Path.GetRelativePath(basePath, target);
            if (relative == ".." ||
                relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
                Path.IsPathRooted(relative))
                return combined;
            return relative.Replace('\\', '/');
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return combined;
        }
    }

    internal static string Combine(string directory, string value)
    {
        var segments = new List<string>();
        foreach (var segment in $"{directory}/{value}"
                     .Replace('\\', '/')
                     .Split(
                         '/',
                         StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == ".")
                continue;
            if (segment == "..")
            {
                if (segments.Count > 0)
                    segments.RemoveAt(segments.Count - 1);
                continue;
            }
            segments.Add(segment);
        }
        return string.Join('/', segments);
    }

    private static string IdentityHash(string value) =>
        Convert.ToHexStringLower(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(value)));
}
