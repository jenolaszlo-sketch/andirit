namespace Andirit.Mcp.Tools.Handlers;

using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Abstractions.Tools;
using Andirit.Mcp.Tools.Extensions;
using Andirit.Mcp.Tools.Services;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol.Types;
using System.Diagnostics;
using System.Text.Json;

/// <summary>
/// Handler for the search tool, which searches for symbols, types, or patterns across the codebase.
/// Supports qualified names, partial names, and pattern matching.
/// </summary>
public sealed class SearchHandler : IToolHandler
{
    private readonly ISemanticService _semanticService;
    private readonly ILogger<SearchHandler> _logger;

    /// <summary>
    /// Gets the name of the tool this handler implements.
    /// </summary>
    public string ToolName => AndiritToolDefinitions.Names.Search;

    /// <summary>
    /// Initializes a new instance of the <see cref="SearchHandler"/> class.
    /// </summary>
    /// <param name="semanticService">The semantic service for querying code intelligence.</param>
    /// <param name="logger">The logger for diagnostics.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="semanticService"/> or <paramref name="logger"/> is null.</exception>
    public SearchHandler(ISemanticService semanticService, ILogger<SearchHandler> logger)
    {
        _semanticService = semanticService ?? throw new ArgumentNullException(nameof(semanticService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Handles a search tool invocation.
    /// </summary>
    /// <param name="arguments">The tool arguments containing the search query and filter options.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A tool response containing the search results or an error.</returns>
    public async ValueTask<CallToolResponse> HandleAsync(JsonElement arguments, CancellationToken cancellationToken = default)
    {
        var correlationId = CorrelationId();

        try
        {
            var query = arguments.GetPropertyOrDefault("query", "")!;
            if (string.IsNullOrWhiteSpace(query))
            {
                _logger.LogDebug("{CorrelationId} {EventId} {Phase} tool={ToolName} validation=missing_parameter argument=query",
                    correlationId, "mcp.tool", "validation", ToolName);
                return CreateErrorResult("Missing required parameter: query", "missing_parameter");
            }

            var repositoryId = arguments.GetPropertyOrDefault<string?>("repositoryId", null);
            var kind = arguments.GetPropertyOrDefault("kind", "symbol")!;
            var @namespace = arguments.GetPropertyOrDefault<string?>("namespace", null);
            var limit = arguments.GetPropertyOrDefault("limit", 20);
            // Schema contract: limit is 1..100. Out-of-range caller values are
            // clamped (not propagated) so an oversized request can never surface
            // as an infrastructure exception.
            limit = Math.Clamp(limit, 1, 100);
            var freshnessPolicyStr = arguments.GetPropertyOrDefault("freshnessPolicy", "require_current");
            var detailStr = arguments.GetPropertyOrDefault("detail", "summary");

            // M-02/R-01: policy values arrive in the documented textual form
            // (require_current / allow_stale / reconcile). The shared parser
            // rejects numeric ordinals and defaults every invalid value
            // conservatively to require_current so a malformed request can never
            // silently downgrade to a more permissive policy.
            var freshnessPolicy = FreshnessPolicyParser.Parse(freshnessPolicyStr);

            if (!Enum.TryParse<ResponseDetail>(detailStr, true, out var detail))
            {
                detail = ResponseDetail.Summary;
            }

            ResponseBudget? budget = null;
            if (arguments.TryGetProperty("responseBudget", out var budgetElement))
            {
                budget = JsonSerializer.Deserialize<ResponseBudget>(budgetElement.GetRawText(), JsonSerialization.McpOptions);
            }

            var snapshots = _semanticService.GetAllSnapshots();
            var firstSnapshot = snapshots.Count > 0 ? snapshots[0] : null;

            // An explicitly scoped request is always resolved against its own
            // repository identity: an unknown id is refused as not_registered
            // even when no repository is registered at all (DEF-OA04: explicit
            // scope is honoured, never silently substituted).
            if (!string.IsNullOrWhiteSpace(repositoryId))
            {
                var snapshot = snapshots.FirstOrDefault(s => s.Descriptor.Id.Value == repositoryId);
                if (snapshot == null)
                {
                    _logger.LogWarning("{CorrelationId} {EventId} {Phase} tool={ToolName} validation=not_registered repository={RepositoryId}",
                        correlationId, "mcp.tool", "validation", ToolName, repositoryId);
                    return CreateErrorResult($"Repository not registered: {repositoryId}", "not_registered");
                }
            }
            else
            {
                if (firstSnapshot is null)
                {
                    _logger.LogWarning("{CorrelationId} {EventId} {Phase} tool={ToolName} validation=no_repositories",
                        correlationId, "mcp.tool", "validation", ToolName);
                    return CreateErrorResult("No repositories registered", "no_repositories");
                }

                repositoryId = firstSnapshot.Descriptor.Id.Value;
            }

            var result = await _semanticService.SearchAsync(
                repositoryId,
                query,
                kind,
                @namespace,
                limit,
                freshnessPolicy,
                budget,
                cancellationToken);

            var response = new
            {
                results = result.Results,
                totalCount = result.TotalCount,
                freshness = result.Freshness,
                truncation = result.Truncation
            };

            _logger.LogInformation("{CorrelationId} {EventId} {Phase} tool={ToolName} repository={RepositoryId} query={Query} classification=success",
                correlationId, "mcp.tool", "completion", ToolName, repositoryId, query);

            return new CallToolResponse
            {
                Content = [new Content { Type = "text", Text = JsonSerializer.Serialize(response, JsonSerialization.McpOptions) }],
                IsError = false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{CorrelationId} {EventId} {Phase} tool={ToolName} exceptionType={ExceptionType}",
                correlationId, "mcp.tool", "failure", ToolName, ex.GetType().Name);
            return CreateErrorResult($"Search failed: {ex.Message}", "execution_error");
        }
    }

    /// <summary>
    /// Produces a request correlation identifier for structured diagnostics.
    /// </summary>
    private static string CorrelationId() =>
        Activity.Current?.Id ?? Guid.NewGuid().ToString("N")[..16];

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
