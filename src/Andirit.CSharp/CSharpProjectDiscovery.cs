using System.Collections.Immutable;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;

namespace Andirit;

/// <summary>
/// Currency state of restored assets relative to project configuration.
/// </summary>
internal enum RestoreCurrency
{
    /// <summary>Assets present, up-to-date, all assemblies found.</summary>
    Current = 0,

    /// <summary>Assets present but project configuration newer (non-limiting warning).</summary>
    Stale = 1,

    /// <summary>Assets missing or unreadable (limiting refusal).</summary>
    Missing = 2,

    /// <summary>Declared packages differ from resolved packages (warning).</summary>
    Inconsistent = 3,
}

/// <summary>
/// Result of resolving package references for a project.
/// </summary>
internal sealed record PackageResolutionResult(
    ImmutableArray<VerifiedMetadataReference> References,
    RestoreCurrency Currency,
    ImmutableArray<string> Warnings);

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
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (project.PackageReferences.Count == 0)
            return new(ImmutableArray<VerifiedMetadataReference>.Empty, RestoreCurrency.Current, []);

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
                if (parts.Length == 2 && libProp.Value.TryGetProperty("path", out var pathProp))
                {
                    libraryPaths[parts[0]] = pathProp.GetString()!;
                }
            }
        }

        // Resolve compile assemblies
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
                    // Missing assembly - will be caught by returning null overall
                    return null;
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
                    // Invalid assembly - treat as missing
                    return null;
                }
            }
        }

        // Currency check
        var currency = DetermineCurrency(project, assetsPath, doc.RootElement);

        // Cross-validation: declared vs resolved
        var declaredNames = project.PackageReferences.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var resolvedNames = references.Select(r =>
        {
            var identityParts = r.Identity.Split('|', 5);
            return identityParts.Length >= 2 ? identityParts[1] : string.Empty;
        }).Where(n => !string.IsNullOrEmpty(n)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!declaredNames.SetEquals(resolvedNames))
        {
            warnings.Add($"csharp.nuget.declared-mismatch:{project.Path}");
        }

        return new(references.ToImmutable(), currency, warnings.ToImmutable());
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
        JsonElement assetsRoot)
    {
        // Primary check: content-based comparison of declared vs resolved packages.
        // Timestamps are hints only; they must not be the sole basis for currency.
        var declaredNames = project.PackageReferences.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var resolvedNames = GetResolvedPackageNames(assetsRoot, project.TargetFramework ?? "net10.0");

        if (!declaredNames.SetEquals(resolvedNames))
            return RestoreCurrency.Stale;

        // Secondary check: timestamps as hints only.
        var assetsTime = File.GetLastWriteTimeUtc(assetsPath);
        var projectTime = File.GetLastWriteTimeUtc(project.Path);

        var projectDir = Path.GetDirectoryName(project.Path)!;
        var lockPath = Path.Combine(projectDir, "packages.lock.json");
        var lockTime = File.Exists(lockPath) ? File.GetLastWriteTimeUtc(lockPath) : DateTime.MinValue;

        var centralPath = FindCentralPackagesProps(projectDir);
        var centralTime = centralPath != null ? File.GetLastWriteTimeUtc(centralPath) : DateTime.MinValue;

        if (projectTime > assetsTime || lockTime > assetsTime || centralTime > assetsTime)
            return RestoreCurrency.Stale;

        return RestoreCurrency.Current;
    }

    private static HashSet<string> GetResolvedPackageNames(JsonElement assetsRoot, string targetFramework)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!assetsRoot.TryGetProperty("targets", out var targets) ||
            !targets.TryGetProperty(targetFramework, out var tfmTargets))
        {
            return result;
        }

        foreach (var prop in tfmTargets.EnumerateObject())
        {
            // prop.Name = "PackageId/Version"
            var parts = prop.Name.Split('/', 2);
            if (parts.Length == 2)
                result.Add(parts[0]);
        }

        return result;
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
        IReadOnlyDictionary<string, string> content)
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
            .Select(path => Parse(path, content[path], sourcePaths))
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
        IReadOnlyList<string> repositorySources)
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
            .Select(reference => Combine(directory, reference))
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
