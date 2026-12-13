# TypeScript language profile

**Status:** current capability profile, recorded 2026-12-10.
**Baseline:** commit `9f64fe7`, released package `Andirit.TreeSitter` `0.2.0-preview.9`.
**Canonical catalogue:** [language feature matrix](../language-feature-matrix.md).
**Related canonical documents:** [ECMAScript symbol identity](../ecmascript-symbol-identity.md) ·
[ECMAScript module resolution](../ecmascript-module-resolution.md) ·
[consumer guide](../consumer-guidance-qualified-name-lookup.md).

JavaScript is documented separately in [javascript.md](javascript.md) because its
grammar, dialect and several capability cells differ.

## 1. Overview

`TreeSitterTypeScriptPlugin` (plugin ID `penghou.hetu.tree-sitter.typescript`,
language `typescript`) parses `.ts`/`.mts`/`.cts`/`.tsx` with pinned
tree-sitter grammars and extracts a documented structural subset: declarations,
containment, written imports, invocation spellings, structural heritage, a
positive-only export-name inventory, policy-scoped relative module-file
resolution, and the EC-6D single-file interface/import/export occurrence
inventory that powers a bounded **interface impact** query. There is no
compiler-equivalent type resolution.

## 2. Installation and configuration

```sh
dotnet add package Andirit --version 0.2.0-preview.9
dotnet add package Andirit.TreeSitter --version 0.2.0-preview.9
```

```csharp
await using var host = new AndiritHostBuilder()
    .AddTreeSitterTypeScriptPlugin()   // Andirit.TreeSitter namespace
    .Build();
```

Natives (`tree-sitter-typescript` v0.23.2/ABI 14, `tree-sitter-tsx`
v0.23.2/ABI 14) ride in the package for `win-x64`, `linux-x64`, `osx-arm64`
through the pinned `TreeSitter.DotNet` binding; no runtime downloads. `.tsx`
selects the TSX grammar because JSX changes how type assertions parse.

## 3. Provider architecture and analysis approach

1. **Grammar registry** (`TreeSitterGrammarRegistry.cs`): pins grammar source,
   version, commit and ABI; the pinned ABI is validated at load and unsupported
   runtimes report `ProviderUnavailable`.
2. **Extraction profile** (`EcmaScriptExtractionProfile.cs`, shared with
   JavaScript): walks the syntax tree and emits nodes/declarations/edges with
   path-scoped identity rules (classes and interfaces bind the source path;
   members derive identity from the owner plus member kind and static/instance
   ownership).
3. **Module resolution** (`TreeSitterModuleResolution.cs`): policy `relative-v1`,
   plugin-local inventory only — exact matches, ordered language suffixes and
   `index` files; no package metadata, filesystem or network inspection.
4. **Export publication** (`EcmaScriptExportGraphPublisher.cs`): one
   module-scoped `export` entry per supported exported name plus one Structural
   `exports` edge per written occurrence (allowlist-based, positive-only).
5. **EC-6D interface impact** (`EcmaScriptInterfaceFacts.cs` +
   `InterfaceImpactQueryV1.cs`): publishes single-file occurrence facts
   (`imports-name`, `export-reference`, `export-attribution`,
   `heritage-context`, `declaration-context`, `interface-profile`) and joins them
   at query time into confirmed implementations, import consumers and
   classified unknowns.
6. **Incremental lifecycle** (`TreeSitterExtractionSession.cs`): per-file units
   plus the `{language}:modules` resolver unit; a parse error makes produced
   kinds Partial for the session and undecodable files are cleared with a
   warning.

## 4. Supported file types

`.ts`, `.mts`, `.cts`, `.tsx`. A file extension does not imply mapping of all
syntax of that dialect.

## 5. Comprehensive capability matrix

Legend — support: **S**upported · **P**artial · **N**ot implemented ·
**C**ontext-dependent · **NA** · **U**. Evidence: **St**, **R**, **D**, **I**.

This table is generated from the canonical capability registry (capability-registry.json, schema 1.0.0) by dotnet run --project tools/Andirit.LanguageRegistry -- generate. Do not hand-edit it; edit the registry and regenerate. Legend — support: **S**upported within documented scope · **P**artially supported · **N**ot implemented · **C**ontext-dependent · **NA** not applicable · **U**nassessed. Evidence: **St**ructural, **R**esolved, **D**erived, **I**nferred, recorded independently of support.
<!-- registry:begin feature-matrix -->

**Common capabilities** (full legend and cross-language matrix: [README section B](../../README.md#b-common-language-capability-matrix)):

| Capability | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Source discovery (`source-discovery`) | S (supported within documented scope) | St | .ts/.mts/.cts/.tsx grammar selection; .tsx uses the TSX grammar. |
| Declaration discovery (`declaration-discovery`) | P (partial) | St | Classes, interfaces, namespaces, aliases, enums (node only), functions/methods, identifier-named members, file-level variables. Limitations: identifier-named members only; parameters, generics, enum members and anonymous class identity not emitted. |
| Symbol identity (`symbol-identity`) | P (partial) | St | Path-scoped identity for classes, interfaces and file-level variables; owner-derived member identity. Limitations: top-level functions, enums, namespaces and imports keep name-derived identity and may converge across files. |
| Qualified symbol lookup (`qualified-lookup`) | C (context-dependent) | St | Exact lookup succeeds for path-scoped identities. Limitations: name-derived top-level symbols can converge across files, so the same qualified name may match the wrong declaration. |
| Containment (`containment`) | S (supported within documented scope) | St | Module/class/interface containment for emitted members. |
| Invocation discovery (`invocation-discovery`) | S (supported within documented scope) | St | invokes-name for call/new spellings, including field initializers and static blocks attributed per policy. Limitations: never resolves to a callee; JSX and control forms excluded. |
| Resolved calls (`resolved-calls`) | N (not implemented) | — | Not implemented; negative fixture assertions pin this. |
| Reference discovery and resolution (`reference-resolution`) | N (not implemented) | — | No resolved references; name mentions are not references. |
| Import discovery (`import-discovery`) | S (supported within documented scope) | St | Written imports incl. type-only flags, local names and per-specifier spans (EC-6D fact inventory). Limitations: import-to-symbol binding is not established. |
| Module resolution (`module-resolution`) | S (supported within documented scope) | R | relative-v1 policy: exact suffixes, ordered language suffixes and index files, within the plugin's own inventory. Limitations: bare specifiers and packages never resolve; escaped specifiers rejected. |
| Export intelligence (`export-intelligence`) | P (partial) | St | One module-scoped export entry per supported exported name plus one Structural exports edge per written occurrence (allowlist). Limitations: re-export publication, export =, import binding and completeness excluded. |
| Type intelligence (`type-intelligence`) | N (not implemented) | — | No compiler-equivalent type resolution; alias names only. |
| Dependency relationships (`dependency-relationships`) | N (not implemented) | — | No package or project dependency facts. |
| Project-level analysis (`project-analysis`) | P (partial) | St | EC-6D joins span files within one publication: interface implementations plus importing consumers. Limitations: no package.json/workspace intelligence. |
| Diagnostics (`diagnostics`) | S (supported within documented scope) | St | typescript.parse-error with partial coverage flags across the session. |
| Partial-source handling (`partial-source`) | S (supported within documented scope) | St | Valid facts retained; parse error marks produced kinds Partial. |
| Incremental indexing (`incremental-indexing`) | S (supported within documented scope) | St | Per-file units plus a rebuilt {language}:modules resolver unit; profile revisions invalidate prior manifests. |
| Impact analysis (`impact-analysis`) | P (partial) | St | Interface impact V1 (confirmed implementations, consumers, unknowns) plus structural traversals. Limitations: no resolved call/reference impact; one-hop bound. |
| MCP query applicability (`mcp-query`) | P (partial) | St | Structural nodes and declarations over the MCP surface; no resolved call/reference relationships. |

**Catalogue features**:

| Feature | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Module declaration (`declaration.module`) | P (partial) | St | File nodes act as module boundaries; no module-scoped identity registry. |
| Namespace declaration (`declaration.namespace`) | S (supported within documented scope) | St | TypeScript namespace declarations. |
| Class declaration (`declaration.class`) | S (supported within documented scope) | St | Path-scoped class identity; duplicate same-file declarations converge with separate declarations. Limitations: class expressions keep name-based form. |
| Interface declaration (`declaration.interface`) | S (supported within documented scope) | St | Path-scoped interfaces with identifier-named member signatures. |
| Enum declaration (`declaration.enum`) | S (supported within documented scope) | St | Enum declarations as nodes. Limitations: enum bodies walked but members not emitted. |
| Enum member declaration (`declaration.enum-member`) | N (not implemented) | — | No enum-member handler. |
| Type alias declaration (`declaration.type-alias`) | S (supported within documented scope) | St | Alias declarations as type nodes with exact locations. Limitations: alias target meaning is not extracted. |
| Callable declaration (`declaration.callable`) | S (supported within documented scope) | St | Functions, methods, accessors, overload signatures and arrow/function-expression callables. |
| Constructor declaration (`declaration.constructor`) | P (partial) | St | JavaScript-style constructor methods on classes. |
| Field declaration (`declaration.field`) | S (supported within documented scope) | St | Class fields as property members plus file-level variables as field nodes (EC-5). Limitations: computed, string, numeric and private names skipped. |
| Property declaration (`declaration.property`) | S (supported within documented scope) | St | Interface property signatures and class fields as property members. |
| Parameter declaration (`declaration.parameter`) | N (not implemented) | — | Parameters not emitted. |
| Nested declaration (`declaration.nested`) | S (supported within documented scope) | St | Nested classes retain their owner. |
| Generic parameter declaration (`declaration.generic-parameter`) | N (not implemented) | — | Generic parameters not extracted. |
| Anonymous function declaration (`declaration.anonymous-function`) | P (partial) | St | Named variable values receive callables; inline callbacks do not. Limitations: no independent identity for inline callbacks. |
| Merged declaration (`declaration.merged`) | P (partial) | St | Same-file same-name declarations converge with retained physical occurrences. Limitations: legal merging not verified. |
| Containment relationship (`relationship.contains`) | S (supported within documented scope) | St | Module/class/interface containment. |
| Declares relationship (`relationship.declares`) | S (supported within documented scope) | St | Per-declaration locations. |
| Inheritance relationship (`relationship.inherits`) | S (supported within documented scope) | St | Written extends heritage with file-scoped declaration-less targets. Limitations: heritage targets are names, not bindings. |
| Implements relationship (`relationship.implements`) | S (supported within documented scope) | St | Written implements targets remain declaration-less. Limitations: not imported-symbol binding; EC-6D joins confirm bindings at query time. |
| Module import (`module.import`) | S (supported within documented scope) | St | Written imports with per-specifier spans, local names and type-only flags (EC-6D fact A). Limitations: no symbol binding. |
| Module export (`module.export`) | P (partial) | St | Allowlisted export entries and per-occurrence Structural exports edges. Limitations: re-exports and export = excluded; no attribution or binding. |
| Depends-on relationship (`relationship.depends-on`) | N (not implemented) | — | Not implemented. |
| Calls relationship (`relationship.calls`) | N (not implemented) | — | Never emitted; negative assertions pin this. |
| Invokes-name relationship (`relationship.invokes-name`) | S (supported within documented scope) | St | call/new spellings to declaration-less callables. Limitations: static-block calls attribute to the class node; decorator calls to the decorated member node; JSX excluded. |
| References relationship (`relationship.references`) | N (not implemented) | — | Never emitted; negative assertions pin this. |
| Type reference (`type.reference`) | N (not implemented) | — | Not extracted. |
| Alias relationship (`relationship.alias`) | N (not implemented) | — | Import alias syntax retained in EC-6D facts; no alias resolution. |
| JavaScript prototype inheritance (`javascript.prototype-inheritance`) | P (partial) | D | Shared handler available without a dedicated TypeScript fixture. Limitations: no TS pattern fixture. |
| JavaScript CommonJS (`javascript.commonjs`) | C (context-dependent) | St | Literal require captured when the configured dialect admits it. |
| Union type (`type.union`) | N (not implemented) | — | Alias name only; components not extracted. |
| Intersection type (`type.intersection`) | N (not implemented) | — | Not extracted. |
| Mapped type (`type.mapped`) | N (not implemented) | — | Not extracted. |
| Conditional type (`type.conditional`) | N (not implemented) | — | Not extracted. |
| Decorator (`language.decorator`) | C (context-dependent) | — | Depends on configured dialect; decorator-factory calls are emitted as invokes-name from the decorated member node. |
| Callable overload (`callable.overload`) | P (partial) | St | One name-based symbol with one declaration per signature. Limitations: stable overload identity remains open. |
| TypeScript interface binding (EC-6D) (`typescript.interface-binding`) | S (supported within documented scope) | St | GetInterfaceImpactV1Async over the p10 EC-6D fact inventory: confirmed bindings with witnesses, importing consumers with occurrence spans, classified unknowns and coverage counts. Limitations: requires a publication indexed by the corrected p10 provider; older publications refuse; authority 40/0, lifecycle 12/0, independent adversarial probe 66 checks with 0 failures (as recorded). |

Not applicable to TypeScript: Struct declaration (`declaration.struct`); Trait declaration (`declaration.trait`); Trait implementation relationship (`relationship.trait-implementation`); Go embedding (`go.embedding`); Go implicit interface satisfaction (`go.implicit-interface`); Macro declaration boundary (`language.macro-boundary`); Annotation (`language.annotation`); Callable extension (`callable.extension`); Kotlin companion object (`kotlin.companion-object`); Sealed type (`type.sealed`).
<!-- registry:hash sha256:5a857266fc50d9c741809947df3bed167709f182fca4ad7c4c8743e8ac746b3a -->
<!-- registry:end feature-matrix -->

Particularly useful: (1) the EC-6D interface impact query — a deterministic,
witness-backed list of classes implementing an interface plus the import sites
consuming it, with explicit unknowns/barriers, without a compiler;
(2) policy-scoped relative module-file resolution with occurrence-level
provenance; (3) positive-only structural export-name publication that never
fabricates binding.

## 7. Symbol identity conventions

Path-scoped identity binds class and interface declarations to the source path;
members derive from owner + kind + static/instance. File-level variables use the
`variable` discriminator with path + written name. Top-level functions, enums,
namespaces, imports and invocation placeholders retain discriminator + lexical
name and may converge across files. Heritage targets use separate file-scoped,
declaration-less `type` nodes. See the [identity document](../ecmascript-symbol-identity.md).

## 8. Relationship and evidence classifications

| Fact | Edge | Evidence |
| --- | --- | --- |
| Declarations, containment, file links, imports, export entries/edges, EC-6D occurrence facts | `declares`, `contains`, `imports`, `exports`, EC-6D internal kinds | Structural |
| Relative module resolution | `resolves-to` | Resolved (policy-scoped: a file target only) |
| Prototype idioms (JS; shared code available to TS without a dedicated fixture) | `inherits` | Derived |
| Invocation spellings | `invokes-name` | Structural |
| Confirmed interface implementations | none stored; computed at query | Structural join over the published inventory (binding route `import`/`same-file`) |

`calls`/`references` are never emitted.

## 9. Representative source examples

```typescript
// service.ts
import type { Logger } from "./logger";        // import, type-only
import { Helpers } from "./helpers";            // import, value

export interface Renderable { render(): void }  // interface + callable member

export class Button implements Renderable {     // structural implements
  render(): void { return; }                    // callable member
}
```

```typescript
// app.ts
import { Button } from "./service";
const b = new Button();                         // invokes-name (Structural)
```

## 10. Supported query examples

```csharp
// Locate the interface node first (exact qualified lookup returns candidates;
// see the consumer guide for expectation setting), then:
var impact = await publication.GetInterfaceImpactV1Async(interfaceNodeId);
// impact.Confirmed: classes implementing the interface with binding route + witness steps
// impact.Consumers: files importing the name, with per-occurrence spans
// impact.Unknowns: classified reasons (shadowing, ambient, re-export barrier, ...)
// impact.Coverage: evaluated/unresolved/unsupported counts and truncation state
```

Module and export questions use graph queries over `imports`/`resolves-to`/
`exports` facts (exact-name lookup, declarations-in-file, containment), within
the documented scope above. Do not expect compiler symbol resolution for call
targets or type uses.

## 11. Partial and unsupported features

Partial: member coverage subset, export surface (positive-only), import binding
retention (specifier/local name/type-only only). Unsupported: parameters,
generic parameters, enum members, anonymous class/function identity, decorator
mapping, re-export publication, `export =`, CommonJS export modelling, import
symbol binding, type resolution, `calls`/`references`, package (`node_modules`)
intelligence, `.astro` files.

## 12. Context-dependent functionality

- Module resolution is policy-scoped (`relative-v1`) and inventory-local: the
  target file must be indexed by the same plugin; bare specifiers and external
  packages never resolve.
- Interface impact requires a publication indexed by the corrected EC-6D p10
  provider; older publications refuse with a reindex instruction.
- Export fate: allowlisted syntactic forms only; occurrence-level export
  completeness is never claimed.

## 13. Inherent technical limitations

Tree-sitter has no symbol table: names are never bound to declarations except
through the EC-6D single-hop join, which is deliberately bounded (no transitive
re-export closure, no call/type-use conclusions). Same-name top-level symbols
converge across files. Compiler-equivalent validation, `tsconfig` path mapping,
and workspace/package resolution are outside scope.

## 14. Future improvement opportunities

Tracked in the [improvement backlog](improvement-backlog.md): enum members,
parameters, generic parameters, stable overload/top-level identities, decorator
mapping, EC-6D widening (multi-hop re-export, occurrence attribution reasons),
CI-2 resolved calls/references, DI-3 npm/workspace intelligence.

## 15. Platform and dependency requirements

`net10.0`; `Andirit.TreeSitter` with per-RID natives; no other runtime
dependency. Windows x64 consumer evidence is recorded; Linux x64 carries native
source qualification; macOS ARM64 is asset-evidence level.

## 16. Relevant tests and qualification evidence

- Catalogue anchors EC-D/I/H/M/C/F/5/6B/6C with their fixture files under
  `tests/Andirit.TreeSitter.Tests/`.
- EC-6D: `docs/implementation/ec6d-impl-01/*`, independent review
  `docs/reviews/ec6d-qual-02/`, acceptance `docs/decisions/ec6d-owner-02-acceptance.md`
  (**ACCEPTED WITH QUALIFICATIONS**: published-fact trust boundary, platform
  qualification via hosted CI, operational qualification, bounded analysis).
- `TreeSitterCapabilityContractTests` binds advertised capability flags to
  produced coverage.

## 17. Released version availability

`0.2.0-preview.9` (verified present at tag `v0.2.0-preview.9`). The EC-6D
interface impact implementation and the EC-6C.2 export publication are present
in the tag; `CHANGELOG.md` does not itemise EC-6D — recorded as a documentation
gap in the [verification report](verification-report.md), not a capability gap.
