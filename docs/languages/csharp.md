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

| Capability | Status | Evidence | Notes |
| --- | --- | --- | --- |
| Roslyn semantic binding | S | R | Bounded by the constructed compilation context. |
| Overload resolution | S | R | Generic calls normalize to definitions (`ExtractAsync_ResolvesGenericMethodCallsToTheirDefinition`). |
| Extension methods | S | R | `ExtractAsync_ResolvesExtensionMethodCallsToTheirDefinition`; no receiver-role property. |
| Interfaces and implementations | S | R | `implements` is explicit; interface dispatch binds to the interface member, not all runtime implementations. |
| Inheritance | S | R | Explicit base types only; no transitive closure. |
| Partial declarations | S | St | `ExtractAsync_ModelsPartialTypesMembersParametersAndContainment`. |
| Project references | S | R (constructed context) | `depends-on` between projects; conditional/missing/cyclic handled as documented. |
| Assembly intelligence | P | — | Host runtime platform references are constructed as verified metadata for binding; external assembly API metadata is not published (DI-2 is future). |
| External dependency intelligence | P | St (declared), — (resolved) | `package` nodes with version/condition syntax metadata; not an evaluated restore (DI-1 is future). |
| Semantic Find Usages | P | R | Public `FindReferencesAsync` returns resolved references (smallest indexed owner). The occurrence reader is bounded, target-scoped and not a public Find Usages API (CI-1). |
| Call hierarchy | P | R | Incoming/outgoing traversal via `FindCallersAsync`/`FindCalleesAsync` over resolved `calls`; bounded, not dispatch-complete. |
| Source discovery | S | — | Project-aware discovery of the extensions above. |
| Declaration discovery | S | St | Classes, structs, interfaces, enums (type nodes), callables (incl. constructors), fields, properties, parameters, nested, locals; partial types share one symbol. |
| Symbol identity | S | R | Roslyn `ISymbol`-derived `SymbolId`/qualified names; enums have no member symbols. |
| Qualified symbol lookup | S | — | Exact qualified lookup returns every candidate (see consumer guide). |
| Enum members | N | — | `EnumMemberDeclarationSyntax` is omitted by the selector (matrix finding 6). |
| Type parameters | N | — | No `type-parameter` nodes or instantiated type graph. |
| Type uses | P | R | `references` carry bound type uses; `returns`/`accepts` remain `NotProduced`. |
| Diagnostics | S | — | Roslyn diagnostics; unresolved-diagnostic IDs are classified. |
| Partial-source handling | C | St | Roslyn always yields an error-tolerant tree; semantic accuracy in malformed regions is not separately qualified. |
| Test identification | P | D | `exercised-by` from allowlisted test methods to resolved production targets; not exhaustive test-impact coverage. |
| Attributes | P | St | Bounded `attributes`, `test-method`, `http-endpoint`, `route-template` allowlists. |
| Import aliases | P | R | `import-alias` flags and alias targets preserved. |
| Export intelligence | NA | — | C# has no module export graph; access queries are not an export surface. |
| MCP query applicability | N | — | Andirit exposes no MCP surface (see [common matrix in README](../../README.md#b-common-language-capability-matrix)). |

## 6. Language-specific capabilities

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