namespace Andirit.Mcp.Server.Host;

using Andirit;
using Andirit.Mcp.Abstractions.Tools;
using Andirit.Mcp.Server.Configuration;
using Andirit.Mcp.Tools.Registry;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol;
using ModelContextProtocol.Protocol.Transport;
using ModelContextProtocol.Protocol.Types;
using ModelContextProtocol.Server;
using System.Diagnostics;

/// <summary>
/// MCP server host for Andirit semantic code intelligence.
/// </summary>
public sealed class McpServerHost : IHostedService, IDisposable, IAsyncDisposable
{
    private readonly ILogger<McpServerHost> _logger;
    private readonly Configuration.McpServerOptions _options;
    private readonly ToolRegistry _toolRegistry;
    private readonly ISemanticService _semanticService;
    private readonly ActivitySource _activitySource;
    private readonly AndiritHost _andiritHost;
    private readonly IRefreshCoordinator _refreshCoordinator;
    private readonly IHostApplicationLifetime? _lifetime;
    private IMcpServer? _mcpServer;
    private readonly SemaphoreSlim _requestSemaphore;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="McpServerHost"/> class.
    /// </summary>
    /// <param name="logger">The logger for diagnostics.</param>
    /// <param name="options">The server configuration options.</param>
    /// <param name="toolRegistry">The tool registry.</param>
    /// <param name="semanticService">The semantic service.</param>
    /// <param name="andiritHost">The Andirit host.</param>
    /// <param name="refreshCoordinator">The refresh coordinator.</param>
    /// <param name="activitySource">Optional activity source for telemetry.</param>
    /// <param name="lifetime">Optional application lifetime used to stop the host when the transport ends.</param>
    /// <exception cref="ArgumentNullException">Thrown when any required parameter is null.</exception>
    public McpServerHost(
        ILogger<McpServerHost> logger,
        IOptions<Configuration.McpServerOptions> options,
        ToolRegistry toolRegistry,
        ISemanticService semanticService,
        AndiritHost andiritHost,
        IRefreshCoordinator refreshCoordinator,
        ActivitySource? activitySource = null,
        IHostApplicationLifetime? lifetime = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _toolRegistry = toolRegistry ?? throw new ArgumentNullException(nameof(toolRegistry));
        _semanticService = semanticService ?? throw new ArgumentNullException(nameof(semanticService));
        _andiritHost = andiritHost ?? throw new ArgumentNullException(nameof(andiritHost));
        _refreshCoordinator = refreshCoordinator ?? throw new ArgumentNullException(nameof(refreshCoordinator));
        _activitySource = activitySource ?? new ActivitySource("Andirit.Mcp.Server");
        _lifetime = lifetime;
        _requestSemaphore = new SemaphoreSlim(_options.MaxConcurrentRequests);
    }

    /// <summary>
    /// Starts the MCP server.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the async operation.</returns>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var activity = _activitySource.StartActivity("server.start", ActivityKind.Internal);

        _logger.LogInformation("Starting Andirit MCP Server...");

        // Create Andirit host
        await InitializeAndiritHostAsync(cancellationToken);

        // Register repositories
        await RegisterRepositoriesAsync(cancellationToken);

        // Create MCP server
        _mcpServer = CreateMcpServer();

        // Start MCP server based on transport
        switch (_options.Transport)
        {
            case TransportMode.Stdio:
                await StartStdioAsync(cancellationToken);
                break;
            case TransportMode.Http:
                await StartHttpAsync(cancellationToken);
                break;
        }

        _logger.LogInformation("Andirit MCP Server started successfully");
        activity?.SetTag("status", "started");
    }

    /// <summary>
    /// Stops the MCP server.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the async operation.</returns>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        using var activity = _activitySource.StartActivity("server.stop", ActivityKind.Internal);

        _logger.LogInformation("Stopping Andirit MCP Server...");

        if (_mcpServer != null)
        {
            await _mcpServer.DisposeAsync();
            _mcpServer = null;
        }

        // Unregister repositories
        var snapshots = _semanticService.GetAllSnapshots();
        foreach (var snapshot in snapshots)
        {
            try
            {
                await _semanticService.UnregisterRepositoryAsync(snapshot.Descriptor.Id.Value, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to unregister repository {RepositoryId}", snapshot.Descriptor.Id.Value);
            }
        }

        _logger.LogInformation("Andirit MCP Server stopped");
        activity?.SetTag("status", "stopped");
    }

    /// <summary>
    /// Initializes the Andirit host.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private async Task InitializeAndiritHostAsync(CancellationToken cancellationToken)
    {
        // AndiritHost is already created via DI
        _logger.LogDebug("Andirit host initialized");
        await Task.CompletedTask;
    }

    /// <summary>
    /// Registers all configured repositories with the semantic service.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private async Task RegisterRepositoriesAsync(CancellationToken cancellationToken)
    {
        // An absent or empty repository list is a valid, diagnosable state: the
        // server starts and answers `status` with zero repositories rather than
        // failing with a NullReferenceException from enumerating null.
        if (_options.Repositories is null)
        {
            _logger.LogWarning(
                "No repositories are configured. Set McpServer:Repositories (appsettings.json, "
                + "the ANDIRIT_MCP_ environment variables, or command-line arguments) before querying.");
            return;
        }

        foreach (var registration in _options.Repositories)
        {
            var location = NormalizeLocation(registration.Location);
            var repositoryId = registration.RepositoryId ?? GenerateRepositoryId(location);

            var descriptor = new CodeRepositoryDescriptor(
                new CodeRepositoryId(repositoryId),
                location,
                registration.Settings);

            _logger.LogInformation("Registering repository: {RepositoryId} at {Location}", repositoryId, location);

            try
            {
                var mode = registration.RefreshMode ?? _options.DefaultRefreshMode;
                var refreshOptions = _options.RefreshOptions with
                {
                    Mode = mode
                };

                // The refresh coordinator will be configured with these options
                var snapshot = await _semanticService.RegisterRepositoryAsync(descriptor, cancellationToken);

                _logger.LogInformation("Repository registered: {RepositoryId}, Freshness: {State}",
                    repositoryId, snapshot.State);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to register repository: {RepositoryId}", repositoryId);
                throw;
            }
        }
    }

    /// <summary>
    /// Creates and configures the MCP server instance.
    /// </summary>
    /// <returns>The configured MCP server instance.</returns>
    private IMcpServer CreateMcpServer()
    {
        var serverOptions = new ModelContextProtocol.Server.McpServerOptions
        {
            ServerInfo = new Implementation
            {
                Name = "andirit-mcp",
                Version = "0.2.0-preview.9"
            },
            Capabilities = new ServerCapabilities
            {
                Tools = new ToolsCapability
                {
                    ListToolsHandler = HandleListToolsAsync,
                    CallToolHandler = HandleCallToolAsync
                }
            },
            ProtocolVersion = "2024-11-05",
            ServerInstructions = "Andirit MCP Server - Semantic code intelligence for AI agents"
        };

        // Create a service provider that includes our tool registry
        var services = new ServiceCollection();
        services.AddSingleton(_toolRegistry);
        services.AddSingleton(_semanticService);
        services.AddSingleton(_andiritHost);
        services.AddSingleton(_refreshCoordinator);
        var serviceProvider = services.BuildServiceProvider();

        // Create stdio transport. All logging must go to stderr: stdout carries the
        // MCP protocol stream and any non-protocol output on stdout corrupts it.
        var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
            builder.SetMinimumLevel(LogLevel.Information);
        });
        var transport = new StdioServerTransport(serverOptions, loggerFactory);

        // Create server using factory
        var server = McpServerFactory.Create(transport, serverOptions, loggerFactory, serviceProvider);

        // Register tools with the server
        RegisterTools(server);

        return server;
    }

    /// <summary>
    /// Registers tools with the MCP server.
    /// </summary>
    /// <param name="server">The MCP server instance.</param>
    private void RegisterTools(IMcpServer server)
    {
        var tools = _toolRegistry.GetToolDefinitions();

        // Tools are exposed through the ToolsCapability handlers configured in
        // CreateMcpServer: ListToolsHandler serves the registry's definitions and
        // CallToolHandler dispatches to the registry's tool handlers.
        _logger.LogInformation("Registered {Count} tools: {Tools}", tools.Count, string.Join(", ", tools.Select(t => t.Name)));
    }

    /// <summary>
    /// Serves the list of available tools from the tool registry.
    /// </summary>
    private Task<ListToolsResult> HandleListToolsAsync(
        RequestContext<ListToolsRequestParams> context,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(new ListToolsResult
        {
            Tools = _toolRegistry.GetToolDefinitions().ToList()
        });
    }

    /// <summary>
    /// Dispatches a tool call to the tool registry.
    /// </summary>
    private async Task<CallToolResponse> HandleCallToolAsync(
        RequestContext<CallToolRequestParams> context,
        CancellationToken cancellationToken)
    {
        var name = context.Params?.Name ?? "";
        var arguments = context.Params?.Arguments is { } args
            ? System.Text.Json.JsonSerializer.SerializeToElement(args)
            : default(System.Text.Json.JsonElement);
        return await _toolRegistry.InvokeAsync(name, arguments, cancellationToken);
    }

    /// <summary>
    /// Starts the MCP server on stdio transport.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private async Task StartStdioAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting MCP server on stdio transport");

        if (_mcpServer == null)
        {
            throw new InvalidOperationException("MCP server not initialized");
        }

        // Run the server - this will block until cancellation or stdin EOF
        await _mcpServer.RunAsync(cancellationToken);

        // The stdio transport ended (client closed the stream): shut the process
        // down cleanly instead of lingering after the protocol session is over.
        _logger.LogInformation("Stdio transport ended; shutting down");
        _lifetime?.StopApplication();
    }

    /// <summary>
    /// Starts the MCP server on HTTP transport.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="InvalidOperationException">Thrown when HTTP endpoint is not configured.</exception>
    /// <exception cref="InvalidOperationException">Thrown when MCP server is not initialized.</exception>
    /// <exception cref="NotImplementedException">HTTP transport is not yet implemented.</exception>
    private async Task StartHttpAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.HttpEndpoint))
        {
            throw new InvalidOperationException("HTTP endpoint not configured");
        }

        _logger.LogInformation("Starting MCP server on HTTP transport at {Endpoint}", _options.HttpEndpoint);

        if (_mcpServer == null)
        {
            throw new InvalidOperationException("MCP server not initialized");
        }

        // HTTP transport would be implemented here
        throw new NotImplementedException("HTTP transport not yet implemented");
    }

    /// <summary>
    /// Normalizes a repository location to an absolute file path.
    /// </summary>
    /// <param name="location">The repository location (file path or file:// URI).</param>
    /// <returns>The normalized absolute file path.</returns>
    private static string NormalizeLocation(string location)
    {
        if (location.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            return new Uri(location).LocalPath;
        }
        return Path.GetFullPath(location);
    }

    /// <summary>
    /// Generates a stable repository ID from a location.
    /// </summary>
    /// <param name="location">The repository location.</param>
    /// <returns>A stable repository identifier.</returns>
    private static string GenerateRepositoryId(string location)
    {
        // Generate a stable ID from the repository location
        var normalized = NormalizeLocation(location);
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(normalized));
        return $"repo:{Convert.ToHexString(hash)[..16].ToLowerInvariant()}";
    }

    /// <summary>
    /// Disposes the server host resources.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _requestSemaphore?.Dispose();
            _activitySource?.Dispose();
        }
    }

    /// <summary>
    /// Asynchronously disposes the server host resources.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            _disposed = true;
            _requestSemaphore?.Dispose();
            _activitySource?.Dispose();
            await Task.CompletedTask;
        }
    }
}
