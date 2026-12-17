namespace Andirit.Mcp.Tools.Handlers;

using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Abstractions.Tools;
using Andirit.Mcp.Tools.Extensions;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol.Types;
using System.Text.Json;

/// <summary>
/// Handler for the status tool, which reports repository, index, and freshness state for one or all registered repositories.
/// </summary>
public sealed class StatusHandler : IToolHandler
{
    private readonly ISemanticService _semanticService;
    private readonly ILogger<StatusHandler> _logger;

    /// <summary>
    /// Gets the name of the tool this handler implements.
    /// </summary>
    public string ToolName => AndiritToolDefinitions.Names.Status;

    /// <summary>
    /// Initializes a new instance of the <see cref="StatusHandler"/> class.
    /// </summary>
    /// <param name="semanticService">The semantic service for querying code intelligence.</param>
    /// <param name="logger">The logger for diagnostics.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="semanticService"/> or <paramref name="logger"/> is null.</exception>
    public StatusHandler(ISemanticService semanticService, ILogger<StatusHandler> logger)
    {
        _semanticService = semanticService ?? throw new ArgumentNullException(nameof(semanticService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Handles a status tool invocation.
    /// </summary>
    /// <param name="arguments">The tool arguments containing optional repository ID and inclusion options.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A tool response containing the repository status information or an error.</returns>
    public async ValueTask<CallToolResponse> HandleAsync(JsonElement arguments, CancellationToken cancellationToken = default)
    {
        try
        {
            var repositoryId = arguments.GetPropertyOrDefault<string?>("repositoryId", null);
            var includeFreshness = arguments.GetPropertyOrDefault("includeFreshness", true);
            var includeIndexStats = arguments.GetPropertyOrDefault("includeIndexStats", false);

            IReadOnlyList<RepositoryFreshnessSnapshot> snapshots;

            if (!string.IsNullOrWhiteSpace(repositoryId))
            {
                var id = new CodeRepositoryId(repositoryId);
                if (!_semanticService.IsRegistered(repositoryId))
                {
                    // Consistent with every other tool: an unregistered repository
                    // is a not_registered condition, not an execution error.
                    return CreateErrorResult($"Repository not registered: {repositoryId}", "not_registered");
                }

                var snapshot = _semanticService.GetSnapshot(repositoryId);
                snapshots = snapshot != null ? [snapshot] : [];
            }
            else
            {
                snapshots = _semanticService.GetAllSnapshots();
            }

            var repositories = snapshots.Select(s => new RepositoryStatus(
                s.Descriptor.Id.Value,
                s.Descriptor.Location,
                includeFreshness ? MapFreshness(s) : new FreshnessInfo(FreshnessState.Uninitialized, "gen:0", 0, DateTimeOffset.UtcNow),
                includeIndexStats ? null : null, // IndexedFiles not available in CodeGraphPublication
                includeIndexStats ? null : null, // IndexSizeBytes not available
                includeIndexStats ? s.LastSuccessfulRefreshAtUtc : null,
                s.Publication?.IndexRunId.Value
            )).ToList();

            var response = new
            {
                repositories,
                totalRepositories = repositories.Count
            };

            return new CallToolResponse
            {
                Content = [new Content { Type = "text", Text = JsonSerializer.Serialize(response, JsonSerialization.McpOptions) }],
                IsError = false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Status tool failed");
            return CreateErrorResult($"Status failed: {ex.Message}", "execution_error");
        }
    }

    /// <summary>
    /// Maps a repository freshness snapshot to a freshness info object.
    /// </summary>
    /// <param name="snapshot">The repository freshness snapshot.</param>
    /// <returns>A freshness info object representing the snapshot state.</returns>
    private static FreshnessInfo MapFreshness(RepositoryFreshnessSnapshot snapshot)
    {
        return new FreshnessInfo(
            snapshot.State switch
            {
                RepositoryRefreshState.Uninitialized => FreshnessState.Uninitialized,
                RepositoryRefreshState.Current => FreshnessState.Current,
                RepositoryRefreshState.Dirty => FreshnessState.Dirty,
                RepositoryRefreshState.Refreshing => FreshnessState.Refreshing,
                RepositoryRefreshState.Stale => FreshnessState.Stale,
                RepositoryRefreshState.Degraded => FreshnessState.Degraded,
                RepositoryRefreshState.Stopped => FreshnessState.Stopped,
                _ => FreshnessState.Degraded
            },
            $"gen:{snapshot.PublishedGeneration}",
            snapshot.PendingInvalidationCount,
            snapshot.LastSuccessfulRefreshAtUtc ?? DateTimeOffset.UtcNow,
            snapshot.LastObservation?.ObservedAtUtc, snapshot.Detail);
    }

    /// <summary>
    /// Creates an error response for the tool.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="code">The error code.</param>
    /// <returns>A tool response indicating an error.</returns>
    private static CallToolResponse CreateErrorResult(string message, string code)
    {
        return new CallToolResponse
        {
            IsError = true,
            Content = [new Content { Type = "text", Text = JsonSerializer.Serialize(new { error = new { code, message } }, JsonSerialization.McpOptions) }]
        };
    }
}
