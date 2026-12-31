namespace Andirit.Mcp.Abstractions.Contracts;

using System.Text.Json.Serialization;

/// <summary>
/// Opt-in composite source context requested through the existing explore tool.
/// The object is only active when a caller supplies <c>context</c>; omitting it
/// preserves the legacy explore request and response contract.
/// </summary>
public sealed record CompositeContextOptions
{
    /// <summary>Gets whether verified source slices are requested. Default true inside the opt-in object.</summary>
    public bool IncludeSource { get; init; } = true;

    /// <summary>
    /// Gets requested relationship kinds (callers, callees, implementations,
    /// references, dependencies, dependents, tests). When omitted, explicit
    /// legacy explore relationship flags are used, or callers and callees by default.
    /// </summary>
    public IReadOnlyList<string>? Relationships { get; init; }

    /// <summary>Gets whether declarations of related symbols are also sliced. Default true.</summary>
    public bool IncludeRelatedSource { get; init; } = true;

    /// <summary>Gets the maximum number of distinct source files read.</summary>
    public int MaxFiles { get; init; } = 4;

    /// <summary>Gets the maximum number of distinct source windows processed.</summary>
    public int MaxSpans { get; init; } = 8;

    /// <summary>Gets the raw-byte limit applied to one source file.</summary>
    public int MaxBytesPerFile { get; init; } = 262_144;

    /// <summary>Gets the aggregate raw-byte read limit for one request.</summary>
    public int MaxTotalReadBytes { get; init; } = 1_048_576;

    /// <summary>Gets the UTF-8 JSON response byte limit applied to the composite response.</summary>
    public int MaxResponseBytes { get; init; } = 65_536;

    /// <summary>Gets the maximum number of relationship records returned after filtering and deduplication.</summary>
    public int MaxRelationships { get; init; } = 40;

    /// <summary>Gets the number of complete neighbouring lines added around each verified span.</summary>
    public int NeighbourLines { get; init; }
}

/// <summary>Publication provenance captured for a composite response.</summary>
/// <param name="RepositoryId">Registered repository identity.</param>
/// <param name="PublicationId">Durable publication (index run) identity.</param>
/// <param name="IndexIdentity">Analyzed source-state identity bound to the publication.</param>
/// <param name="SnapshotIdentity">Provider snapshot identity when the source provider supplies one.</param>
/// <param name="IsConsistentSnapshot">Whether the source provider guarantees one snapshot for all reads.</param>
/// <param name="FreshnessState">Wire freshness state observed for the publication.</param>
public sealed record CompositePublicationInfo(
    string RepositoryId,
    string PublicationId,
    string IndexIdentity,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? SnapshotIdentity,
    bool IsConsistentSnapshot,
    string FreshnessState);

/// <summary>One candidate symbol returned for an ambiguous or unresolved seed.</summary>
/// <param name="Id">Stable node identity.</param>
/// <param name="Name">Display name.</param>
/// <param name="QualifiedName">Qualified name when available.</param>
/// <param name="Kind">Node kind.</param>
public sealed record CompositeCandidateInfo(
    string Id,
    string Name,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? QualifiedName,
    string Kind);

/// <summary>Seed resolution result. Ambiguity is preserved explicitly and never silently resolved.</summary>
/// <param name="Input">Caller-supplied seed.</param>
/// <param name="Resolution">resolved, ambiguous, not_found, or not_attempted.</param>
/// <param name="SymbolId">Resolved node identity when resolution is resolved.</param>
/// <param name="Candidates">Candidate identities for ambiguous resolution or not_found context.</param>
public sealed record CompositeSeedResult(
    string Input,
    string Resolution,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? SymbolId,
    IReadOnlyList<CompositeCandidateInfo> Candidates);

/// <summary>One graph symbol referenced by the seed, relationships, or tests.</summary>
/// <param name="Id">Stable node identity.</param>
/// <param name="Name">Display name.</param>
/// <param name="QualifiedName">Qualified name when available.</param>
/// <param name="Kind">Node kind.</param>
/// <param name="Language">Provider language property when available.</param>
/// <param name="SourceRefs">Source slice identifiers whose windows cover this symbol's declarations.</param>
public sealed record CompositeSymbolInfo(
    string Id,
    string Name,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? QualifiedName,
    string Kind,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Language,
    IReadOnlyList<string> SourceRefs);

/// <summary>Evidence attached to a graph relationship when present.</summary>
/// <param name="Quality">Evidence quality.</param>
/// <param name="Provider">Evidence provider.</param>
/// <param name="ProviderVersion">Provider version when available.</param>
/// <param name="Location">Source location of the evidence when available.</param>
public sealed record CompositeEvidenceInfo(
    string Quality,
    string Provider,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ProviderVersion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CodeLocation? Location);

/// <summary>One bounded directional relationship record derived from an existing graph query.</summary>
/// <param name="From">Source node identity.</param>
/// <param name="To">Target node identity.</param>
/// <param name="Kind">Edge or relation kind.</param>
/// <param name="Relationship">Requested relationship family (callers, callees, ...).</param>
/// <param name="Direction">incoming or outgoing.</param>
/// <param name="EdgeId">Original edge identity when the record comes from a graph edge.</param>
/// <param name="Evidence">Edge evidence when available.</param>
public sealed record CompositeRelationshipInfo(
    string From,
    string To,
    string Kind,
    string Relationship,
    string Direction,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? EdgeId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CompositeEvidenceInfo? Evidence);

/// <summary>One-based inclusive-start and exclusive-end line/column range.</summary>
/// <param name="StartLine">One-based start line.</param>
/// <param name="StartColumn">One-based UTF-16 code-unit start column.</param>
/// <param name="EndLine">One-based end line.</param>
/// <param name="EndColumn">One-based UTF-16 code-unit exclusive end column.</param>
public sealed record CompositeSourceRange(
    int StartLine,
    int StartColumn,
    int EndLine,
    int EndColumn);

/// <summary>One source window and its verification/provenance state.</summary>
/// <param name="Id">Stable response-local source identifier (s1, s2, ...).</param>
/// <param name="Path">Repository-relative path.</param>
/// <param name="Range">Returned range in the declared coordinate system.</param>
/// <param name="CoordinateSystem">Coordinate system identifier.</param>
/// <param name="Status">Final source status (verified, stale_but_matching, truncated, or an explicit omission/failure).</param>
/// <param name="Verification">Content/span verification result, preserved when response truncation omits text.</param>
/// <param name="ContentIdentity">Raw-byte SHA-256 content identity matching the publication manifest when verified.</param>
/// <param name="AnalysisIdentity">Publication index identity against which the source was verified.</param>
/// <param name="Encoding">Detected and validated encoding label.</param>
/// <param name="SymbolIds">Symbols whose declarations map to this window.</param>
/// <param name="Text">Verified source text; omitted when unverified or fully omitted by a budget.</param>
/// <param name="Truncated">Whether the requested text was partially or fully omitted by a response budget.</param>
/// <param name="Reason">Machine-readable reason for an omission, failure, or truncation.</param>
/// <param name="RequestedRange">Original requested range when neighbouring-line expansion changed the returned range.</param>
/// <param name="TextBytes">UTF-8 byte count of returned text when present.</param>
public sealed record CompositeSourceInfo(
    string Id,
    string Path,
    CompositeSourceRange Range,
    string CoordinateSystem,
    string Status,
    string Verification,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ContentIdentity,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? AnalysisIdentity,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Encoding,
    IReadOnlyList<string> SymbolIds,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Text,
    bool Truncated,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Reason,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CompositeSourceRange? RequestedRange,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? TextBytes);

/// <summary>Explicit limitation or unknown reported with a composite result.</summary>
/// <param name="Kind">Stable unknown category.</param>
/// <param name="Detail">Bounded human-readable detail.</param>
/// <param name="SymbolId">Related symbol identity when applicable.</param>
public sealed record CompositeUnknownInfo(
    string Kind,
    string Detail,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? SymbolId = null);

/// <summary>Truncation and counting metadata for a composite response.</summary>
/// <param name="IsTruncated">Whether any graph, relationship, source, or response budget truncated the result.</param>
/// <param name="Reasons">Ordered distinct truncation reasons.</param>
/// <param name="ReturnedRelationships">Relationships returned after deduplication and limits.</param>
/// <param name="TotalRelationships">Relationships observed before the limit.</param>
/// <param name="ReturnedSources">Source windows with returned text.</param>
/// <param name="RequestedSources">Distinct requested source windows.</param>
/// <param name="OmittedSources">Source windows omitted by a limit, budget, or verification failure.</param>
/// <param name="HasMore">Whether additional material was omitted within the configured scope.</param>
public sealed record CompositeTruncationInfo(
    bool IsTruncated,
    IReadOnlyList<string> Reasons,
    int ReturnedRelationships,
    int TotalRelationships,
    int ReturnedSources,
    int RequestedSources,
    int OmittedSources,
    bool HasMore);

/// <summary>Effective server-enforced limits used for a composite response.</summary>
/// <param name="MaxFiles">Maximum distinct files read.</param>
/// <param name="MaxSpans">Maximum distinct source windows processed.</param>
/// <param name="MaxBytesPerFile">Per-file raw-byte limit.</param>
/// <param name="MaxTotalReadBytes">Aggregate read-byte limit.</param>
/// <param name="MaxResponseBytes">UTF-8 JSON response byte limit.</param>
/// <param name="MaxRelationships">Relationship record limit.</param>
/// <param name="NeighbourLines">Neighbouring full lines added around spans.</param>
/// <param name="IncludeSource">Whether source slicing was requested.</param>
/// <param name="IncludeRelatedSource">Whether related-symbol declarations were sliced.</param>
/// <param name="Relationships">Requested relationship families after validation.</param>
public sealed record CompositeLimitsInfo(
    int MaxFiles,
    int MaxSpans,
    int MaxBytesPerFile,
    int MaxTotalReadBytes,
    int MaxResponseBytes,
    int MaxRelationships,
    int NeighbourLines,
    bool IncludeSource,
    bool IncludeRelatedSource,
    IReadOnlyList<string> Relationships);

/// <summary>Separate graph-relationship and source-verification completeness.</summary>
/// <param name="Graph">complete, partial, or unknown.</param>
/// <param name="Source">complete, partial, unavailable, or not_requested.</param>
/// <param name="RelationshipsComplete">Whether the requested relationships were returned without truncation.</param>
/// <param name="SourcesComplete">Whether every requested source window was returned as verified text.</param>
public sealed record CompositeCompletenessInfo(
    string Graph,
    string Source,
    bool RelationshipsComplete,
    bool SourcesComplete);

/// <summary>Composite exploration result returned by the opt-in explore context extension.</summary>
/// <param name="Status">ok, seed_ambiguous, seed_not_found, refused, publication_changed, or response_budget_exceeded.</param>
/// <param name="ReasonCode">Stable refusal/failure code when status is not ok.</param>
/// <param name="RetryHints">Bounded retry hints for refusal conditions.</param>
/// <param name="Publication">Captured publication provenance when graph facts are returned.</param>
/// <param name="Freshness">Freshness observed for the repository under the requested policy.</param>
/// <param name="Seed">Seed resolution result.</param>
/// <param name="Symbols">Referenced graph symbols.</param>
/// <param name="Relationships">Bounded directional relationships.</param>
/// <param name="Sources">Requested/returned source windows and explicit statuses.</param>
/// <param name="Unknowns">Explicit limitations and unknowns.</param>
/// <param name="Truncation">Truncation and counting metadata.</param>
/// <param name="Limits">Effective limits.</param>
/// <param name="Completeness">Graph and source completeness.</param>
public sealed record CompositeExploreResult(
    string Status,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ReasonCode,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? RetryHints,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CompositePublicationInfo? Publication,
    FreshnessInfo Freshness,
    CompositeSeedResult Seed,
    IReadOnlyList<CompositeSymbolInfo> Symbols,
    IReadOnlyList<CompositeRelationshipInfo> Relationships,
    IReadOnlyList<CompositeSourceInfo> Sources,
    IReadOnlyList<CompositeUnknownInfo> Unknowns,
    CompositeTruncationInfo Truncation,
    CompositeLimitsInfo Limits,
    CompositeCompletenessInfo Completeness);
