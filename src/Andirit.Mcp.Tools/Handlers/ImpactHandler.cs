namespace Andirit.Mcp.Tools.Handlers;

using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Abstractions.Tools;
using Andirit.Mcp.Tools.Extensions;
using Andirit.Mcp.Tools.Services;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol.Types;
using System.Text.Json;

/// <summary>
/// Handler for the impact tool, which analyzes the impact of a potential change
/// on the codebase including affected entities, breaking changes, and test impact.
/// </summary>
public sealed class ImpactHandler : IToolHandler
{
    private readonly ISemanticService _semanticService;
    private readonly ILogger<ImpactHandler> _logger;

    /// <summary>
    /// Gets the name of the tool this handler implements.
    /// </summary>
    public string ToolName => AndiritToolDefinitions.Names.Impact;

    /// <summary>
    /// Initializes a new instance of the <see cref="ImpactHandler"/> class.
    /// </summary>
    /// <param name="semanticService">The semantic service for querying code intelligence.</param>
    /// <param name="logger">The logger for diagnostics.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="semanticService"/> or <paramref name="logger"/> is null.</exception>
    public ImpactHandler(ISemanticService semanticService, ILogger<ImpactHandler> logger)
    {
        _semanticService = semanticService ?? throw new ArgumentNullException(nameof(semanticService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Handles an impact analysis tool invocation.
    /// </summary>
    /// <param name="arguments">The tool arguments containing the target and analysis options.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A tool response containing the impact analysis results or an error.</returns>
    public async ValueTask<CallToolResponse> HandleAsync(JsonElement arguments, CancellationToken cancellationToken = default)
    {
        try
        {
            var target = arguments.GetPropertyOrDefault("target", "")!;
            if (string.IsNullOrWhiteSpace(target))
            {
                return CreateErrorResult("Missing required parameter: target", "missing_parameter");
            }

            var repositoryId = arguments.GetPropertyOrDefault<string?>("repositoryId", null);
            var changeType = arguments.GetPropertyOrDefault("changeType", "modify")!;
            var scope = arguments.GetPropertyOrDefault("scope", "transitive")!;
            var includeTests = arguments.GetPropertyOrDefault("includeTests", true);
            var freshnessPolicyStr = arguments.GetPropertyOrDefault("freshnessPolicy", "require_current");
            var detailStr = arguments.GetPropertyOrDefault("detail", "standard");

            // M-02: policy values arrive in the documented snake_case form
            // (require_current / allow_stale / reconcile); normalize before parsing
            // so an unknown value never silently downgrades the request.
            var normalizedPolicy = (freshnessPolicyStr ?? string.Empty).Replace("_", string.Empty);
            if (!Enum.TryParse<FreshnessPolicy>(normalizedPolicy, true, out var freshnessPolicy))
            {
                freshnessPolicy = FreshnessPolicy.RequireCurrent;
            }

            if (!Enum.TryParse<ResponseDetail>(detailStr, true, out var detail))
            {
                detail = ResponseDetail.Standard;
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
                    return CreateErrorResult($"Repository not registered: {repositoryId}", "not_registered");
                }
            }
            else
            {
                if (firstSnapshot is null)
                {
                    return CreateErrorResult("No repositories registered", "no_repositories");
                }

                repositoryId = firstSnapshot.Descriptor.Id.Value;
            }

            var result = await _semanticService.AnalyzeImpactAsync(
                repositoryId,
                target,
                changeType,
                scope,
                includeTests,
                freshnessPolicy,
                budget,
                cancellationToken);

            var response = new
            {
                directlyAffected = result.DirectlyAffected,
                transitivelyAffected = result.TransitivelyAffected,
                breakingChanges = result.BreakingChanges,
                testImpact = result.TestImpact,
                freshness = result.Freshness,
                truncation = result.Truncation,
                riskScore = result.RiskScore
            };

            return new CallToolResponse
            {
                Content = [new Content { Type = "text", Text = JsonSerializer.Serialize(response, JsonSerialization.McpOptions) }],
                IsError = false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Impact tool failed");
            return CreateErrorResult($"Impact analysis failed: {ex.Message}", "execution_error");
        }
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
