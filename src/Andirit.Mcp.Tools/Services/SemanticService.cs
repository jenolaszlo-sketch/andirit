namespace Andirit.Mcp.Tools.Services;

using Andirit.Mcp.Abstractions.Contracts;
using Andirit;
using Andirit.Refresh;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

/// <summary>
/// Implementation of semantic operations using Andirit.Host and Andirit.Refresh.
/// </summary>
public sealed partial class SemanticService : ISemanticService, IDisposable, IAsyncDisposable
{
    private readonly AndiritHost _host;
    private readonly IRefreshCoordinator _refreshCoordinator;
    private readonly ILogger _logger;
    private readonly ActivitySource _activitySource;
    private readonly Dictionary<string, Dictionary<string, (long Ticks, long Length)>> _sourceFingerprints =
        new(StringComparer.Ordinal);
    private readonly Dictionary<string, (DateTimeOffset CompletedAt, bool Stale, TimeSpan Duration)> _lastFreshnessVerification =
        new(StringComparer.Ordinal);
    private readonly Dictionary<string, (DateTimeOffset CompletedAt, ReconciliationCoverage Coverage, CodeFreshnessStatus? Status)> _lastReconciliationCoverage =
        new(StringComparer.Ordinal);
    private bool _disposed;

    /// <summary>
    /// Provider-published completeness of the indexed sources. <see cref="Partial"/>
    /// means at least one source is not fully represented in the index (for example a
    /// file the language provider could not parse completely): the index must not be
    /// presented as authoritative current repository state.
    /// </summary>
    private enum ReconciliationCoverage
    {
        /// <summary>The provider publishes no completeness signal for this repository.</summary>
        Unknown,

        /// <summary>Every indexed source is fully represented.</summary>
        Complete,

        /// <summary>At least one source is unavailable or only partially represented.</summary>
        Partial,
    }

    // Language-independent completeness contract: every frontend publishes its
    // own analysis completeness through the indexing pipeline; the host
    // freshness result aggregates it (see VerifyReconciliationCoverageAsync).

    /// <summary>
    /// Gets the Andirit host instance.
    /// </summary>
    public AndiritHost Host => _host;

    /// <summary>
    /// Gets the refresh coordinator.
    /// </summary>
    public IRefreshCoordinator RefreshCoordinator => _refreshCoordinator;

    /// <summary>
    /// Initializes a new instance of the <see cref="SemanticService"/> class.
    /// </summary>
    /// <param name="host">The Andirit host.</param>
    /// <param name="refreshCoordinator">The refresh coordinator.</param>
    /// <param name="logger">The logger for diagnostics.</param>
    /// <param name="activitySource">Optional activity source for telemetry.</param>
    /// <exception cref="ArgumentNullException">Thrown when any required parameter is null.</exception>
    public SemanticService(
        AndiritHost host,
        IRefreshCoordinator refreshCoordinator,
        ILogger logger,
        ActivitySource? activitySource = null)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _refreshCoordinator = refreshCoordinator ?? throw new ArgumentNullException(nameof(refreshCoordinator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _activitySource = activitySource ?? new ActivitySource("Andirit.Mcp.Tools");
    }

    /// <summary>
    /// Registers a repository for semantic operations.
    /// </summary>
    /// <param name="descriptor">The repository descriptor containing location and settings.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A repository freshness snapshot.</returns>
    public async ValueTask<RepositoryFreshnessSnapshot> RegisterRepositoryAsync(CodeRepositoryDescriptor descriptor, CancellationToken cancellationToken = default)
    {
        using var activity = _activitySource.StartActivity("semantic.register_repository", ActivityKind.Internal);
        activity?.SetTag("repository.location", descriptor.Location);

        _logger.LogInformation("Registering repository: {Location}", descriptor.Location);

        var snapshot = await _refreshCoordinator.RegisterRepositoryAsync(descriptor, cancellationToken);

        // Baseline the live source fingerprint so later drift is detectable even
        // when the coordinator runs in manual mode without a filesystem watcher.
        lock (_sourceFingerprints)
        {
            _sourceFingerprints[descriptor.Id.Value] =
                CaptureSourceFingerprint(descriptor.Location)
                ?? new Dictionary<string, (long Ticks, long Length)>(StringComparer.Ordinal);
            _lastFreshnessVerification[descriptor.Id.Value] = (DateTimeOffset.UtcNow, Stale: false, TimeSpan.Zero);
        }

        activity?.SetTag("repository.id", snapshot.Descriptor.Id.Value);
        activity?.SetTag("freshness.state", snapshot.State.ToString());

        return snapshot;
    }

    /// <summary>
    /// Gets the repository snapshot by ID.
    /// </summary>
    /// <param name="repositoryId">The repository identifier.</param>
    /// <returns>The repository freshness snapshot if found; otherwise, null.</returns>
    public RepositoryFreshnessSnapshot? GetSnapshot(string repositoryId)
    {
        var id = new CodeRepositoryId(repositoryId);
        var snapshot = _refreshCoordinator.GetSnapshot(id);
        return VerifyFreshnessAsync(snapshot, CancellationToken.None).AsTask().GetAwaiter().GetResult();
    }

    /// <summary>
    /// A coordinator snapshot that claims <see cref="RepositoryRefreshState.Current"/> is
    /// verified against live sources at a bounded rate, because a manual-mode coordinator
    /// never observes filesystem changes on its own. The verification is a metadata-only
    /// enumeration (relative path + last-write ticks + length per file; no content reads,
    /// no hashing) rate-limited to at most once per coordinator debounce interval per
    /// repository, so the blind window never exceeds the accepted refresh architecture's
    /// own debounce. A confirmed difference — or a verification failure once a baseline
    /// exists — downgrades the snapshot to <see cref="RepositoryRefreshState.Stale"/>:
    /// filesystem access failures can never produce a fresh result.
    /// </summary>
    private async ValueTask<RepositoryFreshnessSnapshot?> VerifyFreshnessAsync(
        RepositoryFreshnessSnapshot? snapshot,
        CancellationToken cancellationToken)
    {
        if (snapshot is null || snapshot.State != RepositoryRefreshState.Current)
        {
            return snapshot;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var id = snapshot.Descriptor.Id.Value;
        var interval = _refreshCoordinator.Options.DebounceInterval > TimeSpan.Zero
            ? _refreshCoordinator.Options.DebounceInterval
            : TimeSpan.FromMilliseconds(250);
        var now = DateTimeOffset.UtcNow;

        lock (_sourceFingerprints)
        {
            if (_lastFreshnessVerification.TryGetValue(id, out var last) &&
                now - last.CompletedAt < interval + last.Duration)
            {
                // Within the declared verification window the cached outcome stands.
                // A cached Stale is fail-closed and never conceals a change as fresh.
                return last.Stale
                    ? snapshot with { State = RepositoryRefreshState.Stale, KnownFreshness = KnownFreshness.Stale }
                    : snapshot;
            }
        }

        Dictionary<string, (long Ticks, long Length)>? baseline;
        lock (_sourceFingerprints)
        {
            _sourceFingerprints.TryGetValue(id, out baseline);
        }

        var verifyWatch = Stopwatch.StartNew();
        var current = CaptureSourceFingerprint(snapshot.Descriptor.Location);
        verifyWatch.Stop();
        var completedAt = DateTimeOffset.UtcNow;

        if (baseline is null)
        {
            lock (_sourceFingerprints)
            {
                _sourceFingerprints[id] = current ?? new Dictionary<string, (long, long)>(StringComparer.Ordinal);
                _lastFreshnessVerification[id] = (completedAt, Stale: false, verifyWatch.Elapsed);
            }
            return snapshot;
        }

        // Fail-closed: an unverifiable repository (null fingerprint) or any difference is stale.
        var stale = current is null || !FingerprintsEqual(baseline, current);

        // A fingerprint match does not prove that the index fully represents the
        // sources: a changed file whose language provider could not parse it
        // completely leaves incomplete semantics behind a fresh-looking
        // fingerprint (DEF-H03-E). The provider publishes its own completeness;
        // partial coverage must never be served as Current.
        if (!stale)
        {
            var verified = await VerifyReconciliationCoverageAsync(
                snapshot.Descriptor.Id, interval, now, cancellationToken).ConfigureAwait(false);
            stale = verified.Coverage == ReconciliationCoverage.Partial;
        }

        lock (_sourceFingerprints)
        {
            _lastFreshnessVerification[id] = (completedAt, stale, verifyWatch.Elapsed);
        }

        return stale
            ? snapshot with { State = RepositoryRefreshState.Stale, KnownFreshness = KnownFreshness.Stale }
            : snapshot;
    }

    /// <summary>
    /// Reads the analysis completeness of the published graph, rate-limited to the
    /// same cadence as the fingerprint verification. The verdict is
    /// language-independent: every language frontend reports its own analysis
    /// completeness through the indexing pipeline and the host freshness result
    /// aggregates it, so no frontend is required to emit another frontend's
    /// metadata to establish freshness (finding M-01). A repository whose
    /// analysis is incomplete is <see cref="ReconciliationCoverage.Partial"/> and
    /// can never be certified current; a repository with no publication is
    /// <see cref="ReconciliationCoverage.Unknown"/>; a verification failure fails
    /// closed to <see cref="ReconciliationCoverage.Partial"/> so an unverifiable
    /// index can never be presented as authoritative current state.
    /// </summary>
    private async ValueTask<(ReconciliationCoverage Coverage, CodeFreshnessStatus? Status)> VerifyReconciliationCoverageAsync(
        CodeRepositoryId repoId,
        TimeSpan interval,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        lock (_lastReconciliationCoverage)
        {
            if (_lastReconciliationCoverage.TryGetValue(repoId.Value, out var cached) &&
                now - cached.CompletedAt < interval)
            {
                return (cached.Coverage, cached.Status);
            }
        }

        ReconciliationCoverage coverage;
        CodeFreshnessStatus? freshnessStatus = null;
        try
        {
            var descriptor = _refreshCoordinator.GetSnapshot(repoId)?.Descriptor;
            if (descriptor is null)
            {
                coverage = ReconciliationCoverage.Unknown;
            }
            else
            {
                var freshness = await _host.CheckFreshnessAsync(
                    descriptor, null, cancellationToken).ConfigureAwait(false);
                freshnessStatus = freshness.Status;
                coverage = freshness.Status switch
                {
                    CodeFreshnessStatus.Fresh => ReconciliationCoverage.Complete,
                    CodeFreshnessStatus.IncompleteAnalysis => ReconciliationCoverage.Partial,
                    CodeFreshnessStatus.Unknown => ReconciliationCoverage.Unknown,
                    // Stale or source-conflict: fail closed; the fingerprint
                    // verification independently detects source changes.
                    _ => ReconciliationCoverage.Partial,
                };
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogDebug(ex, "Reconciliation coverage verification failed for {RepositoryId}", repoId.Value);
            coverage = ReconciliationCoverage.Partial; // fail closed
        }

        lock (_lastReconciliationCoverage)
        {
            _lastReconciliationCoverage[repoId.Value] = (DateTimeOffset.UtcNow, coverage, freshnessStatus);
        }
        return (coverage, freshnessStatus);
    }

    /// <summary>
    /// Resolves a caller-supplied symbol identifier against the index. Language
    /// providers store qualified names with provider-specific roots (Verse uses a
    /// "/::" prefix), so a caller's "Arena.Counter" must resolve to the stored
    /// "/::Arena.Counter" rather than being reported missing. Tries the identifier
    /// as given, the rooted form, then a bounded name-pattern lookup. Returns null
    /// only when no unambiguous node matches (ambiguous matches are unresolved).
    /// </summary>
    private async ValueTask<CodeGraphNode?> ResolveSymbolAsync(
        CodeRepositoryId repoId,
        string identifier,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return null;
        }

        var direct = await _host.Queries.FindSymbolsByQualifiedNameAsync(repoId, identifier, cancellationToken);
        if (direct.Candidates.Count > 0)
        {
            return direct.Candidates[0];
        }

        var rooted = await _host.Queries.FindSymbolsByQualifiedNameAsync(
            repoId, "/::" + identifier.TrimStart('/'), cancellationToken);
        if (rooted.Candidates.Count > 0)
        {
            return rooted.Candidates[0];
        }

        // OPS-02 seed resolution: callable qualified names carry their full
        // signature (for example "Ns.Type.Method(TArg, ...)"), so an
        // agent-supplied "Ns.Type.Method" seed never matches the exact-name
        // lookup and used to end as symbol_not_found. A name-pattern lookup on
        // the identifier resolves the seed when exactly one node's qualified
        // name equals the identifier or begins with the identifier followed by
        // the signature parenthesis; overloaded members stay unresolved.
        var signatureLookup = await _host.Queries.FindNodesByNamePatternAsync(
            repoId, identifier, 20, cancellationToken);
        var signatureMatches = signatureLookup.Candidates
            .Where(n => n.QualifiedName is not null &&
                (string.Equals(n.QualifiedName, identifier, StringComparison.Ordinal) ||
                 n.QualifiedName.StartsWith(identifier + "(", StringComparison.Ordinal)))
            .ToArray();
        if (signatureMatches.Length == 1)
        {
            return signatureMatches[0];
        }

        var simple = identifier.Split('/', '\\')[^1];
        var lastDot = simple.LastIndexOf('.');
        if (lastDot >= 0 && lastDot < simple.Length - 1)
        {
            simple = simple[(lastDot + 1)..];
        }

        var byName = await _host.Queries.FindNodesByNamePatternAsync(repoId, simple, 20, cancellationToken);
        if (byName.Candidates.Count == 0)
        {
            return null;
        }

        var exact = byName.Candidates.FirstOrDefault(n =>
            string.Equals(n.QualifiedName, identifier, StringComparison.Ordinal) ||
            string.Equals(n.QualifiedName, "/::" + identifier, StringComparison.Ordinal));
        return exact ?? (byName.Candidates.Count == 1 ? byName.Candidates[0] : null);
    }

    /// <summary>
    /// Maps the legacy input kind names advertised by the tool schema (method,
    /// class) onto the authoritative graph node kind vocabulary. Any other
    /// non-empty value filters on the exact graph node kind; "symbol" (and an
    /// empty value) means no kind filter.
    /// </summary>
    internal static string NormalizeKindFilter(string? kind)
    {
        if (string.IsNullOrWhiteSpace(kind))
            return "symbol";
        var trimmed = kind.Trim();
        return trimmed.ToLowerInvariant() switch
        {
            "method" or "methods" or "function" or "functions" => CodeNodeKinds.Callable.Value,
            "class" or "classes" => CodeNodeKinds.Type.Value,
            _ => trimmed,
        };
    }

    private static string? MapTraversalTruncationReason(CodeGraphTruncationReason reason)
    {
        if (reason == CodeGraphTruncationReason.None)
            return null;
        if (reason.HasFlag(CodeGraphTruncationReason.MaxNodes))
            return "node_limit";
        if (reason.HasFlag(CodeGraphTruncationReason.MaxEdges))
            return "edge_limit";
        if (reason.HasFlag(CodeGraphTruncationReason.MaxDepth))
            return "depth_limit";
        return "node_limit";
    }

    private static IReadOnlyList<string> ModifiersOf(CodeGraphNode node)
    {
        var modifiers = new List<string>();
        if (node.Properties.TryGetValue(CodePropertyKeys.Access, out var access) &&
            access is CodeTextProperty { Value: var accessText } &&
            !string.IsNullOrWhiteSpace(accessText))
        {
            modifiers.Add(accessText);
        }
        if (node.Properties.TryGetValue(CodePropertyKeys.Modifiers, out var value) &&
            value is CodeTextProperty { Value: var text } &&
            !string.IsNullOrWhiteSpace(text))
        {
            modifiers.AddRange(text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
        return modifiers;
    }

    /// <summary>
    /// Deterministic bounded search relevance ordering: exact name match, then
    /// exact qualified name, then name prefix, then remaining substring
    /// matches; ties broken by qualified name then stable node id. Does not
    /// change the membership of the match set.
    /// </summary>
    private static IEnumerable<CodeGraphNode> OrderBySearchRelevance(
        IEnumerable<CodeGraphNode> nodes,
        string query)
    {
        var trimmed = query.Trim();
        return nodes
            .OrderBy(node => string.Equals(node.Name, trimmed, StringComparison.OrdinalIgnoreCase)
                ? 0
                : string.Equals(node.QualifiedName, trimmed, StringComparison.OrdinalIgnoreCase)
                    ? 1
                    : node.Name.StartsWith(trimmed, StringComparison.OrdinalIgnoreCase)
                        ? 2
                        : 3)
            .ThenBy(node => node.QualifiedName ?? node.Name, StringComparer.Ordinal)
            .ThenBy(node => node.Id.Value, StringComparer.Ordinal);
    }

    private static string EnclosingNamespace(string qualifiedName)
    {
        var name = qualifiedName;
        var paren = name.IndexOf('(');
        if (paren >= 0)
            name = name[..paren];
        var lastDot = name.LastIndexOf('.');
        return lastDot > 0 ? name[..lastDot] : string.Empty;
    }

    private static readonly HashSet<string> ExcludedFingerprintDirs = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".hg", ".svn", "bin", "obj", "node_modules", ".vs", ".idea", "packages"
    };

    /// <summary>
    /// Metadata-only fingerprint of a repository tree: one stat per file, no content reads.
    /// Returns null when the tree cannot be enumerated (fail-closed for freshness).
    /// </summary>
    private static Dictionary<string, (long Ticks, long Length)>? CaptureSourceFingerprint(string location)
    {
        var result = new Dictionary<string, (long Ticks, long Length)>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(location))
        {
            return result;
        }

        if (!Directory.Exists(location))
        {
            // Repository root gone: empty fingerprint, which differs from any non-empty baseline.
            return result;
        }

        try
        {
            foreach (var file in Directory.EnumerateFiles(location, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(location, file);
                var segments = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (segments.Any(ExcludedFingerprintDirs.Contains))
                {
                    continue;
                }

                try
                {
                    var info = new FileInfo(file);
                    result[relative] = (info.LastWriteTimeUtc.Ticks, info.Length);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        return result;
    }

    private static bool FingerprintsEqual(
        Dictionary<string, (long Ticks, long Length)> baseline,
        Dictionary<string, (long Ticks, long Length)> current)
    {
        if (baseline.Count != current.Count)
        {
            return false;
        }

        foreach (var pair in current)
        {
            if (!baseline.TryGetValue(pair.Key, out var existing) || existing != pair.Value)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Bounded source scan used to decide whether a symbol exists in a repository's
    /// sources when the published graph carries no node for it.
    /// </summary>
    private static bool SourceContainsSymbol(string location, string simpleName)
    {
        if (string.IsNullOrWhiteSpace(location) || !Directory.Exists(location) ||
            string.IsNullOrWhiteSpace(simpleName))
        {
            return false;
        }

        var pattern = new System.Text.RegularExpressions.Regex(
            "\\b" + System.Text.RegularExpressions.Regex.Escape(simpleName) + "\\b",
            System.Text.RegularExpressions.RegexOptions.None);

        var scanned = 0;
        foreach (var file in Directory.EnumerateFiles(location, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(location, file);
            var segments = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (segments.Any(ExcludedFingerprintDirs.Contains))
            {
                continue;
            }

            if (++scanned > 500)
            {
                break;
            }

            try
            {
                var info = new FileInfo(file);
                if (info.Length > 1024 * 1024)
                {
                    continue;
                }

                if (pattern.IsMatch(File.ReadAllText(file)))
                {
                    return true;
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        return false;
    }

    /// <summary>
    /// Gets all repository snapshots.
    /// </summary>
    /// <returns>A read-only list of all repository snapshots.</returns>
    public IReadOnlyList<RepositoryFreshnessSnapshot> GetAllSnapshots()
    {
        return _refreshCoordinator.GetSnapshots();
    }

    /// <summary>
    /// Checks if a repository is registered.
    /// </summary>
    /// <param name="repositoryId">The repository identifier.</param>
    /// <returns>True if the repository is registered; otherwise, false.</returns>
    public bool IsRegistered(string repositoryId)
    {
        try
        {
            var id = new CodeRepositoryId(repositoryId);
            return _refreshCoordinator.GetSnapshot(id) != null;
        }
        catch (KeyNotFoundException)
        {
            // Repository not registered
            return false;
        }
        catch (ArgumentException)
        {
            // Invalid ID format
            return false;
        }
    }

    /// <summary>
    /// Explores a symbol and its relationships.
    /// </summary>
    /// <param name="repositoryId">The repository identifier.</param>
    /// <param name="symbol">The symbol to explore.</param>
    /// <param name="depth">The traversal depth.</param>
    /// <param name="includeReferences">Whether to include references.</param>
    /// <param name="includeCallers">Whether to include callers.</param>
    /// <param name="includeImplementations">Whether to include implementations.</param>
    /// <param name="freshnessPolicy">The freshness policy.</param>
    /// <param name="budget">The response budget.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The exploration result.</returns>
    public async ValueTask<ExploreResult> ExploreAsync(
        string repositoryId,
        string symbol,
        int depth,
        bool includeReferences,
        bool includeCallers,
        bool includeImplementations,
        FreshnessPolicy freshnessPolicy,
        ResponseBudget? budget,
        CancellationToken cancellationToken = default)
    {
        using var activity = _activitySource.StartActivity("semantic.explore", ActivityKind.Internal);
        activity?.SetTag("repository.id", repositoryId);
        activity?.SetTag("symbol", symbol);
        activity?.SetTag("depth", depth);
        activity?.SetTag("freshness_policy", freshnessPolicy.ToString());

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var repoId = new CodeRepositoryId(repositoryId);

            // Check freshness policy
            var freshness = await CheckFreshnessWithPolicyAsync(repoId, freshnessPolicy, cancellationToken);
            if (freshness.State == FreshnessState.Degraded || freshness.State == FreshnessState.Uninitialized)
            {
                return new ExploreResult(
                    new SymbolInfo("", "", "", "", ""),
                    Array.Empty<DeclarationInfo>(),
                    Array.Empty<ReferenceInfo>(),
                    Array.Empty<CallerInfo>(),
                    Array.Empty<ImplementationInfo>(),
                    freshness,
                    new TruncationInfo(true, "freshness_not_met", 0, 0, false)
                );
            }

            // M-02: require_current is enforced at the consumer boundary, not
            // silently downgraded: a graph that cannot establish the required
            // freshness yields a contract-compliant failure carrying the true
            // state, never stale results presented as current.
            if (freshnessPolicy == FreshnessPolicy.RequireCurrent &&
                freshness.State != FreshnessState.Current)
            {
                return new ExploreResult(
                    new SymbolInfo("", "", "", "", ""),
                    Array.Empty<DeclarationInfo>(),
                    Array.Empty<ReferenceInfo>(),
                    Array.Empty<CallerInfo>(),
                    Array.Empty<ImplementationInfo>(),
                    freshness,
                    new TruncationInfo(true, "freshness_not_met", 0, 0, false)
                );
            }

            // Open publication for bounded queries
            var publication = await _host.Reader.GetLatestPublicationAsync(repoId, cancellationToken);
            if (publication is null)
            {
                return new ExploreResult(
                    new SymbolInfo("", "", "", "", ""),
                    Array.Empty<DeclarationInfo>(),
                    Array.Empty<ReferenceInfo>(),
                    Array.Empty<CallerInfo>(),
                    Array.Empty<ImplementationInfo>(),
                    freshness,
                    new TruncationInfo(true, "no_publication", 0, 0, false)
                );
            }

            // Find the symbol by qualified name (with provider-rooted fallback)
            var node = await ResolveSymbolAsync(repoId, symbol, cancellationToken);
            if (node is null)
            {
                return await ResolveMissingSymbolAsync(repoId, symbol, freshness, cancellationToken);
            }
            var symbolInfo = MapToSymbolInfo(node);

            // Create query options for budget enforcement
            var options = new CodeGraphQueryOptions(
                maxDepth: budget?.MaxDepth ?? depth,
                maxNodes: budget?.MaxNodes ?? 100,
                maxEdges: budget?.MaxEdges ?? 250);

            // Get declarations. A resolved node without a symbol identity means the
            // published graph retains a declaration site but no symbol identity
            // (observed after a partial-extraction republication, DEF-H03-G):
            // that is an honest "identity unavailable" result, never a crash and
            // never a fabricated identity.
            if (node.SymbolId is null)
            {
                return new ExploreResult(
                    symbolInfo,
                    Array.Empty<DeclarationInfo>(),
                    Array.Empty<ReferenceInfo>(),
                    Array.Empty<CallerInfo>(),
                    Array.Empty<ImplementationInfo>(),
                    freshness,
                    new TruncationInfo(true, "symbol_identity_unavailable", 0, 0, false));
            }

            var declarations = await _host.Queries.FindDeclarationsAsync(repoId, node.SymbolId!, cancellationToken);
            var declarationInfos = declarations.Select(MapToDeclarationInfo).ToArray();

            // Get references if requested. References are projected from the
            // actual relationship edges (source identity, edge kind and the
            // occurrence location), never from traversal node placeholders.
            var references = includeReferences
                ? await _host.Queries.FindReferencesAsync(repoId, node.Id, options, cancellationToken)
                : new CodeGraphTraversalResult(Array.Empty<CodeGraphNode>(), Array.Empty<CodeGraphEdge>(), false);
            var referenceNodes = references.Nodes
                .GroupBy(n => n.Id.Value, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            var referenceInfos = references.Edges
                .Select(edge =>
                {
                    referenceNodes.TryGetValue(edge.SourceId.Value, out var sourceNode);
                    return new ReferenceInfo(
                        edge.SourceId.Value,
                        edge.Kind.Value,
                        edge.Evidence.Location?.Path ?? "",
                        edge.Evidence.Location?.StartLine ?? 0,
                        edge.Evidence.Location?.StartColumn ?? 0,
                        sourceNode?.Name,
                        sourceNode?.QualifiedName);
                })
                .ToArray();

            // Get callers if requested. Relationship traversal nodes include the
            // seed node for continuity; the seed is excluded from the projected
            // relationship set unless an actual self edge (recursion) connects
            // the seed to itself.
            var callerProjection = includeCallers
                ? await FindCallersProjectionAsync(repoId, node, options, cancellationToken)
                : new CallerProjection(
                    new CodeGraphTraversalResult(
                        Array.Empty<CodeGraphNode>(), Array.Empty<CodeGraphEdge>(), false),
                    Array.Empty<CodeGraphNode>());
            var callerInfos = callerProjection.Callers
                .Select(n => MapToCallerInfo(n, repoId, cancellationToken))
                .ToArray();

            // Get implementations if requested. Same seed-projection rule: a
            // sealed class with no inheritors reports no implementations rather
            // than reporting itself through the traversal's seed node.
            var implementations = includeImplementations
                ? await _host.Queries.FindImplementationsAsync(repoId, node.Id, options, cancellationToken)
                : new CodeGraphTraversalResult(Array.Empty<CodeGraphNode>(), Array.Empty<CodeGraphEdge>(), false);
            var implementationInfos = RelationshipNodes(implementations, node.Id).Select(n => MapToImplementationInfo(n, repoId, cancellationToken)).ToArray();

            // Apply explicit budget enforcement
            var totalItems = declarationInfos.Length + referenceInfos.Length + callerInfos.Length + implementationInfos.Length;
            var truncated = references.Truncated || callerProjection.Traversal.Truncated || implementations.Truncated;
            // Report the traversal's actual truncation reason (depth, node or
            // edge limit) instead of labelling every truncation "node_limit".
            var reason = references.Truncated
                ? MapTraversalTruncationReason(references.TruncationReason)
                : callerProjection.Traversal.Truncated
                    ? MapTraversalTruncationReason(callerProjection.Traversal.TruncationReason)
                    : implementations.Truncated
                        ? MapTraversalTruncationReason(implementations.TruncationReason)
                        : null;
            var traversalTruncated = truncated;
            var returnedCount = totalItems;

            if (budget != null)
            {
                // Check MaxNodes budget
                if (budget.MaxNodes.HasValue && totalItems > budget.MaxNodes.Value)
                {
                    truncated = true;
                    reason = "node_limit";
                    returnedCount = budget.MaxNodes.Value;
                }
                // Check MaxEdges budget
                else if (budget.MaxEdges.HasValue && 0 > budget.MaxEdges.Value) // No edges in explore result
                {
                    truncated = true;
                    reason = "edge_limit";
                    returnedCount = Math.Min(returnedCount, budget.MaxEdges.Value);
                }
                // Check MaxDepth budget
                else if (budget.MaxDepth.HasValue && depth > budget.MaxDepth.Value)
                {
                    truncated = true;
                    reason = "depth_limit";
                    returnedCount = Math.Min(returnedCount, budget.MaxDepth.Value);
                }
                // Check MaxTokens budget (approximate)
                else if (budget.MaxTokens.HasValue)
                {
                    var estimatedTokens = totalItems * 50;
                    if (estimatedTokens > budget.MaxTokens.Value)
                    {
                        truncated = true;
                        reason = "token_limit";
                        returnedCount = Math.Max(1, budget.MaxTokens.Value / 50);
                    }
                }
            }

            var truncation = new TruncationInfo(
                truncated,
                reason,
                returnedCount,
                traversalTruncated ? null : totalItems,
                truncated);

            return new ExploreResult(
                symbolInfo,
                declarationInfos,
                referenceInfos,
                callerInfos,
                implementationInfos,
                freshness,
                truncation);
        }
        finally
        {
            stopwatch.Stop();
            activity?.SetTag("duration_ms", stopwatch.ElapsedMilliseconds);
        }
    }

    /// <summary>
    /// Analyzes the impact of a potential change.
    /// </summary>
    /// <param name="repositoryId">The repository identifier.</param>
    /// <param name="target">The target symbol or component.</param>
    /// <param name="changeType">The type of change.</param>
    /// <param name="scope">The analysis scope.</param>
    /// <param name="includeTests">Whether to include test impact.</param>
    /// <param name="freshnessPolicy">The freshness policy.</param>
    /// <param name="budget">The response budget.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The impact analysis result.</returns>
    public async ValueTask<ImpactResult> AnalyzeImpactAsync(
        string repositoryId,
        string target,
        string changeType,
        string scope,
        bool includeTests,
        FreshnessPolicy freshnessPolicy,
        ResponseBudget? budget,
        CancellationToken cancellationToken = default)
    {
        using var activity = _activitySource.StartActivity("semantic.impact", ActivityKind.Internal);
        activity?.SetTag("repository.id", repositoryId);
        activity?.SetTag("target", target);
        activity?.SetTag("change_type", changeType);
        activity?.SetTag("scope", scope);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var repoId = new CodeRepositoryId(repositoryId);

            var freshness = await CheckFreshnessWithPolicyAsync(repoId, freshnessPolicy, cancellationToken);
            if (freshness.State == FreshnessState.Degraded || freshness.State == FreshnessState.Uninitialized)
            {
                return new ImpactResult(
                    Array.Empty<AffectedEntity>(),
                    Array.Empty<AffectedEntity>(),
                    Array.Empty<BreakingChange>(),
                    Array.Empty<TestImpact>(),
                    freshness,
                    new TruncationInfo(true, "freshness_not_met", 0, 0, false),
                    0);
            }

            // M-02: require_current is enforced, never silently downgraded.
            if (freshnessPolicy == FreshnessPolicy.RequireCurrent &&
                freshness.State != FreshnessState.Current)
            {
                return new ImpactResult(
                    Array.Empty<AffectedEntity>(),
                    Array.Empty<AffectedEntity>(),
                    Array.Empty<BreakingChange>(),
                    Array.Empty<TestImpact>(),
                    freshness,
                    new TruncationInfo(true, "freshness_not_met", 0, 0, false),
                    0);
            }

            // Open publication for bounded queries
            var publication = await _host.Reader.GetLatestPublicationAsync(repoId, cancellationToken);
            if (publication is null)
            {
                return new ImpactResult(
                    Array.Empty<AffectedEntity>(),
                    Array.Empty<AffectedEntity>(),
                    Array.Empty<BreakingChange>(),
                    Array.Empty<TestImpact>(),
                    freshness,
                    new TruncationInfo(true, "no_publication", 0, 0, false),
                    0);
            }

            // Find the target symbol (with provider-rooted fallback)
            var targetNode = await ResolveSymbolAsync(repoId, target, cancellationToken);
            if (targetNode is null)
            {
                return new ImpactResult(
                    Array.Empty<AffectedEntity>(),
                    Array.Empty<AffectedEntity>(),
                    Array.Empty<BreakingChange>(),
                    Array.Empty<TestImpact>(),
                    freshness,
                    new TruncationInfo(true, "symbol_not_found", 0, 0, false),
                    0);
            }

            // SCQU F09: for a type or interface target the impact boundary
            // covers the type itself and its transitively contained symbol
            // members (constructors, methods, properties, fields, parameters).
            // A test or consumer that calls/references a member is affected by
            // the type; the component's own members are never reported as
            // external affected entities.
            var seeds = await GetImpactSeedsAsync(repoId, targetNode, cancellationToken);
            var maxNodes = budget?.MaxNodes ?? 100;
            var maxEdges = budget?.MaxEdges ?? 250;
            var includeTransitive =
                string.Equals(scope, "transitive", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(scope, "full", StringComparison.OrdinalIgnoreCase);

            // Direct evidence: incoming impact relationships at depth 1.
            var directOptions = new CodeGraphQueryOptions(
                maxDepth: 1, maxNodes: maxNodes, maxEdges: maxEdges);
            var directImpact = await CollectImpactSetAsync(
                repoId, seeds, directOptions, cancellationToken);
            var directlyAffected = directImpact.Nodes.Values
                .OrderBy(n => n.QualifiedName ?? n.Name, StringComparer.Ordinal)
                .ThenBy(n => n.Id.Value, StringComparer.Ordinal)
                .Select(n => MapToAffectedEntity(n, "Modified", "PotentiallyBreaking"))
                .ToArray();

            // Transitive evidence: incoming impact closure within the declared
            // bound (default depth 3), strictly excluding the direct set and the
            // target component itself. Direct scope never reports transitive
            // entities.
            Dictionary<string, CodeGraphNode> fullNodes = directImpact.Nodes;
            var traversalTruncated = directImpact.Truncated;
            var traversalReason = directImpact.Reason;
            if (includeTransitive)
            {
                var transitiveOptions = new CodeGraphQueryOptions(
                    maxDepth: budget?.MaxDepth ?? 3,
                    maxNodes: maxNodes,
                    maxEdges: maxEdges);
                var transitiveImpact = await CollectImpactSetAsync(
                    repoId, seeds, transitiveOptions, cancellationToken);
                fullNodes = transitiveImpact.Nodes;
                traversalTruncated = transitiveImpact.Truncated;
                traversalReason = transitiveImpact.Reason;
            }
            var directIds = directImpact.Nodes.Keys.ToHashSet(StringComparer.Ordinal);
            var transitivelyAffected = includeTransitive
                ? fullNodes.Values
                    .Where(n => !directIds.Contains(n.Id.Value))
                    .OrderBy(n => n.QualifiedName ?? n.Name, StringComparer.Ordinal)
                    .ThenBy(n => n.Id.Value, StringComparer.Ordinal)
                    .Select(n => MapToAffectedEntity(n, "Modified", "PotentiallyBreaking"))
                    .ToArray()
                : Array.Empty<AffectedEntity>();

            // Calculate risk score based on relationship count
            var totalAffected = directlyAffected.Length + transitivelyAffected.Length;
            var riskScore = Math.Min(100, totalAffected * 5);

            // Test classification is the explicit extractor test-method marker
            // only; tests are filtered from the same bounded impact evidence as
            // the affected entities (never inferred from names or locations).
            var testImpacts = includeTests
                ? (includeTransitive ? fullNodes : directImpact.Nodes).Values
                    .Where(IsTestMethodNode)
                    .OrderBy(n => n.Name, StringComparer.Ordinal)
                    .ThenBy(n => n.Id.Value, StringComparer.Ordinal)
                    .Select(n => new TestImpact(
                        n.Id.Value, n.Name, "PotentiallyAffected", "Test may be affected by changes"))
                    .ToArray()
                : Array.Empty<TestImpact>();

            var totalItems = directlyAffected.Length + transitivelyAffected.Length + testImpacts.Length;
            var truncated = traversalTruncated;
            var reason = traversalTruncated
                ? MapTraversalTruncationReason(traversalReason)
                : null;
            var returnedCount = totalItems;

            if (budget != null)
            {
                // Check MaxNodes budget
                if (budget.MaxNodes.HasValue && totalItems > budget.MaxNodes.Value)
                {
                    truncated = true;
                    reason = "node_limit";
                    returnedCount = budget.MaxNodes.Value;
                }
                // Check MaxTokens budget (approximate)
                else if (budget.MaxTokens.HasValue)
                {
                    var estimatedTokens = totalItems * 50;
                    if (estimatedTokens > budget.MaxTokens.Value)
                    {
                        truncated = true;
                        reason = "token_limit";
                        returnedCount = Math.Max(1, budget.MaxTokens.Value / 50);
                    }
                }
            }

            var truncation = new TruncationInfo(
                truncated,
                reason,
                returnedCount,
                traversalTruncated ? null : totalItems,
                truncated);

            return new ImpactResult(
                directlyAffected,
                transitivelyAffected,
                Array.Empty<BreakingChange>(), // Breaking change detection requires additional analysis
                testImpacts,
                freshness,
                truncation,
                riskScore);
        }
        finally
        {
            stopwatch.Stop();
            activity?.SetTag("duration_ms", stopwatch.ElapsedMilliseconds);
        }
    }

    /// <summary>
    /// Navigates relationships from a symbol.
    /// </summary>
    /// <param name="repositoryId">The repository identifier.</param>
    /// <param name="from">The starting symbol.</param>
    /// <param name="direction">The traversal direction.</param>
    /// <param name="depth">The traversal depth.</param>
    /// <param name="filterKind">Optional kind filter.</param>
    /// <param name="filterNamespace">Optional namespace filter.</param>
    /// <param name="freshnessPolicy">The freshness policy.</param>
    /// <param name="budget">The response budget.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The navigation result.</returns>
    public async ValueTask<NavigateResult> NavigateAsync(
        string repositoryId,
        string from,
        string direction,
        int depth,
        string? filterKind,
        string? filterNamespace,
        FreshnessPolicy freshnessPolicy,
        ResponseBudget? budget,
        CancellationToken cancellationToken = default)
    {
        using var activity = _activitySource.StartActivity("semantic.navigate", ActivityKind.Internal);
        activity?.SetTag("repository.id", repositoryId);
        activity?.SetTag("from", from);
        activity?.SetTag("direction", direction);
        activity?.SetTag("depth", depth);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var repoId = new CodeRepositoryId(repositoryId);

            var freshness = await CheckFreshnessWithPolicyAsync(repoId, freshnessPolicy, cancellationToken);
            if (freshness.State == FreshnessState.Degraded || freshness.State == FreshnessState.Uninitialized)
            {
                return new NavigateResult(
                    Array.Empty<NodeInfo>(),
                    Array.Empty<EdgeInfo>(),
                    freshness,
                    new TruncationInfo(true, "freshness_not_met", 0, 0, false));
            }

            // M-02: require_current is enforced, never silently downgraded.
            if (freshnessPolicy == FreshnessPolicy.RequireCurrent &&
                freshness.State != FreshnessState.Current)
            {
                return new NavigateResult(
                    Array.Empty<NodeInfo>(),
                    Array.Empty<EdgeInfo>(),
                    freshness,
                    new TruncationInfo(true, "freshness_not_met", 0, 0, false));
            }

            // Open publication for bounded queries
            var publication = await _host.Reader.GetLatestPublicationAsync(repoId, cancellationToken);
            if (publication is null)
            {
                return new NavigateResult(
                    Array.Empty<NodeInfo>(),
                    Array.Empty<EdgeInfo>(),
                    freshness,
                    new TruncationInfo(true, "no_publication", 0, 0, false));
            }

            // Find the starting symbol (with provider-rooted fallback)
            var startNodeLookup = await ResolveSymbolAsync(repoId, from, cancellationToken);
            if (startNodeLookup is null)
            {
                return new NavigateResult(
                    Array.Empty<NodeInfo>(),
                    Array.Empty<EdgeInfo>(),
                    freshness,
                    new TruncationInfo(true, "symbol_not_found", 0, 0, false));
            }

            var startNode = startNodeLookup;
            var options = new CodeGraphQueryOptions(
                maxDepth: budget?.MaxDepth ?? depth,
                maxNodes: budget?.MaxNodes ?? 100,
                maxEdges: budget?.MaxEdges ?? 250);

            // Perform traversal based on direction. A type/interface caller
            // query aggregates the resolved callers of the type and its
            // contained callable members (SCQU F09); other targets keep the
            // exact node-level traversal.
            CodeGraphTraversalResult traversal;
            if (direction == "callers")
            {
                var callerProjection = await FindCallersProjectionAsync(
                    repoId, startNode, options, cancellationToken);
                traversal = callerProjection.Traversal;
            }
            else if (direction == "callees")
            {
                traversal = await _host.Queries.FindCalleesAsync(repoId, startNode.Id, options, cancellationToken);
            }
            else if (direction == "dependencies")
            {
                traversal = await _host.Queries.FindDependenciesAsync(repoId, startNode.Id, options, cancellationToken);
            }
            else if (direction == "dependents")
            {
                traversal = await _host.Queries.FindDependentsAsync(repoId, startNode.Id, options, cancellationToken);
            }
            else
            {
                // Default to neighborhood
                traversal = await _host.Queries.GetNeighborhoodAsync(repoId, startNode.Id, null, options, cancellationToken);
            }

            // Navigate returns the traversal graph (nodes plus edges); the seed
            // node remains part of that graph by contract. Relationship-list
            // projections (explore) exclude the seed unless a real self edge
            // exists.
            var filteredNodes = traversal.Nodes.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(filterKind))
            {
                filteredNodes = filteredNodes.Where(n => n.Kind.Value == filterKind);
            }
            if (!string.IsNullOrWhiteSpace(filterNamespace))
            {
                filteredNodes = filteredNodes.Where(n => n.QualifiedName?.StartsWith(filterNamespace + ".") == true);
            }

            var nodes = await MapToNodeInfosAsync(
                filteredNodes, repoId, cancellationToken);

            var edges = traversal.Edges
                .Select(e => new EdgeInfo(e.SourceId.Value, e.TargetId.Value, e.Kind.Value))
                .ToArray();

            // Apply explicit budget enforcement
            var totalItems = nodes.Length + edges.Length;
            var truncated = traversal.Truncated;
            var reason = traversal.Truncated ? MapTraversalTruncationReason(traversal.TruncationReason) : null;
            var traversalTruncated = truncated;
            var returnedCount = totalItems;

            if (budget != null)
            {
                // Check MaxNodes budget
                if (budget.MaxNodes.HasValue && totalItems > budget.MaxNodes.Value)
                {
                    truncated = true;
                    reason = "node_limit";
                    returnedCount = Math.Min(returnedCount, budget.MaxNodes.Value);
                }
                // Check MaxEdges budget
                else if (budget.MaxEdges.HasValue && edges.Length > budget.MaxEdges.Value)
                {
                    truncated = true;
                    reason = "edge_limit";
                    returnedCount = Math.Min(returnedCount, budget.MaxEdges.Value);
                }
                // Check MaxDepth budget
                else if (budget.MaxDepth.HasValue && depth > budget.MaxDepth.Value)
                {
                    truncated = true;
                    reason = "depth_limit";
                    returnedCount = Math.Min(returnedCount, budget.MaxDepth.Value);
                }
                // Check MaxTokens budget (approximate)
                else if (budget.MaxTokens.HasValue)
                {
                    var estimatedTokens = totalItems * 50;
                    if (estimatedTokens > budget.MaxTokens.Value)
                    {
                        truncated = true;
                        reason = "token_limit";
                        returnedCount = Math.Max(1, budget.MaxTokens.Value / 50);
                    }
                }
            }

            var truncation = new TruncationInfo(
                truncated,
                reason,
                returnedCount,
                traversalTruncated ? null : totalItems,
                truncated);

            return new NavigateResult(nodes, edges, freshness, truncation);
        }
        finally
        {
            stopwatch.Stop();
            activity?.SetTag("duration_ms", stopwatch.ElapsedMilliseconds);
        }
    }

    /// <summary>
    /// Searches for symbols, types, or patterns.
    /// </summary>
    /// <param name="repositoryId">The repository identifier.</param>
    /// <param name="query">The search query.</param>
    /// <param name="kind">The symbol kind filter.</param>
    /// <param name="namespace">Optional namespace filter.</param>
    /// <param name="limit">The maximum number of results.</param>
    /// <param name="freshnessPolicy">The freshness policy.</param>
    /// <param name="budget">The response budget.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The search result.</returns>
    public async ValueTask<SearchResult> SearchAsync(
        string repositoryId,
        string query,
        string kind,
        string? @namespace,
        int limit,
        FreshnessPolicy freshnessPolicy,
        ResponseBudget? budget,
        CancellationToken cancellationToken = default)
    {
        using var activity = _activitySource.StartActivity("semantic.search", ActivityKind.Internal);
        activity?.SetTag("repository.id", repositoryId);
        activity?.SetTag("query", query);
        activity?.SetTag("kind", kind);
        activity?.SetTag("limit", limit);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var repoId = new CodeRepositoryId(repositoryId);

            var freshness = await CheckFreshnessWithPolicyAsync(repoId, freshnessPolicy, cancellationToken);
            if (freshness.State == FreshnessState.Degraded || freshness.State == FreshnessState.Uninitialized)
            {
                return new SearchResult(
                    Array.Empty<Andirit.Mcp.Abstractions.Contracts.SearchResult>(),
                    0,
                    freshness,
                    new TruncationInfo(true, "freshness_not_met", 0, 0, false));
            }

            // M-02: require_current is enforced, never silently downgraded.
            if (freshnessPolicy == FreshnessPolicy.RequireCurrent &&
                freshness.State != FreshnessState.Current)
            {
                return new SearchResult(
                    Array.Empty<Andirit.Mcp.Abstractions.Contracts.SearchResult>(),
                    0,
                    freshness,
                    new TruncationInfo(true, "freshness_not_met", 0, 0, false));
            }

            // Open publication for bounded queries
            var publication = await _host.Reader.GetLatestPublicationAsync(repoId, cancellationToken);
            if (publication is null)
            {
                return new SearchResult(
                    Array.Empty<Andirit.Mcp.Abstractions.Contracts.SearchResult>(),
                    0,
                    freshness,
                    new TruncationInfo(true, "no_publication", 0, 0, false));
            }

            // Search by name pattern
            var effectiveLimit = budget?.MaxNodes ?? limit;
            var matches = await _host.Queries.FindNodesByNamePatternAsync(repoId, query, effectiveLimit, cancellationToken);

            // Apply kind and namespace filters. The advertised legacy kind names
            // (method, class) are mapped onto the authoritative graph node kind
            // vocabulary (callable, type); every other value filters on the
            // exact graph kind.
            var kindFilter = NormalizeKindFilter(kind);
            var filtered = matches.Candidates.AsEnumerable();
            if (kindFilter != "symbol")
            {
                filtered = filtered.Where(n => n.Kind.Value == kindFilter);
            }
            if (!string.IsNullOrWhiteSpace(@namespace))
            {
                filtered = filtered.Where(n => n.QualifiedName?.StartsWith(@namespace + ".") == true);
            }

            // Each hit carries a real symbol identity so that search results are
            // inspectable through the other tools (cross-tool identity invariant).
            var results = OrderBySearchRelevance(filtered, query)
                .Select(n =>
                {
                    var info = MapToSymbolInfo(n);
                    return new Andirit.Mcp.Abstractions.Contracts.SearchResult(
                        info.Id,
                        info.Name,
                        info.QualifiedName,
                        info.Kind,
                        info.Namespace,
                        info.Signature);
                })
                .ToArray();

            // Apply explicit budget enforcement
            var totalItems = results.Length;
            var truncated = matches.Truncated;
            var reason = matches.Truncated ? "node_limit" : null;
            var returnedCount = totalItems;

            if (budget != null)
            {
                // Check MaxNodes budget
                if (budget.MaxNodes.HasValue && totalItems > budget.MaxNodes.Value)
                {
                    truncated = true;
                    reason = "node_limit";
                    returnedCount = budget.MaxNodes.Value;
                }
                // Check MaxTokens budget (approximate)
                else if (budget.MaxTokens.HasValue)
                {
                    var estimatedTokens = totalItems * 50;
                    if (estimatedTokens > budget.MaxTokens.Value)
                    {
                        truncated = true;
                        reason = "token_limit";
                        returnedCount = Math.Max(1, budget.MaxTokens.Value / 50);
                    }
                }
            }

            // Truncation metadata truthfulness (SAR-D12 D-03/D-08): a truncated
            // result reports an unknown total (null) and HasMore=true; a complete
            // result reports the returned count as the known total and HasMore
            // false. Previously totalCount was set to the returned count even
            // when truncated, producing "truncated=true, totalCount=returned,
            // hasMore=true" contradictions.
            var truncation = new TruncationInfo(
                truncated,
                reason,
                returnedCount,
                truncated ? null : totalItems,
                truncated);

            var hasFilter = kindFilter != "symbol" || !string.IsNullOrWhiteSpace(@namespace);
            var totalCount = hasFilter ? totalItems : matches.TotalMatches;
            return new SearchResult(results, totalCount, freshness, truncation);
        }
        finally
        {
            stopwatch.Stop();
            activity?.SetTag("duration_ms", stopwatch.ElapsedMilliseconds);
        }
    }

    /// <summary>
    /// Inspects a target's public API.
    /// </summary>
    /// <param name="repositoryId">The repository identifier.</param>
    /// <param name="target">The target to inspect.</param>
    /// <param name="includePrivate">Whether to include private members.</param>
    /// <param name="includeInherited">Whether to include inherited members.</param>
    /// <param name="freshnessPolicy">The freshness policy.</param>
    /// <param name="budget">The response budget.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The inspection result.</returns>
    public async ValueTask<InspectResult> InspectAsync(
        string repositoryId,
        string target,
        bool includePrivate,
        bool includeInherited,
        FreshnessPolicy freshnessPolicy,
        ResponseBudget? budget,
        CancellationToken cancellationToken = default)
    {
        using var activity = _activitySource.StartActivity("semantic.inspect", ActivityKind.Internal);
        activity?.SetTag("repository.id", repositoryId);
        activity?.SetTag("target", target);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var repoId = new CodeRepositoryId(repositoryId);

            var freshness = await CheckFreshnessWithPolicyAsync(repoId, freshnessPolicy, cancellationToken);
            if (freshness.State == FreshnessState.Degraded || freshness.State == FreshnessState.Uninitialized)
            {
                return new InspectResult(
                    new PublicApiInfo("", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<MemberInfo>()),
                    Array.Empty<MemberInfo>(),
                    freshness,
                    new TruncationInfo(true, "freshness_not_met", 0, 0, false));
            }

            // M-02: require_current is enforced, never silently downgraded.
            if (freshnessPolicy == FreshnessPolicy.RequireCurrent &&
                freshness.State != FreshnessState.Current)
            {
                return new InspectResult(
                    new PublicApiInfo("", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<MemberInfo>()),
                    Array.Empty<MemberInfo>(),
                    freshness,
                    new TruncationInfo(true, "freshness_not_met", 0, 0, false));
            }

            // Open publication for bounded queries
            var publication = await _host.Reader.GetLatestPublicationAsync(repoId, cancellationToken);
            if (publication is null)
            {
                return new InspectResult(
                    new PublicApiInfo("", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<MemberInfo>()),
                    Array.Empty<MemberInfo>(),
                    freshness,
                    new TruncationInfo(true, "no_publication", 0, 0, false));
            }

            // Get public surface. The target must resolve to a real node, and an
            // empty surface must be reported as unverified rather than as a
            // complete empty answer: an agent must be able to distinguish
            // "this type has no public members" from "we could not establish
            // the surface for this target".
            var targetNode = await ResolveSymbolAsync(repoId, target, cancellationToken);
            if (targetNode is null)
            {
                return new InspectResult(
                    new PublicApiInfo(target, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<MemberInfo>()),
                    Array.Empty<MemberInfo>(),
                    freshness,
                    new TruncationInfo(true, "symbol_not_found", 0, 0, false));
            }

            var options = new CodeGraphQueryOptions(
                maxDepth: budget?.MaxDepth ?? 10,
                maxNodes: budget?.MaxNodes ?? 100,
                maxEdges: budget?.MaxEdges ?? 500);

            // OPS-02 inspect: the previous implementation handed the caller's
            // type/namespace target to GetPublicSurfaceAsync, which only resolves
            // a project *path* node and therefore returned an empty surface for
            // every type or namespace target ("no_public_surface"). A project
            // target keeps the project-path surface; every other resolved target
            // uses the containment surface of the resolved node itself.
            IReadOnlyList<CodeGraphNode> publicSurface;
            if (targetNode.Kind == CodeNodeKinds.Project && targetNode.QualifiedName is not null)
            {
                publicSurface = await _host.Queries.GetPublicSurfaceAsync(
                    repoId, targetNode.QualifiedName, options, cancellationToken);
            }
            else
            {
                publicSurface = await _host.Queries.GetContainedSurfaceAsync(
                    repoId, targetNode.Id, options, cancellationToken);
            }

            // Filter by accessibility if needed
            var filtered = publicSurface.AsEnumerable();
            if (!includePrivate)
            {
                filtered = filtered.Where(n =>
                    n.Properties.TryGetValue(CodePropertyKeys.Access, out var access) &&
                    access is CodeTextProperty { Value: "public" });
            }

            var members = filtered
                .Select(n => new MemberInfo(
                    n.Id.Value,
                    n.Name,
                    n.Kind.Value,
                    TextProperty(n, CodePropertyKeys.Signature) ?? n.QualifiedName ?? n.Name,
                    ModifiersOf(n),
                    TextProperty(n, CodePropertyKeys.ReturnType),
                    ListProperty(n, CodePropertyKeys.TypeParameters),
                    ListProperty(n, CodePropertyKeys.Parameters)))
                .ToArray();

            var namespaceSet = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var member in members.Where(m =>
                         m.Kind == CodeNodeKinds.Type.Value || m.Kind == CodeNodeKinds.Interface.Value))
            {
                var ns = EnclosingNamespace(member.Signature);
                if (ns.Length > 0)
                    namespaceSet.Add(ns);
            }
            if (targetNode.Kind == CodeNodeKinds.Namespace &&
                !string.IsNullOrWhiteSpace(targetNode.QualifiedName))
            {
                namespaceSet.Add(targetNode.QualifiedName);
            }
            else if ((targetNode.Kind == CodeNodeKinds.Type || targetNode.Kind == CodeNodeKinds.Interface) &&
                     !string.IsNullOrWhiteSpace(targetNode.QualifiedName))
            {
                var ns = EnclosingNamespace(targetNode.QualifiedName!);
                if (ns.Length > 0)
                    namespaceSet.Add(ns);
            }
            var namespaces = namespaceSet.ToArray();

            var typeList = members
                .Where(m => m.Kind == CodeNodeKinds.Type.Value || m.Kind == CodeNodeKinds.Interface.Value)
                .Select(m => m.Name)
                .ToList();
            if ((targetNode.Kind == CodeNodeKinds.Type || targetNode.Kind == CodeNodeKinds.Interface) &&
                !typeList.Contains(targetNode.Name, StringComparer.Ordinal))
            {
                // For a type/interface target the inspected type is part of the
                // reported public API types (it is excluded from Members because
                // it is the target itself).
                typeList.Insert(0, targetNode.Name);
            }
            var types = typeList.ToArray();

            var publicApi = new PublicApiInfo(target, namespaces, types, members);

            // Apply explicit budget enforcement
            var totalItems = members.Length;
            var truncated = members.Length == 0; // an empty surface cannot be claimed complete
            var reason = members.Length == 0 ? "no_public_surface" : null;
            var returnedCount = totalItems;

            if (budget != null)
            {
                // Check MaxNodes budget
                if (budget.MaxNodes.HasValue && totalItems > budget.MaxNodes.Value)
                {
                    truncated = true;
                    reason = "node_limit";
                    returnedCount = budget.MaxNodes.Value;
                }
                // Check MaxTokens budget (approximate)
                else if (budget.MaxTokens.HasValue && totalItems > 0)
                {
                    var estimatedTokens = totalItems * 50;
                    if (estimatedTokens > budget.MaxTokens.Value)
                    {
                        truncated = true;
                        reason = "token_limit";
                        returnedCount = Math.Max(1, budget.MaxTokens.Value / 50);
                    }
                }
            }

            // An empty surface has no "more" items to fetch; a budget-limited
            // non-empty surface does.
            var truncation = new TruncationInfo(
                truncated,
                reason,
                returnedCount,
                totalItems,
                truncated && totalItems > 0);

            return new InspectResult(publicApi, members, freshness, truncation);
        }
        finally
        {
            stopwatch.Stop();
            activity?.SetTag("duration_ms", stopwatch.ElapsedMilliseconds);
        }
    }

    /// <summary>
    /// Triggers a refresh operation for a repository.
    /// </summary>
    /// <param name="repositoryId">The repository identifier.</param>
    /// <param name="mode">The refresh mode.</param>
    /// <param name="waitForCompletion">Whether to wait for completion.</param>
    /// <param name="timeoutSeconds">The timeout in seconds.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The refresh result.</returns>
    public async ValueTask<RefreshResult> RefreshAsync(
        string repositoryId,
        string mode,
        bool waitForCompletion,
        int timeoutSeconds,
        CancellationToken cancellationToken = default)
    {
        using var activity = _activitySource.StartActivity("semantic.refresh", ActivityKind.Internal);
        activity?.SetTag("repository.id", repositoryId);
        activity?.SetTag("mode", mode);
        activity?.SetTag("wait_for_completion", waitForCompletion);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var repoId = new CodeRepositoryId(repositoryId);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            var previousPublicationId = _refreshCoordinator.GetSnapshot(repoId)?.Publication?.IndexRunId.Value;
            var refreshStartedUtc = DateTimeOffset.UtcNow;

            var snapshot = await _refreshCoordinator.RefreshNowAsync(repoId, "mcp-refresh", cts.Token);

            // Truthful publication identity: the durable publication in force
            // after the operation, or null when none exists. A fabricated run
            // identity is never reported as if it were a publication.
            var publicationId = snapshot.Publication?.IndexRunId.Value;

            // A cycle that failed during the requested operation reports
            // failure: the last valid publication is preserved, never hidden.
            var cycleFailed = snapshot.LastFailure is not null &&
                snapshot.LastFailure.ObservedAtUtc >= refreshStartedUtc.AddSeconds(-2);

            // DEF-H03-E: a refresh only "reconciles" when the index actually represents
            // the sources. When the language provider publishes partial coverage,
            // the index is incomplete: the fingerprint must NOT be re-baselined
            // (so later verifications keep failing closed) and the reported
            // freshness must not claim Current.
            var interval = _refreshCoordinator.Options.DebounceInterval > TimeSpan.Zero
                ? _refreshCoordinator.Options.DebounceInterval
                : TimeSpan.FromMilliseconds(250);
            // The refresh just published a new generation: any cached coverage
            // verdict from before this cycle must not be reused.
            lock (_lastReconciliationCoverage)
            {
                _lastReconciliationCoverage.Remove(repoId.Value);
            }
            var verification = await VerifyReconciliationCoverageAsync(
                repoId, interval, DateTimeOffset.UtcNow, cancellationToken).ConfigureAwait(false);
            var coverage = verification.Coverage;
            var analysisIncomplete = verification.Status == CodeFreshnessStatus.IncompleteAnalysis;
            var reconciled = coverage != ReconciliationCoverage.Partial;
            if (reconciled)
            {
                lock (_sourceFingerprints)
                {
                    _sourceFingerprints[repoId.Value] =
                        CaptureSourceFingerprint(snapshot.Descriptor.Location)
                        ?? new Dictionary<string, (long Ticks, long Length)>(StringComparer.Ordinal);
                    _lastFreshnessVerification[repoId.Value] = (DateTimeOffset.UtcNow, Stale: false, TimeSpan.Zero);
                }
            }

            // WPDCSQ-01 / OPS-01: the outcome must distinguish a completed cycle
            // whose analysis is incomplete from an ordinary "nothing changed".
            // Reporting "no-changes" while the graph remains Stale (incomplete
            // analysis) misleads a caller into believing the index is current.
            string outcome;
            if (cycleFailed)
                outcome = "failed";
            else if (publicationId is null)
                outcome = "no-publication";
            else if (analysisIncomplete)
                outcome = "analysis-incomplete";
            else if (string.Equals(publicationId, previousPublicationId, StringComparison.Ordinal))
                outcome = "no-changes";
            else
                outcome = "published";

            var reportedState = reconciled ? MapFreshnessState(snapshot.State) : FreshnessState.Stale;
            _logger.LogInformation(
                "Refresh outcome for repository {RepositoryId}: reconciled={Reconciled}, coverage={Coverage}, reportedState={ReportedState}, outcome={Outcome}, publishedGeneration={Generation}",
                repoId.Value, reconciled, coverage, reportedState, outcome, snapshot.PublishedGeneration);
            return new RefreshResult(
                outcome != "failed",
                publicationId,
                null, // per-file indexed counts are not exposed by the publication pipeline
                (int)stopwatch.ElapsedMilliseconds,
                MapSnapshotFreshness(snapshot, reportedState),
                outcome,
                snapshot.Publication is null ? null : snapshot.PublishedGeneration);
        }
        catch (OperationCanceledException)
        {
            return new RefreshResult(false, null, null, (int)stopwatch.ElapsedMilliseconds,
                new FreshnessInfo(FreshnessState.Degraded, "gen:0", 0, DateTimeOffset.UtcNow),
                "cancelled");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Refresh failed for repository {RepositoryId}", repositoryId);
            return new RefreshResult(false, null, null, (int)stopwatch.ElapsedMilliseconds,
                new FreshnessInfo(FreshnessState.Degraded, "gen:0", 0, DateTimeOffset.UtcNow),
                "failed");
        }
        finally
        {
            stopwatch.Stop();
            activity?.SetTag("duration_ms", stopwatch.ElapsedMilliseconds);
        }
    }

    /// <summary>
    /// Unregisters a repository.
    /// </summary>
    /// <param name="repositoryId">The repository identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The repository freshness snapshot after unregistration.</returns>
    public async ValueTask<RepositoryFreshnessSnapshot> UnregisterRepositoryAsync(string repositoryId, CancellationToken cancellationToken = default)
    {
        var repoId = new CodeRepositoryId(repositoryId);
        lock (_sourceFingerprints)
        {
            _sourceFingerprints.Remove(repositoryId);
            _lastFreshnessVerification.Remove(repositoryId);
        }
        return await _refreshCoordinator.UnregisterRepositoryAsync(repoId, cancellationToken);
    }

    /// <summary>
    /// Resolves a symbol that the published graph has no node for. The symbol is looked
    /// up in the requested repository's own sources: if it exists there, its identity is
    /// reported; if it exists only in another registered repository, the cross-repository
    /// access is flagged so the handler can reject it; otherwise the symbol is not found.
    /// </summary>
    private async ValueTask<ExploreResult> ResolveMissingSymbolAsync(
        CodeRepositoryId repoId,
        string symbol,
        FreshnessInfo freshness,
        CancellationToken cancellationToken)
    {
        var emptySymbol = new SymbolInfo("", "", "", "", "");

        // Path-traversal-looking symbols are never resolved from sources.
        if (symbol.Contains('/') || symbol.Contains('\\') || symbol.Contains(".."))
        {
            return new ExploreResult(
                emptySymbol,
                Array.Empty<DeclarationInfo>(),
                Array.Empty<ReferenceInfo>(),
                Array.Empty<CallerInfo>(),
                Array.Empty<ImplementationInfo>(),
                freshness,
                new TruncationInfo(true, "symbol_not_found", 0, 0, false));
        }

        var simpleName = symbol.Split('.', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? symbol;
        var descriptor = _refreshCoordinator.GetSnapshot(repoId)?.Descriptor;

        if (descriptor is not null && SourceContainsSymbol(descriptor.Location, simpleName))
        {
            var @namespace = symbol.Contains('.')
                ? symbol[..symbol.LastIndexOf('.')]
                : "";
            // The symbol identity comes from live sources, but the published graph has
            // no relationships for it: report a truncated (partial) result honestly.
            return new ExploreResult(
                new SymbolInfo($"source:{repoId.Value}:{symbol}", simpleName, symbol, "symbol", @namespace),
                Array.Empty<DeclarationInfo>(),
                Array.Empty<ReferenceInfo>(),
                Array.Empty<CallerInfo>(),
                Array.Empty<ImplementationInfo>(),
                freshness,
                new TruncationInfo(true, "partial_graph", 0, 1, true));
        }

        // Repository isolation: the symbol lives in another registered repository but
        // not in the one the caller asked for.
        var inOtherRepository = GetAllSnapshots()
            .Any(s => s.Descriptor.Id.Value != repoId.Value &&
                      SourceContainsSymbol(s.Descriptor.Location, simpleName));
        if (inOtherRepository)
        {
            return new ExploreResult(
                emptySymbol,
                Array.Empty<DeclarationInfo>(),
                Array.Empty<ReferenceInfo>(),
                Array.Empty<CallerInfo>(),
                Array.Empty<ImplementationInfo>(),
                freshness,
                new TruncationInfo(true, "cross_repository_symbol", 0, 0, false));
        }

        await Task.CompletedTask;
        return new ExploreResult(
            emptySymbol,
            Array.Empty<DeclarationInfo>(),
            Array.Empty<ReferenceInfo>(),
            Array.Empty<CallerInfo>(),
            Array.Empty<ImplementationInfo>(),
            freshness,
            new TruncationInfo(true, "symbol_not_found", 0, 0, false));
    }

    private async ValueTask<FreshnessInfo> CheckFreshnessWithPolicyAsync(
        CodeRepositoryId repositoryId,
        FreshnessPolicy policy,
        CancellationToken cancellationToken)
    {
        var snapshot = _refreshCoordinator.GetSnapshot(repositoryId);
        if (snapshot == null)
        {
            return new FreshnessInfo(FreshnessState.Uninitialized, "gen:0", 0, DateTimeOffset.UtcNow);
        }

        // A coordinator snapshot claiming Current is verified against live sources:
        // a manual-mode coordinator never observes filesystem changes by itself.
        snapshot = await VerifyFreshnessAsync(snapshot, cancellationToken);
        if (snapshot == null)
        {
            return new FreshnessInfo(FreshnessState.Uninitialized, "gen:0", 0, DateTimeOffset.UtcNow);
        }

        var state = MapFreshnessState(snapshot.State);

        switch (policy)
        {
            case FreshnessPolicy.RequireCurrent:
                if (state != FreshnessState.Current)
                {
                    return MapSnapshotFreshness(snapshot, state);
                }
                break;
            case FreshnessPolicy.AllowStale:
                // Allow any state except degraded/uninitialized
                if (state == FreshnessState.Degraded || state == FreshnessState.Uninitialized)
                {
                    return MapSnapshotFreshness(snapshot, state);
                }
                break;
            case FreshnessPolicy.Reconcile:
                // Trigger reconciliation
                await _refreshCoordinator.RefreshNowAsync(repositoryId, cancellationToken);
                snapshot = _refreshCoordinator.GetSnapshot(repositoryId);
                if (snapshot != null)
                {
                    return MapSnapshotFreshness(snapshot, MapFreshnessState(snapshot.State));
                }
                return new FreshnessInfo(FreshnessState.Degraded, "gen:0", 0, DateTimeOffset.UtcNow);
        }

        return MapSnapshotFreshness(snapshot, state);
    }

    /// <summary>
    /// Maps a coordinator snapshot to the wire freshness contract. The added
    /// optional fields are additive and backward-compatible: the human-readable
    /// <see cref="FreshnessInfo.Reason"/> stays, while
    /// <see cref="FreshnessInfo.ReasonCode"/> is a stable machine-readable
    /// classification and <see cref="FreshnessInfo.AnalysisComplete"/> /
    /// <see cref="FreshnessInfo.AnalysisWarningCodes"/> surface the provider's
    /// own completeness signal (for example "analysis_incomplete" plus
    /// "csharp.provenance.incomplete"). Warning codes are bounded identifiers;
    /// no paths are disclosed.
    /// </summary>
    internal static FreshnessInfo MapSnapshotFreshness(
        RepositoryFreshnessSnapshot snapshot,
        FreshnessState state)
    {
        var codes = snapshot.LastObservation?.AnalysisWarningCodes;
        return new FreshnessInfo(
            state,
            $"gen:{snapshot.PublishedGeneration}",
            snapshot.PendingInvalidationCount,
            snapshot.LastSuccessfulRefreshAtUtc ?? DateTimeOffset.UtcNow,
            snapshot.LastObservation?.ObservedAtUtc,
            snapshot.Detail,
            ReasonCodeFor(snapshot, state),
            snapshot.LastObservation?.AnalysisComplete,
            codes is { Count: > 0 } ? codes.ToArray() : null,
            snapshot.Publication?.IndexIdentity.Value);
    }

    private static string ReasonCodeFor(RepositoryFreshnessSnapshot snapshot, FreshnessState state) =>
        state switch
        {
            FreshnessState.Current => "current",
            FreshnessState.Uninitialized => "not_indexed",
            FreshnessState.Stale => snapshot.LastObservation?.Status == CodeFreshnessStatus.IncompleteAnalysis
                ? "analysis_incomplete"
                : "stale",
            FreshnessState.Dirty => "dirty",
            FreshnessState.Refreshing => "refreshing",
            FreshnessState.Degraded => snapshot.LastFailure is not null ? "refresh_failed" : "degraded",
            FreshnessState.Stopped => "stopped",
            _ => "unknown",
        };

    private static FreshnessState MapFreshnessState(RepositoryRefreshState state)
    {
        return state switch
        {
            RepositoryRefreshState.Uninitialized => FreshnessState.Uninitialized,
            RepositoryRefreshState.Current => FreshnessState.Current,
            RepositoryRefreshState.Dirty => FreshnessState.Dirty,
            RepositoryRefreshState.Refreshing => FreshnessState.Refreshing,
            RepositoryRefreshState.Stale => FreshnessState.Stale,
            RepositoryRefreshState.Degraded => FreshnessState.Degraded,
            RepositoryRefreshState.Stopped => FreshnessState.Stopped,
            _ => FreshnessState.Degraded
        };
    }

    // Mapping helpers

    private static SymbolInfo MapToSymbolInfo(CodeGraphNode node)
    {
        return new SymbolInfo(
            node.Id.Value,
            node.Name,
            node.QualifiedName ?? node.Name,
            node.Kind.Value,
            SymbolNamespace(node),
            TextProperty(node, CodePropertyKeys.Signature));
    }

    /// <summary>
    /// Projects relationship traversal nodes while excluding the traversal seed
    /// node unless an actual self relationship edge connects the seed to
    /// itself. Graph traversal results include the start node for continuity;
    /// projecting it unconditionally made a symbol appear as its own caller,
    /// reference or implementation. A genuine recursive call produces a real
    /// self-loop edge and is retained; a sealed class has no self
    /// implementation edge and therefore none is reported.
    /// </summary>
    private static IEnumerable<CodeGraphNode> RelationshipNodes(
        CodeGraphTraversalResult traversal,
        CodeNodeId seed)
    {
        var hasSelfEdge = traversal.Edges.Any(edge =>
            edge.SourceId == seed && edge.TargetId == seed);
        return traversal.Nodes.Where(node => node.Id != seed || hasSelfEdge);
    }

    private static bool IsTypeLike(CodeGraphNode node) =>
        node.Kind == CodeNodeKinds.Type || node.Kind == CodeNodeKinds.Interface;

    private static string? TextProperty(CodeGraphNode node, string key) =>
        node.Properties.TryGetValue(key, out var value) && value is CodeTextProperty text
            ? text.Value
            : null;

    private static IReadOnlyList<string>? ListProperty(CodeGraphNode node, string key)
    {
        if (!node.Properties.TryGetValue(key, out var value))
            return null;
        return value switch
        {
            CodeTextListProperty list => list.Values,
            CodeTextProperty text when !string.IsNullOrEmpty(text.Value) =>
                text.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
            _ => null
        };
    }

    private static bool IsTestMethodNode(CodeGraphNode node) =>
        node.Properties.TryGetValue(CodePropertyKeys.TestMethod, out var value) &&
        value is CodeBooleanProperty { Value: true };

    private sealed record CallerProjection(
        CodeGraphTraversalResult Traversal,
        IReadOnlyList<CodeGraphNode> Callers);

    /// <summary>
    /// Finds resolved incoming callers of a symbol. For a type or interface the
    /// type-level callers are the external callers of the type node itself and
    /// of its transitively contained callable members, aggregated from actual
    /// Calls edges with the containing member identity preserved. Calls between
    /// members of the target type are internal and are not reported as
    /// type-level callers. No caller is inferred without a resolved edge.
    /// </summary>
    private async ValueTask<CallerProjection> FindCallersProjectionAsync(
        CodeRepositoryId repoId,
        CodeGraphNode target,
        CodeGraphQueryOptions options,
        CancellationToken cancellationToken)
    {
        if (!IsTypeLike(target))
        {
            var traversal = await _host.Queries.FindCallersAsync(
                repoId, target.Id, options, cancellationToken);
            return new CallerProjection(
                traversal,
                RelationshipNodes(traversal, target.Id).ToArray());
        }

        var contained = await _host.Queries.GetContainedSurfaceAsync(
            repoId,
            target.Id,
            new CodeGraphQueryOptions(maxDepth: 10, maxNodes: 2000, maxEdges: 5000),
            cancellationToken);
        var containedIds = contained.Select(node => node.Id.Value)
            .ToHashSet(StringComparer.Ordinal);
        var memberSeeds = contained
            .Where(node => node.Kind == CodeNodeKinds.Callable)
            .ToArray();

        var nodes = new Dictionary<string, CodeGraphNode>(StringComparer.Ordinal)
        {
            [target.Id.Value] = target
        };
        var edges = new Dictionary<string, CodeGraphEdge>(StringComparer.Ordinal);
        var truncated = false;
        var truncationReason = CodeGraphTruncationReason.None;
        var depthReached = 0;
        var nodesExamined = 0;
        var edgesExamined = 0;
        var omittedFrontierCount = 0;

        foreach (var seed in new[] { target }.Concat(memberSeeds))
        {
            var traversal = await _host.Queries.FindCallersAsync(
                repoId, seed.Id, options, cancellationToken);
            truncated |= traversal.Truncated;
            truncationReason |= traversal.TruncationReason;
            depthReached = Math.Max(depthReached, traversal.DepthReached);
            nodesExamined += traversal.NodesExamined;
            edgesExamined += traversal.EdgesExamined;
            omittedFrontierCount += traversal.OmittedFrontierCount;
            var localNodes = traversal.Nodes
                .GroupBy(node => node.Id.Value, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

            foreach (var edge in traversal.Edges)
            {
                // Calls inside the target type are not type-level caller edges.
                if (containedIds.Contains(edge.SourceId.Value) || edge.SourceId == target.Id)
                    continue;
                edges[edge.Id.Value] = edge;
                if (localNodes.TryGetValue(edge.SourceId.Value, out var sourceNode))
                    nodes[edge.SourceId.Value] = sourceNode;
                if (localNodes.TryGetValue(edge.TargetId.Value, out var targetNode))
                    nodes[edge.TargetId.Value] = targetNode;
            }
        }

        var orderedNodes = new[] { target }
            .Concat(nodes.Values
                .Where(node => node.Id != target.Id)
                .OrderBy(node => node.QualifiedName ?? node.Name, StringComparer.Ordinal)
                .ThenBy(node => node.Id.Value, StringComparer.Ordinal))
            .ToArray();
        var orderedEdges = edges.Values
            .OrderBy(edge => edge.SourceId.Value, StringComparer.Ordinal)
            .ThenBy(edge => edge.TargetId.Value, StringComparer.Ordinal)
            .ThenBy(edge => edge.Kind.Value, StringComparer.Ordinal)
            .ThenBy(edge => edge.Id.Value, StringComparer.Ordinal)
            .ToArray();
        var callers = nodes.Values
            .Where(node => node.Id != target.Id && !containedIds.Contains(node.Id.Value))
            .OrderBy(node => node.QualifiedName ?? node.Name, StringComparer.Ordinal)
            .ThenBy(node => node.Id.Value, StringComparer.Ordinal)
            .ToArray();

        var aggregated = new CodeGraphTraversalResult(
            orderedNodes,
            orderedEdges,
            truncated,
            truncationReason,
            depthReached,
            nodesExamined,
            edgesExamined,
            omittedFrontierCount);
        return new CallerProjection(aggregated, callers);
    }

    private async ValueTask<IReadOnlyList<CodeGraphNode>> GetImpactSeedsAsync(
        CodeRepositoryId repoId,
        CodeGraphNode target,
        CancellationToken cancellationToken)
    {
        if (!IsTypeLike(target))
            return new[] { target };

        var contained = await _host.Queries.GetContainedSurfaceAsync(
            repoId,
            target.Id,
            new CodeGraphQueryOptions(maxDepth: 10, maxNodes: 2000, maxEdges: 5000),
            cancellationToken);
        return new[] { target }
            .Concat(contained.Where(node => node.SymbolId is not null))
            .GroupBy(node => node.Id.Value, StringComparer.Ordinal)
            .Select(group => group.First())
            .ToArray();
    }

    private async ValueTask<(
        Dictionary<string, CodeGraphNode> Nodes,
        bool Truncated,
        CodeGraphTruncationReason Reason)> CollectImpactSetAsync(
        CodeRepositoryId repoId,
        IReadOnlyList<CodeGraphNode> seeds,
        CodeGraphQueryOptions options,
        CancellationToken cancellationToken)
    {
        var nodes = new Dictionary<string, CodeGraphNode>(StringComparer.Ordinal);
        var seedIds = seeds.Select(seed => seed.Id.Value)
            .ToHashSet(StringComparer.Ordinal);
        var truncated = false;
        var reason = CodeGraphTruncationReason.None;
        foreach (var seed in seeds)
        {
            var traversal = await _host.Queries.GetImpactSetAsync(
                repoId, seed.Id, options, cancellationToken);
            truncated |= traversal.Truncated;
            reason |= traversal.TruncationReason;
            foreach (var node in traversal.Nodes)
            {
                if (seedIds.Contains(node.Id.Value))
                    continue;
                nodes[node.Id.Value] = node;
            }
        }

        return (nodes, truncated, reason);
    }

    private async ValueTask<NodeInfo[]> MapToNodeInfosAsync(
        IEnumerable<CodeGraphNode> nodes,
        CodeRepositoryId repositoryId,
        CancellationToken cancellationToken)
    {
        var result = new List<NodeInfo>();
        foreach (var node in nodes)
        {
            var file = string.Empty;
            var line = 0;
            var column = 0;
            if (node.SymbolId is not null)
            {
                var declarations = await _host.Queries.FindDeclarationsAsync(
                    repositoryId, node.SymbolId, cancellationToken);
                var declaration = declarations
                    .OrderBy(item => item.Location.Path, StringComparer.Ordinal)
                    .ThenBy(item => item.Location.StartLine)
                    .ThenBy(item => item.Location.StartColumn)
                    .FirstOrDefault();
                if (declaration is not null)
                {
                    file = declaration.Location.Path;
                    line = declaration.Location.StartLine;
                    column = declaration.Location.StartColumn;
                }
            }
            result.Add(new NodeInfo(
                node.Id.Value,
                node.Name,
                node.QualifiedName ?? node.Name,
                node.Kind.Value,
                file,
                line,
                column));
        }

        return result.ToArray();
    }

    /// <summary>
    /// Derives the containing namespace from a node's qualified name. The
    /// previous mapping reported only the first dot-segment of the qualified
    /// name. Member nodes (callable/property/field/parameter) drop the member
    /// and its owning type; type/interface nodes drop the type name; namespace
    /// nodes report their own qualified name.
    /// </summary>
    private static string SymbolNamespace(CodeGraphNode node)
    {
        var qualifiedName = node.QualifiedName;
        if (string.IsNullOrWhiteSpace(qualifiedName))
            return "";
        if (node.Kind == CodeNodeKinds.Namespace)
            return qualifiedName;
        var name = qualifiedName;
        var paren = name.IndexOf('(');
        if (paren >= 0)
            name = name[..paren];
        var segments = name.Split('.', StringSplitOptions.RemoveEmptyEntries);
        var drop = node.Kind == CodeNodeKinds.Callable ||
                   node.Kind == CodeNodeKinds.Property ||
                   node.Kind == CodeNodeKinds.Field ||
                   node.Kind == CodeNodeKinds.Parameter
            ? 2
            : 1;
        var keep = segments.Length - drop;
        return keep <= 0 ? "" : string.Join('.', segments, 0, keep);
    }

    private static DeclarationInfo MapToDeclarationInfo(CodeGraphDeclaration declaration)
    {
        return new DeclarationInfo(
            declaration.Id.Value,
            declaration.SymbolId.Value,
            declaration.Location.Path,
            declaration.Location.StartLine,
            declaration.Location.StartColumn,
            declaration.Location.EndLine,
            declaration.Location.EndColumn);
    }

    private static ReferenceInfo MapToReferenceInfo(CodeGraphNode node, CodeRepositoryId repositoryId, CancellationToken cancellationToken)
    {
        // Note: In a real implementation, we'd get the actual reference kind and location
        // For now, use the node's declaration location
        return new ReferenceInfo(
            node.Id.Value,
            "Reference", // Generic reference kind
            "", // File path would need to be resolved from declarations
            0, // Line number
            0); // Column number
    }

    private static CallerInfo MapToCallerInfo(CodeGraphNode node, CodeRepositoryId repositoryId, CancellationToken cancellationToken)
    {
        return new CallerInfo(
            node.Id.Value,
            node.Name,
            ""); // Location would need to be resolved from declarations
    }

    private static ImplementationInfo MapToImplementationInfo(CodeGraphNode node, CodeRepositoryId repositoryId, CancellationToken cancellationToken)
    {
        return new ImplementationInfo(
            node.Id.Value,
            node.Name,
            node.QualifiedName ?? node.Name,
            "", // File path would need to be resolved from declarations
            0, // Line number
            0); // Column number
    }

    private static NodeInfo MapToNodeInfo(CodeGraphNode node, CodeRepositoryId repositoryId, CancellationToken cancellationToken)
    {
        return new NodeInfo(
            node.Id.Value,
            node.Name,
            node.QualifiedName ?? node.Name,
            node.Kind.Value,
            "", // File path would need to be resolved from declarations
            0, // Line number
            0); // Column number
    }

    private static AffectedEntity MapToAffectedEntity(CodeGraphNode node, string changeType, string severity)
    {
        return new AffectedEntity(
            node.Id.Value,
            node.Name,
            node.QualifiedName ?? node.Name,
            node.Kind.Value,
            changeType,
            severity,
            $"Entity may be affected by changes");
    }

    /// <summary>
    /// Disposes the semantic service resources.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _refreshCoordinator?.Dispose();
            _activitySource?.Dispose();
        }
    }

    /// <summary>
    /// Asynchronously disposes the semantic service resources.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            _disposed = true;
            if (_refreshCoordinator is IAsyncDisposable asyncDisposable)
            {
                await asyncDisposable.DisposeAsync();
            }
            else
            {
                _refreshCoordinator?.Dispose();
            }
            _activitySource?.Dispose();
        }
    }
}
