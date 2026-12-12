namespace Andirit.Mcp.Tools.Handlers;

using Andirit.Mcp.Abstractions.Contracts;
using ModelContextProtocol.Protocol.Types;
using System.Text.Json;

/// <summary>
/// Base interface for MCP tool handlers.
/// </summary>
public interface IToolHandler
{
    /// <summary>
    /// Gets the tool name.
    /// </summary>
    string ToolName { get; }

    /// <summary>
    /// Handles the tool invocation.
    /// </summary>
    /// <param name="arguments">The tool arguments.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A tool response.</returns>
    ValueTask<CallToolResponse> HandleAsync(JsonElement arguments, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of tool execution with structured data.
/// </summary>
/// <typeparam name="T">The type of the result data.</typeparam>
public sealed record ToolResult<T>
{
    /// <summary>
    /// Gets the result data when the operation succeeded.
    /// </summary>
    public T? Data { get; init; }

    /// <summary>
    /// Gets a value indicating whether the operation failed.
    /// </summary>
    public bool IsError { get; init; }

    /// <summary>
    /// Gets the error message when the operation failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Gets the error code when the operation failed.
    /// </summary>
    public string? ErrorCode { get; init; }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <param name="data">The result data.</param>
    /// <returns>A successful tool result.</returns>
    public static ToolResult<T> Success(T data) => new() { Data = data, IsError = false };

    /// <summary>
    /// Creates an error result.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="code">The optional error code.</param>
    /// <returns>An error tool result.</returns>
    public static ToolResult<T> Error(string message, string? code = null) => new() { IsError = true, ErrorMessage = message, ErrorCode = code };
}
