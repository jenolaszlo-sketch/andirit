# C# language profile

**Status:** current capability profile, recorded 2026-12-10.
**Baseline:** commit `9f64fe7`, released package `Andirit.CSharp` `0.2.0-preview.9`.
**Canonical catalogue:** [language feature matrix](../language-feature-matrix.md).
**Consumer guide:** [qualified name lookup](../consumer-guidance-qualified-name-lookup.md).

## 1. Overview

C# is Andirit's semantic reference implementation. `CSharpCodeGraphPlugin`
(plugin ID `penghou.hetu.csharp`, language `csharp`) uses Roslyn to build a
compilation per discovered project and emits resolved `calls`, `references`,
`inherits`, `implements`, scoped `imports`, declarations, containment, project
and package dependency facts, and diagnostics. It is the only provider that
emits `calls`/`references` with `Resolved` evidence, and the only provider with
project-graph analysis. The plugin is the proving ground for occurrence-level
invocation extraction and the future agent capabilities (CI-1, DI-1, DI-2).

## 2. Installation and configuration

```sh
dotnet add package Andirit --version 0.2.0-preview.9
dotnet add package Andirit.CSharp --version 0.2.0-preview.9
```

```csharp
await using var host = new AndiritHostBuilder()
    .AddCSharpPlugin()          // Andirit.CSharp namespace
    .Build();
```

No additional runtime download occurs at indexing time; Roslyn and the host
platform reference set are used in-process. For persistence, add
`.UseLatticeStore("app.ltdb")` with `Andirit.LatticeDb` at the same version.
Configure alternative providers per language with `WithLanguageProviders`
(`CodeLanguageProviderMap`); the C# plugin has no competing C# provider today.

## 3. Provider architecture and analysis approach

1. **Project discovery** (`CSharpProjectDiscovery.cs`): SDK-style `.csproj`
   discovery plus `.sln`/`.slnx` scoping, using a lightweight project model.
   MSBuild conditions, custom targets and imported `.props`/`.targets` are not
   evaluated.
2. **Compilation** (`CSharpCodeGraphPlugin.Compilation.cs`): one
   `CSharpCompilation` per project with `LanguageVersion.Latest` (or the
   project's written language version), written `DefineConstants`, nullable
   context, and host platform references recorded as verified metadata
   reference evidence.
3. **Extraction** (`CSharpCodeGraphPlugin.Symbols.cs`,
   `CSharpCodeGraphPlugin.GraphBuilder.cs`): a symbol selector walks the
   compilation; the graph builder maps Roslyn symbols/operations to graph nodes,
   declarations and relationships.
4. **Occurrence authority** (`VerifiedCSharpOccurrenceExtractor.cs`,
   `VerifiedCSharpAnalysis.cs`, `CodeOccurrenceAuthority.cs`): supported
   invocation sites extract as occurrence facts with canonical identities
   (`usage4`/`asmctx3`); minting requires a recorded defining compilation and
   every non-Complete resolution refuses.

## 4. Supported file types

`.cs`, `.csproj`, `.sln`, `.slnx`, `.props`, `.targets` (plugin
`FileExtensions`). An analyzed project needs its project file and source in the
indexed tree; external inputs come from the host platform reference set.

## 5. Comprehensive capability matrix

Legend — support: **S**upported within documented scope · **P**artially
supported · **N**ot implemented · **C**ontext-dependent · **NA** not applicable ·
**U**nassessed. Evidence: **St**ructural, **R**esolved, **D**erived,
**I**nferred (recorded independently of support).

This table is generated from the canonical capability registry (capability-registry.json, schema 1.0.0) by dotnet run --project tools/Andirit.LanguageRegistry -- generate. Do not hand-edit it; edit the registry and regenerate. Legend — support: **S**upported within documented scope · **P**artially supported · **N**ot implemented · **C**ontext-dependent · **NA** not applicable · **U**nassessed. Evidence: **St**ructural, **R**esolved, **D**erived, **I**nferred, recorded independently of support.
<!-- registry:begin feature-matrix -->

**Common capabilities** (full legend and cross-language matrix: [README section B](../../README.md#b-common-language-capability-matrix)):

| Capability | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Source discovery (`source-discovery`) | S (supported within documented scope) | St | SDK-style project discovery over .cs/.csproj/.sln/.slnx/.props/.targets. |
| Declaration discovery (`declaration-discovery`) | S (supported within documented scope) | St | Classes, structs, interfaces, enums as types, callables incl. constructors, fields, properties, parameters, nested, locals; partial types share one symbol. Limitations: enum members and type parameters omitted. |
| Symbol identity (`symbol-identity`) | S (supported within documented scope) | R | Roslyn-symbol-derived SymbolId and qualified names; one symbol may carry several physical declarations (partial types). |
| Qualified symbol lookup (`qualified-lookup`) | S (supported within documented scope) | R | Exact lookup over Roslyn-derived qualified names; candidate lists returned intact. |
| Containment (`containment`) | S (supported within documented scope) | St | Smallest indexed owner with qualified names; partial types nested. |
| Invocation discovery (`invocation-discovery`) | S (supported within documented scope) | R | Ordinary, implicit, constructor-initializer, generic, extension and interface-dispatch calls resolved to definitions. Limitations: no invokes-name structural edge is emitted; interface dispatch binds to the interface member. |
| Resolved calls (`resolved-calls`) | S (supported within documented scope) | R | Internal and cross-project calls with overload, generic, extension and interface-dispatch handling. Limitations: bounded by the constructed compilation context; no complete runtime dispatch claim. |
| Reference discovery and resolution (`reference-resolution`) | S (supported within documented scope) | R | References attributed to the smallest indexed owner. Limitations: repeated uses may consolidate into one edge; returns/accepts type roles unproduced. |
| Import discovery (`import-discovery`) | S (supported within documented scope) | St+R | Imports with alias, static, global and scope metadata resolved in the compilation context. |
| Module resolution (`module-resolution`) | C (context-dependent) | R | Project references resolved within the analyzed compilation context; not a language module resolver. Limitations: MSBuild conditions unevaluated; no package-manifest resolution. |
| Export intelligence (`export-intelligence`) | NA (not applicable) | — | C# has no module export graph; access queries are a separate surface. |
| Type intelligence (`type-intelligence`) | P (partial) | R | Bound type uses carried on references (parameter/return/base/attribute sites where resolved). Limitations: no type-parameter nodes or instantiated graph; returns/accepts NotProduced. |
| Dependency relationships (`dependency-relationships`) | S (supported within documented scope) | St+R | Project references (Resolved in the constructed context) plus syntax-derived package nodes with version/condition metadata. Limitations: not an evaluated NuGet restore; no transitive closure. |
| Project-level analysis (`project-analysis`) | S (supported within documented scope) | St+R+D | Project discovery, project references, per-project coverage entries, test-project allowlist and exercised-by derivation, public surface by project. Limitations: lightweight unevaluated project model. |
| Diagnostics (`diagnostics`) | S (supported within documented scope) | St | Roslyn diagnostics with unresolved-diagnostic classification. |
| Partial-source handling (`partial-source`) | C (context-dependent) | St | Roslyn error-tolerant parsing yields a tree with diagnostics; semantic accuracy in malformed regions is not separately qualified. Limitations: no dedicated partial-file recovery fixture. |
| Incremental indexing (`incremental-indexing`) | S (supported within documented scope) | St | Project-scoped replacement units; stale facts removed on rebind. |
| Impact analysis (`impact-analysis`) | S (supported within documented scope) | R+D | GetImpactSetAsync/GetImpactSetsAsync over resolved edges; GetAffectedTestsAsync over exercised-by. Limitations: empty impact is never proof of safety. |
| MCP query applicability (`mcp-query`) | S (supported within documented scope) | St | Resolved call, reference and type-use relationships over the MCP surface. |

**Catalogue features**:

| Feature | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Module declaration (`declaration.module`) | P (partial) | St | Project and file nodes with declarations; no dedicated module identity. |
| Namespace declaration (`declaration.namespace`) | S (supported within documented scope) | St | Namespaces incl. file-scoped forms with contains/declares. |
| Class declaration (`declaration.class`) | S (supported within documented scope) | St | Named/nested/abstract/partial classes with containment. |
| Struct declaration (`declaration.struct`) | P (partial) | St | Struct declarations as type nodes; not independently fully asserted. |
| Interface declaration (`declaration.interface`) | S (supported within documented scope) | St | Interface declarations with members and explicit implementation edges. |
| Enum declaration (`declaration.enum`) | P (partial) | St | Enum declarations as type nodes; member extraction omitted by the selector. Limitations: no enum members. |
| Enum member declaration (`declaration.enum-member`) | N (not implemented) | — | EnumMemberDeclarationSyntax omitted by the symbol selector. |
| Type alias declaration (`declaration.type-alias`) | N (not implemented) | — | Using aliases are covered as relationship metadata, not alias declarations. |
| Callable declaration (`declaration.callable`) | S (supported within documented scope) | St | Top-level, member, local, generator and extension forms with parameters. |
| Constructor declaration (`declaration.constructor`) | S (supported within documented scope) | St | Explicit constructors and initializer calls. |
| Field declaration (`declaration.field`) | S (supported within documented scope) | St | Static/instance/private fields with constant values where literal. |
| Property declaration (`declaration.property`) | S (supported within documented scope) | St | Properties incl. get/set/indexer/auto forms. |
| Parameter declaration (`declaration.parameter`) | S (supported within documented scope) | St | Named parameters with positions and owners. |
| Nested declaration (`declaration.nested`) | S (supported within documented scope) | St | Nested types and local functions as call owners. |
| Generic parameter declaration (`declaration.generic-parameter`) | N (not implemented) | — | Type parameters omitted; generic calls normalize to definitions. |
| Anonymous function declaration (`declaration.anonymous-function`) | N (not implemented) | — | Lambdas omitted by the selector. |
| Merged declaration (`declaration.merged`) | S (supported within documented scope) | St | Partial types share one symbol with per-declaration metadata. |
| Containment relationship (`relationship.contains`) | S (supported within documented scope) | St | Smallest indexed owner, no self-edge. |
| Declares relationship (`relationship.declares`) | S (supported within documented scope) | St | Exact file/location links incl. partial declarations. |
| Inheritance relationship (`relationship.inherits`) | S (supported within documented scope) | R | Explicit base types resolved in the compilation context. Limitations: no transitive closure. |
| Implements relationship (`relationship.implements`) | S (supported within documented scope) | R | Explicit interface adoption; interface dispatch binds to the interface member. Limitations: no transitive implementation edges. |
| Module import (`module.import`) | S (supported within documented scope) | St+R | Imports with alias/static/global/scope metadata resolved in context. |
| Depends-on relationship (`relationship.depends-on`) | S (supported within documented scope) | St+R | Project links (Resolved in context) plus package nodes with version/condition metadata. Limitations: not an evaluated restore. |
| Calls relationship (`relationship.calls`) | S (supported within documented scope) | R | Internal/cross-project calls incl. overload, generic, extension and interface dispatch. Limitations: unresolved/ambiguous/external targets produce no edge. |
| Invokes-name relationship (`relationship.invokes-name`) | N (not implemented) | — | C# emits resolved calls instead; no structural invocation edge. |
| References relationship (`relationship.references`) | S (supported within documented scope) | R | Smallest-owner references; repeated uses may consolidate. |
| Type reference (`type.reference`) | P (partial) | R | Bound type uses carried on references. |
| Alias relationship (`relationship.alias`) | P (partial) | R | Using aliases with alias flags and target metadata. Limitations: general alias binding undecided. |
| Annotation (`language.annotation`) | S (supported within documented scope) | St+R | Bounded attributes with test-method, http-endpoint and route-template allowlists. |
| Callable overload (`callable.overload`) | S (supported within documented scope) | St+R | Distinct symbols per signature; resolved calls select the definition. |
| Callable extension (`callable.extension`) | P (partial) | St+R | Resolved extension-method calls to definitions. Limitations: no receiver mapping. |
| Sealed type (`type.sealed`) | P (partial) | St | sealed modifier on declarations. Limitations: no permitted-subtype model. |

**Language-specific capabilities**:

| Capability | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Roslyn semantic binding (`csharp.roslyn-semantic-binding`) | S (supported within documented scope) | R | Per-project compilations with host platform references and lightweight project model. |
| Assembly intelligence (`csharp.assembly-intelligence`) | P (partial) | St | Verified host platform reference evidence enables binding only. |
| External dependency intelligence (`csharp.external-dependency-intelligence`) | P (partial) | St | PackageReference nodes with version and unevaluated condition metadata. |
| Semantic Find Usages (`csharp.semantic-find-usages`) | P (partial) | R | FindReferencesAsync over resolved references; internal occurrence index with continuation and examined accounting. |
| Call hierarchy (`csharp.call-hierarchy`) | P (partial) | R | FindCallersAsync/FindCalleesAsync over resolved calls. |
| Test identification (`csharp.test-identification`) | P (partial) | D | test-project allowlist plus exercised-by derived from resolved calls; GetAffectedTestsAsync. Limitations: the allowlisted subset is fixture-verified; the capability is partial by scope. |

Not applicable to C#: Trait declaration (`declaration.trait`); Trait implementation relationship (`relationship.trait-implementation`); Module export (`module.export`); JavaScript prototype inheritance (`javascript.prototype-inheritance`); JavaScript CommonJS (`javascript.commonjs`); Union type (`type.union`); Intersection type (`type.intersection`); Mapped type (`type.mapped`); Conditional type (`type.conditional`); Decorator (`language.decorator`); Go embedding (`go.embedding`); Go implicit interface satisfaction (`go.implicit-interface`); Macro declaration boundary (`language.macro-boundary`); Kotlin companion object (`kotlin.companion-object`); TypeScript interface binding (EC-6D) (`typescript.interface-binding`).
<!-- registry:hash sha256:2d8bb447d3f5e8c2ab53f4b2b392ada05a16eb8740a2c884f1273e5838bf4620 -->
<!-- registry:end feature-matrix -->

Particularly useful: resolved cross-project calls and references with a
documented `exercised-by` derivation from resolved calls, and per-project
coverage reporting (run-wide and per-unit) that distinguishes
candidates/emitted/unresolved/internal/external/ambiguous counts — the honest
coverage contract is unusual for an embedded index.

## 7. Symbol identity conventions

`SymbolId` derives from the Roslyn symbol. Qualified names are exact; the same
symbol can have several physical `CodeGraphDeclaration` records (partial types).
Containment uses the smallest indexed owner. A unique qualified name can still
return multiple candidates; consumers must handle the candidate list.

## 8. Relationship and evidence classifications

| Fact | Edge | Evidence |
| --- | --- | --- |
| Declarations, containment, file links, package/project structure | `declares`, `contains`, `depends-on` | Structural (project links use Resolved evidence in the constructed context) |
| Calls, references, heritage | `calls`, `references`, `inherits`, `implements` | Resolved |
| Test exercise, exercised-by | `exercised-by` | Derived |

Coverage kinds report runtime states `Produced`/`Partial`/`NotProduced`/
`Unavailable`/`NotApplicable` per relationship kind, with counts.

## 9. Representative source examples

```csharp
// Model.cs
namespace Example;

public interface IOrderService { void Submit(Order order); }

public partial class OrderService : IOrderService
{
    private readonly ILogger _logger;              // field
    public void Submit(Order order) => _logger.Log("submit");   // call
}

public class Order { public decimal Total { get; init; } }
```

```csharp
// App.csproj (SDK-style, referenced by Api.csproj)
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
</Project>
```

## 10. Supported query examples

```csharp
var lookup = await publication.FindSymbolAsync("Example.OrderService");

var callers = await publication.FindCallersAsync(symbol);       // resolved incoming calls
var callees = await publication.FindCalleesAsync(symbol);       // resolved outgoing calls
var refs    = await publication.FindReferencesAsync(symbol);    // resolved references
var impls   = await publication.FindImplementationsAsync(symbol);
var impact  = await publication.GetImpactSetAsync(symbol);      // refs+calls+inherits+implements+depends-on
var tests   = await publication.GetAffectedTestsAsync([symbol]); // exercised-by candidates
var surface = await publication.GetPublicSurfaceAsync("src/App/App.csproj");
```

All queries are publication-bound, bounded (node/edge/depth limits), and report
truncation. An empty result is never "the symbol is unused".

## 11. Partial and unsupported features

Partial: external package/dependency intelligence (declared syntax only);
enum members; generic parameters; `returns`/`accepts` type roles; test impact
(allowlisted `exercised-by` only); overload identity uses distinct symbols
without a shared cross-language signature schema.

## 12. Context-dependent functionality

- Host runtime platform references determine whether external symbols resolve.
- Lightweight, unevaluated project model: conditions, custom targets and
  imported props may miss references.
- Interface dispatch binds to the interface member; dynamic/runtime dispatch is
  not modelled.
- `exercised-by` depends on the test-framework package allowlist.

## 13. Inherent technical limitations

No transitive closure; no generic instantiation graph; no enum-member facts; no
lambda/anonymous-function symbols; unresolved diagnostics classify missing
bindings instead of inventing targets; a compilation context cannot prove
runtime behaviour, reflection or dynamic invocation targets.

## 14. Future improvement opportunities

Tracked in the [improvement backlog](improvement-backlog.md) as CI-1
(occurrence-level public Find Usages), DI-1 (evaluated restore provenance), DI-2
(external API metadata), TI-1 (test impact), DF-1 (bounded data flow). These
remain future candidates; no delivery estimate is made here.

## 15. Platform and dependency requirements

`net10.0`. NuGet `Microsoft.CodeAnalysis.CSharp` via the package (no source
dependency). Native persistence via `Andirit.LatticeDb` (Windows x64, Linux x64,
macOS ARM64 assets; public-feed consumer evidence recorded for Windows x64).

## 16. Relevant tests and qualification evidence

- `tests/Andirit.CSharp.Tests/CSharpCodeGraphPluginTests.cs` — catalogue anchors
  CS-D/CS-R/CS-P (declarations, resolved calls/references/heritage/imports,
  partial types, package references, allowlists).
- `CSharpCorrectnessRegressionTests`, `CSharpProvenance*`, `S23*`, `S24*`,
  `S2_2*` suites — Stage 2 occurrence/native authority evidence.
- Catalogue: [language feature matrix](../language-feature-matrix.md) rows and
  anchors; CHANGELOG Stage 1–Stage 2.6 entries.

## 17. Released version availability

`0.2.0-preview.9` (verified present at tag `v0.2.0-preview.9`). The occurrence
reader is internal by design; a public Find Usages surface is not released.
