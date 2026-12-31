namespace Andirit.Mcp.Tools.Services;

using System.Diagnostics;
using Andirit;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Refresh;

/// <summary>
/// Opt-in composite context entry point on the existing explore semantic service.
/// Keeps the legacy ExploreAsync path unchanged and reads source only through
/// the bounded, publication-bound CompositeContextService.
/// </summary>
public sealed partial class SemanticService
{
    /// <summary>
    /// Builds a bounded composite graph/source context response for one seed.
    /// </summary>
    /// <param name="repositoryId">Registered repository identifier.</param>
    /// <param name="symbol">Caller-supplied symbol seed.</param>
    /// <param name="depth">Relationship traversal depth (clamped to 0..3).</param>
    /// <param name="freshnessPolicy">Existing freshness policy.</param>
    /// <param name="context">Validated and clamped opt-in context options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The composite response envelope.</returns>
    public async ValueTask<CompositeExploreResult> ExploreContextAsync(
        string repositoryId,
        string symbol,
        int depth,
        FreshnessPolicy freshnessPolicy,
        CompositeContextOptions context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        using var activity = _activitySource.StartActivity("semantic.explore_context", ActivityKind.Internal);
        activity?.SetTag("repository.id", repositoryId);
        activity?.SetTag("symbol", symbol);
        activity?.SetTag("depth", depth);
        activity?.SetTag("freshness_policy", freshnessPolicy.ToString());

        var repoId = new CodeRepositoryId(repositoryId);
        var freshness = await CheckFreshnessWithPolicyAsync(repoId, freshnessPolicy, cancellationToken)
            .ConfigureAwait(false);
        CompositeExploreResult Bound(CompositeExploreResult result) =>
            CompositeResponseBudget.Enforce(result, context, symbol, freshness);
        if (freshness.State is FreshnessState.Degraded or FreshnessState.Uninitialized)
        {
            return Bound(CompositeResultFactory.Refused(
                context,
                symbol,
                freshness,
                freshness.ReasonCode ?? "freshness_not_met",
                ["refresh"]));
        }

        if (freshnessPolicy == FreshnessPolicy.RequireCurrent &&
            freshness.State != FreshnessState.Current)
        {
            return Bound(CompositeResultFactory.Refused(
                context,
                symbol,
                freshness,
                freshness.ReasonCode ?? "freshness_not_met",
                ["allow_stale", "refresh"]));
        }

        var view = await _host.Queries.OpenLatestPublicationAsync(repoId, cancellationToken)
            .ConfigureAwait(false);
        if (view is null)
        {
            return Bound(CompositeResultFactory.Refused(
                context,
                symbol,
                freshness,
                "no_publication",
                ["refresh"]));
        }

        var publication = view.Publication;
        var state = await _host.GetLatestIndexStateAsync(repoId, cancellationToken)
            .ConfigureAwait(false);
        if (state is null || state.IndexRunId != publication.IndexRunId)
        {
            return Bound(CompositeResultFactory.PublicationChanged(context, symbol, freshness));
        }

        var descriptor = _refreshCoordinator.GetSnapshot(repoId)?.Descriptor;
        var root = descriptor?.Location ?? string.Empty;
        if (string.IsNullOrWhiteSpace(root))
        {
            return Bound(CompositeResultFactory.Refused(
                context,
                symbol,
                freshness,
                "repository_location_unavailable",
                ["refresh"]));
        }

        var service = new CompositeContextService(
            _host,
            view,
            publication,
            state,
            freshness,
            root,
            context,
            symbol,
            depth,
            cancellationToken);
        return Bound(await service.BuildAsync().ConfigureAwait(false));
    }
}
