using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Andirit;

/// <summary>
/// ANDIRIT-C15PROJ-01 A1: bounded, explicit opt-in projection of qualified
/// C# 15 type-union semantics into the existing graph contract.
///
/// Authority and boundaries:
/// - Accepted contract: LNSC <c>lensc-neutral-semantic-envelope/0.1</c>
///   (SHA-256 4807312FB4141FE97947386AD995F0ED9EEC72A083D6ADB5B5CBC1335AC9D601):
///   a C# <c>union-declaration</c> relates to its <c>type</c> alternatives with
///   the relationship <c>type-union-permits-alternative</c>; named C#
///   <c>union-case</c> is forbidden; an alternative is never coerced to
///   inheritance/containment/generic-argument/named case.
/// - Witnessed compiler shape (C15TQ U01-net11-15; Stage D s05a/s08b on
///   Roslyn 5.13.0): <c>UnionDeclarationSyntax</c> (a TypeDeclarationSyntax)
///   whose declared symbol is a sealed struct implementing
///   <c>System.Runtime.CompilerServices.IUnion</c>, with one case constructor
///   per alternative plus a parameterless default constructor and a
///   <c>Value:object</c> storage property. The Struct + IUnion + constructors +
///   default + Value:object pattern alone is NOT a dedicated compiler union
///   API: the source-level <c>UnionDeclarationSyntax</c> is the discriminator
///   that separates a real union declaration from ordinary structs, user
///   lookalikes and compiler-generated machinery.
/// - This projection is default OFF. It runs only for repositories whose
///   settings select <c>andirit.csharp15.unionProjection=enabled</c>; an
///   unrecognized explicit value fails safe to OFF with a visible warning code.
///   The standing live/canonical union-graph activation hold is untouched:
///   these facts are produced only in an explicitly selected analysis and are
///   never a default, a provider activation or a schema migration.
/// - Unsupported, ambiguous, malformed or unresolved subjects produce no
///   facts and keep the existing truthful diagnostic/coverage behavior; no
///   complete fact is ever fabricated.
/// </summary>
internal static class CSharp15UnionProjection
{
    /// <summary>Per-repository opt-in setting key (same channel as the S4 reference-mode seam).</summary>
    public const string SettingKey = "andirit.csharp15.unionProjection";

    /// <summary>The only value that selects the projection.</summary>
    public const string EnabledSettingValue = "enabled";

    /// <summary>Projection identity emitted with every projected fact family.</summary>
    public const string ProjectionIdentity = "csharp15-union-projection/0.1";

    /// <summary>Visible when the projection ran for this analysis.</summary>
    public const string EnabledWarningCode = "csharp.csharp15.union-projection.enabled";

    /// <summary>Visible when an explicit but unrecognized selection value failed safe to OFF.</summary>
    public const string InvalidSettingWarningCode = "csharp.csharp15.union-projection.invalid-setting";

    /// <summary>The compiler-lowering interface full name observed by C15TQ/Stage D (not a user-facing claim).</summary>
    internal const string LoweredInterfaceFullName = "global::System.Runtime.CompilerServices.IUnion";

    internal enum Selection
    {
        /// <summary>No explicit selection: legacy behavior, byte-identical facts.</summary>
        Disabled,

        /// <summary>The projection is explicitly selected.</summary>
        Enabled,

        /// <summary>An explicit value was recognized as unsupported: fail safe to OFF.</summary>
        Invalid
    }

    /// <summary>One observed alternative of a qualified union declaration.</summary>
    /// <param name="Syntax">The alternative's type syntax inside the union declaration (source evidence location).</param>
    /// <param name="Type">The semantic type the compiler bound for the alternative.</param>
    /// <param name="DisplayString">The fully qualified display string used in the ordered alternatives list.</param>
    internal sealed record UnionAlternative(TypeSyntax Syntax, ITypeSymbol Type, string DisplayString);

    /// <summary>The classification result for one union declaration syntax node.</summary>
    /// <param name="Qualified">True only when every classification gate passed.</param>
    /// <param name="UnionType">The compiler-bound lowered declared symbol (the union declaration's semantic identity).</param>
    /// <param name="Alternatives">Ordered alternatives in source declaration order (empty when not qualified).</param>
    /// <param name="RejectionReason">Bounded, path-free reason when not qualified (diagnostic context, never a graph fact).</param>
    internal sealed record UnionClassification(
        bool Qualified,
        INamedTypeSymbol? UnionType,
        IReadOnlyList<UnionAlternative> Alternatives,
        string? RejectionReason)
    {
        internal static UnionClassification NotQualified(string reason) =>
            new(false, null, [], reason);
    }

    /// <summary>
    /// Resolves the explicit selection from repository settings. Absent or
    /// empty is OFF; the exact ordinal value <c>enabled</c> is ON; any other
    /// explicit value is INVALID (fail safe to OFF with a visible code).
    /// </summary>
    internal static Selection ResolveSelection(IReadOnlyDictionary<string, string> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!settings.TryGetValue(SettingKey, out var declared) ||
            string.IsNullOrWhiteSpace(declared))
        {
            return Selection.Disabled;
        }

        return string.Equals(declared, EnabledSettingValue, StringComparison.Ordinal)
            ? Selection.Enabled
            : Selection.Invalid;
    }

    /// <summary>
    /// Classifies one <see cref="UnionDeclarationSyntax"/> against the witnessed
    /// qualified shape. Every gate is evidence-based; any failure rejects the
    /// declaration (no facts) with a bounded reason.
    /// </summary>
    internal static UnionClassification Classify(UnionDeclarationSyntax union, SemanticModel model)
    {
        ArgumentNullException.ThrowIfNull(union);
        ArgumentNullException.ThrowIfNull(model);

        // Gate 1 — witnessed declaration form: the C15TQ/Stage D qualified
        // observations only cover a plain type-only parameter list without
        // attribute lists, base list, constraints or member bodies. Any other
        // form is unwitnessed and must not be guessed.
        if (union.AttributeLists.Count > 0)
            return UnionClassification.NotQualified("attribute-list-unwitnessed");
        if (union.BaseList is not null)
            return UnionClassification.NotQualified("base-list-unwitnessed");
        if (union.ConstraintClauses.Count > 0)
            return UnionClassification.NotQualified("constraint-clauses-unwitnessed");
        if (union.Members.Count > 0)
            return UnionClassification.NotQualified("member-body-unwitnessed");
        if (union.ParameterList is not { } parameterList ||
            parameterList.Parameters.Count == 0)
        {
            return UnionClassification.NotQualified("no-alternatives-unwitnessed");
        }

        // Gate 2 — alternatives: each parameter must be type-only (the
        // witnessed grammar) and must bind to a real, non-error, non-dynamic
        // type. An unresolved alternative blocks membership: the accepted
        // evidence treats unresolved alternatives as graph-blocked (C15SC-F03),
        // never as fabricated facts.
        var alternatives = new List<UnionAlternative>(parameterList.Parameters.Count);
        foreach (var parameter in parameterList.Parameters)
        {
            if (!string.IsNullOrWhiteSpace(parameter.Identifier.Text))
                return UnionClassification.NotQualified("named-parameter-unwitnessed");

            if (parameter.Type is not { } typeSyntax)
                return UnionClassification.NotQualified("missing-alternative-type");

            var bound = model.GetTypeInfo(typeSyntax).Type;
            if (bound is null ||
                bound.TypeKind is TypeKind.Error or TypeKind.Dynamic)
            {
                return UnionClassification.NotQualified("unresolved-alternative");
            }

            alternatives.Add(new UnionAlternative(
                typeSyntax,
                bound,
                bound.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));
        }

        // Gate 3 — the source-level declaration's compiler-bound symbol: the
        // declared symbol must be a real struct. A null symbol (parse-only
        // recovery) or any other kind means this syntax is not a bound union
        // declaration in this context.
        if (model.GetDeclaredSymbol(union) is not INamedTypeSymbol declared ||
            declared.TypeKind != TypeKind.Struct)
        {
            return UnionClassification.NotQualified("declared-symbol-not-struct");
        }

        // Gate 4 — compiler-lowering corroboration: the witnessed net11 lowering
        // implements System.Runtime.CompilerServices.IUnion and exposes the
        // Value:object storage property. This is corroboration of the observed
        // binding, never a standalone union API claim. The interface must be a
        // RESOLVED interface: in a legacy/incompatible context the same display
        // name can surface as an unresolved error type, which must not qualify.
        if (!declared.AllInterfaces.Any(interfaceType =>
                interfaceType.TypeKind == TypeKind.Interface &&
                string.Equals(
                    interfaceType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    LoweredInterfaceFullName,
                    StringComparison.Ordinal)))
        {
            return UnionClassification.NotQualified("lowered-interface-missing");
        }

        var valueProperty = declared.GetMembers()
            .OfType<IPropertySymbol>()
            .FirstOrDefault(property =>
                string.Equals(property.Name, "Value", StringComparison.Ordinal));
        if (valueProperty is null ||
            valueProperty.Type.SpecialType != SpecialType.System_Object)
        {
            return UnionClassification.NotQualified("value-storage-missing");
        }

        // Gate 5 — membership corroboration (Stage D M3 oracle rule): the
        // non-default instance constructors must be in exact type bijection
        // with the ordered alternatives. The default constructor is never an
        // alternative; not every constructor is a member; an incompatible
        // constructor set rejects the declaration.
        var instanceConstructors = declared.InstanceConstructors.ToArray();
        if (instanceConstructors.Count(ctor => ctor.Parameters.Length == 0) != 1)
            return UnionClassification.NotQualified("default-constructor-mismatch");

        var caseConstructors = instanceConstructors
            .Where(ctor => ctor.Parameters.Length > 0)
            .ToList();
        if (caseConstructors.Count != alternatives.Count)
            return UnionClassification.NotQualified("constructor-alternative-count-mismatch");

        foreach (var alternative in alternatives)
        {
            var match = caseConstructors.FirstOrDefault(ctor =>
                ctor.Parameters.Length == 1 &&
                SymbolEqualityComparer.Default.Equals(ctor.Parameters[0].Type, alternative.Type));
            if (match is null)
                return UnionClassification.NotQualified("constructor-alternative-mismatch");
            caseConstructors.Remove(match);
        }

        if (caseConstructors.Count > 0)
            return UnionClassification.NotQualified("constructor-alternative-mismatch");

        return new UnionClassification(true, declared, alternatives, null);
    }
}
