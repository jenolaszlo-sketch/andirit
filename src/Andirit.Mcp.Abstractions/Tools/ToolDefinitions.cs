namespace Andirit.Mcp.Abstractions.Tools;

using ModelContextProtocol.Protocol.Types;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// MCP tool definitions for Andirit semantic code intelligence.
/// </summary>
public static class AndiritToolDefinitions
{
    /// <summary>
    /// Gets all Andirit tool definitions.
    /// </summary>
    public static IReadOnlyList<Tool> AllTools => new[]
    {
        ExploreTool,
        ImpactTool,
        NavigateTool,
        SearchTool,
        InspectTool,
        StatusTool,
        RefreshTool
    };

    /// <summary>
    /// Tool names for reference.
    /// </summary>
    public static class Names
    {
        /// <summary>Explore tool: explore a symbol and its relationships.</summary>
        public const string Explore = "explore";

        /// <summary>Impact tool: analyze change impact.</summary>
        public const string Impact = "impact";

        /// <summary>Navigate tool: traverse semantic relationships.</summary>
        public const string Navigate = "navigate";

        /// <summary>Search tool: search for symbols and patterns.</summary>
        public const string Search = "search";

        /// <summary>Inspect tool: inspect public API surface.</summary>
        public const string Inspect = "inspect";

        /// <summary>Status tool: report repository and index status.</summary>
        public const string Status = "status";

        /// <summary>Refresh tool: trigger repository refresh.</summary>
        public const string Refresh = "refresh";
    }

    private static readonly Tool ExploreTool = CreateTool(
        Names.Explore,
        "Explore a symbol or component and its surrounding context. Returns declarations, relationships, and source locations within specified depth. The symbol seed is a qualified name resolved against the index; a member seed may omit the callable signature (Ns.Type.Method resolves the unique member). A truncated result reports totalCount=null and hasMore=true. Supplying the optional opt-in context object requests a bounded composite response that adds verified source slices from the registered repository bound to the analyzed publication and explicit directional relationships; omitting context preserves the legacy response unchanged and reads no source content.",
        CreateExploreSchema());

    private static readonly Tool ImpactTool = CreateTool(
        Names.Impact,
        "Analyze the impact of a potential change. Returns affected entities, relationships, and risk assessment.",
        CreateImpactSchema());

    private static readonly Tool NavigateTool = CreateTool(
        Names.Navigate,
        "Navigate semantic relationships from a starting entity. Supports callers, callees, implementations, references, inheritance, containment, dependencies, and dependents. The seed is a qualified name resolved against the index; a member seed may omit the callable signature (Ns.Type.Method resolves the unique member).",
        CreateNavigateSchema());

    private static readonly Tool SearchTool = CreateTool(
        Names.Search,
        "Search for symbols, types, or patterns across the codebase. Supports qualified names, partial names, and pattern matching. Kind filter values are the graph node kinds (type, interface, callable, property, field, parameter, namespace, file, project, repository, package, export); the legacy aliases 'method' (callable) and 'class' (type) are accepted. A truncated result reports totalCount=null and hasMore=true; a complete result reports totalCount equal to the returned count.",
        CreateSearchSchema());

    private static readonly Tool InspectTool = CreateTool(
        Names.Inspect,
        "Inspect the public API surface, signatures, and structure of a component, namespace, or assembly. A type, interface, namespace, file or project target resolves to the public members transitively contained in it; symbol_not_found and no_public_surface are reported explicitly (an empty surface is never claimed complete).",
        CreateInspectSchema());

    private static readonly Tool StatusTool = CreateTool(
        Names.Status,
        "Report repository, index, and freshness state for one or all registered repositories. Freshness carries a stable reasonCode (current, stale, analysis_incomplete, not_indexed, refreshing, dirty, refresh_failed, degraded, stopped) plus analysisComplete and analysisWarningCodes when a publication exists.",
        CreateStatusSchema());

    private static readonly Tool RefreshTool = CreateTool(
        Names.Refresh,
        "Trigger a refresh operation for a registered repository via Andirit.Refresh. Outcomes: published (a new current publication), no-changes (sources unchanged and current), analysis-incomplete (the cycle completed but the provider reported the published analysis is incomplete, so freshness stays Stale and the graph is not certified current), no-publication, failed.",
        CreateRefreshSchema());

    private static Tool CreateTool(string name, string description, JsonElement inputSchema)
    {
        return new Tool
        {
            Name = name,
            Description = description,
            InputSchema = inputSchema
        };
    }

    private static JsonElement CreateExploreSchema()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                repositoryId = new { type = "string", description = "Optional repository to query. Omit only when a single repository is registered; otherwise results are limited to the first registered repository." },
                symbol = new { type = "string", description = "Qualified symbol name or ID" },
                depth = new { type = "integer", minimum = 0, maximum = 3, @default = 1, description = "Traversal depth" },
                includeReferences = new { type = "boolean", @default = false, description = "Include references" },
                includeCallers = new { type = "boolean", @default = false, description = "Include callers" },
                includeImplementations = new { type = "boolean", @default = false, description = "Include implementations" },
                freshnessPolicy = new { type = "string", @enum = new[] { "require_current", "allow_stale", "reconcile" }, @default = "require_current", description = "Freshness requirement" },
                responseBudget = new
                {
                    type = "object",
                    description = "Response budget constraints",
                    properties = new
                    {
                        maxTokens = new { type = "integer", minimum = 100 },
                        maxNodes = new { type = "integer", minimum = 1 },
                        maxEdges = new { type = "integer", minimum = 1 },
                        maxDepth = new { type = "integer", minimum = 1 },
                        preferSummary = new { type = "boolean" }
                    }
                },
                detail = new { type = "string", @enum = new[] { "summary", "standard", "detailed" }, @default = "summary", description = "Response detail level" },
                context = new
                {
                    type = "object",
                    description = "Opt-in bounded composite context. When present, explore resolves the seed without silently choosing among ambiguous candidates, returns bounded directional relationships, and (when includeSource is true) adds verified source slices whose raw-byte SHA-256 identity matches the analyzed publication manifest. Omitting context keeps the legacy response and performs no source reads.",
                    properties = new
                    {
                        includeSource = new { type = "boolean", @default = true, description = "Include verified source slices bound to the captured publication" },
                        relationships = new
                        {
                            type = "array",
                            description = "Requested relationship families. Omit to use legacy includeCallers/includeReferences/includeImplementations flags, or callers+callees when none are set. Supply [] for seed-only composite context.",
                            items = new { type = "string", @enum = new[] { "callers", "callees", "implementations", "references", "dependencies", "dependents", "tests" } }
                        },
                        includeRelatedSource = new { type = "boolean", @default = true, description = "Also slice declarations of related symbols (bounded by limits)" },
                        maxFiles = new { type = "integer", minimum = 1, maximum = 16, @default = 4, description = "Maximum distinct source files read" },
                        maxSpans = new { type = "integer", minimum = 0, maximum = 32, @default = 8, description = "Maximum distinct requested source windows" },
                        maxBytesPerFile = new { type = "integer", minimum = 256, maximum = 1048576, @default = 262144, description = "Raw-byte limit per source file" },
                        maxTotalReadBytes = new { type = "integer", minimum = 256, maximum = 4194304, @default = 1048576, description = "Aggregate raw-byte read limit" },
                        maxResponseBytes = new { type = "integer", minimum = 2048, maximum = 262144, @default = 65536, description = "UTF-8 JSON response byte limit" },
                        maxRelationships = new { type = "integer", minimum = 0, maximum = 200, @default = 40, description = "Maximum relationship records returned after filtering and deduplication" },
                        neighbourLines = new { type = "integer", minimum = 0, maximum = 5, @default = 0, description = "Complete neighbouring lines added around each verified span" }
                    }
                }
            },
            required = new[] { "symbol" }
        };
        return JsonSerializer.SerializeToElement(schema, JsonSerializerOptions.Default);
    }

    private static JsonElement CreateImpactSchema()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                repositoryId = new { type = "string", description = "Optional repository to query. Omit only when a single repository is registered; otherwise results are limited to the first registered repository." },
                target = new { type = "string", description = "Symbol, file, or component to analyze" },
                changeType = new { type = "string", @enum = new[] { "modify", "delete", "rename", "signature_change" }, @default = "modify", description = "Type of change" },
                scope = new { type = "string", @enum = new[] { "direct", "transitive", "full" }, @default = "transitive", description = "Analysis scope" },
                includeTests = new { type = "boolean", @default = true, description = "Include test impact" },
                freshnessPolicy = new { type = "string", @enum = new[] { "require_current", "allow_stale", "reconcile" }, @default = "require_current", description = "Freshness requirement" },
                responseBudget = new { type = "object", description = "Response budget constraints" },
                detail = new { type = "string", @enum = new[] { "summary", "standard", "detailed" }, @default = "standard", description = "Response detail level" }
            },
            required = new[] { "target" }
        };
        return JsonSerializer.SerializeToElement(schema, JsonSerializerOptions.Default);
    }

    private static JsonElement CreateNavigateSchema()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                repositoryId = new { type = "string", description = "Optional repository to query. Omit only when a single repository is registered; otherwise results are limited to the first registered repository." },
                from = new { type = "string", description = "Starting symbol or component ID" },
                direction = new { type = "string", @enum = new[] { "callers", "callees", "implementations", "references", "inheritance", "containment", "dependencies", "dependents" }, @default = "callees", description = "Traversal direction" },
                depth = new { type = "integer", minimum = 1, maximum = 5, @default = 2, description = "Traversal depth" },
                filterKind = new { type = "string", description = "Optional kind filter" },
                filterNamespace = new { type = "string", description = "Optional namespace filter" },
                freshnessPolicy = new { type = "string", @enum = new[] { "require_current", "allow_stale", "reconcile" }, @default = "require_current", description = "Freshness requirement" },
                responseBudget = new { type = "object", description = "Response budget constraints" },
                detail = new { type = "string", @enum = new[] { "summary", "standard", "detailed" }, @default = "standard", description = "Response detail level" }
            },
            required = new[] { "from" }
        };
        return JsonSerializer.SerializeToElement(schema, JsonSerializerOptions.Default);
    }

    private static JsonElement CreateSearchSchema()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                repositoryId = new { type = "string", description = "Optional repository to query. Omit only when a single repository is registered; otherwise results are limited to the first registered repository." },
                query = new { type = "string", description = "Search query (qualified name, partial name, or pattern)" },
                kind = new { type = "string", @enum = new[] { "symbol", "type", "interface", "callable", "property", "field", "parameter", "namespace", "file", "project", "repository", "package", "export", "method", "class" }, @default = "symbol", description = "Node kind filter. 'symbol' (default) applies no kind filter. The graph node kinds are type, interface, callable, property, field, parameter, namespace, file, project, repository, package and export; the legacy aliases 'method' (-> callable) and 'class' (-> type) are also accepted (listed in the enum so schema-validating clients accept them)." },
                @namespace = new { type = "string", description = "Optional namespace filter" },
                limit = new { type = "integer", minimum = 1, maximum = 100, @default = 20, description = "Maximum results" },
                freshnessPolicy = new { type = "string", @enum = new[] { "require_current", "allow_stale", "reconcile" }, @default = "require_current", description = "Freshness requirement" },
                responseBudget = new { type = "object", description = "Response budget constraints" },
                detail = new { type = "string", @enum = new[] { "summary", "standard", "detailed" }, @default = "summary", description = "Response detail level" }
            },
            required = new[] { "query" }
        };
        return JsonSerializer.SerializeToElement(schema, JsonSerializerOptions.Default);
    }

    private static JsonElement CreateInspectSchema()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                repositoryId = new { type = "string", description = "Optional repository to query. Omit only when a single repository is registered; otherwise results are limited to the first registered repository." },
                target = new { type = "string", description = "Component, namespace, assembly, or type to inspect" },
                includePrivate = new { type = "boolean", @default = false, description = "Include private members" },
                includeInherited = new { type = "boolean", @default = true, description = "Include inherited members" },
                freshnessPolicy = new { type = "string", @enum = new[] { "require_current", "allow_stale", "reconcile" }, @default = "require_current", description = "Freshness requirement" },
                responseBudget = new { type = "object", description = "Response budget constraints" },
                detail = new { type = "string", @enum = new[] { "summary", "standard", "detailed" }, @default = "standard", description = "Response detail level" }
            },
            required = new[] { "target" }
        };
        return JsonSerializer.SerializeToElement(schema, JsonSerializerOptions.Default);
    }

    private static JsonElement CreateStatusSchema()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                repositoryId = new { type = "string", description = "Optional specific repository ID" },
                includeFreshness = new { type = "boolean", @default = true, description = "Include freshness details" },
                includeIndexStats = new { type = "boolean", @default = false, description = "Include index statistics" }
            }
        };
        return JsonSerializer.SerializeToElement(schema, JsonSerializerOptions.Default);
    }

    private static JsonElement CreateRefreshSchema()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                repositoryId = new { type = "string", description = "Repository to refresh" },
                mode = new { type = "string", @enum = new[] { "full", "incremental" }, @default = "incremental", description = "Refresh mode" },
                waitForCompletion = new { type = "boolean", @default = true, description = "Wait for refresh to complete" },
                timeout = new { type = "integer", minimum = 10, maximum = 3600, @default = 300, description = "Timeout in seconds" }
            },
            required = new[] { "repositoryId" }
        };
        return JsonSerializer.SerializeToElement(schema, JsonSerializerOptions.Default);
    }
}
