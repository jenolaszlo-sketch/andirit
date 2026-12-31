using System.Globalization;
using System.Text.Json;
using Andirit;
using GremlinSharp;

namespace Andirit.Gremlin.Tests;

internal sealed class GraphSnapshot
{
    public List<NodeFact> Nodes { get; init; } = [];
    public List<DeclarationFact> Declarations { get; init; } = [];
    public List<EdgeFact> Edges { get; init; } = [];

    public string CanonicalJson() => JsonSerializer.Serialize(this);
}

internal sealed record NodeFact(
    string Id,
    string Kind,
    string Name,
    string? QualifiedName,
    string? SymbolId,
    List<KeyValuePair<string, string>> Properties);

internal sealed record DeclarationFact(
    string Id,
    string SymbolId,
    string SymbolNodeId,
    string Location,
    List<KeyValuePair<string, string>> Properties);

internal sealed record EdgeFact(
    string Id,
    string SourceId,
    string TargetId,
    string Kind,
    string Quality,
    string Provider,
    string? ProviderVersion,
    string? Location,
    string? Confidence,
    List<KeyValuePair<string, string>> Properties);

internal static class GraphContent
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNameCaseInsensitive = true
    };

    public static GraphSnapshot FromUnits(IEnumerable<CodeIndexUnitReplacement> units)
    {
        var nodes = new Dictionary<string, CodeGraphNode>(StringComparer.Ordinal);
        var declarations = new Dictionary<string, CodeGraphDeclaration>(StringComparer.Ordinal);
        var edges = new Dictionary<string, CodeGraphEdge>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            foreach (var node in unit.Nodes) nodes[node.Id.Value] = node;
            foreach (var declaration in unit.Declarations) declarations[declaration.Id.Value] = declaration;
            foreach (var edge in unit.Edges) edges[edge.Id.Value] = edge;
        }
        return Build(nodes.Values, declarations.Values, edges.Values);
    }

    public static GraphSnapshot FromProviderSnapshot(IGraphSession snapshot, string repositoryId)
    {
        var nodes = new List<CodeGraphNode>();
        var declarations = new List<CodeGraphDeclaration>();
        var edges = new List<CodeGraphEdge>();
        foreach (var vertex in snapshot.VerticesByLabel("code-node"))
        {
            if (!string.Equals(GetString(vertex, "repo"), repositoryId, StringComparison.Ordinal)) continue;
            var json = GetString(vertex, "payload-json") ?? throw new InvalidDataException("Missing node payload.");
            nodes.Add(JsonSerializer.Deserialize<CodeGraphNode>(json, JsonOptions)!);
        }
        foreach (var vertex in snapshot.VerticesByLabel("code-declaration"))
        {
            if (!string.Equals(GetString(vertex, "repo"), repositoryId, StringComparison.Ordinal)) continue;
            var json = GetString(vertex, "payload-json") ?? throw new InvalidDataException("Missing declaration payload.");
            declarations.Add(JsonSerializer.Deserialize<CodeGraphDeclaration>(json, JsonOptions)!);
        }
        foreach (var edge in snapshot.Edges())
        {
            if (!edge.Label.StartsWith("code-edge:", StringComparison.Ordinal)) continue;
            if (!string.Equals(GetString(edge, "repo"), repositoryId, StringComparison.Ordinal)) continue;
            var json = GetString(edge, "payload-json") ?? throw new InvalidDataException("Missing edge payload.");
            edges.Add(JsonSerializer.Deserialize<CodeGraphEdge>(json, JsonOptions)!);
        }
        return Build(nodes, declarations, edges);
    }

    public static Dictionary<string, object> ElementIdMap(IGraphSession snapshot, string repositoryId)
    {
        var map = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var vertex in snapshot.VerticesByLabel("code-node"))
        {
            if (!string.Equals(GetString(vertex, "repo"), repositoryId, StringComparison.Ordinal)) continue;
            if (GetString(vertex, "fact-id") is { } id) map["V:" + id] = vertex.Id;
        }
        foreach (var vertex in snapshot.VerticesByLabel("code-declaration"))
        {
            if (!string.Equals(GetString(vertex, "repo"), repositoryId, StringComparison.Ordinal)) continue;
            if (GetString(vertex, "fact-id") is { } id) map["V:" + id] = vertex.Id;
        }
        foreach (var edge in snapshot.Edges())
        {
            if (!edge.Label.StartsWith("code-edge:", StringComparison.Ordinal)) continue;
            if (!string.Equals(GetString(edge, "repo"), repositoryId, StringComparison.Ordinal)) continue;
            if (GetString(edge, "fact-id") is { } id) map["E:" + id] = edge.Id;
        }
        return map;
    }

    private static GraphSnapshot Build(
        IEnumerable<CodeGraphNode> rawNodes,
        IEnumerable<CodeGraphDeclaration> rawDeclarations,
        IEnumerable<CodeGraphEdge> rawEdges) => new()
    {
        Nodes = rawNodes
            .OrderBy(node => node.Id.Value, StringComparer.Ordinal)
            .Select(node => new NodeFact(
                node.Id.Value,
                node.Kind.Value,
                node.Name,
                node.QualifiedName,
                node.SymbolId?.Value,
                NormalizeProperties(node.Properties)))
            .ToList(),
        Declarations = rawDeclarations
            .OrderBy(declaration => declaration.Id.Value, StringComparer.Ordinal)
            .Select(declaration => new DeclarationFact(
                declaration.Id.Value,
                declaration.SymbolId.Value,
                declaration.SymbolNodeId.Value,
                FormatLocation(declaration.Location),
                NormalizeProperties(declaration.Properties)))
            .ToList(),
        Edges = rawEdges
            .OrderBy(edge => edge.Id.Value, StringComparer.Ordinal)
            .Select(edge => new EdgeFact(
                edge.Id.Value,
                edge.SourceId.Value,
                edge.TargetId.Value,
                edge.Kind.Value,
                edge.Evidence.Quality.ToString(),
                edge.Evidence.Provider,
                edge.Evidence.ProviderVersion,
                edge.Evidence.Location is null ? null : FormatLocation(edge.Evidence.Location),
                edge.Evidence.Confidence?.ToString("R", CultureInfo.InvariantCulture),
                NormalizeProperties(edge.Properties)))
            .ToList()
    };

    private static List<KeyValuePair<string, string>> NormalizeProperties(
        IReadOnlyDictionary<string, CodePropertyValue> properties) =>
        properties.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new KeyValuePair<string, string>(pair.Key, FormatProperty(pair.Value)))
            .ToList();

    private static string FormatProperty(CodePropertyValue value) => value switch
    {
        CodeTextProperty text => "text:" + text.Value,
        CodeIntegerProperty integer => "int:" + integer.Value.ToString(CultureInfo.InvariantCulture),
        CodeNumberProperty number => "number:" + number.Value.ToString("R", CultureInfo.InvariantCulture),
        CodeBooleanProperty boolean => "bool:" + (boolean.Value ? "true" : "false"),
        CodeTextListProperty list => "list:" + string.Join("\u001f", list.Values),
        _ => "other:" + value.GetType().Name
    };

    private static string FormatLocation(CodeLocation location) =>
        $"{location.Path}:{location.StartLine}:{location.StartColumn}-{location.EndLine}:{location.EndColumn}";

    private static string? GetString(IElement element, string key) =>
        element.GetProperty(key) is string value ? value : null;
}
