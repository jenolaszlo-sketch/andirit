namespace Andirit.Mcp.Tools.Services;

using System.Text;
using System.Text.Json;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Tools.Extensions;

/// <summary>
/// Assembles a deterministic, bounded composite graph/source response from one
/// captured publication. Existing graph query services provide relationships;
/// SourceSliceResolver provides verified local source slices. No refresh,
/// mutation, model inference or source storage occurs here.
/// </summary>
internal sealed class CompositeContextService
{
    private readonly AndiritHost _host;
    private readonly CodeGraphPublicationQuery _view;
    private readonly CodeGraphPublication _publication;
    private readonly CodeRepositoryIndexState _state;
    private readonly FreshnessInfo _freshness;
    private readonly string _root;
    private readonly CompositeContextOptions _options;
    private readonly string _symbol;
    private readonly int _depth;
    private readonly IReadOnlyList<string> _relationships;
    private readonly CancellationToken _cancellationToken;

    internal CompositeContextService(
        AndiritHost host,
        CodeGraphPublicationQuery view,
        CodeGraphPublication publication,
        CodeRepositoryIndexState state,
        FreshnessInfo freshness,
        string root,
        CompositeContextOptions options,
        string symbol,
        int depth,
        CancellationToken cancellationToken)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _publication = publication ?? throw new ArgumentNullException(nameof(publication));
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _freshness = freshness ?? throw new ArgumentNullException(nameof(freshness));
        _root = root ?? throw new ArgumentNullException(nameof(root));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _symbol = symbol ?? throw new ArgumentNullException(nameof(symbol));
        _depth = Math.Clamp(depth, 0, 3);
        _relationships = options.Relationships ?? [];
        _cancellationToken = cancellationToken;
    }

    internal async ValueTask<CompositeExploreResult> BuildAsync()
    {
        try
        {
            return await BuildCoreAsync().ConfigureAwait(false);
        }
        catch (CodeGraphPublicationChangedException)
        {
            return PublicationChangedResult();
        }
    }

    private async ValueTask<CompositeExploreResult> BuildCoreAsync()
    {
        var resolution = await ResolveSeedCandidatesAsync().ConfigureAwait(false);
        var candidates = resolution.Candidates;
        if (candidates.Count == 0)
        {
            return CompositeResultFactory.SeedNotResolved(
                _options,
                _symbol,
                _freshness,
                PublicationInfo(),
                "not_found",
                [],
                null,
                resolution.Truncated);
        }

        if (candidates.Count > 1)
        {
            var candidatesTruncated = resolution.Truncated || candidates.Count > 20;
            var candidateInfos = candidates
                .Take(20)
                .Select(node => new CompositeCandidateInfo(
                    node.Id.Value,
                    node.Name,
                    node.QualifiedName,
                    node.Kind.Value))
                .ToArray();
            var candidateUnknowns = new List<CompositeUnknownInfo>();
            if (candidatesTruncated)
            {
                candidateUnknowns.Add(new CompositeUnknownInfo(
                    "candidate_list_truncated",
                    "Additional ambiguous seed candidates were omitted at the bound of 20."));
            }
            return CompositeResultFactory.SeedNotResolved(
                _options,
                _symbol,
                _freshness,
                PublicationInfo(),
                "ambiguous",
                candidateInfos,
                candidateUnknowns,
                candidatesTruncated);
        }

        var seedNode = candidates[0];
        var nodes = new Dictionary<string, CodeGraphNode>(StringComparer.Ordinal)
        {
            [seedNode.Id.Value] = seedNode,
        };
        var unknowns = new List<CompositeUnknownInfo>();
        var graphReasons = new List<string>();
        var relationRecords = new List<CompositeRelationshipInfo>();
        var seenEdgeIds = new HashSet<string>(StringComparer.Ordinal);
        int totalRelationships = 0;
        bool graphTruncated = false;

        if (_options.MaxRelationships > 0 && _relationships.Count > 0)
        {
            var queryOptions = new CodeGraphQueryOptions(
                maxDepth: _depth,
                maxNodes: Math.Min(200, Math.Max(50, _options.MaxRelationships * 2)),
                maxEdges: Math.Min(500, Math.Max(100, _options.MaxRelationships * 4)));

            foreach (var relationship in _relationships)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                if (relationship == "tests")
                {
                    var testsEnvelope = await _view.GetAffectedTestsAsync(
                        [seedNode.Id],
                        queryOptions,
                        _cancellationToken).ConfigureAwait(false);
                    testsEnvelope.Result.TestsBySeed.TryGetValue(seedNode.Id.Value, out var tests);
                    if (tests is not null)
                    {
                        foreach (var test in tests.OrderBy(node => node.Id.Value, StringComparer.Ordinal))
                        {
                            nodes[test.Id.Value] = test;
                            totalRelationships++;
                            relationRecords.Add(new CompositeRelationshipInfo(
                                seedNode.Id.Value,
                                test.Id.Value,
                                "test-candidate",
                                "tests",
                                "incoming",
                                null,
                                null));
                        }
                    }
                    if (testsEnvelope.Result.Truncated)
                    {
                        graphTruncated = true;
                        AddReason(graphReasons, "test_impact_truncated");
                        unknowns.Add(new CompositeUnknownInfo(
                            "graph_truncated",
                            "The existing affected-tests query reported truncation for the requested depth/limits."));
                    }
                    unknowns.Add(new CompositeUnknownInfo(
                        "test_candidates_scope",
                        "Test candidates come from the existing affected-tests traversal; completeness is bounded by configured depth and limits."));
                    continue;
                }

                CodeGraphQueryEnvelope<CodeGraphTraversalResult>? envelope = relationship switch
                {
                    "callers" => await _view.FindCallersAsync(seedNode.Id, queryOptions, _cancellationToken).ConfigureAwait(false),
                    "callees" => await _view.FindCalleesAsync(seedNode.Id, queryOptions, _cancellationToken).ConfigureAwait(false),
                    "implementations" => await _view.FindImplementationsAsync(seedNode.Id, queryOptions, _cancellationToken).ConfigureAwait(false),
                    "references" => await _view.FindReferencesAsync(seedNode.Id, queryOptions, _cancellationToken).ConfigureAwait(false),
                    "dependencies" => await _view.FindDependenciesAsync(seedNode.Id, queryOptions, _cancellationToken).ConfigureAwait(false),
                    "dependents" => await _view.FindDependentsAsync(seedNode.Id, queryOptions, _cancellationToken).ConfigureAwait(false),
                    _ => null,
                };
                if (envelope is null)
                    continue;

                var traversal = envelope.Result;
                foreach (var node in traversal.Nodes)
                    nodes[node.Id.Value] = node;

                foreach (var edge in traversal.Edges)
                {
                    if (!seenEdgeIds.Add(edge.Id.Value))
                        continue;
                    totalRelationships++;
                    relationRecords.Add(new CompositeRelationshipInfo(
                        edge.SourceId.Value,
                        edge.TargetId.Value,
                        edge.Kind.Value,
                        relationship,
                        relationship is "callers" or "implementations" or "references" or "dependents"
                            ? "incoming"
                            : "outgoing",
                        edge.Id.Value,
                        new CompositeEvidenceInfo(
                            edge.Evidence.Quality.ToString(),
                            edge.Evidence.Provider,
                            edge.Evidence.ProviderVersion,
                            edge.Evidence.Location)));
                }

                if (traversal.Truncated)
                {
                    graphTruncated = true;
                    var reason = traversal.TruncationReason switch
                    {
                        CodeGraphTruncationReason.MaxNodes => "node_limit",
                        CodeGraphTruncationReason.MaxEdges => "edge_limit",
                        CodeGraphTruncationReason.MaxDepth => "depth_limit",
                        _ => "graph_limit",
                    };
                    AddReason(graphReasons, reason);
                    unknowns.Add(new CompositeUnknownInfo(
                        "graph_truncated",
                        $"The existing traversal for relationship '{relationship}' reported truncation ({reason})."));
                }
            }
        }

        relationRecords = relationRecords
            .OrderBy(item => RelationshipOrder(item.Relationship))
            .ThenBy(item => item.Kind, StringComparer.Ordinal)
            .ThenBy(item => item.From, StringComparer.Ordinal)
            .ThenBy(item => item.To, StringComparer.Ordinal)
            .ThenBy(item => item.Evidence?.Location?.Path ?? string.Empty, StringComparer.Ordinal)
            .ThenBy(item => item.Evidence?.Location?.StartLine ?? 0)
            .ThenBy(item => item.Evidence?.Location?.StartColumn ?? 0)
            .ThenBy(item => item.EdgeId ?? string.Empty, StringComparer.Ordinal)
            .ToList();

        bool relationshipLimitApplied = relationRecords.Count > _options.MaxRelationships;
        if (relationshipLimitApplied)
        {
            relationRecords = relationRecords.Take(_options.MaxRelationships).ToList();
            graphTruncated = true;
            AddReason(graphReasons, "relationship_limit");
        }

        var keptNodeIds = new HashSet<string>(StringComparer.Ordinal) { seedNode.Id.Value };
        foreach (var relationship in relationRecords)
        {
            keptNodeIds.Add(relationship.From);
            keptNodeIds.Add(relationship.To);
        }

        var symbolNodes = keptNodeIds
            .Where(nodes.ContainsKey)
            .Select(id => nodes[id])
            .OrderBy(node => node.Id.Value, StringComparer.Ordinal)
            .ToList();

        if (!await IsPublicationUnchangedAsync().ConfigureAwait(false))
            return PublicationChangedResult();

        var sourceBuild = await BuildSourcesAsync(seedNode, symbolNodes, unknowns).ConfigureAwait(false);
        var symbolSourceRefs = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var source in sourceBuild.Sources)
        {
            foreach (var symbolId in source.SymbolIds)
            {
                if (!symbolSourceRefs.TryGetValue(symbolId, out var refs))
                {
                    refs = [];
                    symbolSourceRefs[symbolId] = refs;
                }
                refs.Add(source.Id);
            }
        }

        var symbols = symbolNodes.Select(node => new CompositeSymbolInfo(
            node.Id.Value,
            node.Name,
            node.QualifiedName,
            node.Kind.Value,
            LanguageOf(node),
            symbolSourceRefs.TryGetValue(node.Id.Value, out var refs) ? refs : [])).ToArray();

        if (!await IsPublicationUnchangedAsync().ConfigureAwait(false))
            return PublicationChangedResult();

        var sourceCompleteness = !_options.IncludeSource
            ? "not_requested"
            : sourceBuild.SourcesComplete ? "complete" : "partial";
        var graphCompleteness = graphTruncated ? "partial" : "complete";
        var truncationReasons = graphReasons.ToList();
        if (sourceBuild.Reasons.Count > 0)
        {
            foreach (var reason in sourceBuild.Reasons)
                AddReason(truncationReasons, reason);
        }
        int returnedSources = sourceBuild.Sources.Count(source => source.Text is not null);
        int omittedSources = sourceBuild.Sources.Count - returnedSources;
        bool isTruncated = graphTruncated ||
                           sourceBuild.Reasons.Count > 0 ||
                           omittedSources > 0;
        if (isTruncated && truncationReasons.Count == 0)
            truncationReasons.Add("source_omitted");

        var result = new CompositeExploreResult(
            "ok",
            null,
            null,
            PublicationInfo(),
            _freshness,
            new CompositeSeedResult(_symbol, "resolved", seedNode.Id.Value, []),
            symbols,
            relationRecords,
            sourceBuild.Sources,
            unknowns,
            new CompositeTruncationInfo(
                isTruncated,
                truncationReasons,
                relationRecords.Count,
                totalRelationships,
                returnedSources,
                sourceBuild.Sources.Count,
                omittedSources,
                isTruncated),
            CompositeResultFactory.LimitsFor(_options),
            new CompositeCompletenessInfo(
                graphCompleteness,
                sourceCompleteness,
                !graphTruncated,
                _options.IncludeSource && sourceBuild.SourcesComplete));

        return CompositeResponseBudget.Enforce(result, _options, _symbol, _freshness);
    }

    private async ValueTask<(List<CodeGraphNode> Candidates, bool Truncated)> ResolveSeedCandidatesAsync()
    {
        _cancellationToken.ThrowIfCancellationRequested();
        var exact = await _view.FindSymbolAsync(_symbol, _cancellationToken).ConfigureAwait(false);
        if (exact.Result.Candidates.Count > 0)
        {
            var list = exact.Result.Candidates
                .OrderBy(node => node.Id.Value, StringComparer.Ordinal)
                .ToList();
            return (list, list.Count > 20);
        }

        var rootedName = "/::" + _symbol.TrimStart('/');
        if (!string.Equals(rootedName, _symbol, StringComparison.Ordinal))
        {
            var rooted = await _view.FindSymbolAsync(rootedName, _cancellationToken).ConfigureAwait(false);
            if (rooted.Result.Candidates.Count > 0)
            {
                var list = rooted.Result.Candidates
                    .OrderBy(node => node.Id.Value, StringComparer.Ordinal)
                    .ToList();
                return (list, list.Count > 20);
            }
        }

        var pattern = await _host.Queries.FindNodesByNamePatternAsync(
            _publication.RepositoryId,
            _symbol,
            20,
            _cancellationToken).ConfigureAwait(false);
        await EnsurePublicationUnchangedAsync().ConfigureAwait(false);
        var patternTruncated = pattern.TotalMatches > pattern.Candidates.Count;
        var signatureMatches = pattern.Candidates
            .Where(node => node.QualifiedName is not null &&
                (string.Equals(node.QualifiedName, _symbol, StringComparison.Ordinal) ||
                 node.QualifiedName.StartsWith(_symbol + "(", StringComparison.Ordinal) ||
                 string.Equals(node.QualifiedName, rootedName, StringComparison.Ordinal) ||
                 node.QualifiedName.StartsWith(rootedName + "(", StringComparison.Ordinal)))
            .OrderBy(node => node.Id.Value, StringComparer.Ordinal)
            .ToList();
        if (signatureMatches.Count > 0)
            return (signatureMatches, patternTruncated || signatureMatches.Count > 20);

        var simple = _symbol.Split('/', '\\')[^1];
        var lastDot = simple.LastIndexOf('.');
        if (lastDot >= 0 && lastDot < simple.Length - 1)
            simple = simple[(lastDot + 1)..];
        var byName = await _host.Queries.FindNodesByNamePatternAsync(
            _publication.RepositoryId,
            simple,
            20,
            _cancellationToken).ConfigureAwait(false);
        await EnsurePublicationUnchangedAsync().ConfigureAwait(false);
        var byNameTruncated = byName.TotalMatches > byName.Candidates.Count;
        var exactName = byName.Candidates
            .Where(node => string.Equals(node.QualifiedName, _symbol, StringComparison.Ordinal) ||
                           string.Equals(node.QualifiedName, rootedName, StringComparison.Ordinal))
            .OrderBy(node => node.Id.Value, StringComparer.Ordinal)
            .ToList();
        if (exactName.Count > 0)
            return (exactName, byNameTruncated || exactName.Count > 20);
        var remaining = byName.Candidates
            .OrderBy(node => node.Id.Value, StringComparer.Ordinal)
            .ToList();
        return (remaining, byNameTruncated || remaining.Count > 20);
    }

    private async ValueTask<SourceBuildResult> BuildSourcesAsync(
        CodeGraphNode seedNode,
        IReadOnlyList<CodeGraphNode> symbolNodes,
        List<CompositeUnknownInfo> unknowns)
    {
        var requestedWindows = new List<RequestedWindow>();
        var byKey = new Dictionary<string, RequestedWindow>(StringComparer.Ordinal);
        if (_options.IncludeSource)
        {
            foreach (var node in symbolNodes)
            {
                if (!_options.IncludeRelatedSource && node.Id.Value != seedNode.Id.Value)
                    continue;
                if (node.SymbolId is null)
                {
                    if (node.Id.Value == seedNode.Id.Value)
                    {
                        unknowns.Add(new CompositeUnknownInfo(
                            "symbol_identity_unavailable",
                            "The resolved node has no symbol identity; source declarations cannot be located.",
                            node.Id.Value));
                    }
                    continue;
                }

                var declarationsEnvelope = await _view.FindDeclarationsAsync(
                    node.SymbolId,
                    _cancellationToken).ConfigureAwait(false);
                foreach (var declaration in declarationsEnvelope.Result
                             .OrderBy(item => item.Location.Path, StringComparer.Ordinal)
                             .ThenBy(item => item.Location.StartLine)
                             .ThenBy(item => item.Location.StartColumn)
                             .ThenBy(item => item.Location.EndLine)
                             .ThenBy(item => item.Location.EndColumn)
                             .ThenBy(item => item.Id.Value, StringComparer.Ordinal))
                {
                    var location = declaration.Location;
                    var key = $"{location.Path}\n{location.StartLine}:{location.StartColumn}:{location.EndLine}:{location.EndColumn}";
                    if (!byKey.TryGetValue(key, out var window))
                    {
                        window = new RequestedWindow(location, node.Id.Value, LanguageOf(node));
                        byKey[key] = window;
                        requestedWindows.Add(window);
                    }
                    else
                    {
                        window.AddSymbol(node.Id.Value, LanguageOf(node));
                    }
                }
            }
        }

        var sources = new List<CompositeSourceInfo>();
        var reasons = new List<string>();
        var fileCache = new Dictionary<string, SourceFileReadResult>(StringComparer.Ordinal);
        int filesAttempted = 0;
        int totalBytesRead = 0;
        bool allRequestedVerified = true;
        bool sourceIncomplete = false;

        for (int index = 0; index < requestedWindows.Count; index++)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            var window = requestedWindows[index];
            var id = $"s{sources.Count + 1}";
            var symbolIds = window.SymbolIds.OrderBy(item => item, StringComparer.Ordinal).ToArray();
            var requestedRange = ToRange(window.Location);

            if (index >= _options.MaxSpans)
            {
                sourceIncomplete = true;
                AddReason(reasons, "source_span_limit");
                sources.Add(StatusSource(
                    id,
                    window.Location,
                    requestedRange,
                    "omitted_limit",
                    "not_attempted",
                    "source_span_limit",
                    symbolIds));
                continue;
            }

            if (window.Languages.Any(language =>
                    !string.Equals(language, SourceSliceResolver.SupportedLanguage, StringComparison.Ordinal)))
            {
                sourceIncomplete = true;
                AddReason(reasons, "unsupported_locator");
                sources.Add(StatusSource(
                    id,
                    window.Location,
                    requestedRange,
                    "unsupported_locator",
                    "unsupported_locator",
                    "unsupported_locator",
                    symbolIds));
                continue;
            }

            if (!SourceSliceResolver.TryValidateRelativePath(window.Location.Path, out _, out var pathReason))
            {
                sourceIncomplete = true;
                AddReason(reasons, "denied_path");
                sources.Add(StatusSource(
                    id,
                    window.Location,
                    requestedRange,
                    "denied_path",
                    "denied_path",
                    pathReason,
                    symbolIds));
                continue;
            }

            if (!window.Location.Path.EndsWith(SourceSliceResolver.SupportedExtension, StringComparison.OrdinalIgnoreCase))
            {
                sourceIncomplete = true;
                AddReason(reasons, "unsupported_locator");
                sources.Add(StatusSource(
                    id,
                    window.Location,
                    requestedRange,
                    "unsupported_locator",
                    "unsupported_locator",
                    "unsupported_source_extension",
                    symbolIds));
                continue;
            }

            var manifest = _state.Sources.FirstOrDefault(source =>
                string.Equals(source.SourcePath, window.Location.Path, StringComparison.Ordinal) &&
                string.Equals(source.PluginId.Value, SourceSliceResolver.SupportedCSharpPluginId, StringComparison.Ordinal));
            if (manifest is null)
            {
                var otherOwner = _state.Sources.Any(source =>
                    string.Equals(source.SourcePath, window.Location.Path, StringComparison.Ordinal));
                sourceIncomplete = true;
                var status = otherOwner ? "unsupported_locator" : "missing";
                AddReason(reasons, status);
                sources.Add(StatusSource(
                    id,
                    window.Location,
                    requestedRange,
                    status,
                    status,
                    otherOwner ? "source_plugin_unsupported" : "source_not_in_publication",
                    symbolIds));
                continue;
            }

            if (!fileCache.TryGetValue(window.Location.Path, out var fileResult))
            {
                if (filesAttempted >= _options.MaxFiles)
                {
                    sourceIncomplete = true;
                    AddReason(reasons, "source_file_limit");
                    sources.Add(StatusSource(
                        id,
                        window.Location,
                        requestedRange,
                        "omitted_limit",
                        "not_attempted",
                        "source_file_limit",
                        symbolIds));
                    continue;
                }

                int remaining = _options.MaxTotalReadBytes - totalBytesRead;
                if (remaining < 1)
                {
                    sourceIncomplete = true;
                    AddReason(reasons, "total_read_byte_limit");
                    sources.Add(StatusSource(
                        id,
                        window.Location,
                        requestedRange,
                        "budget_exhausted",
                        "budget_exhausted",
                        "total_read_byte_limit_exceeded",
                        symbolIds));
                    continue;
                }

                filesAttempted++;
                fileResult = await SourceSliceResolver.ReadVerifiedFileAsync(
                    _root,
                    window.Location.Path,
                    SourceSliceResolver.SupportedLanguage,
                    SourceSliceResolver.SupportedCSharpPluginId,
                    manifest.SourceHash,
                    _options.MaxBytesPerFile,
                    remaining,
                    _cancellationToken).ConfigureAwait(false);
                totalBytesRead += fileResult.BytesRead;
                fileCache[window.Location.Path] = fileResult;
            }

            if (fileResult.Status != SourceFileStatus.Verified)
            {
                sourceIncomplete = true;
                var status = StatusName(fileResult.Status);
                AddReason(reasons, status);
                sources.Add(StatusSource(
                    id,
                    window.Location,
                    requestedRange,
                    status,
                    status,
                    fileResult.Reason,
                    symbolIds));
                continue;
            }

            var mapping = SourceSliceResolver.MapSpan(
                fileResult.Text!,
                fileResult.Lines!,
                window.Location,
                _options.NeighbourLines);
            if (!mapping.Valid)
            {
                sourceIncomplete = true;
                AddReason(reasons, "invalid_locator");
                sources.Add(StatusSource(
                    id,
                    window.Location,
                    requestedRange,
                    "invalid_locator",
                    "invalid_locator",
                    mapping.Reason,
                    symbolIds));
                continue;
            }

            var text = fileResult.Text!.Substring(
                mapping.StartOffset,
                mapping.EndOffset - mapping.StartOffset);
            var verification = _freshness.State == FreshnessState.Current
                ? "verified"
                : "stale_but_matching";
            var range = new CompositeSourceRange(
                mapping.StartLine,
                mapping.StartColumn,
                mapping.EndLine,
                mapping.EndColumn);
            allRequestedVerified &= verification == "verified";
            sources.Add(new CompositeSourceInfo(
                id,
                window.Location.Path,
                range,
                SourceSliceResolver.CoordinateSystem,
                verification,
                verification,
                fileResult.ContentHash,
                _publication.IndexIdentity.Value,
                fileResult.Encoding,
                symbolIds,
                text,
                false,
                null,
                mapping.Expanded ? requestedRange : null,
                Encoding.UTF8.GetByteCount(text)));
        }

        bool sourcesComplete = _options.IncludeSource &&
                               allRequestedVerified &&
                               !sourceIncomplete &&
                               requestedWindows.Count <= _options.MaxSpans;
        if (!_options.IncludeSource)
            sourcesComplete = false;

        return new SourceBuildResult(sources, reasons, sourcesComplete);
    }

    private static CompositeSourceInfo StatusSource(
        string id,
        CodeLocation location,
        CompositeSourceRange requestedRange,
        string status,
        string verification,
        string? reason,
        IReadOnlyList<string> symbolIds) =>
        new(
            id,
            location.Path,
            requestedRange,
            SourceSliceResolver.CoordinateSystem,
            status,
            verification,
            null,
            null,
            null,
            symbolIds,
            null,
            false,
            reason,
            null,
            null);

    private async ValueTask<bool> IsPublicationUnchangedAsync()
    {
        _cancellationToken.ThrowIfCancellationRequested();
        var latestPublication = await _host.Reader.GetLatestPublicationAsync(
            _publication.RepositoryId,
            _cancellationToken).ConfigureAwait(false);
        if (latestPublication is null || latestPublication != _publication)
            return false;
        var latestState = await _host.GetLatestIndexStateAsync(
            _publication.RepositoryId,
            _cancellationToken).ConfigureAwait(false);
        return latestState is not null &&
               latestState.IndexRunId == _state.IndexRunId &&
               latestState.IndexIdentity == _state.IndexIdentity;
    }

    private async ValueTask EnsurePublicationUnchangedAsync()
    {
        if (!await IsPublicationUnchangedAsync().ConfigureAwait(false))
            throw new CodeGraphPublicationChangedException(_publication, null);
    }

    private CompositeExploreResult PublicationChangedResult() =>
        CompositeResultFactory.PublicationChanged(_options, _symbol, _freshness);

    private CompositePublicationInfo PublicationInfo() =>
        new(
            _publication.RepositoryId.Value,
            _publication.IndexRunId.Value,
            _publication.IndexIdentity.Value,
            _publication.SnapshotIdentity,
            _publication.IsConsistentSnapshot,
            _freshness.State.ToString());

    private static string? LanguageOf(CodeGraphNode node) =>
        node.Properties.TryGetValue(CodePropertyKeys.Language, out var value) &&
        value is CodeTextProperty text
            ? text.Value
            : null;

    private static CompositeSourceRange ToRange(CodeLocation location) =>
        new(
            location.StartLine,
            location.StartColumn,
            location.EndLine,
            location.EndColumn);

    private static int RelationshipOrder(string relationship) => relationship switch
    {
        "callers" => 0,
        "callees" => 1,
        "implementations" => 2,
        "references" => 3,
        "dependencies" => 4,
        "dependents" => 5,
        "tests" => 6,
        _ => 99,
    };

    private static string StatusName(SourceFileStatus status) => status switch
    {
        SourceFileStatus.Verified => "verified",
        SourceFileStatus.ContentMismatch => "content_mismatch",
        SourceFileStatus.Missing => "missing",
        SourceFileStatus.UnsupportedLocator => "unsupported_locator",
        SourceFileStatus.UnsupportedSourceIdentity => "unsupported_source_identity",
        SourceFileStatus.UnsupportedEncoding => "unsupported_encoding",
        SourceFileStatus.DeniedPath => "denied_path",
        SourceFileStatus.FileTooLarge => "file_too_large",
        SourceFileStatus.BudgetExhausted => "budget_exhausted",
        SourceFileStatus.ReadFailed => "read_failed",
        _ => "read_failed",
    };

    private static void AddReason(List<string> reasons, string reason)
    {
        if (!reasons.Contains(reason, StringComparer.Ordinal))
            reasons.Add(reason);
    }

    private sealed class RequestedWindow
    {
        private readonly HashSet<string> _symbolIds = new(StringComparer.Ordinal);
        private readonly HashSet<string> _languages = new(StringComparer.Ordinal);

        internal RequestedWindow(CodeLocation location, string symbolId, string? language)
        {
            Location = location;
            _symbolIds.Add(symbolId);
            if (!string.IsNullOrEmpty(language))
                _languages.Add(language!);
            else
                _languages.Add(SourceSliceResolver.SupportedLanguage);
        }

        internal CodeLocation Location { get; }
        internal IReadOnlyCollection<string> SymbolIds => _symbolIds;
        internal IReadOnlyCollection<string> Languages => _languages;

        internal void AddSymbol(string symbolId, string? language)
        {
            _symbolIds.Add(symbolId);
            if (!string.IsNullOrEmpty(language))
                _languages.Add(language!);
        }
    }

    private sealed record SourceBuildResult(
        IReadOnlyList<CompositeSourceInfo> Sources,
        IReadOnlyList<string> Reasons,
        bool SourcesComplete);
}

/// <summary>
/// Enforces the UTF-8 JSON response budget for every composite status (ok and
/// non-ok), trimming only deterministic metadata/source text and preserving
/// valid JSON and honest truncation flags.
/// </summary>
internal static class CompositeResponseBudget
{
    internal static CompositeExploreResult Enforce(
        CompositeExploreResult result,
        CompositeContextOptions options,
        string symbol,
        FreshnessInfo freshness)
    {
        int maxBytes = options.MaxResponseBytes;
        if (SerializedBytes(result) <= maxBytes)
            return result;

        var current = result;
        var reasons = current.Truncation.Reasons.ToList();
        while (SerializedBytes(current) > maxBytes)
        {
            int sourceIndex = FindLastSourceWithText(current.Sources);
            if (sourceIndex >= 0)
            {
                var source = current.Sources[sourceIndex];
                var originalText = source.Text!;
                if (originalText.Length > 0)
                {
                    int best = 0;
                    int low = 1;
                    int high = originalText.Length;
                    while (low <= high)
                    {
                        int mid = low + ((high - low) / 2);
                        int safe = SafePrefixLength(originalText, mid);
                        var candidateSource = TruncateSource(source, originalText[..safe]);
                        var candidate = ReplaceSource(current, sourceIndex, candidateSource, reasons, "response_byte_limit");
                        if (SerializedBytes(candidate) <= maxBytes)
                        {
                            best = safe;
                            low = mid + 1;
                        }
                        else
                        {
                            high = mid - 1;
                        }
                    }

                    if (best > 0)
                    {
                        var truncated = TruncateSource(source, originalText[..best]);
                        return ReplaceSource(current, sourceIndex, truncated, reasons, "response_byte_limit");
                    }
                }

                var omitted = OmitSourceText(source);
                AddReason(reasons, "response_byte_limit");
                current = ReplaceSource(current, sourceIndex, omitted, reasons, "response_byte_limit");
                continue;
            }

            if (current.Relationships.Count > 0)
            {
                var trimmed = current.Relationships.Take(current.Relationships.Count - 1).ToArray();
                AddReason(reasons, "response_byte_limit");
                current = current with
                {
                    Relationships = trimmed,
                    Truncation = UpdateTruncation(current, trimmed.Length, reasons),
                    Completeness = current.Completeness with
                    {
                        Graph = "partial",
                        RelationshipsComplete = false,
                    },
                };
                continue;
            }

            if (current.Unknowns.Count > 0)
            {
                var trimmed = current.Unknowns.Take(current.Unknowns.Count - 1).ToArray();
                AddReason(reasons, "response_byte_limit");
                current = current with
                {
                    Unknowns = trimmed,
                    Truncation = UpdateTruncation(current, current.Relationships.Count, reasons),
                };
                continue;
            }

            if (current.Seed.Candidates.Count > 0)
            {
                var trimmed = current.Seed.Candidates.Take(current.Seed.Candidates.Count - 1).ToArray();
                AddReason(reasons, "response_byte_limit");
                current = current with
                {
                    Seed = current.Seed with { Candidates = trimmed },
                    Truncation = UpdateTruncation(current, current.Relationships.Count, reasons),
                };
                continue;
            }

            if (current.Seed.Input.Length > 0)
            {
                var originalInput = current.Seed.Input;
                int best = -1;
                int low = 0;
                int high = originalInput.Length;
                while (low <= high)
                {
                    int mid = low + ((high - low) / 2);
                    int safe = SafePrefixLength(originalInput, mid);
                    var candidate = current with
                    {
                        Seed = current.Seed with { Input = originalInput[..safe] },
                    };
                    if (SerializedBytes(candidate) <= maxBytes)
                    {
                        best = safe;
                        low = mid + 1;
                    }
                    else
                    {
                        high = mid - 1;
                    }
                }

                if (best >= 0)
                {
                    AddReason(reasons, "response_byte_limit");
                    var shortened = current with
                    {
                        Seed = current.Seed with { Input = originalInput[..SafePrefixLength(originalInput, best)] },
                    };
                    return shortened with
                    {
                        Truncation = UpdateTruncation(shortened, shortened.Relationships.Count, reasons),
                    };
                }
            }

            var fallback = CompositeResultFactory.ResponseBudgetExceeded(options, symbol, freshness);
            if (SerializedBytes(fallback) <= maxBytes)
                return fallback;

            // Fixed freshness/limits metadata can still exceed a tight budget;
            // shrink the seed input safely and retain an honest truncation reason.
            var fallbackInput = fallback.Seed.Input;
            int fallbackBest = -1;
            int fallbackLow = 0;
            int fallbackHigh = fallbackInput.Length;
            while (fallbackLow <= fallbackHigh)
            {
                int mid = fallbackLow + ((fallbackHigh - fallbackLow) / 2);
                int safe = SafePrefixLength(fallbackInput, mid);
                var candidate = fallback with { Seed = fallback.Seed with { Input = fallbackInput[..safe] } };
                if (SerializedBytes(candidate) <= maxBytes)
                {
                    fallbackBest = safe;
                    fallbackLow = mid + 1;
                }
                else
                {
                    fallbackHigh = mid - 1;
                }
            }
            if (fallbackBest >= 0)
            {
                var trimmedFallback = fallback with
                {
                    Seed = fallback.Seed with { Input = fallbackInput[..SafePrefixLength(fallbackInput, fallbackBest)] },
                    Truncation = fallback.Truncation with
                    {
                        Reasons = fallback.Truncation.Reasons.Concat(["response_byte_limit"]).Distinct(StringComparer.Ordinal).ToArray(),
                    },
                };
                return trimmedFallback;
            }
            return fallback with
            {
                Seed = fallback.Seed with { Input = string.Empty },
                Truncation = fallback.Truncation with
                {
                    Reasons = fallback.Truncation.Reasons.Concat(["response_byte_limit"]).Distinct(StringComparer.Ordinal).ToArray(),
                },
            };
        }

        return current;
    }

    private static int FindLastSourceWithText(IReadOnlyList<CompositeSourceInfo> sources)
    {
        for (int index = sources.Count - 1; index >= 0; index--)
        {
            if (sources[index].Text is not null)
                return index;
        }
        return -1;
    }

    private static int SafePrefixLength(string text, int requested)
    {
        int length = Math.Clamp(requested, 0, text.Length);
        if (length > 0 && length < text.Length &&
            char.IsHighSurrogate(text[length - 1]) &&
            char.IsLowSurrogate(text[length]))
        {
            length--;
        }
        return length;
    }

    private static CompositeSourceInfo TruncateSource(CompositeSourceInfo source, string prefix) =>
        source with
        {
            Status = "truncated",
            Text = prefix,
            Truncated = true,
            Reason = "response_byte_limit",
            TextBytes = Encoding.UTF8.GetByteCount(prefix),
        };

    private static CompositeSourceInfo OmitSourceText(CompositeSourceInfo source) =>
        source with
        {
            Status = "truncated",
            Text = null,
            Truncated = true,
            Reason = "response_byte_limit",
            TextBytes = null,
        };

    private static CompositeExploreResult ReplaceSource(
        CompositeExploreResult current,
        int index,
        CompositeSourceInfo replacement,
        List<string> reasons,
        string reason)
    {
        AddReason(reasons, reason);
        var sources = current.Sources.ToArray();
        sources[index] = replacement;
        var candidate = current with
        {
            Sources = sources,
            Completeness = current.Completeness with
            {
                Source = "partial",
                SourcesComplete = false,
            },
        };
        return candidate with
        {
            Truncation = UpdateTruncation(candidate, candidate.Relationships.Count, reasons),
        };
    }

    private static CompositeTruncationInfo UpdateTruncation(
        CompositeExploreResult current,
        int returnedRelationships,
        List<string> reasons)
    {
        int returnedSources = current.Sources.Count(source => source.Text is not null);
        int omittedSources = current.Sources.Count - returnedSources;
        bool truncated = current.Truncation.IsTruncated ||
                         reasons.Count > 0 ||
                         omittedSources > 0 ||
                         returnedRelationships < current.Truncation.TotalRelationships ||
                         current.Completeness.Source == "partial" ||
                         current.Completeness.Graph == "partial";
        return new CompositeTruncationInfo(
            truncated,
            reasons.Distinct(StringComparer.Ordinal).ToArray(),
            returnedRelationships,
            current.Truncation.TotalRelationships,
            returnedSources,
            current.Sources.Count,
            omittedSources,
            truncated);
    }

    private static void AddReason(List<string> reasons, string reason)
    {
        if (!reasons.Contains(reason, StringComparer.Ordinal))
            reasons.Add(reason);
    }

    private static int SerializedBytes(CompositeExploreResult result) =>
        Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(result, JsonSerialization.McpOptions));
}

/// <summary>Factories for refusal and small deterministic composite envelopes.</summary>
internal static class CompositeResultFactory
{
    internal static CompositeLimitsInfo LimitsFor(CompositeContextOptions options) =>
        new(
            options.MaxFiles,
            options.MaxSpans,
            options.MaxBytesPerFile,
            options.MaxTotalReadBytes,
            options.MaxResponseBytes,
            options.MaxRelationships,
            options.NeighbourLines,
            options.IncludeSource,
            options.IncludeRelatedSource,
            options.Relationships ?? []);

    internal static CompositeExploreResult Refused(
        CompositeContextOptions options,
        string symbol,
        FreshnessInfo freshness,
        string reasonCode,
        IReadOnlyList<string>? retryHints) =>
        new(
            "refused",
            reasonCode,
            retryHints,
            null,
            freshness,
            new CompositeSeedResult(symbol, "not_attempted", null, []),
            [],
            [],
            [],
            [],
            new CompositeTruncationInfo(true, [reasonCode], 0, 0, 0, 0, 0, false),
            LimitsFor(options),
            new CompositeCompletenessInfo("unavailable", "unavailable", false, false));

    internal static CompositeExploreResult PublicationChanged(
        CompositeContextOptions options,
        string symbol,
        FreshnessInfo freshness) =>
        new(
            "publication_changed",
            "publication_changed",
            ["retry"],
            null,
            freshness,
            new CompositeSeedResult(symbol, "not_attempted", null, []),
            [],
            [],
            [],
            [new CompositeUnknownInfo(
                "publication_changed",
                "The repository publication moved during assembly; no graph facts or source slices were returned.")],
            new CompositeTruncationInfo(true, ["publication_changed"], 0, 0, 0, 0, 0, false),
            LimitsFor(options),
            new CompositeCompletenessInfo("unknown", "unavailable", false, false));

    internal static CompositeExploreResult ResponseBudgetExceeded(
        CompositeContextOptions options,
        string symbol,
        FreshnessInfo freshness)
    {
        var inputLength = 128;
        if (symbol.Length > inputLength &&
            char.IsHighSurrogate(symbol[inputLength - 1]) &&
            char.IsLowSurrogate(symbol[inputLength]))
        {
            inputLength--;
        }
        var input = symbol.Length > 128 ? symbol[..inputLength] : symbol;
        return new(
            "response_budget_exceeded",
            "response_budget_exceeded",
            ["reduce_requested_scope"],
            null,
            freshness,
            new CompositeSeedResult(input, "not_attempted", null, []),
            [],
            [],
            [],
            [],
            new CompositeTruncationInfo(true, ["response_budget_exceeded"], 0, 0, 0, 0, 0, false),
            LimitsFor(options),
            new CompositeCompletenessInfo("unknown", "unavailable", false, false));
    }

    internal static CompositeExploreResult SeedNotResolved(
        CompositeContextOptions options,
        string symbol,
        FreshnessInfo freshness,
        CompositePublicationInfo publication,
        string resolution,
        IReadOnlyList<CompositeCandidateInfo> candidates,
        IReadOnlyList<CompositeUnknownInfo>? unknowns = null,
        bool candidatesTruncated = false) =>
        new(
            resolution == "ambiguous" ? "seed_ambiguous" : "seed_not_found",
            resolution == "ambiguous" ? "seed_ambiguous" : "seed_not_found",
            null,
            publication,
            freshness,
            new CompositeSeedResult(symbol, resolution, null, candidates),
            [],
            [],
            [],
            unknowns ?? [],
            new CompositeTruncationInfo(
                candidatesTruncated,
                candidatesTruncated ? ["candidate_limit"] : [],
                0, 0, 0, 0, 0,
                candidatesTruncated),
            LimitsFor(options),
            new CompositeCompletenessInfo(
                candidatesTruncated ? "partial" : "complete",
                "not_requested",
                !candidatesTruncated,
                false));
}
