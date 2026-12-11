using System.Text.Json.Serialization;

namespace Andirit.LanguageRegistry;

/// <summary>Baseline binding of the registry to a repository revision and release.</summary>
public sealed record BaselineModel
{
    public string? Commit { get; init; }
    public string? Branch { get; init; }
    public string? Release { get; init; }
    public string? RecordedDate { get; init; }
    public string? Note { get; init; }
}

public sealed record LanguageModel
{
    public string? Id { get; init; }
    public string? Name { get; init; }
    public List<string>? ProviderIds { get; init; }
    public List<string>? PackageIds { get; init; }
    public string? Approach { get; init; }
    public List<string>? Variants { get; init; }
    public List<string>? FileExtensions { get; init; }
    public string? Maturity { get; init; }
    public List<string>? ProviderLimitations { get; init; }
    public string? ProfileDoc { get; init; }
    public string? Notes { get; init; }
}

public sealed record ProviderModel
{
    public string? Id { get; init; }
    public string? LanguageId { get; init; }
    public string? PackageId { get; init; }
    public string? Technology { get; init; }
    public List<string>? AdvertisedCapabilities { get; init; }
    public string? ExtractionProfile { get; init; }
    public string? Notes { get; init; }
}

public sealed record CellModel
{
    public string? LanguageId { get; init; }
    public string? Support { get; init; }
    public string? Applicability { get; init; }
    public string? Coverage { get; init; }
    public List<string>? Evidence { get; init; }
    public string? Qualification { get; init; }
    public string? Extent { get; init; }
    public List<string>? Limitations { get; init; }
    public List<string>? EvidenceRefs { get; init; }
    public List<string>? ImprovementRefs { get; init; }
    public string? Release { get; init; }
    public string? Notes { get; init; }
}

public sealed record CommonCapabilityModel
{
    public string? Id { get; init; }
    public string? Name { get; init; }
    public string? Definition { get; init; }
    public string? Scope { get; init; }
    public string? ApplicabilityCriteria { get; init; }
    public List<string>? Terminology { get; init; }
    public List<string>? RelatedFeatures { get; init; }
    public bool? RuntimeLevel { get; init; }
    public List<CellModel>? Cells { get; init; }
}

public sealed record FeatureModel
{
    public string? Id { get; init; }
    public string? Name { get; init; }
    public string? Definition { get; init; }
    public string? Origin { get; init; }
    public string? ReleaseStatus { get; init; }
    public List<string>? Limitations { get; init; }
    public List<CellModel>? Cells { get; init; }
    public List<string>? NotApplicableLanguages { get; init; }
    public List<string>? EvidenceRefs { get; init; }
}

public sealed record LanguageCapabilityModel
{
    public string? Id { get; init; }
    public string? Name { get; init; }
    public string? Definition { get; init; }
    public string? LanguageId { get; init; }
    public List<string>? RelatedFeatures { get; init; }
    public List<string>? Limitations { get; init; }
    public List<CellModel>? Cells { get; init; }
}

public sealed record EvidenceModel
{
    public string? Id { get; init; }
    public string? Type { get; init; }
    public List<string>? CapabilityRefs { get; init; }
    public string? Reference { get; init; }
    public string? SymbolOrTestId { get; init; }
    public string? Revision { get; init; }
    public string? Provenance { get; init; }
    public List<string>? Limitations { get; init; }
    public string? LastVerified { get; init; }
}

public sealed record ImprovementModel
{
    public string? Id { get; init; }
    public string? LanguageId { get; init; }
    public List<string>? CapabilityRefs { get; init; }
    public string? CurrentLimitation { get; init; }
    public string? Objective { get; init; }
    public string? Priority { get; init; }
    public string? Complexity { get; init; }
    public string? QualificationRequired { get; init; }
    public List<string>? Dependencies { get; init; }
    public bool? FeasibilityInvestigation { get; init; }
    public string? Disposition { get; init; }
}

public sealed record CompetitiveAssessmentModel
{
    public string? Id { get; init; }
    public string? Question { get; init; }
    public List<string>? CapabilityRefs { get; init; }
    public string? ComparatorId { get; init; }
    public string? MethodConstraints { get; init; }
    public string? EvidenceRequirements { get; init; }
    public string? Status { get; init; }
    public List<string>? KnownQualifications { get; init; }
}

public sealed class RegistryModel
{
    public string? SchemaVersion { get; init; }
    public string? RegistryVersion { get; init; }
    public string? Title { get; init; }
    public BaselineModel? Baseline { get; init; }
    public List<LanguageModel>? Languages { get; init; }
    public List<ProviderModel>? Providers { get; init; }
    public List<CommonCapabilityModel>? CommonCapabilities { get; init; }
    public List<FeatureModel>? Features { get; init; }
    public List<LanguageCapabilityModel>? LanguageCapabilities { get; init; }
    public List<EvidenceModel>? Evidence { get; init; }
    public List<ImprovementModel>? Improvements { get; init; }
    public List<CompetitiveAssessmentModel>? CompetitiveAssessments { get; init; }
}
