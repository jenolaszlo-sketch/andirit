namespace Andirit;

/// <summary>
/// Well-known normalized property keys. Plugins write these; queries read
/// them. Using the constants keeps both sides in sync instead of failing
/// silently on a typo.
/// </summary>
public static class CodePropertyKeys
{
    public const string Language = "language";
    public const string CanonicalKey = "canonical-key";
    public const string SymbolKind = "symbol-kind";
    public const string Access = "access";
    public const string Modifiers = "modifiers";
    public const string Signature = "signature";
    public const string ReturnType = "return-type";
    public const string Parameters = "parameters";
    public const string TypeParameters = "type-parameters";
    public const string Arity = "arity";
    public const string TypeParameterConstraints = "type-parameter-constraints";
    public const string TypeParameterOwners = "type-parameter-owners";
    public const string EffectiveTarget = "effective-target";
    public const string TargetForm = "target-form";
    public const string TypeArguments = "type-arguments";
    public const string MethodTypeArguments = "method-type-arguments";
    public const string MethodTypeArgumentsSource = "method-type-arguments-source";
    public const string ReducedExtension = "reduced-extension";
    public const string ReceiverType = "receiver-type";
    public const string ResolvedReturnType = "resolved-return-type";
    public const string ResolvedParameters = "resolved-parameters";
    public const string MemberRelationship = "member-relationship";
    public const string Attributes = "attributes";
    public const string Obsolete = "obsolete";
    public const string TestMethod = "test-method";
    public const string TestProject = "test-project";
    public const string HttpEndpoint = "http-endpoint";
    public const string RouteTemplate = "route-template";
    public const string ConstantValue = "constant-value";
    public const string DocSummary = "doc-summary";
    public const string DocRemarks = "doc-remarks";
    public const string AssemblyName = "assembly-name";
    public const string TargetFramework = "target-framework";
    public const string Nullable = "nullable";
    public const string ImplicitUsings = "implicit-usings";
    public const string DefineConstants = "define-constants";
    public const string ContentHash = "content-hash";
    public const string PackageVersion = "package-version";
    public const string PackageCondition = "package-condition";
    public const string ImportAlias = "import-alias";
    public const string ImportStatic = "import-static";
    public const string ImportGlobal = "import-global";
    public const string ImportScope = "import-scope";
    public const string Specifier = "specifier";
    public const string ModuleReference = "module-reference";
    public const string ResolutionPolicy = "resolution-policy";
    public const string ResolutionRule = "resolution-rule";
    public const string TypeOnly = "type-only";
    public const string ExportKind = "export-kind";
    public const string ExportVia = "export-via";
    public const string LocalName = "local-name";
    public const string NamespaceProjection = "namespace-projection";
}
