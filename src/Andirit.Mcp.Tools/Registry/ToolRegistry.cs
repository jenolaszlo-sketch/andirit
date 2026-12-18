namespace Andirit.Mcp.Tools.Registry;

using Andirit.Mcp.Abstractions.Tools;
using Andirit.Mcp.Tools.Extensions;
using Andirit.Mcp.Tools.Handlers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol.Types;
using System.Diagnostics;
using System.Text.Json;

/// <summary>
/// Registry for MCP tools.
/// </summary>
public sealed class ToolRegistry
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ToolRegistry> _logger;
    private readonly Dictionary<string, IToolHandler> _handlers = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="ToolRegistry"/> class.
    /// </summary>
    /// <param name="serviceProvider">The service provider for resolving handlers.</param>
    /// <param name="logger">The logger for diagnostics.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="serviceProvider"/> or <paramref name="logger"/> is null.</exception>
    public ToolRegistry(IServiceProvider serviceProvider, ILogger<ToolRegistry> logger)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        InitializeHandlers();
    }

    private void InitializeHandlers()
    {
        // Resolve all tool handlers from DI
        var handlerTypes = new[]
        {
            typeof(ExploreHandler),
            typeof(ImpactHandler),
            typeof(NavigateHandler),
            typeof(SearchHandler),
            typeof(InspectHandler),
            typeof(StatusHandler),
            typeof(RefreshHandler)
        };

        foreach (var handlerType in handlerTypes)
        {
            var handler = _serviceProvider.GetRequiredService(handlerType) as IToolHandler;
            if (handler != null)
            {
                _handlers[handler.ToolName] = handler;
                _logger.LogDebug("Registered tool: {ToolName}", handler.ToolName);
            }
        }
    }

    /// <summary>
    /// Gets all tool definitions.
    /// </summary>
    /// <returns>A read-only list of tool definitions.</returns>
    public IReadOnlyList<Tool> GetToolDefinitions()
    {
        return AndiritToolDefinitions.AllTools;
    }

    /// <summary>
    /// Gets a tool handler by name.
    /// </summary>
    /// <param name="toolName">The name of the tool.</param>
    /// <returns>The tool handler if found; otherwise, null.</returns>
    public IToolHandler? GetHandler(string toolName)
    {
        _handlers.TryGetValue(toolName, out var handler);
        return handler;
    }

    /// <summary>
    /// Invokes a tool by name.
    /// </summary>
    /// <param name="toolName">The name of the tool to invoke.</param>
    /// <param name="arguments">The tool arguments.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A tool response.</returns>
    public async ValueTask<CallToolResponse> InvokeAsync(string toolName, JsonElement arguments, CancellationToken cancellationToken = default)
    {
        var handler = GetHandler(toolName);
        if (handler == null)
        {
            return new CallToolResponse
            {
                IsError = true,
                Content = [new Content { Type = "text", Text = JsonSerializer.Serialize(new { error = new { code = "tool_not_found", message = $"Tool '{toolName}' not found" } }, JsonSerialization.McpOptions) }]
            };
        }

        _logger.LogInformation("{CorrelationId} {EventId} {Phase} tool={ToolName}", CorrelationId(), "mcp.tool", "select", toolName);
        return await handler.HandleAsync(arguments, cancellationToken);
    }

    /// <summary>
    /// Produces a request correlation identifier for structured diagnostics.
    /// </summary>
    private static string CorrelationId() =>
        Activity.Current?.Id ?? Guid.NewGuid().ToString("N")[..16];
    /// <summary>
    /// Gets all registered tool names.
    /// </summary>
    /// <returns>A read-only list of registered tool names.</returns>
    public IReadOnlyList<string> GetToolNames()
    {
        return _handlers.Keys.ToList();
    }
}

/// <summary>
/// Extension methods for registering MCP tools.
/// </summary>
public static class ToolRegistryExtensions
{
    /// <summary>
    /// Adds Andirit MCP tools to the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddAndiritMcpTools(this IServiceCollection services)
    {
        services.AddSingleton<ToolRegistry>();
        services.AddTransient<ExploreHandler>();
        services.AddTransient<ImpactHandler>();
        services.AddTransient<NavigateHandler>();
        services.AddTransient<SearchHandler>();
        services.AddTransient<InspectHandler>();
        services.AddTransient<StatusHandler>();
        services.AddTransient<RefreshHandler>();
        return services;
    }
}
