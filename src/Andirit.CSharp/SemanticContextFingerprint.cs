using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Andirit;

/// <summary>
/// A deterministic, versioned fingerprint of all material semantic inputs
/// that govern the correctness of a project's semantic analysis.
///
/// The fingerprint establishes a trustworthy relationship between the effective
/// semantic inputs (dependency resolution, compiler context, project configuration,
/// central package management) and the indexed semantic state produced from them.
/// It is stored alongside the graph generation to which it applies and compared
/// on subsequent analyses to detect changes that would invalidate previously
/// published semantic contributions.
///
/// <para>Inputs intentionally excluded: filesystem timestamps, absolute machine
/// paths, and any input whose change cannot affect semantic binding.</para>
/// </summary>
internal sealed record SemanticContextFingerprint
{
    /// <summary>Schema version of the fingerprint format. Changing this invalidates all previously stored fingerprints.</para>
    public const string SchemaVersion = "semctx2";

    public string Schema { get; init; } = SchemaVersion;

    /// <summary>
    /// Effective compiler library identity (Roslyn assembly name | version | MVID).
    /// Compiler-only changes at identical content/options/reference inputs must
    /// change the fingerprint. The schema bump invalidates stored semctx1
    /// fingerprints by design.
    /// </summary>
    public string CompilerIdentity { get; init; } = string.Empty;

    /// <summary>Canonical index unit identity for the project.</summary>
    public string ProjectUnitId { get; init; } = string.Empty;

    /// <summary>Effective target framework moniker.</summary>
    public string TargetFramework { get; init; } = string.Empty;

    /// <summary>Effective language version (e.g. "12", "14").</summary>
    public string? LanguageVersion { get; init; }

    /// <summary>Effective nullable context ("enable", "disable", "annotations", "warnings").</summary>
    public string? Nullable { get; init; }

    /// <summary>Effective preprocessor symbols, sorted.</summary>
    public ImmutableArray<string> DefineConstants { get; init; } = ImmutableArray<string>.Empty;

    /// <summary>Direct package references: identity and resolved version.</summary>
    public ImmutableArray<ResolvedPackage> DirectPackages { get; init; } = ImmutableArray<ResolvedPackage>.Empty;

    /// <summary>Transitive packages resolved for the target framework: identity and resolved version.</summary>
    public ImmutableArray<ResolvedPackage> TransitivePackages { get; init; } = ImmutableArray<ResolvedPackage>.Empty;

    /// <summary>Central package management pins (Directory.Packages.props): identity and declared version.</summary>
    public ImmutableArray<CentralPackagePin> CentralPackagePins { get; init; } = ImmutableArray<CentralPackagePin>.Empty;

    /// <summary>Project reference identities, sorted.</summary>
    public ImmutableArray<string> ProjectReferences { get; init; } = ImmutableArray<string>.Empty;

    /// <summary>
    /// Computes a deterministic SHA-256 digest over all fingerprint fields.
    /// Identical effective inputs always produce the same digest.
    /// </summary>
    public string ComputeDigest()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Append(string value)
        {
            var data = Encoding.UTF8.GetBytes(value);
            var lengthBytes = new byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(lengthBytes, data.Length);
            hash.AppendData(lengthBytes);
            hash.AppendData(data);
        }

        Append(Schema);
        Append(ProjectUnitId);
        Append(TargetFramework);
        Append(LanguageVersion ?? string.Empty);
        Append(Nullable ?? string.Empty);

        foreach (var constant in DefineConstants)
            Append(constant);

        foreach (var pkg in DirectPackages)
        {
            Append(pkg.Name);
            Append(pkg.Version ?? string.Empty);
        }

        foreach (var pkg in TransitivePackages)
        {
            Append(pkg.Name);
            Append(pkg.Version ?? string.Empty);
        }

        foreach (var pin in CentralPackagePins)
        {
            Append(pin.Name);
            Append(pin.Version ?? string.Empty);
        }

        foreach (var reference in ProjectReferences)
            Append(reference);

        Append(CompilerIdentity);

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }
}

/// <summary>A resolved package identity: package name and resolved version.</summary>
internal sealed record ResolvedPackage(string Name, string? Version);

/// <summary>A central package management pin: package name and declared version constraint.</summary>
internal sealed record CentralPackagePin(string Name, string? Version);
