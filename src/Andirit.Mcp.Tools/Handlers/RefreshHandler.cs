namespace Andirit.Mcp.Tools.Handlers;

using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Abstractions.Tools;
using Andirit.Mcp.Tools.Extensions;
using Andirit.Mcp.Tools.Services;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol.Types;
using System.Text.Json;

/// <summary>
/// Handler for the refresh tool, which triggers a refresh operation for a registered repository via Andirit.Refresh.
/// </summary>
public sealed class RefreshHandler : IToolHandler
{
    private readonly ISemanticService _semanticService;
    private readonly ILogger<RefreshHandler> _logger;

    /// <summary>
    /// Gets the name of the tool this handler implements.
    /// </summary>
    public string ToolName => AndiritToolDefinitions.Names.Refresh;

    /// <summary>
    /// Initializes a new instance of the <see cref="RefreshHandler"/> class.
    /// </summary>
    /// <param name="semanticService">The semantic service for querying code intelligence.</param>
    /// <param name="logger">The logger for diagnostics.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="semanticService"/> or <paramref name="logger"/> is null.</exception>
    public RefreshHandler(ISemanticService semanticService, ILogger<RefreshHandler> logger)
    {
        _semanticService = semanticService ?? throw new ArgumentNullException(nameof(semanticService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Handles a refresh tool invocation.
    /// </summary>
    /// <param name="arguments">The tool arguments containing the repository ID and refresh options.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A tool response containing the refresh result or an error.</returns>
    public async ValueTask<CallToolResponse> HandleAsync(JsonElement arguments, CancellationToken cancellationToken = default)
    {
        string repositoryId = "";
        try
        {
            repositoryId = arguments.GetPropertyOrDefault("repositoryId", "")!;
            if (string.IsNullOrWhiteSpace(repositoryId))
            {
                return CreateErrorResult("Missing required parameter: repositoryId", "missing_parameter");
            }

            var mode = arguments.GetPropertyOrDefault("mode", "incremental")!;
            var waitForCompletion = arguments.GetPropertyOrDefault("waitForCompletion", true);
            var timeout = arguments.GetPropertyOrDefault("timeout", 300);

            // CodeRepositoryId constructor validates the ID. An id that violates the
            // identity contract is not a registered repository: report the same
            // not_registered envelope as every other tool instead of leaking an
            // argument-validation exception as execution_error (DEV-05).
            CodeRepositoryId repoId;
            try
            {
                repoId = new CodeRepositoryId(repositoryId);
            }
            catch (ArgumentException)
            {
                return CreateErrorResult($"Repository not registered: {repositoryId}", "not_registered");
            }

            // Check if repository is registered
            var isRegistered = _semanticService.IsRegistered(repositoryId);
            
            if (!isRegistered)
            {
                return CreateErrorResult($"Repository not registered: {repositoryId}", "not_registered");
            }

            var result = await _semanticService.RefreshAsync(
                repositoryId,
                mode,
                waitForCompletion,
                timeout,
                cancellationToken);

            // Check if refresh succeeded
            if (!result.Success)
            {
                return CreateErrorResult($"Refresh failed: {result.Freshness?.State}", "refresh_failed");
            }

            var response = new
            {
                success = result.Success,
                publicationId = result.PublicationId,
                indexedFiles = result.IndexedFiles,
                durationMs = result.DurationMs,
                freshness = result.Freshness
            };

            return new CallToolResponse
            {
                Content = [new Content { Type = "text", Text = JsonSerializer.Serialize(response, JsonSerialization.McpOptions) }],
                IsError = false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Refresh tool failed for {RepositoryId}", repositoryId);
            return CreateErrorResult($"Refresh failed: {ex.Message}", "execution_error");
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