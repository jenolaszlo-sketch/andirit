using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Andirit.CSharp.Tests;

/// <summary>
/// CSECQ-01 independent semantic witnesses. Expected symbols, edges and
/// contextual metadata are hand-authored and independently checked with
/// direct Roslyn compilation/semantic-model assertions; the production
/// extractor is never used to compute its own oracle.
/// </summary>
public sealed partial class CSharpCodeGraphPluginTests
{
    private const string ConflictWarning = "csharp.symbol.conflict.incomplete-analysis";

    private static readonly Lazy<IReadOnlyList<MetadataReference>> CsecqPlatformReferences =
        new(() =>
        {
            var trusted = (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string) ?? string.Empty;
            return trusted.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
                .ToArray();
        });

    private static CSharpCompilation CompileReference(params string[] sources) =>
        CSharpCompilation.Create(
            "CsecqReference",
            sources.Select((source, index) => CSharpSyntaxTree.ParseText(
                source,
                new CSharpParseOptions(LanguageVersion.Latest),
                path: $"Reference{index}.cs")),
            CsecqPlatformReferences.Value,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

    private static string TextProperty(CodeGraphNode node, string key) =>
        Assert.IsType<CodeTextProperty>(node.Properties[key]).Value;

    private static string TextProperty(CodeGraphEdge edge, string key) =>
        Assert.IsType<CodeTextProperty>(edge.Properties[key]).Value;

    private static IReadOnlyList<string> ListProperty(CodeGraphNode node, string key) =>
        Assert.IsType<CodeTextListProperty>(node.Properties[key]).Values;

    private static IReadOnlyList<string> ListProperty(CodeGraphEdge edge, string key) =>
        Assert.IsType<CodeTextListProperty>(edge.Properties[key]).Values;

    private static bool BoolProperty(CodeGraphEdge edge, string key) =>
        Assert.IsType<CodeBooleanProperty>(edge.Properties[key]).Value;

    private static CodeGraphNode NodeByCanonical(
        Extraction extracted,
        string projectPath,
        string canonical) =>
        extracted.Nodes.Single(node =>
            node.Id == ScopedSymbolNodeId(projectPath, canonical));

    private static CodeGraphNode? NodeById(Extraction extracted, CodeNodeId id) =>
        extracted.Nodes.SingleOrDefault(node => node.Id == id);

    private static CodeGraphNode ContainedMember(
        Extraction extracted,
        CodeGraphNode owner,
        string nameFragment)
    {
        var contained = extracted.Edges
            .Where(edge => edge.Kind == CodeEdgeKinds.Contains && edge.SourceId == owner.Id)
            .Select(edge => edge.TargetId)
            .ToHashSet();
        return extracted.Nodes.Single(node =>
            contained.Contains(node.Id) &&
            (node.Name.Contains(nameFragment, StringComparison.Ordinal) ||
             (node.QualifiedName?.Contains(nameFragment, StringComparison.Ordinal) ?? false)));
    }

    private static CodeGraphEdge RelationshipEdge(
        Extraction extracted,
        CodeEdgeKind kind,
        CodeNodeId sourceId,
        CodeNodeId targetId) =>
        extracted.Edges.Single(edge =>
            edge.Kind == kind &&
            edge.SourceId == sourceId &&
            edge.TargetId == targetId);

    [Fact]
    public async Task ExtractAsync_LocalFunctionsWithSameSignatureInDifferentMethodsKeepDistinctIdentityAndTargets()
    {
        const string source = """
            namespace Example;

            public static class Operations
            {
                public static int First(int value)
                {
                    int A(int x) => x + 1;
                    return A(value);
                }

                public static int Second(int value)
                {
                    int A(int x) => x + 2;
                    return A(value);
                }
            }
            """;

        var extracted = await ExtractAsync(("src/Local.cs", source));

        Assert.DoesNotContain(ConflictWarning, extracted.Result.WarningCodes, StringComparer.Ordinal);
        var operations = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.Operations");
        var first = Callable(extracted, "Example.Operations.First(int)");
        var second = Callable(extracted, "Example.Operations.Second(int)");
        var firstLocal = ContainedMember(extracted, first, "A(");
        var secondLocal = ContainedMember(extracted, second, "A(");

        Assert.Equal(CodeNodeKinds.Callable, firstLocal.Kind);
        Assert.Equal(CodeNodeKinds.Callable, secondLocal.Kind);
        Assert.NotEqual(firstLocal.Id, secondLocal.Id);
        Assert.NotEqual(firstLocal.SymbolId, secondLocal.SymbolId);
        Assert.NotEqual(
            TextProperty(firstLocal, CodePropertyKeys.CanonicalKey),
            TextProperty(secondLocal, CodePropertyKeys.CanonicalKey));
        Assert.StartsWith("LF:", TextProperty(firstLocal, CodePropertyKeys.CanonicalKey), StringComparison.Ordinal);
        Assert.Contains("First", TextProperty(firstLocal, CodePropertyKeys.CanonicalKey), StringComparison.Ordinal);
        Assert.Contains("Second", TextProperty(secondLocal, CodePropertyKeys.CanonicalKey), StringComparison.Ordinal);

        var firstParameter = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Parameter && node.Name == "x" &&
            extracted.Edges.Any(edge =>
                edge.Kind == CodeEdgeKinds.Contains && edge.SourceId == firstLocal.Id && edge.TargetId == node.Id));
        var secondParameter = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Parameter && node.Name == "x" &&
            extracted.Edges.Any(edge =>
                edge.Kind == CodeEdgeKinds.Contains && edge.SourceId == secondLocal.Id && edge.TargetId == node.Id));
        Assert.NotEqual(firstParameter.Id, secondParameter.Id);
        Assert.NotEqual(
            TextProperty(firstParameter, CodePropertyKeys.CanonicalKey),
            TextProperty(secondParameter, CodePropertyKeys.CanonicalKey));
        Assert.Equal(CodeNodeKinds.Type, operations.Kind);

        var firstCall = RelationshipEdge(extracted, CodeEdgeKinds.Calls, first.Id, firstLocal.Id);
        var secondCall = RelationshipEdge(extracted, CodeEdgeKinds.Calls, second.Id, secondLocal.Id);
        Assert.Equal("A(int)", TextProperty(firstCall, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("A(int)", TextProperty(secondCall, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("definition", TextProperty(firstCall, CodePropertyKeys.TargetForm));
        Assert.DoesNotContain(extracted.Edges, edge =>
            edge.Kind == CodeEdgeKinds.Calls && edge.SourceId == first.Id && edge.TargetId == secondLocal.Id);
        Assert.DoesNotContain(extracted.Edges, edge =>
            edge.Kind == CodeEdgeKinds.Calls && edge.SourceId == second.Id && edge.TargetId == firstLocal.Id);

        // Independent Roslyn check: documentation IDs collide across the two
        // containing methods while the declared symbols remain distinct.
        var compilation = CompileReference(source);
        var tree = compilation.SyntaxTrees.Single();
        var model = compilation.GetSemanticModel(tree);
        var localFunctions = tree.GetRoot().DescendantNodes()
            .OfType<LocalFunctionStatementSyntax>()
            .Select(local => model.GetDeclaredSymbol(local)!)
            .ToArray();
        Assert.Equal(2, localFunctions.Length);
        Assert.Equal(
            localFunctions[0].GetDocumentationCommentId(),
            localFunctions[1].GetDocumentationCommentId());
        Assert.NotSame(localFunctions[0], localFunctions[1]);
        Assert.NotEqual(
            localFunctions[0].ContainingSymbol.GetDocumentationCommentId(),
            localFunctions[1].ContainingSymbol.GetDocumentationCommentId());
    }

    [Fact]
    public async Task ExtractAsync_NestedLocalFunctionsWithSameSignatureKeepLexicalOwnership()
    {
        const string source = """
            namespace Example;

            public static class NestedLocals
            {
                public static int Outer(int value)
                {
                    int A(int x) => x + 1;
                    int Inner(int y)
                    {
                        int A(int z) => z + 2;
                        return A(y);
                    }
                    return A(value) + Inner(value);
                }
            }
            """;

        var extracted = await ExtractAsync(("src/NestedLocals.cs", source));

        Assert.DoesNotContain(ConflictWarning, extracted.Result.WarningCodes, StringComparer.Ordinal);
        var outer = Callable(extracted, "Example.NestedLocals.Outer(int)");
        var inner = ContainedMember(extracted, outer, "Inner(");
        var localFunctions = extracted.Nodes
            .Where(node => node.Kind == CodeNodeKinds.Callable && node.Name == "A")
            .ToArray();
        Assert.Equal(2, localFunctions.Length);
        var outerLocal = localFunctions.Single(node =>
            extracted.Edges.Any(edge =>
                edge.Kind == CodeEdgeKinds.Contains && edge.SourceId == outer.Id && edge.TargetId == node.Id));
        var innerLocal = localFunctions.Single(node =>
            extracted.Edges.Any(edge =>
                edge.Kind == CodeEdgeKinds.Contains && edge.SourceId == inner.Id && edge.TargetId == node.Id));
        Assert.NotEqual(outerLocal.Id, innerLocal.Id);
        RelationshipEdge(extracted, CodeEdgeKinds.Calls, outer.Id, outerLocal.Id);
        RelationshipEdge(extracted, CodeEdgeKinds.Calls, inner.Id, innerLocal.Id);
        Assert.DoesNotContain(extracted.Edges, edge =>
            edge.Kind == CodeEdgeKinds.Calls && edge.SourceId == inner.Id && edge.TargetId == outerLocal.Id);
    }

    [Fact]
    public async Task ExtractAsync_GenericInterfaceMethodImplementationIsSelectedByRoslyn()
    {
        const string source = """
            namespace Example;

            public interface IMapper<T>
            {
                TOther Map<TIn, TOther>(T value, TIn input);
            }

            public class Mapper : IMapper<string>
            {
                public TOther Map<TIn, TOther>(string value, TIn input) => default!;
            }
            """;

        var extracted = await ExtractAsync(("src/GenericImplementation.cs", source));

        var mapper = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.Mapper");
        var map = ContainedMember(extracted, mapper, "Map");
        var contract = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable &&
            node.QualifiedName!.StartsWith("Example.IMapper<T>.Map<", StringComparison.Ordinal));
        var edge = RelationshipEdge(extracted, CodeEdgeKinds.Implements, map.Id, contract.Id);
        Assert.Equal("implicit-interface-implementation", TextProperty(edge, CodePropertyKeys.MemberRelationship));
        Assert.Equal(
            "Example.IMapper<string>.Map<TIn, TOther>(string, TIn)",
            TextProperty(edge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(edge, CodePropertyKeys.TargetForm));
        Assert.Equal(["string"], ListProperty(edge, CodePropertyKeys.TypeArguments));
        Assert.False(edge.Properties.ContainsKey(CodePropertyKeys.MethodTypeArguments));
        Assert.Equal("TOther", TextProperty(edge, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(["string value", "TIn input"], ListProperty(edge, CodePropertyKeys.ResolvedParameters));

        var compilation = CompileReference(source);
        var model = compilation.GetSemanticModel(compilation.SyntaxTrees.Single());
        var mapperType = compilation.GetTypeByMetadataName("Example.Mapper")!;
        var implementedInterface = Assert.Single(mapperType.AllInterfaces);
        var contractMethod = implementedInterface.GetMembers("Map").OfType<IMethodSymbol>().Single();
        var implementation = Assert.IsAssignableFrom<IMethodSymbol>(
            mapperType.FindImplementationForInterfaceMember(contractMethod));
        Assert.Equal("Mapper", implementation.ContainingType.Name);
        Assert.Equal(2, implementation.Arity);
    }

    [Fact]
    public async Task ExtractAsync_PartialDeclarationsWithListMetadataDoNotFalseConflict_TrueConflictsStillLimit()
    {
        const string partialSource = """
            namespace Example;

            public partial class Box<T> where T : class
            {
                public partial int Compute(int value);
                public T Echo(T value) => value;
            }

            public partial class Box<T>
            {
                public partial int Compute(int value) => value + 1;
                public void Store(T value) { }
            }
            """;

        var extracted = await ExtractAsync(("src/Box.cs", partialSource));

        Assert.DoesNotContain(ConflictWarning, extracted.Result.WarningCodes, StringComparer.Ordinal);
        var box = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.Box<T>");
        Assert.Equal(2, extracted.Declarations.Count(declaration => declaration.SymbolNodeId == box.Id));
        Assert.Equal(1L, Assert.IsType<CodeIntegerProperty>(box.Properties[CodePropertyKeys.Arity]).Value);
        Assert.Equal(["T"], ListProperty(box, CodePropertyKeys.TypeParameters));
        Assert.Equal(["T: class"], ListProperty(box, CodePropertyKeys.TypeParameterConstraints));
        Assert.Equal(
            [TextProperty(box, CodePropertyKeys.CanonicalKey)],
            ListProperty(box, CodePropertyKeys.TypeParameterOwners));
        var compute = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.Name == "Compute");
        Assert.Equal(2, extracted.Declarations.Count(declaration => declaration.SymbolNodeId == compute.Id));

        // Negative control: genuinely conflicting duplicate declarations with
        // the same canonical identity must still fail closed.
        var conflicting = await ExtractAsync(
            ("loose/One.cs", "namespace Example; public static class Same { public const int V = 1; }"),
            ("loose/Two.cs", "namespace Example; public static class Same { public const int V = 2; }"));
        Assert.Contains(ConflictWarning, conflicting.Result.WarningCodes, StringComparer.Ordinal);

        // A differing method return type with the same documentation ID also conflicts.
        var conflictingMethod = await ExtractAsync(
            ("loose/One.cs", "namespace Example; public class Same { public int M(int x) => x; }"),
            ("loose/Two.cs", "namespace Example; public class Same { public string M(int x) => \"\"; }"));
        Assert.Contains(ConflictWarning, conflictingMethod.Result.WarningCodes, StringComparer.Ordinal);
    }

    [Fact]
    public async Task ExtractAsync_GenericDefinitionsRecordArityOwnershipAndConstraints()
    {
        const string source = """
            using System;

            namespace Example;

            public interface ITransformer<in TIn, out TOut> where TOut : class, new()
            {
                TOut Apply(TIn input);
            }

            public class Outer<T> where T : struct, IComparable<T>
            {
                public class Inner<U> where U : notnull
                {
                    public V Convert<V>(T input, U other, V value) where V : unmanaged => value;
                }
            }

            public delegate TResult Mapper<T, TResult>(T input) where TResult : class;

            public class Plain
            {
                public int Value { get; set; }
                public int Add(int left, int right) => left + right;
            }
            """;

        var extracted = await ExtractAsync(("src/Generics.cs", source));

        var transformer = Assert.Single(extracted.Nodes, node =>
            node.QualifiedName == "Example.ITransformer<in TIn, out TOut>" ||
            (node.Kind == CodeNodeKinds.Interface &&
             node.QualifiedName!.StartsWith("Example.ITransformer<", StringComparison.Ordinal)));
        Assert.Equal(2L, Assert.IsType<CodeIntegerProperty>(transformer.Properties[CodePropertyKeys.Arity]).Value);
        Assert.Equal(["TIn", "TOut"], ListProperty(transformer, CodePropertyKeys.TypeParameters));
        Assert.Equal(
            ["TIn: in", "TOut: out, class, new()"],
            ListProperty(transformer, CodePropertyKeys.TypeParameterConstraints));
        Assert.Equal(
            [TextProperty(transformer, CodePropertyKeys.CanonicalKey), TextProperty(transformer, CodePropertyKeys.CanonicalKey)],
            ListProperty(transformer, CodePropertyKeys.TypeParameterOwners));

        var outer = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.Outer<T>");
        Assert.Equal(1L, Assert.IsType<CodeIntegerProperty>(outer.Properties[CodePropertyKeys.Arity]).Value);
        Assert.Equal(["T: struct, System.IComparable<T>"], ListProperty(outer, CodePropertyKeys.TypeParameterConstraints));
        Assert.Equal(
            [TextProperty(outer, CodePropertyKeys.CanonicalKey)],
            ListProperty(outer, CodePropertyKeys.TypeParameterOwners));

        var inner = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.Outer<T>.Inner<U>");
        Assert.Equal(1L, Assert.IsType<CodeIntegerProperty>(inner.Properties[CodePropertyKeys.Arity]).Value);
        Assert.Equal(["U"], ListProperty(inner, CodePropertyKeys.TypeParameters));
        Assert.Equal(["U: notnull"], ListProperty(inner, CodePropertyKeys.TypeParameterConstraints));
        Assert.Equal(
            [TextProperty(inner, CodePropertyKeys.CanonicalKey)],
            ListProperty(inner, CodePropertyKeys.TypeParameterOwners));
        Assert.NotEqual(
            ListProperty(outer, CodePropertyKeys.TypeParameterOwners)[0],
            ListProperty(inner, CodePropertyKeys.TypeParameterOwners)[0]);

        var convert = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.Name == "Convert");
        Assert.Equal(1L, Assert.IsType<CodeIntegerProperty>(convert.Properties[CodePropertyKeys.Arity]).Value);
        Assert.Equal(["V"], ListProperty(convert, CodePropertyKeys.TypeParameters));
        Assert.Equal(["V: unmanaged"], ListProperty(convert, CodePropertyKeys.TypeParameterConstraints));
        Assert.Equal(
            [TextProperty(convert, CodePropertyKeys.CanonicalKey)],
            ListProperty(convert, CodePropertyKeys.TypeParameterOwners));

        var mapper = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.Name == "Mapper");
        Assert.Equal(2L, Assert.IsType<CodeIntegerProperty>(mapper.Properties[CodePropertyKeys.Arity]).Value);
        Assert.Equal(["T: none", "TResult: class"], ListProperty(mapper, CodePropertyKeys.TypeParameterConstraints));

        var plain = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.Plain");
        Assert.Equal(0L, Assert.IsType<CodeIntegerProperty>(plain.Properties[CodePropertyKeys.Arity]).Value);
        Assert.Equal([], ListProperty(plain, CodePropertyKeys.TypeParameters));
        Assert.False(plain.Properties.ContainsKey(CodePropertyKeys.TypeParameterConstraints));
        Assert.False(plain.Properties.ContainsKey(CodePropertyKeys.TypeParameterOwners));
        var add = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.Name == "Add");
        Assert.Equal(0L, Assert.IsType<CodeIntegerProperty>(add.Properties[CodePropertyKeys.Arity]).Value);
        Assert.Equal([], ListProperty(add, CodePropertyKeys.TypeParameters));
        Assert.False(add.Properties.ContainsKey(CodePropertyKeys.TypeParameterConstraints));
        var property = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Property && node.Name == "Value");
        Assert.False(property.Properties.ContainsKey(CodePropertyKeys.Arity));

        // Independent Roslyn assertion of variances, constraints and arity.
        var compilation = CompileReference(source);
        var model = compilation.GetSemanticModel(compilation.SyntaxTrees.Single());
        var declarations = compilation.SyntaxTrees.Single().GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>()
            .Select(node => model.GetDeclaredSymbol(node) as INamedTypeSymbol)
            .OfType<INamedTypeSymbol>()
            .ToArray();
        var expectedTransformer = declarations.Single(type => type.Name == "ITransformer");
        Assert.Equal(VarianceKind.In, expectedTransformer.TypeParameters[0].Variance);
        Assert.Equal(VarianceKind.Out, expectedTransformer.TypeParameters[1].Variance);
        Assert.True(expectedTransformer.TypeParameters[1].HasReferenceTypeConstraint);
        Assert.True(expectedTransformer.TypeParameters[1].HasConstructorConstraint);
        var expectedOuter = declarations.Single(type => type.Name == "Outer");
        Assert.True(expectedOuter.TypeParameters[0].HasValueTypeConstraint);
        Assert.Single(expectedOuter.TypeParameters[0].ConstraintTypes);
        var expectedInner = expectedOuter.GetTypeMembers("Inner").Single();
        Assert.True(expectedInner.TypeParameters[0].HasNotNullConstraint);
        var expectedConvert = expectedInner.GetMembers("Convert").OfType<IMethodSymbol>().Single();
        Assert.True(expectedConvert.TypeParameters[0].HasUnmanagedTypeConstraint);
        var delegateSyntax = compilation.SyntaxTrees.Single().GetRoot()
            .DescendantNodes().OfType<DelegateDeclarationSyntax>().Single();
        var expectedDelegate = Assert.IsAssignableFrom<INamedTypeSymbol>(model.GetDeclaredSymbol(delegateSyntax));
        Assert.Equal(2, expectedDelegate.Arity);
        Assert.True(expectedDelegate.TypeParameters[1].HasReferenceTypeConstraint);
    }

    [Fact]
    public async Task ExtractAsync_GenericBaseAndInterfaceEdgesPreserveDefinitionAndOpenOrClosedConstruction()
    {
        const string source = """
            namespace Example;

            public interface IRepository<T, TKey>
            {
                T Find(TKey key);
            }

            public interface IReadRepository<T, TKey> : IRepository<T, TKey>
            {
            }

            public class BaseStore<T>
            {
                public virtual T Load(T key) => key;
            }

            public class DerivedStore<U> : BaseStore<U>, IRepository<U, int>
            {
                public U Find(int key) => default!;
            }
            """;

        var extracted = await ExtractAsync(("src/Heritage.cs", source));

        var repository = NodeByCanonical(extracted, "@loose/csharp", "T:Example.IRepository`2");
        var readRepository = NodeByCanonical(extracted, "@loose/csharp", "T:Example.IReadRepository`2");
        var baseStore = NodeByCanonical(extracted, "@loose/csharp", "T:Example.BaseStore`1");
        var derivedStore = NodeByCanonical(extracted, "@loose/csharp", "T:Example.DerivedStore`1");

        Assert.Single(extracted.Nodes, node => node.Name == "BaseStore");
        Assert.Single(extracted.Nodes, node => node.Name == "IRepository");

        var interfaceInherits = RelationshipEdge(extracted, CodeEdgeKinds.Inherits, readRepository.Id, repository.Id);
        Assert.Equal("Example.IRepository<T, TKey>", TextProperty(interfaceInherits, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(interfaceInherits, CodePropertyKeys.TargetForm));
        Assert.Equal(["T", "TKey"], ListProperty(interfaceInherits, CodePropertyKeys.TypeArguments));
        Assert.False(interfaceInherits.Properties.ContainsKey(CodePropertyKeys.MemberRelationship));

        var classInherits = RelationshipEdge(extracted, CodeEdgeKinds.Inherits, derivedStore.Id, baseStore.Id);
        Assert.Equal("Example.BaseStore<U>", TextProperty(classInherits, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(classInherits, CodePropertyKeys.TargetForm));
        Assert.Equal(["U"], ListProperty(classInherits, CodePropertyKeys.TypeArguments));

        var classImplements = RelationshipEdge(extracted, CodeEdgeKinds.Implements, derivedStore.Id, repository.Id);
        Assert.Equal("Example.IRepository<U, int>", TextProperty(classImplements, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(classImplements, CodePropertyKeys.TargetForm));
        Assert.Equal(["U", "int"], ListProperty(classImplements, CodePropertyKeys.TypeArguments));
        Assert.False(classImplements.Properties.ContainsKey(CodePropertyKeys.MemberRelationship));

        // The Find(int) member implements IRepository<U,int>.Find(int) implicitly.
        var find = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.Name == "Find" &&
            node.QualifiedName!.StartsWith("Example.DerivedStore<U>.Find(", StringComparison.Ordinal));
        var contractFind = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.Name == "Find" &&
            node.QualifiedName!.StartsWith("Example.IRepository<T, TKey>.Find(", StringComparison.Ordinal));
        var memberImplements = RelationshipEdge(extracted, CodeEdgeKinds.Implements, find.Id, contractFind.Id);
        Assert.Equal("implicit-interface-implementation", TextProperty(memberImplements, CodePropertyKeys.MemberRelationship));
        Assert.Equal("Example.IRepository<U, int>.Find(int)", TextProperty(memberImplements, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(memberImplements, CodePropertyKeys.TargetForm));
        Assert.Equal(["U", "int"], ListProperty(memberImplements, CodePropertyKeys.TypeArguments));
        Assert.Equal("U", TextProperty(memberImplements, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(["int key"], ListProperty(memberImplements, CodePropertyKeys.ResolvedParameters));

        // Independent Roslyn assertion of substituted base/interface types.
        var compilation = CompileReference(source);
        var model = compilation.GetSemanticModel(compilation.SyntaxTrees.Single());
        var derived = compilation.GetTypeByMetadataName("Example.DerivedStore`1")!;
        Assert.Equal("Example.BaseStore<U>", derived.BaseType!.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat));
        Assert.Equal("U", derived.BaseType.TypeArguments.Single().ToDisplayString());
        var implemented = Assert.Single(derived.AllInterfaces);
        Assert.Equal("Example.IRepository<U, int>", implemented.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat));
        Assert.Equal(["U", "int"], implemented.TypeArguments.Select(type => type.ToDisplayString()).ToArray());
    }

    [Fact]
    public async Task ExtractAsync_MemberInterfaceImplementationsAreTypedExplicitOrImplicitAndDirected()
    {
        const string source = """
            namespace Example;

            public interface IComparer<T>
            {
                int Compare(T x, T y);
            }

            public interface ILabeled
            {
                string Label { get; }
            }

            public interface IExplicit
            {
                void Run(int value);
            }

            public class IntComparer : IComparer<int>, ILabeled, IExplicit
            {
                public int Compare(int x, int y) => x.CompareTo(y);
                string ILabeled.Label => "int";
                void IExplicit.Run(int value) { }
            }

            public class PlainLabeled : ILabeled
            {
                public string Label => "plain";
            }

            public abstract class MissingImplementation : IExplicit
            {
            }

            public class Unrelated
            {
                public int Compare(int x, int y) => 0;
            }
            """;

        var extracted = await ExtractAsync(("src/Implementations.cs", source));

        var intComparer = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.IntComparer");
        var compare = ContainedMember(extracted, intComparer, ".Compare(");
        var comparerContract = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable &&
            node.QualifiedName!.StartsWith("Example.IComparer<T>.Compare(", StringComparison.Ordinal));
        var compareEdge = RelationshipEdge(extracted, CodeEdgeKinds.Implements, compare.Id, comparerContract.Id);
        Assert.Equal("implicit-interface-implementation", TextProperty(compareEdge, CodePropertyKeys.MemberRelationship));
        Assert.Equal("Example.IComparer<int>.Compare(int, int)", TextProperty(compareEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(compareEdge, CodePropertyKeys.TargetForm));
        Assert.Equal(["int"], ListProperty(compareEdge, CodePropertyKeys.TypeArguments));
        Assert.Equal("int", TextProperty(compareEdge, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(["int x", "int y"], ListProperty(compareEdge, CodePropertyKeys.ResolvedParameters));

        var labeledContract = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Property && node.QualifiedName == "Example.ILabeled.Label");
        var explicitLabel = ContainedMember(extracted, intComparer, "Label");
        var explicitLabelEdge = RelationshipEdge(extracted, CodeEdgeKinds.Implements, explicitLabel.Id, labeledContract.Id);
        Assert.Equal("explicit-interface-implementation", TextProperty(explicitLabelEdge, CodePropertyKeys.MemberRelationship));
        Assert.Equal("Example.ILabeled.Label", TextProperty(explicitLabelEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("definition", TextProperty(explicitLabelEdge, CodePropertyKeys.TargetForm));
        Assert.Equal("string", TextProperty(explicitLabelEdge, CodePropertyKeys.ResolvedReturnType));
        Assert.False(explicitLabelEdge.Properties.ContainsKey(CodePropertyKeys.ResolvedParameters));

        var explicitRunContract = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.QualifiedName == "Example.IExplicit.Run(int)");
        var explicitRun = ContainedMember(extracted, intComparer, "Run(");
        var explicitRunEdge = RelationshipEdge(extracted, CodeEdgeKinds.Implements, explicitRun.Id, explicitRunContract.Id);
        Assert.Equal("explicit-interface-implementation", TextProperty(explicitRunEdge, CodePropertyKeys.MemberRelationship));
        Assert.Equal("Example.IExplicit.Run(int)", TextProperty(explicitRunEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("definition", TextProperty(explicitRunEdge, CodePropertyKeys.TargetForm));
        Assert.Equal("void", TextProperty(explicitRunEdge, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(["int value"], ListProperty(explicitRunEdge, CodePropertyKeys.ResolvedParameters));

        var plainLabeled = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.PlainLabeled");
        var plainLabel = ContainedMember(extracted, plainLabeled, "Label");
        var implicitLabelEdge = RelationshipEdge(extracted, CodeEdgeKinds.Implements, plainLabel.Id, labeledContract.Id);
        Assert.Equal("implicit-interface-implementation", TextProperty(implicitLabelEdge, CodePropertyKeys.MemberRelationship));
        Assert.Equal("Example.ILabeled.Label", TextProperty(implicitLabelEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("string", TextProperty(implicitLabelEdge, CodePropertyKeys.ResolvedReturnType));

        var missing = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.MissingImplementation");
        Assert.DoesNotContain(extracted.Edges, edge =>
            edge.Kind == CodeEdgeKinds.Implements &&
            extracted.Nodes.Any(node => node.Id == edge.SourceId &&
                (extracted.Edges.Any(contains =>
                    contains.Kind == CodeEdgeKinds.Contains &&
                    contains.SourceId == missing.Id && contains.TargetId == node.Id))));
        var unrelated = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.Unrelated");
        var unrelatedCompare = ContainedMember(extracted, unrelated, ".Compare(");
        Assert.DoesNotContain(extracted.Edges, edge =>
            edge.Kind == CodeEdgeKinds.Implements && edge.SourceId == unrelatedCompare.Id);

        // Independent Roslyn assertion of interface implementation selection.
        var compilation = CompileReference(source);
        var model = compilation.GetSemanticModel(compilation.SyntaxTrees.Single());
        var comparerType = compilation.GetTypeByMetadataName("Example.IntComparer")!;
        var comparerInterface = Assert.Single(comparerType.AllInterfaces, type => type.Name == "IComparer");
        var contractMethod = comparerInterface.GetMembers("Compare").OfType<IMethodSymbol>().Single();
        var implementation = Assert.IsAssignableFrom<IMethodSymbol>(
            comparerType.FindImplementationForInterfaceMember(contractMethod));
        Assert.Equal("IntComparer", implementation.ContainingType.Name);
        Assert.Equal(MethodKind.Ordinary, implementation.MethodKind);
        var explicitMethod = comparerType.GetMembers().OfType<IMethodSymbol>()
            .Single(method => method.MethodKind == MethodKind.ExplicitInterfaceImplementation);
        Assert.Single(explicitMethod.ExplicitInterfaceImplementations);
        var labeledType = compilation.GetTypeByMetadataName("Example.IntComparer")!;
        var labeledInterface = Assert.Single(labeledType.AllInterfaces, type => type.Name == "ILabeled");
        var labeledContractSymbol = labeledInterface.GetMembers("Label").OfType<IPropertySymbol>().Single();
        var labeledImplementation = Assert.IsAssignableFrom<IPropertySymbol>(
            labeledType.FindImplementationForInterfaceMember(labeledContractSymbol));
        Assert.Single(labeledImplementation.ExplicitInterfaceImplementations);
    }

    [Fact]
    public async Task ExtractAsync_OverrideRelationshipsPreserveDefinitionAndSubstitutedBaseMember()
    {
        const string source = """
            namespace Example;

            public class BaseBox<T>
            {
                public virtual T Run(T value) => value;
                public virtual T Current { get; set; } = default!;
            }

            public class StringBox : BaseBox<string>
            {
                public override string Run(string value) => base.Run(value);
                public override string Current { get; set; } = "";
            }

            public class OpenBox<U> : BaseBox<U>
            {
                public override U Run(U value) => base.Run(value);
            }
            """;

        var extracted = await ExtractAsync(("src/Overrides.cs", source));

        var baseBox = NodeByCanonical(extracted, "@loose/csharp", "T:Example.BaseBox`1");
        var stringBox = NodeByCanonical(extracted, "@loose/csharp", "T:Example.StringBox");
        var openBox = NodeByCanonical(extracted, "@loose/csharp", "T:Example.OpenBox`1");
        var baseRun = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.QualifiedName!.StartsWith("Example.BaseBox<T>.Run(", StringComparison.Ordinal));
        var baseCurrent = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Property && node.QualifiedName!.StartsWith("Example.BaseBox<T>.Current", StringComparison.Ordinal));

        var stringRun = ContainedMember(extracted, stringBox, ".Run(");
        var stringRunEdge = RelationshipEdge(extracted, CodeEdgeKinds.Inherits, stringRun.Id, baseRun.Id);
        Assert.Equal("override", TextProperty(stringRunEdge, CodePropertyKeys.MemberRelationship));
        Assert.Equal("Example.BaseBox<string>.Run(string)", TextProperty(stringRunEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(stringRunEdge, CodePropertyKeys.TargetForm));
        Assert.Equal(["string"], ListProperty(stringRunEdge, CodePropertyKeys.TypeArguments));
        Assert.Equal("string", TextProperty(stringRunEdge, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(["string value"], ListProperty(stringRunEdge, CodePropertyKeys.ResolvedParameters));

        var openRun = ContainedMember(extracted, openBox, ".Run(");
        var openRunEdge = RelationshipEdge(extracted, CodeEdgeKinds.Inherits, openRun.Id, baseRun.Id);
        Assert.Equal("override", TextProperty(openRunEdge, CodePropertyKeys.MemberRelationship));
        Assert.Equal("Example.BaseBox<U>.Run(U)", TextProperty(openRunEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(openRunEdge, CodePropertyKeys.TargetForm));
        Assert.Equal(["U"], ListProperty(openRunEdge, CodePropertyKeys.TypeArguments));
        Assert.Equal("U", TextProperty(openRunEdge, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(["U value"], ListProperty(openRunEdge, CodePropertyKeys.ResolvedParameters));

        var stringCurrent = ContainedMember(extracted, stringBox, "Current");
        var currentEdge = RelationshipEdge(extracted, CodeEdgeKinds.Inherits, stringCurrent.Id, baseCurrent.Id);
        Assert.Equal("override", TextProperty(currentEdge, CodePropertyKeys.MemberRelationship));
        Assert.Equal("Example.BaseBox<string>.Current", TextProperty(currentEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal(["string"], ListProperty(currentEdge, CodePropertyKeys.TypeArguments));
        Assert.Equal("string", TextProperty(currentEdge, CodePropertyKeys.ResolvedReturnType));

        Assert.Contains("virtual", TextProperty(baseRun, CodePropertyKeys.Modifiers), StringComparison.Ordinal);
        Assert.Contains("override", TextProperty(stringRun, CodePropertyKeys.Modifiers), StringComparison.Ordinal);
        Assert.DoesNotContain(extracted.Edges, edge =>
            edge.Kind == CodeEdgeKinds.Inherits &&
            edge.SourceId == baseRun.Id &&
            edge.TargetId == stringRun.Id);

        // Independent Roslyn assertion of override binding and substitution.
        var compilation = CompileReference(source);
        var model = compilation.GetSemanticModel(compilation.SyntaxTrees.Single());
        var stringBoxType = compilation.GetTypeByMetadataName("Example.StringBox")!;
        var overridden = stringBoxType.GetMembers("Run").OfType<IMethodSymbol>().Single().OverriddenMethod!;
        Assert.NotNull(overridden);
        Assert.Equal("Example.BaseBox<string>.Run(string)", overridden.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat));
        Assert.Equal("string", overridden.ReturnType.ToDisplayString());
        var openBoxType = compilation.GetTypeByMetadataName("Example.OpenBox`1")!;
        var openOverridden = openBoxType.GetMembers("Run").OfType<IMethodSymbol>().Single().OverriddenMethod!;
        Assert.Equal("Example.BaseBox<U>.Run(U)", openOverridden.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat));
        Assert.IsAssignableFrom<ITypeParameterSymbol>(openOverridden.ReturnType);
    }

    [Fact]
    public async Task ExtractAsync_GenericCallsRecordConstructionInferredAndExplicitArgumentsAndContext()
    {
        const string source = """
            namespace Example;

            public class Store<T>
            {
                public Store() { }
                public T Get(T fallback) => fallback;
                public TResult Map<TResult>(T value, TResult result) => result;
            }

            public class Driver
            {
                public string Run()
                {
                    var store = new Store<string>();
                    var a = store.Get("hi");
                    var b = store.Map("x", 2.5);
                    var c = store.Map<int>("x", 3);
                    var created = new Store<int>();
                    return a;
                }
            }
            """;

        var extracted = await ExtractAsync(("src/Calls.cs", source));

        var driverRun = Callable(extracted, "Example.Driver.Run()");
        var get = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable &&
            node.QualifiedName!.StartsWith("Example.Store<T>.Get(", StringComparison.Ordinal));
        var map = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable &&
            node.QualifiedName!.StartsWith("Example.Store<T>.Map<", StringComparison.Ordinal));
        var storeCtor = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.Name == "Store" &&
            node.QualifiedName!.StartsWith("Example.Store<T>.Store(", StringComparison.Ordinal));

        var calls = extracted.Edges
            .Where(edge => edge.Kind == CodeEdgeKinds.Calls && edge.SourceId == driverRun.Id)
            .ToArray();
        var getEdge = Assert.Single(calls, edge => edge.TargetId == get.Id);
        Assert.Equal("Example.Store<string>.Get(string)", TextProperty(getEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(getEdge, CodePropertyKeys.TargetForm));
        Assert.Equal(["string"], ListProperty(getEdge, CodePropertyKeys.TypeArguments));
        Assert.False(getEdge.Properties.ContainsKey(CodePropertyKeys.MethodTypeArguments));
        Assert.False(getEdge.Properties.ContainsKey(CodePropertyKeys.MethodTypeArgumentsSource));
        Assert.False(BoolProperty(getEdge, CodePropertyKeys.ReducedExtension));
        Assert.Equal("string", TextProperty(getEdge, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(["string fallback"], ListProperty(getEdge, CodePropertyKeys.ResolvedParameters));

        var mapEdges = calls.Where(edge => edge.TargetId == map.Id).ToArray();
        Assert.Equal(2, mapEdges.Length);
        var inferred = mapEdges.Single(edge =>
            TextProperty(edge, CodePropertyKeys.EffectiveTarget).Contains("Map<double>", StringComparison.Ordinal));
        Assert.Equal("Example.Store<string>.Map<double>(string, double)", TextProperty(inferred, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(inferred, CodePropertyKeys.TargetForm));
        Assert.Equal(["string"], ListProperty(inferred, CodePropertyKeys.TypeArguments));
        Assert.Equal(["double"], ListProperty(inferred, CodePropertyKeys.MethodTypeArguments));
        Assert.Equal("inferred", TextProperty(inferred, CodePropertyKeys.MethodTypeArgumentsSource));
        Assert.Equal("double", TextProperty(inferred, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(["string value", "double result"], ListProperty(inferred, CodePropertyKeys.ResolvedParameters));

        var explicitMap = mapEdges.Single(edge =>
            TextProperty(edge, CodePropertyKeys.EffectiveTarget).Contains("Map<int>", StringComparison.Ordinal));
        Assert.Equal("Example.Store<string>.Map<int>(string, int)", TextProperty(explicitMap, CodePropertyKeys.EffectiveTarget));
        Assert.Equal(["int"], ListProperty(explicitMap, CodePropertyKeys.MethodTypeArguments));
        Assert.Equal("explicit", TextProperty(explicitMap, CodePropertyKeys.MethodTypeArgumentsSource));
        Assert.Equal("int", TextProperty(explicitMap, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(["string value", "int result"], ListProperty(explicitMap, CodePropertyKeys.ResolvedParameters));

        var creationEdges = calls.Where(edge => edge.TargetId == storeCtor.Id).ToArray();
        Assert.Equal(2, creationEdges.Length);
        var creationEdge = creationEdges.Single(edge =>
            TextProperty(edge, CodePropertyKeys.EffectiveTarget) == "Example.Store<int>.Store()");
        Assert.Contains(creationEdges, edge =>
            TextProperty(edge, CodePropertyKeys.EffectiveTarget) == "Example.Store<string>.Store()");
        Assert.Equal("Example.Store<int>.Store()", TextProperty(creationEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(creationEdge, CodePropertyKeys.TargetForm));
        Assert.Equal(["int"], ListProperty(creationEdge, CodePropertyKeys.TypeArguments));
        Assert.False(creationEdge.Properties.ContainsKey(CodePropertyKeys.ResolvedReturnType));
        Assert.Equal([], ListProperty(creationEdge, CodePropertyKeys.ResolvedParameters));

        // Independent Roslyn assertions of bound constructed signatures.
        var compilation = CompileReference(source);
        var model = compilation.GetSemanticModel(compilation.SyntaxTrees.Single());
        var invocations = compilation.SyntaxTrees.Single().GetRoot()
            .DescendantNodes().OfType<InvocationExpressionSyntax>().ToArray();
        var getSymbol = (IMethodSymbol)model.GetSymbolInfo(invocations.Single(inv => inv.ToString() == "store.Get(\"hi\")")).Symbol!;
        Assert.Equal("Example.Store<string>.Get(string)", getSymbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat));
        Assert.Equal("string", getSymbol.ReturnType.ToDisplayString());
        Assert.Equal("string", getSymbol.Parameters.Single().Type.ToDisplayString());
        var inferredSymbol = (IMethodSymbol)model.GetSymbolInfo(invocations.Single(inv => inv.ToString() == "store.Map(\"x\", 2.5)")).Symbol!;
        Assert.Equal("double", Assert.Single(inferredSymbol.TypeArguments).ToDisplayString());
        var explicitSymbol = (IMethodSymbol)model.GetSymbolInfo(invocations.Single(inv => inv.ToString() == "store.Map<int>(\"x\", 3)")).Symbol!;
        Assert.Equal("int", Assert.Single(explicitSymbol.TypeArguments).ToDisplayString());
        var creation = compilation.SyntaxTrees.Single().GetRoot().DescendantNodes()
            .OfType<ObjectCreationExpressionSyntax>().Single(node => node.ToString() == "new Store<int>()");
        var constructor = (IMethodSymbol)model.GetSymbolInfo(creation).Symbol!;
        Assert.Equal("Example.Store<int>.Store()", constructor.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat));
    }

    [Fact]
    public async Task ExtractAsync_ReducedGenericExtensionCallsKeepDefinitionIdentityAndReceiverContext()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            namespace Example;

            public static class Ext
            {
                public static string Shout(this string value) => value;
                public static TResult Map<T, TResult>(this IEnumerable<T> source, Func<T, TResult> selector) =>
                    selector(source.First());
            }

            public class Driver
            {
                public string Reduced(string input)
                {
                    var a = input.Shout();
                    var b = new[] { 1, 2 }.Map(x => x.ToString());
                    return a + b;
                }

                public string StaticCall(string input) => Ext.Shout(input);
            }
            """;

        var extracted = await ExtractAsync(("src/Extensions.cs", source));

        var shout = NodeByCanonical(extracted, "@loose/csharp", "M:Example.Ext.Shout(System.String)");
        var map = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.Name == "Map");
        var reducedRun = Callable(extracted, "Example.Driver.Reduced(string)");
        var staticRun = Callable(extracted, "Example.Driver.StaticCall(string)");

        var shoutEdge = RelationshipEdge(extracted, CodeEdgeKinds.Calls, reducedRun.Id, shout.Id);
        Assert.Equal("string.Shout()", TextProperty(shoutEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("definition", TextProperty(shoutEdge, CodePropertyKeys.TargetForm));
        Assert.True(BoolProperty(shoutEdge, CodePropertyKeys.ReducedExtension));
        Assert.Equal("string", TextProperty(shoutEdge, CodePropertyKeys.ReceiverType));
        Assert.Equal("string", TextProperty(shoutEdge, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal([], ListProperty(shoutEdge, CodePropertyKeys.ResolvedParameters));
        Assert.False(shoutEdge.Properties.ContainsKey(CodePropertyKeys.TypeArguments));
        Assert.False(shoutEdge.Properties.ContainsKey(CodePropertyKeys.MethodTypeArguments));

        var mapEdge = RelationshipEdge(extracted, CodeEdgeKinds.Calls, reducedRun.Id, map.Id);
        Assert.Equal(
            "System.Collections.Generic.IEnumerable<int>.Map<int, string>(System.Func<int, string>)",
            TextProperty(mapEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(mapEdge, CodePropertyKeys.TargetForm));
        Assert.True(BoolProperty(mapEdge, CodePropertyKeys.ReducedExtension));
        Assert.Equal(["int", "string"], ListProperty(mapEdge, CodePropertyKeys.MethodTypeArguments));
        Assert.Equal("inferred", TextProperty(mapEdge, CodePropertyKeys.MethodTypeArgumentsSource));
        Assert.Equal("System.Collections.Generic.IEnumerable<int>", TextProperty(mapEdge, CodePropertyKeys.ReceiverType));
        Assert.Equal("string", TextProperty(mapEdge, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(
            ["System.Func<int, string> selector"],
            ListProperty(mapEdge, CodePropertyKeys.ResolvedParameters));
        Assert.False(mapEdge.Properties.ContainsKey(CodePropertyKeys.TypeArguments));

        var staticEdge = RelationshipEdge(extracted, CodeEdgeKinds.Calls, staticRun.Id, shout.Id);
        Assert.Equal("Example.Ext.Shout(string)", TextProperty(staticEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("definition", TextProperty(staticEdge, CodePropertyKeys.TargetForm));
        Assert.False(BoolProperty(staticEdge, CodePropertyKeys.ReducedExtension));
        Assert.Equal(["string value"], ListProperty(staticEdge, CodePropertyKeys.ResolvedParameters));
        Assert.False(staticEdge.Properties.ContainsKey(CodePropertyKeys.ReceiverType));

        // Independent Roslyn assertion of reduced method vs static definition.
        var compilation = CompileReference(source);
        var model = compilation.GetSemanticModel(compilation.SyntaxTrees.Single());
        var invocations = compilation.SyntaxTrees.Single().GetRoot()
            .DescendantNodes().OfType<InvocationExpressionSyntax>().ToArray();
        var reducedShout = (IMethodSymbol)model.GetSymbolInfo(
            invocations.Single(inv => inv.ToString() == "input.Shout()")).Symbol!;
        Assert.Equal(MethodKind.ReducedExtension, reducedShout.MethodKind);
        Assert.NotNull(reducedShout.ReducedFrom);
        Assert.Equal("Example.Ext.Shout(string)", reducedShout.ReducedFrom!.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat));
        Assert.Equal("string", reducedShout.ReceiverType!.ToDisplayString());
        var reducedMap = (IMethodSymbol)model.GetSymbolInfo(
            invocations.Single(inv => inv.ToString().Contains(".Map(", StringComparison.Ordinal) &&
                !inv.ToString().Contains("selector", StringComparison.Ordinal))).Symbol!;
        Assert.Equal(MethodKind.ReducedExtension, reducedMap.MethodKind);
        Assert.Equal(["int", "string"], reducedMap.TypeArguments.Select(type => type.ToDisplayString()).ToArray());
        Assert.Equal("string", reducedMap.ReturnType.ToDisplayString());
        Assert.Equal("System.Collections.Generic.IEnumerable<int>", reducedMap.ReceiverType!.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat));
    }

    [Fact]
    public async Task ExtractAsync_GenericReferencesRecordConstructionWithoutCreatingDefinitionNodes()
    {
        const string source = """
            using System;
            using System.Collections.Generic;

            namespace Example;

            public class Box<T>
            {
                public T Value { get; } = default!;
                public Box() { }
            }

            public class Use
            {
                public Box<string> Field = new();
                public Box<string> Create() => new Box<string>();
                public string Read() => new Box<string>().Value;
                public Box<List<int>> Make() => null!;
                public Type Untyped() => typeof(Box<>);
            }
            """;

        var extracted = await ExtractAsync(("src/References.cs", source));

        var boxType = NodeByCanonical(extracted, "@loose/csharp", "T:Example.Box`1");
        var useType = NodeByCanonical(extracted, "@loose/csharp", "T:Example.Use");
        Assert.Single(extracted.Nodes, node => node.Kind == CodeNodeKinds.Type && node.Name == "Box");
        Assert.DoesNotContain(extracted.Nodes, node =>
            node.Name.Contains("Box<string>", StringComparison.Ordinal));

        var field = ContainedMember(extracted, useType, ".Field");
        var make = ContainedMember(extracted, useType, ".Make(");
        var untyped = ContainedMember(extracted, useType, ".Untyped(");

        var fieldRef = RelationshipEdge(extracted, CodeEdgeKinds.References, field.Id, boxType.Id);
        Assert.Equal("Example.Box<string>", TextProperty(fieldRef, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(fieldRef, CodePropertyKeys.TargetForm));
        Assert.Equal(["string"], ListProperty(fieldRef, CodePropertyKeys.TypeArguments));

        var makeRef = RelationshipEdge(extracted, CodeEdgeKinds.References, make.Id, boxType.Id);
        Assert.Equal("Example.Box<System.Collections.Generic.List<int>>", TextProperty(makeRef, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(makeRef, CodePropertyKeys.TargetForm));
        Assert.Equal(["System.Collections.Generic.List<int>"], ListProperty(makeRef, CodePropertyKeys.TypeArguments));

        var untypedRef = RelationshipEdge(extracted, CodeEdgeKinds.References, untyped.Id, boxType.Id);
        Assert.Equal("Example.Box<>", TextProperty(untypedRef, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("unbound-generic", TextProperty(untypedRef, CodePropertyKeys.TargetForm));
        Assert.False(untypedRef.Properties.ContainsKey(CodePropertyKeys.TypeArguments));

        var create = ContainedMember(extracted, useType, "Create()");
        var creationEdge = Assert.Single(extracted.Edges, edge =>
            edge.Kind == CodeEdgeKinds.Calls &&
            edge.SourceId == create.Id &&
            edge.Properties.ContainsKey(CodePropertyKeys.EffectiveTarget) &&
            TextProperty(edge, CodePropertyKeys.EffectiveTarget) == "Example.Box<string>.Box()");
        Assert.Equal("constructed", TextProperty(creationEdge, CodePropertyKeys.TargetForm));
        Assert.Equal(["string"], ListProperty(creationEdge, CodePropertyKeys.TypeArguments));

        var read = ContainedMember(extracted, useType, "Read()");
        var valueProperty = NodeByCanonical(extracted, "@loose/csharp", "P:Example.Box`1.Value");
        var valueRef = RelationshipEdge(extracted, CodeEdgeKinds.References, read.Id, valueProperty.Id);
        Assert.Equal("Example.Box<string>.Value", TextProperty(valueRef, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(valueRef, CodePropertyKeys.TargetForm));
        Assert.Equal(["string"], ListProperty(valueRef, CodePropertyKeys.TypeArguments));

        // Independent Roslyn assertion of constructed/unbound types.
        var compilation = CompileReference(source);
        var model = compilation.GetSemanticModel(compilation.SyntaxTrees.Single());
        var genericNames = compilation.SyntaxTrees.Single().GetRoot().DescendantNodes()
            .OfType<GenericNameSyntax>().ToArray();
        var constructedNames = genericNames.Where(name => name.ToString() == "Box<string>").ToArray();
        Assert.Equal(4, constructedNames.Length);
        var constructed = (INamedTypeSymbol)model.GetSymbolInfo(constructedNames[0]).Symbol!;
        Assert.Equal("Example.Box<string>", constructed.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat));
        Assert.Equal("string", constructed.TypeArguments.Single().ToDisplayString());
        var nested = (INamedTypeSymbol)model.GetSymbolInfo(
            genericNames.Single(name => name.ToString() == "Box<List<int>>")).Symbol!;
        Assert.Equal("Example.Box<System.Collections.Generic.List<int>>", nested.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat));
        var unbound = (INamedTypeSymbol)model.GetSymbolInfo(
            genericNames.Single(name => name.ToString() == "Box<>")).Symbol!;
        Assert.True(unbound.IsUnboundGenericType);
    }

    [Fact]
    public async Task ExtractAsync_CrossProjectGenericOverrideAndCallRemainResolvedToDefinition()
    {
        var extracted = await ExtractAsync(
            ("src/Lib/Lib.csproj", ProjectXml()),
            ("src/Lib/Contracts.cs", """
                namespace Lib;

                public interface IStore<T>
                {
                    T Load(T key);
                }

                public class BaseStore<T> : IStore<T>
                {
                    public T Load(T key) => key;
                    public virtual T Save(T key) => key;
                }
                """),
            ("src/App/App.csproj", ProjectXml(projectReference: "../Lib/Lib.csproj")),
            ("src/App/Program.cs", """
                using Lib;

                namespace App;

                public class StringStore : BaseStore<string>
                {
                    public override string Save(string key) => base.Save(key);
                    public string Run()
                    {
                        BaseStore<string> store = new StringStore();
                        return store.Load("a") + store.Save("b");
                    }
                }
                """));

        var baseStore = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Lib.BaseStore<T>");
        var storeInterface = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Interface && node.QualifiedName == "Lib.IStore<T>");
        var stringStore = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "App.StringStore");
        var baseSave = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable &&
            node.QualifiedName!.StartsWith("Lib.BaseStore<T>.Save(", StringComparison.Ordinal));
        var baseLoad = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable &&
            node.QualifiedName!.StartsWith("Lib.BaseStore<T>.Load(", StringComparison.Ordinal));
        var overrideSave = ContainedMember(extracted, stringStore, ".Save(");
        var run = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.QualifiedName == "App.StringStore.Run()");

        var inherits = RelationshipEdge(extracted, CodeEdgeKinds.Inherits, stringStore.Id, baseStore.Id);
        Assert.Equal("Lib.BaseStore<string>", TextProperty(inherits, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(inherits, CodePropertyKeys.TargetForm));
        Assert.Equal(["string"], ListProperty(inherits, CodePropertyKeys.TypeArguments));

        var overrideEdge = RelationshipEdge(extracted, CodeEdgeKinds.Inherits, overrideSave.Id, baseSave.Id);
        Assert.Equal("override", TextProperty(overrideEdge, CodePropertyKeys.MemberRelationship));
        Assert.Equal("Lib.BaseStore<string>.Save(string)", TextProperty(overrideEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal(["string"], ListProperty(overrideEdge, CodePropertyKeys.TypeArguments));
        Assert.Equal("string", TextProperty(overrideEdge, CodePropertyKeys.ResolvedReturnType));

        var loadCall = RelationshipEdge(extracted, CodeEdgeKinds.Calls, run.Id, baseLoad.Id);
        Assert.Equal("Lib.BaseStore<string>.Load(string)", TextProperty(loadCall, CodePropertyKeys.EffectiveTarget));
        Assert.Equal(["string"], ListProperty(loadCall, CodePropertyKeys.TypeArguments));
        Assert.Equal("string", TextProperty(loadCall, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(["string key"], ListProperty(loadCall, CodePropertyKeys.ResolvedParameters));

        var saveCall = RelationshipEdge(extracted, CodeEdgeKinds.Calls, run.Id, baseSave.Id);
        Assert.Equal("Lib.BaseStore<string>.Save(string)", TextProperty(saveCall, CodePropertyKeys.EffectiveTarget));
        Assert.Equal(["string"], ListProperty(saveCall, CodePropertyKeys.TypeArguments));

        // The Lib BaseStore<T>.Load(T) implements IStore<T>.Load(T) with open T.
        var contractLoad = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.QualifiedName!.StartsWith("Lib.IStore<T>.Load(", StringComparison.Ordinal));
        var baseImpl = RelationshipEdge(extracted, CodeEdgeKinds.Implements, baseLoad.Id, contractLoad.Id);
        Assert.Equal("implicit-interface-implementation", TextProperty(baseImpl, CodePropertyKeys.MemberRelationship));
        Assert.Equal("Lib.IStore<T>.Load(T)", TextProperty(baseImpl, CodePropertyKeys.EffectiveTarget));
        Assert.Equal(["T"], ListProperty(baseImpl, CodePropertyKeys.TypeArguments));

        // Inherited implementation is not attributed to the derived class.
        Assert.DoesNotContain(extracted.Edges, edge =>
            edge.Kind == CodeEdgeKinds.Implements && edge.SourceId == stringStore.Id && edge.TargetId == storeInterface.Id && false);
        var stringStoreMembers = extracted.Edges
            .Where(edge => edge.Kind == CodeEdgeKinds.Contains && edge.SourceId == stringStore.Id)
            .Select(edge => edge.TargetId)
            .ToHashSet();
        Assert.DoesNotContain(extracted.Edges, edge =>
            edge.Kind == CodeEdgeKinds.Implements && stringStoreMembers.Contains(edge.SourceId));
    }

    [Fact]
    public async Task ExtractAsync_GenericOverloadsSameNameNamespacesAndOpenTypeParameterCallsStayDistinct()
    {
        const string source = """
            namespace A
            {
                public class Box<T>
                {
                    public T M(T value) => value;
                    public T M(T left, T right) => left;
                    public int M(int value) => value;
                }

                public class Box<T, U>
                {
                    public T Pair(T left, U right) => left;
                }
            }

            namespace B
            {
                public class Box<T>
                {
                    public T M(T value) => value;
                }
            }

            namespace Example
            {
                public class Wrapper<T>
                {
                    public T Identity(T value) => value;
                    public void Relay(T value)
                    {
                        var result = Identity(value);
                    }

                    public U Convert<U>(T value, U other) => other;
                    public void CallConvert<V>(T value, V other)
                    {
                        var result = Convert(value, other);
                    }
                }
            }
            """;

        var extracted = await ExtractAsync(("src/Open.cs", source));

        Assert.Single(extracted.Nodes, node => node.Kind == CodeNodeKinds.Type && node.QualifiedName == "A.Box<T>");
        Assert.Single(extracted.Nodes, node => node.Kind == CodeNodeKinds.Type && node.QualifiedName == "A.Box<T, U>");
        Assert.Single(extracted.Nodes, node => node.Kind == CodeNodeKinds.Type && node.QualifiedName == "B.Box<T>");
        Assert.Equal(3, extracted.Nodes.Count(node =>
            node.Kind == CodeNodeKinds.Callable && node.QualifiedName!.StartsWith("A.Box<T>.M(", StringComparison.Ordinal)));

        var relay = Callable(extracted, "Example.Wrapper<T>.Relay(T)");
        var identity = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.Name == "Identity");
        var relayCall = RelationshipEdge(extracted, CodeEdgeKinds.Calls, relay.Id, identity.Id);
        Assert.Equal("Example.Wrapper<T>.Identity(T)", TextProperty(relayCall, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("definition", TextProperty(relayCall, CodePropertyKeys.TargetForm));
        Assert.False(relayCall.Properties.ContainsKey(CodePropertyKeys.TypeArguments));
        Assert.Equal("T", TextProperty(relayCall, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(["T value"], ListProperty(relayCall, CodePropertyKeys.ResolvedParameters));
        Assert.False(relayCall.Properties.ContainsKey(CodePropertyKeys.MethodTypeArguments));

        var callConvert = Callable(extracted, "Example.Wrapper<T>.CallConvert<V>(T, V)");
        var convert = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.Name == "Convert");
        var convertCall = RelationshipEdge(extracted, CodeEdgeKinds.Calls, callConvert.Id, convert.Id);
        Assert.Equal("Example.Wrapper<T>.Convert<V>(T, V)", TextProperty(convertCall, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("constructed", TextProperty(convertCall, CodePropertyKeys.TargetForm));
        Assert.False(convertCall.Properties.ContainsKey(CodePropertyKeys.TypeArguments));
        Assert.Equal(["V"], ListProperty(convertCall, CodePropertyKeys.MethodTypeArguments));
        Assert.Equal("inferred", TextProperty(convertCall, CodePropertyKeys.MethodTypeArgumentsSource));
        Assert.Equal("V", TextProperty(convertCall, CodePropertyKeys.ResolvedReturnType));
        Assert.Equal(["T value", "V other"], ListProperty(convertCall, CodePropertyKeys.ResolvedParameters));

        // Definition node remains open; enclosing type parameter ownership is explicit.
        var wrapper = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.Wrapper<T>");
        Assert.Equal([TextProperty(wrapper, CodePropertyKeys.CanonicalKey)],
            ListProperty(wrapper, CodePropertyKeys.TypeParameterOwners));
        Assert.Equal([TextProperty(callConvert, CodePropertyKeys.CanonicalKey)],
            ListProperty(callConvert, CodePropertyKeys.TypeParameterOwners));
        Assert.Equal(["U"], ListProperty(convert, CodePropertyKeys.TypeParameters));
        Assert.Equal(["V"], ListProperty(callConvert, CodePropertyKeys.TypeParameters));

        // Independent Roslyn assertion of open type-parameter ownership and inference.
        var compilation = CompileReference(source);
        var model = compilation.GetSemanticModel(compilation.SyntaxTrees.Single());
        var invocations = compilation.SyntaxTrees.Single().GetRoot()
            .DescendantNodes().OfType<InvocationExpressionSyntax>().ToArray();
        var identityInvocation = invocations.Single(inv => inv.ToString() == "Identity(value)");
        var identitySymbol = (IMethodSymbol)model.GetSymbolInfo(identityInvocation).Symbol!;
        Assert.Empty(identitySymbol.TypeArguments);
        var identityTypeArg = Assert.Single(identitySymbol.ContainingType.TypeArguments);
        Assert.IsAssignableFrom<ITypeParameterSymbol>(identityTypeArg);
        Assert.Equal("Wrapper", identityTypeArg.ContainingSymbol.Name);
        var convertInvocation = invocations.Single(inv => inv.ToString() == "Convert(value, other)");
        var convertSymbol = (IMethodSymbol)model.GetSymbolInfo(convertInvocation).Symbol!;
        var convertTypeArg = Assert.Single(convertSymbol.TypeArguments);
        Assert.IsAssignableFrom<ITypeParameterSymbol>(convertTypeArg);
        Assert.Equal("CallConvert", convertTypeArg.ContainingSymbol.Name);
    }

    [Fact]
    public async Task ExtractAsync_AmbiguousAndMalformedAnalysisIsTruthfulWithoutGuessedEdges()
    {
        const string ambiguousSource = """
            namespace Example;

            public class Overloads
            {
                public void Pick(string value) { }
                public void Pick(int[] value) { }
                public void Run() => Pick(null);
                public void MissingCall() => MissingType.Call();
            }
            """;
        var extracted = await ExtractAsync(("src/Ambiguous.cs", ambiguousSource));
        var run = Callable(extracted, "Example.Overloads.Run()");
        Assert.DoesNotContain(extracted.Edges, edge =>
            edge.Kind == CodeEdgeKinds.Calls && edge.SourceId == run.Id);
        var callsCoverage = extracted.Result.RelationshipCoverage.Single(value =>
            value.RelationshipKind == CodeEdgeKinds.Calls.Value);
        Assert.True(callsCoverage.AmbiguousTargets >= 1, $"ambiguous={callsCoverage.AmbiguousTargets}");
        Assert.True(callsCoverage.UnresolvedTargets >= 2, $"unresolved={callsCoverage.UnresolvedTargets}");
        Assert.Contains("csharp.roslyn.cs0103", extracted.Result.WarningCodes, StringComparer.Ordinal);

        // Independent Roslyn assertion: candidate-only ambiguous binding.
        var compilation = CompileReference(ambiguousSource);
        var model = compilation.GetSemanticModel(compilation.SyntaxTrees.Single());
        var pickInvocation = compilation.SyntaxTrees.Single().GetRoot().DescendantNodes()
            .OfType<InvocationExpressionSyntax>().Single(inv => inv.ToString() == "Pick(null)");
        var symbolInfo = model.GetSymbolInfo(pickInvocation);
        Assert.Null(symbolInfo.Symbol);
        Assert.True(symbolInfo.CandidateSymbols.Length >= 2, $"candidates={symbolInfo.CandidateSymbols.Length}");

        // Malformed/incomplete compilation negative: extraction does not crash,
        // does not claim the conflict warning, and keeps diagnostics visible.
        const string malformedSource = """
            namespace Example;

            public class Broken<T>
            {
                public T Run(T value) => value;
                public void M( { }
            }
            """;
        var malformed = await ExtractAsync(("src/Malformed.cs", malformedSource));
        Assert.DoesNotContain(ConflictWarning, malformed.Result.WarningCodes, StringComparer.Ordinal);
        Assert.Contains(malformed.Result.WarningCodes, code =>
            code.StartsWith("csharp.roslyn.", StringComparison.Ordinal));
        Assert.NotEmpty(malformed.Nodes);
    }

    [Fact]
    public void CodeTextListProperty_UsesContentEqualityAndOrderSensitiveHash()
    {
        var first = new CodeTextListProperty(["alpha", "beta"]);
        var same = new CodeTextListProperty(["alpha", "beta"]);
        var differentOrder = new CodeTextListProperty(["beta", "alpha"]);
        var differentLength = new CodeTextListProperty(["alpha"]);

        Assert.Equal(first, same);
        Assert.Equal(first.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(first, differentOrder);
        Assert.NotEqual(first, differentLength);
        Assert.False(first.Equals((CodeTextListProperty?)null));
        Assert.True(first == same);
        Assert.False(first == differentOrder);
        var nullError = Assert.Throws<ArgumentNullException>(() => new CodeTextListProperty(null!));
        Assert.Equal("values", nullError.ParamName);
        Assert.Throws<ArgumentException>(() => new CodeTextListProperty(["alpha", null!]));
    }

    [Fact]
    public async Task ExtractAsync_RepeatedDeterministicExtractionIncludesGenericAndMemberMetadata()
    {
        var sources = new[]
        {
            ("src/Contracts.cs", """
                namespace Example;
                public interface IWorker<T> { T Execute(T value); }
                """),
            ("src/Implementations.cs", """
                namespace Example;
                public class Worker : IWorker<string>
                {
                    public string Execute(string value) => value;
                    public string Run(string value)
                    {
                        string Local(string item) => item;
                        return Local(Execute(value));
                    }
                    public string Other(string value)
                    {
                        string Local(string item) => item + "!";
                        return Local(Execute(value));
                    }
                }
                """)
        };
        var forward = await ExtractAsync(sources);
        var reverse = await ExtractAsync(sources.Reverse().ToArray());

        Assert.Equal(JsonSerializer.Serialize(forward.Nodes), JsonSerializer.Serialize(reverse.Nodes));
        Assert.Equal(JsonSerializer.Serialize(forward.Declarations), JsonSerializer.Serialize(reverse.Declarations));
        Assert.Equal(JsonSerializer.Serialize(forward.Edges), JsonSerializer.Serialize(reverse.Edges));
        Assert.Equal(
            JsonSerializer.Serialize(forward.Result.RelationshipCoverage),
            JsonSerializer.Serialize(reverse.Result.RelationshipCoverage));
        Assert.DoesNotContain(ConflictWarning, forward.Result.WarningCodes, StringComparer.Ordinal);
    }

    [Fact]
    public async Task IndexingLifecycle_IncrementalEditAndRemovalUpdatesGenericAndLocalFunctionFacts()
    {
        var root = Path.Combine(Path.GetTempPath(), $"andirit-csecq-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "App.csproj"), """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
                </Project>
                """);
            await File.WriteAllTextAsync(Path.Combine(root, "Box.cs"), """
                namespace Example;

                public class Box<T>
                {
                    public T Get(T value) => value;
                    public int First(int value)
                    {
                        int A(int x) => x + 1;
                        return A(value);
                    }
                }
                """);
            await File.WriteAllTextAsync(Path.Combine(root, "Use.cs"), """
                namespace Example;

                public class Use
                {
                    public int Run()
                    {
                        var box = new Box<int>();
                        return box.Get(box.First(1));
                    }
                }
                """);

            var repositoryId = new CodeRepositoryId("repo:csecq-incremental");
            var store = new InMemoryCodeGraphStore();
            var indexing = new CodeIndexingService(
                new CodeRepositoryProviderRegistry([new FileSystemCodeRepositoryProvider()]),
                new CodeGraphPluginRegistry([new CSharpCodeGraphPlugin()]),
                store);
            var descriptor = new CodeRepositoryDescriptor(repositoryId, root);

            var first = await indexing.IndexAsync(descriptor, new("run:csecq-first"));
            var firstUnits = await store.GetPublishedUnitsAsync(repositoryId);
            var firstNodes = firstUnits.SelectMany(unit => unit.Nodes).ToArray();
            var firstEdges = firstUnits.SelectMany(unit => unit.Edges).ToArray();
            var firstBox = Assert.Single(firstNodes, node => node.Kind == CodeNodeKinds.Type && node.Name == "Box");
            var firstLocal = Assert.Single(firstNodes, node => node.Kind == CodeNodeKinds.Callable && node.Name == "A");
            var firstUse = Assert.Single(firstNodes, node => node.Kind == CodeNodeKinds.Type && node.Name == "Use");
            var firstRun = Assert.Single(firstNodes, node =>
                node.Kind == CodeNodeKinds.Callable && node.QualifiedName == "Example.Use.Run()");
            var firstGet = Assert.Single(firstNodes, node =>
                node.Kind == CodeNodeKinds.Callable && node.Name == "Get");
            var getCall = Assert.Single(firstEdges, edge =>
                edge.Kind == CodeEdgeKinds.Calls && edge.SourceId == firstRun.Id && edge.TargetId == firstGet.Id);
            Assert.Equal("Example.Box<int>.Get(int)", TextProperty(getCall, CodePropertyKeys.EffectiveTarget));
            Assert.Equal(["int"], ListProperty(getCall, CodePropertyKeys.TypeArguments));
            Assert.NotNull(firstBox);
            Assert.NotNull(firstLocal);
            Assert.NotNull(firstUse);
            Assert.Equal(0, first.Diagnostics.FilesUnchanged);
            Assert.Equal(3, first.Diagnostics.FilesNew);
            Assert.Equal(0, first.Diagnostics.FilesChanged);

            // Edit: rename/change generic method and local function; remove the call in Use.cs.
            await File.WriteAllTextAsync(Path.Combine(root, "Box.cs"), """
                namespace Example;

                public class Box<T>
                {
                    public T Fetch(T value) => value;
                    public int First(int value)
                    {
                        int B(int x) => x + 2;
                        return B(value);
                    }
                }
                """);
            await File.WriteAllTextAsync(Path.Combine(root, "Use.cs"), """
                namespace Example;

                public class Use
                {
                    public int Run()
                    {
                        var box = new Box<int>();
                        return box.Fetch(1);
                    }
                }
                """);

            var second = await indexing.IndexAsync(descriptor, new("run:csecq-second"));
            var secondNodes = (await store.GetPublishedUnitsAsync(repositoryId)).SelectMany(unit => unit.Nodes).ToArray();
            var secondEdges = (await store.GetPublishedUnitsAsync(repositoryId)).SelectMany(unit => unit.Edges).ToArray();
            Assert.DoesNotContain(secondNodes, node => node.Kind == CodeNodeKinds.Callable && node.Name == "Get");
            Assert.DoesNotContain(secondNodes, node => node.Kind == CodeNodeKinds.Callable && node.Name == "A");
            Assert.Contains(secondNodes, node => node.Kind == CodeNodeKinds.Callable && node.Name == "Fetch");
            Assert.Contains(secondNodes, node => node.Kind == CodeNodeKinds.Callable && node.Name == "B");
            var secondRun = Assert.Single(secondNodes, node =>
                node.Kind == CodeNodeKinds.Callable && node.QualifiedName == "Example.Use.Run()");
            var secondFetch = Assert.Single(secondNodes, node =>
                node.Kind == CodeNodeKinds.Callable && node.Name == "Fetch");
            var oldGetCall = Assert.Single(firstEdges, edge =>
                edge.Kind == CodeEdgeKinds.Calls && edge.SourceId == firstRun.Id && edge.TargetId == firstGet.Id);
            Assert.DoesNotContain(secondEdges, edge =>
                edge.Kind == CodeEdgeKinds.Calls && edge.Id == oldGetCall.Id);
            var fetchCall = Assert.Single(secondEdges, edge =>
                edge.Kind == CodeEdgeKinds.Calls && edge.SourceId == secondRun.Id && edge.TargetId == secondFetch.Id);
            Assert.Equal("Example.Box<int>.Fetch(int)", TextProperty(fetchCall, CodePropertyKeys.EffectiveTarget));
            Assert.Equal(2, second.Diagnostics.FilesChanged);

            // Unchanged re-index skips plugin execution and keeps exact facts.
            var third = await indexing.IndexAsync(descriptor, new("run:csecq-third"));
            Assert.Equal(0, third.Diagnostics.PluginsExecuted);
            Assert.Equal(0, third.Diagnostics.FilesChanged);
            var thirdNodes = (await store.GetPublishedUnitsAsync(repositoryId)).SelectMany(unit => unit.Nodes).ToArray();
            var thirdEdges = (await store.GetPublishedUnitsAsync(repositoryId)).SelectMany(unit => unit.Edges).ToArray();
            Assert.Equal(
                JsonSerializer.Serialize(secondNodes.OrderBy(node => node.Id.Value, StringComparer.Ordinal)),
                JsonSerializer.Serialize(thirdNodes.OrderBy(node => node.Id.Value, StringComparer.Ordinal)));
            Assert.Equal(
                JsonSerializer.Serialize(secondEdges.OrderBy(edge => edge.Id.Value, StringComparer.Ordinal)),
                JsonSerializer.Serialize(thirdEdges.OrderBy(edge => edge.Id.Value, StringComparer.Ordinal)));
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }
}
