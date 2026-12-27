using System.Security.Cryptography;
using System.Text;

namespace Andirit.CSharp.Tests;

/// <summary>
/// Bounded ORA01 review witnesses closing consequential mutation/contract
/// coverage gaps identified in the CSECQ mutation survivor register: ordinary
/// definition edge metadata, legacy call-edge ID stability for non-constructed
/// calls, nullable reference constraint formatting and multi-parameter local
/// function canonical identity.
/// </summary>
public sealed partial class CSharpCodeGraphPluginTests
{
    [Fact]
    public async Task ReviewWitness_OrdinaryDefinitionEdgesCarryContractMetadataAndLegacyCallIdentity()
    {
        const string source = """
            namespace Example;

            public interface IThing
            {
                void Act();
            }

            public class Base
            {
                public Base() { }
                public virtual void Go() { }
            }

            public class Derived : Base, IThing
            {
                public Derived() : base() { }
                public override void Go() => base.Go();
                public void Act() { }
                public void Caller() => new Derived();
            }
            """;

        var extracted = await ExtractAsync(("src/Metadata.cs", source));
        var baseType = NodeByCanonical(extracted, "@loose/csharp", "T:Example.Base");
        var derivedType = NodeByCanonical(extracted, "@loose/csharp", "T:Example.Derived");
        var interfaceType = NodeByCanonical(extracted, "@loose/csharp", "T:Example.IThing");
        var baseGo = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.QualifiedName == "Example.Base.Go()");
        var derivedGo = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.QualifiedName == "Example.Derived.Go()");
        var derivedCtor = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.QualifiedName == "Example.Derived.Derived()");
        var caller = Callable(extracted, "Example.Derived.Caller()");

        var inherits = RelationshipEdge(extracted, CodeEdgeKinds.Inherits, derivedType.Id, baseType.Id);
        Assert.Equal("Example.Base", TextProperty(inherits, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("definition", TextProperty(inherits, CodePropertyKeys.TargetForm));
        Assert.False(inherits.Properties.ContainsKey(CodePropertyKeys.MemberRelationship));
        Assert.False(inherits.Properties.ContainsKey(CodePropertyKeys.TypeArguments));

        var implements = RelationshipEdge(extracted, CodeEdgeKinds.Implements, derivedType.Id, interfaceType.Id);
        Assert.Equal("Example.IThing", TextProperty(implements, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("definition", TextProperty(implements, CodePropertyKeys.TargetForm));
        Assert.False(implements.Properties.ContainsKey(CodePropertyKeys.MemberRelationship));

        var overrideEdge = RelationshipEdge(extracted, CodeEdgeKinds.Inherits, derivedGo.Id, baseGo.Id);
        Assert.Equal("override", TextProperty(overrideEdge, CodePropertyKeys.MemberRelationship));
        Assert.Equal("Example.Base.Go()", TextProperty(overrideEdge, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("definition", TextProperty(overrideEdge, CodePropertyKeys.TargetForm));

        var ordinaryCall = RelationshipEdge(extracted, CodeEdgeKinds.Calls, caller.Id, derivedCtor.Id);
        Assert.Equal("Example.Derived.Derived()", TextProperty(ordinaryCall, CodePropertyKeys.EffectiveTarget));
        Assert.Equal("definition", TextProperty(ordinaryCall, CodePropertyKeys.TargetForm));
        Assert.False(BoolProperty(ordinaryCall, CodePropertyKeys.ReducedExtension));
        Assert.Equal([], ListProperty(ordinaryCall, CodePropertyKeys.ResolvedParameters));
        Assert.False(ordinaryCall.Properties.ContainsKey(CodePropertyKeys.ResolvedReturnType));
        Assert.False(ordinaryCall.Properties.ContainsKey(CodePropertyKeys.TypeArguments));
        Assert.False(ordinaryCall.Properties.ContainsKey(CodePropertyKeys.MethodTypeArguments));
        Assert.False(ordinaryCall.Properties.ContainsKey(CodePropertyKeys.ReceiverType));

        var legacyPayload = $"{CodeEdgeKinds.Calls.Value}\n{caller.Id.Value}\n{derivedCtor.Id.Value}\n";
        var expectedLegacyId = "csharp:" +
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(legacyPayload)));
        Assert.Equal(expectedLegacyId, ordinaryCall.Id.Value);
    }

    [Fact]
    public async Task ReviewWitness_NullableConstraintAndMultiParameterLocalFunctionIdentity()
    {
        const string source = """
            namespace Example;

            public class NullableBox<T> where T : class?
            {
                public T Value => default!;
            }

            public static class LocalFunctions
            {
                public static int Run(int value)
                {
                    int Combine(int left, int right) => left + right;
                    return Combine(value, 1);
                }
            }
            """;

        var extracted = await ExtractAsync(("src/Constraints.cs", source));
        var nullableBox = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Type && node.QualifiedName == "Example.NullableBox<T>");
        Assert.Equal(["T: class?"], ListProperty(nullableBox, CodePropertyKeys.TypeParameterConstraints));

        var combine = Assert.Single(extracted.Nodes, node =>
            node.Kind == CodeNodeKinds.Callable && node.Name == "Combine");
        var key = TextProperty(combine, CodePropertyKeys.CanonicalKey);
        Assert.Contains("Combine`0(None:int,None:int)", key, StringComparison.Ordinal);

        var run = Callable(extracted, "Example.LocalFunctions.Run(int)");
        RelationshipEdge(extracted, CodeEdgeKinds.Calls, run.Id, combine.Id);
    }
}
