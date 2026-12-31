namespace Andirit.Mcp.Server.Configuration;

using Andirit;
using Andirit.Refresh;
using Andirit.LatticeDb;
using Andirit.Mcp.Abstractions.Contracts;
using AndiritMcpRefreshMode = Andirit.Refresh.RefreshMode;

/// <summary>
/// Configuration options for the MCP server.
/// </summary>
public sealed record McpServerOptions
{
    /// <summary>
    /// Repositories to register on startup.
    /// </summary>
    public required IEnumerable<RepositoryRegistration> Repositories { get; init; }

    /// <summary>
    /// Default refresh mode for repositories. Production default is
    /// <see cref="AndiritMcpRefreshMode.Hybrid"/>: filesystem notifications drive
    /// refresh with a scheduled authoritative reconciliation backstop, so freshness
    /// transitions happen without consumer polling. The MCP semantic service adds a
    /// bounded, rate-limited source-fingerprint verification as a fail-closed safety
    /// net for coordinators running without a watcher.
    /// </summary>
    public AndiritMcpRefreshMode DefaultRefreshMode { get; init; } = AndiritMcpRefreshMode.Hybrid;

    /// <summary>
    /// Refresh coordinator options.
    /// </summary>
    public RefreshCoordinatorOptions RefreshOptions { get; init; } = new();

    /// <summary>
    /// Transport mode.
    /// </summary>
    public TransportMode Transport { get; init; } = TransportMode.Stdio;

    /// <summary>
    /// HTTP endpoint (if using HTTP transport).
    /// </summary>
    public string? HttpEndpoint { get; init; }

    /// <summary>
    /// Enabled tools (empty means all).
    /// </summary>
    public IReadOnlyList<string> EnabledTools { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Default response budget.
    /// </summary>
    public ResponseBudget DefaultBudget { get; init; } = new();

    /// <summary>
    /// Enable diagnostics.
    /// </summary>
    public bool EnableDiagnostics { get; init; } = true;

    /// <summary>
    /// Include paths in diagnostics.
    /// </summary>
    public bool IncludePathsInDiagnostics { get; init; } = false;

    /// <summary>
    /// Maximum concurrent requests.
    /// </summary>
    public int MaxConcurrentRequests { get; init; } = 10;

    /// <summary>
    /// Maximum concurrent refreshes.
    /// </summary>
    public int MaxConcurrentRefreshes { get; init; } = 2;

    /// <summary>
    /// Request timeout.
    /// </summary>
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Storage configuration (persistence mode, database root, LatticeDB options).
    /// </summary>
    public StorageOptions Storage { get; init; } = new();

    /// <summary>
    /// Indexing configuration.
    /// </summary>
    public IndexingOptions Indexing { get; init; } = new();
}

/// <summary>
/// Storage configuration for the MCP server.
/// </summary>
public sealed record StorageOptions
{
    /// <summary>
    /// Graph store backend selector. <c>Default</c> preserves the existing
    /// <see cref="Mode"/>-driven store selection. <c>GremlinInMemory</c> selects
    /// the opt-in volatile GremlinSharp InMemory reference backend for
    /// development, tests and isolated demonstrations. Unknown, unavailable and
    /// held values fail closed before provider construction.
    /// </summary>
    public string Backend { get; init; } = GraphStoreBackends.Default;

    /// <summary>
    /// Storage mode: InMemory (default) or Persistent (LatticeDB). Applies to
    /// the <c>Default</c> backend only.
    /// </summary>
    public StorageMode Mode { get; init; } = StorageMode.InMemory;

    /// <summary>
    /// Root directory for persistent databases. Required when Mode is Persistent.
    /// Each repository gets a subdirectory: {DatabaseRoot}/{RepositoryId}/graph.ltdb
    /// </summary>
    public string? DatabaseRoot { get; init; }

    /// <summary>
    /// Optional LatticeDB store tuning options.
    /// </summary>
    public LatticeDbStoreOptions? LatticeOptions { get; init; }
}

/// <summary>
/// Storage mode.
/// </summary>
public enum StorageMode
{
    /// <summary>In-memory store (default, non-persistent).</summary>
    InMemory = 0,

    /// <summary>Persistent LatticeDB store.</summary>
    Persistent = 1
}

/// <summary>
/// Repository registration configuration.
/// </summary>
public sealed record RepositoryRegistration
{
    /// <summary>
    /// Repository location (absolute path or file:// URI). This is the
    /// canonical configuration field.
    /// </summary>
    public required string Location { get; init; }

    /// <summary>
    /// Accepted alias for <see cref="Location"/>. Consumer configurations that
    /// use "Path" (for example appsettings.json authored against an earlier
    /// schema) are treated identically to <see cref="Location"/>.
    /// </summary>
    public string? Path { get; init; }

    /// <summary>
    /// The effective repository location: <see cref="Location"/> takes
    /// precedence, falling back to <see cref="Path"/>.
    /// <para>
    /// The configuration binder does not enforce the <see langword="required"/>
    /// modifier, so <see cref="Location"/> can be absent at runtime when a
    /// configuration document only supplies <see cref="Path"/>. This helper
    /// centralizes the resolution so every router and host reads a single,
    /// consistent value instead of dereferencing <see cref="Location"/> directly.
    /// </para>
    /// </summary>
    public string? GetEffectiveLocation() => Location ?? Path;

    /// <summary>
    /// Optional repository ID (generated from location if not provided).
    /// Must be unique across all configured repositories.
    /// </summary>
    public string? RepositoryId { get; init; }

    /// <summary>
    /// Refresh mode for this repository.
    /// </summary>
    public AndiritMcpRefreshMode? RefreshMode { get; init; }

    /// <summary>
    /// Optional settings.
    /// </summary>
    public Dictionary<string, string>? Settings { get; init; }

    /// <summary>
    /// Optional explicit database path. Overrides the DatabaseRoot convention.
    /// If not set, the database will be at {DatabaseRoot}/{RepositoryId}/graph.ltdb
    /// </summary>
    public string? DatabasePath { get; init; }
}

/// <summary>
/// Transport mode.
/// </summary>
public enum TransportMode
{
    /// <summary>
    /// Standard input/output transport (stdio).
    /// </summary>
    Stdio,

    /// <summary>
    /// HTTP transport.
    /// </summary>
    Http
}

/// <summary>
/// Indexing configuration.
/// </summary>
public sealed record IndexingOptions
{
    /// <summary>
    /// NuGet dependency resolution configuration.
    /// </summary>
    public NuGetIndexingOptions NuGet { get; init; } = new();
}

/// <summary>
/// NuGet dependency resolution configuration.
/// </summary>
public sealed record NuGetIndexingOptions
{
    /// <summary>
    /// Enables NuGet dependency resolution. Default: true.
    /// When false, projects with PackageReference are rejected with UnsupportedPackageResolution.
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Relative path to project.assets.json from the project directory. Default: "obj/project.assets.json".
    /// </summary>
    public string AssetsPath { get; init; } = "obj/project.assets.json";

    /// <summary>
    /// Requires packages.lock.json for deterministic resolution. Default: true.
    /// </summary>
    public bool RequireLockFile { get; init; } = true;

    /// <summary>
    /// Override target framework for multi-targeted projects. Default: null (auto).
    /// </summary>
    public string? TargetFramework { get; init; }

    /// <summary>
    /// Maximum size per package assembly in bytes. Default: 50 MiB.
    /// </summary>
    public long MaxPackageAssemblyBytes { get; init; } = 52428800;

    /// <summary>
    /// Maximum total package metadata size per project in bytes. Default: 512 MiB.
    /// </summary>
    public long MaxTotalPackageBytes { get; init; } = 536870912;

    /// <summary>
    /// Emits warning when assets file is stale. Default: true.
    /// </summary>
    public bool WarnOnStaleAssets { get; init; } = true;
}
