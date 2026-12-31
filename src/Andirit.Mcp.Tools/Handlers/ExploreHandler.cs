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
/// Handler for the explore tool, which explores a symbol and its relationships
/// (declarations, references, callers, implementations) within a registered repository.
/// </summary>
public sealed class ExploreHandler : IToolHandler
{
    private readonly ISemanticService _semanticService;
    private readonly ILogger<ExploreHandler> _logger;

    /// <summary>
    /// Gets the name of the tool this handler implements.
    /// </summary>
    public string ToolName => AndiritToolDefinitions.Names.Explore;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExploreHandler"/> class.
    /// </summary>
    /// <param name="semanticService">The semantic service for querying code intelligence.</param>
    /// <param name="logger">The logger for diagnostics.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="semanticService"/> or <paramref name="logger"/> is null.</exception>
    public ExploreHandler(ISemanticService semanticService, ILogger<ExploreHandler> logger)
    {
        _semanticService = semanticService ?? throw new ArgumentNullException(nameof(semanticService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Handles an explore tool invocation.
    /// </summary>
    /// <param name="arguments">The tool arguments containing the symbol to explore and optional parameters.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A tool response containing the exploration results or an error.</returns>
    public async ValueTask<CallToolResponse> HandleAsync(JsonElement arguments, CancellationToken cancellationToken = default)
    {
        using var activity = new ActivitySource("Andirit.Mcp.Tools").StartActivity("tool.explore", ActivityKind.Internal);

        try
        {
            var correlationId = CorrelationId();

            // Parse arguments
            var symbol = arguments.GetPropertyOrDefault("symbol", "");
            if (string.IsNullOrWhiteSpace(symbol))
            {
                _logger.LogDebug("{CorrelationId} {EventId} {Phase} tool={ToolName} validation=missing_parameter argument=symbol",
                    correlationId, "mcp.tool", "validation", ToolName);
                return CreateErrorResult("Missing required parameter: symbol", "missing_parameter");
            }

            var repositoryId = arguments.GetPropertyOrDefault<string?>("repositoryId", null);
            var depth = arguments.GetPropertyOrDefault("depth", 1);
            // Schema contract: depth is 0..3; clamp out-of-range caller values.
            depth = Math.Clamp(depth, 0, 3);
            var includeReferences = arguments.GetPropertyOrDefault("includeReferences", false);
            var includeCallers = arguments.GetPropertyOrDefault("includeCallers", false);
            var includeImplementations = arguments.GetPropertyOrDefault("includeImplementations", false);
            var freshnessPolicyStr = arguments.GetPropertyOrDefault("freshnessPolicy", "require_current");
            var detailStr = arguments.GetPropertyOrDefault("detail", "summary");
            var hasContext = arguments.TryGetProperty("context", out var contextElement) &&
                             contextElement.ValueKind != JsonValueKind.Null;
            if (hasContext && contextElement.ValueKind != JsonValueKind.Object)
            {
                return CreateErrorResult("The context parameter must be a JSON object", "invalid_argument");
            }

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

            // Parse response budget
            ResponseBudget? budget = null;
            if (arguments.TryGetProperty("responseBudget", out var budgetElement))
            {
                budget = JsonSerializer.Deserialize<ResponseBudget>(budgetElement.GetRawText(), JsonSerialization.McpOptions);
            }

            // Determine repository
            var snapshots = _semanticService.GetAllSnapshots();
            var firstSnapshot = snapshots.Count > 0 ? snapshots[0] : null;
            // An explicitly scoped request is always resolved against its own
            // repository identity: an unknown id is refused as not_registered
            // even when no repository is registered at all (DEF-OA04: explicit
            // scope is honoured, never silently substituted).

            var explicitRepositoryId = !string.IsNullOrWhiteSpace(repositoryId);
            if (!string.IsNullOrWhiteSpace(repositoryId))
            {
                // Validate the repository ID exists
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

                // Use the first registered repository
                repositoryId = firstSnapshot.Descriptor.Id.Value;
            }

            if (hasContext)
            {
                if (symbol.Length > 512)
                {
                    return CreateErrorResult("Symbol parameter is too long", "invalid_argument");
                }

                CompositeContextOptions? rawContext;
                try
                {
                    rawContext = JsonSerializer.Deserialize<CompositeContextOptions>(
                        contextElement.GetRawText(),
                        JsonSerialization.McpOptions);
                }
                catch (JsonException)
                {
                    return CreateErrorResult("Invalid context object", "invalid_argument");
                }

                if (!CompositeContextOptionsNormalizer.TryNormalize(
                        rawContext,
                        includeCallers,
                        includeReferences,
                        includeImplementations,
                        out var contextOptions,
                        out var contextError))
                {
                    return CreateErrorResult(contextError ?? "Invalid context options", "invalid_argument");
                }

                var composite = await _semanticService.ExploreContextAsync(
                    repositoryId,
                    symbol,
                    depth,
                    freshnessPolicy,
                    contextOptions,
                    cancellationToken);

                _logger.LogInformation("{CorrelationId} {EventId} {Phase} tool={ToolName} repository={RepositoryId} symbol={Symbol} mode=context status={Status} classification=success",
                    correlationId, "mcp.tool", "completion", ToolName, repositoryId, symbol, composite.Status);

                return new CallToolResponse
                {
                    Content = [new Content { Type = "text", Text = JsonSerializer.Serialize(composite, JsonSerialization.McpOptions) }],
                    IsError = false
                };
            }

            // Execute explore
            var result = await _semanticService.ExploreAsync(
                repositoryId,
                symbol,
                depth,
                includeReferences,
                includeCallers,
                includeImplementations,
                freshnessPolicy,
                budget,
                cancellationToken);

            // Repository isolation: a symbol that exists only in another registered
            // repository must not be served when an explicit repository was requested.
            if (explicitRepositoryId && result.Truncation.TruncationReason == "cross_repository_symbol")
            {
                _logger.LogWarning("{CorrelationId} {EventId} {Phase} tool={ToolName} validation=cross_repository repository={RepositoryId} symbol={Symbol}",
                    correlationId, "mcp.tool", "validation", ToolName, repositoryId, symbol);
                return CreateErrorResult(
                    $"Symbol '{symbol}' is not registered in repository '{repositoryId}'",
                    "not_registered");
            }

            // Build response based on detail level
            var response = BuildResponse(result, detail);

            activity?.SetTag("result.truncated", result.Truncation.Truncated);
            activity?.SetTag("result.item_count", result.Declarations.Count + result.References.Count + result.Callers.Count + result.Implementations.Count);

            _logger.LogInformation("{CorrelationId} {EventId} {Phase} tool={ToolName} repository={RepositoryId} symbol={Symbol} classification=success",
                correlationId, "mcp.tool", "completion", ToolName, repositoryId, symbol);

            return new CallToolResponse
            {
                Content = [new Content { Type = "text", Text = JsonSerializer.Serialize(response, JsonSerialization.McpOptions) }],
                IsError = false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Explore tool failed");
            return CreateErrorResult($"Explore failed: {ex.Message}", "execution_error");
        }
    }

    /// <summary>
    /// Builds the response object based on the detail level.
    /// </summary>
    /// <param name="result">The exploration result from the semantic service.</param>
    /// <param name="detail">The requested detail level.</param>
    /// <returns>An anonymous object representing the response payload.</returns>
    private object BuildResponse(ExploreResult result, ResponseDetail detail)
    {
        var baseResponse = new
        {
            symbol = result.Symbol,
            freshness = result.Freshness,
            truncation = result.Truncation
        };

        return detail switch
        {
            ResponseDetail.Summary => new
            {
                baseResponse.symbol,
                declarationCount = result.Declarations.Count,
                referenceCount = result.References.Count,
                callerCount = result.Callers.Count,
                implementationCount = result.Implementations.Count,
                baseResponse.freshness,
                baseResponse.truncation
            },
            ResponseDetail.Standard => new
            {
                baseResponse.symbol,
                declarations = result.Declarations,
                references = result.References,
                callers = result.Callers,
                implementations = result.Implementations,
                baseResponse.freshness,
                baseResponse.truncation
            },
            ResponseDetail.Detailed => new
            {
                baseResponse.symbol,
                declarations = result.Declarations,
                references = result.References,
                callers = result.Callers,
                implementations = result.Implementations,
                // Additional detailed fields would go here
                baseResponse.freshness,
                baseResponse.truncation
            },
            _ => baseResponse
        };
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

    /// <summary>
    /// Produces a request correlation identifier for structured diagnostics.
    /// </summary>
    private static string CorrelationId() =>
        Activity.Current?.Id ?? Guid.NewGuid().ToString("N")[..16];
}
