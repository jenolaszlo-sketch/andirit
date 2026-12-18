using System.Text.Json;
using Xunit;

namespace Andirit.CSharp.Tests;

/// <summary>
/// Deterministic incomplete-analysis witnesses (Phase C of
/// ANDIRIT-MCP-OPERATIONAL-QUALIFICATION-AND-CANONICAL-READINESS-01).
/// The M-04 correction retains the first declaration in deterministic plan
/// order and records the conflict; these witnesses pin the collision
/// contract: identical duplicates do not conflict, conflicting duplicates
/// limit the analysis, unaffected declarations remain available, and the
/// selection does not depend on source presentation order.
/// </summary>
public sealed partial class CSharpCodeGraphPluginTests
{
    [Fact]
    public async Task ExtractAsync_IdenticalDuplicateDeclarations_DoNotConflict()
    {
        // Identical facts across duplicate declarations are consistent: no
        // conflict is recorded and the analysis stays complete.
        var extracted = await ExtractAsync(
            ("loose/One.cs", "namespace Example; public static class Same { public const int V = 1; }"),
            ("loose/Two.cs", "namespace Example; public static class Same { public const int V = 1; }"));

        Assert.DoesNotContain(
            "csharp.symbol.conflict.incomplete-analysis",
            extracted.Result.WarningCodes,
            StringComparer.Ordinal);
        var same = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.Same");
        Assert.NotNull(same);
        Assert.Contains(extracted.Declarations, declaration => declaration.Location.Path == "loose/One.cs");
        Assert.Contains(extracted.Declarations, declaration => declaration.Location.Path == "loose/Two.cs");
    }

    [Fact]
    public async Task ExtractAsync_UnaffectedDeclarationsSurviveAConflict()
    {
        // A conflict must not remove unrelated valid declarations: the
        // graph keeps the unaffected type fully queryable while the conflict
        // limits the analysis.
        var extracted = await ExtractAsync(
            ("loose/One.cs", "namespace Example; public static class Loose { public const int V = 1; }"),
            ("loose/Two.cs", "namespace Example; public static class Loose { public const int V = 2; }"),
            ("loose/Three.cs", "namespace Example; public static class Unaffected { public const int W = 7; }"));

        Assert.Contains(
            "csharp.symbol.conflict.incomplete-analysis",
            extracted.Result.WarningCodes,
            StringComparer.Ordinal);

        var unaffected = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.Unaffected");
        Assert.NotNull(unaffected);
        Assert.Contains(extracted.Declarations, declaration =>
            declaration.Location.Path == "loose/Three.cs");

        // Both conflicting declarations remain visible as declarations even
        // though only the first keeps the canonical node facts.
        Assert.Contains(extracted.Declarations, declaration => declaration.Location.Path == "loose/One.cs");
        Assert.Contains(extracted.Declarations, declaration => declaration.Location.Path == "loose/Two.cs");
    }

    [Fact]
    public async Task ExtractAsync_ConflictSelectionIsDeterministicAcrossSourceOrder()
    {
        // The retained declaration must not depend on the order sources are
        // presented: plan order (deterministic lexicographic path order)
        // decides, so reversing the source list yields the same canonical
        // node facts.
        var forward = await ExtractAsync(
            ("loose/A.cs", "namespace Example; public static class Sel { public const int V = 1; }"),
            ("loose/B.cs", "namespace Example; public static class Sel { public const int V = 2; }"));
        var reversed = await ExtractAsync(
            ("loose/B.cs", "namespace Example; public static class Sel { public const int V = 2; }"),
            ("loose/A.cs", "namespace Example; public static class Sel { public const int V = 1; }"));

        Assert.Equal(
            JsonSerializer.Serialize(forward.Nodes),
            JsonSerializer.Serialize(reversed.Nodes));
        Assert.Equal(
            JsonSerializer.Serialize(forward.Declarations),
            JsonSerializer.Serialize(reversed.Declarations));
        Assert.Contains(
            "csharp.symbol.conflict.incomplete-analysis",
            reversed.Result.WarningCodes,
            StringComparer.Ordinal);
    }
}
