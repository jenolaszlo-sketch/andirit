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

| Capability | Status | Evidence | Notes |
| --- | --- | --- | --- |
| Interfaces and member signatures | P | St | Identifier-named method signatures → `callable`; property signatures → `property` (EC-M). Computed/string/numeric/private names, call/construct/index signatures skipped. |
| Type aliases | P | St | Alias name emitted as `type`; no target binding or expansion. |
| Classes and members | P | St | Methods, accessors, overload signatures, identifier-named fields with modifiers/access (EC-C/EC-F). `accessor` auto-accessors and `abstract_method_signature` skip. |
| Generic declarations | N | — | No type-parameter nodes; generics are not extracted. |
| Module resolution | S (documented scope) | R (policy-scoped) | `relative-v1` only, within the plugin's own indexed inventory; targets a file, never binds a symbol. |
| Import intelligence | P | St | Written specifier, form, written local name, type-only flag, exact spans (EC-6D fact A). |
| Export intelligence | P | St | Positive-only export entries/edges for the accepted allowlist; re-exports, `export =`, CJS exports, attribution completeness excluded. |
| Type-only imports and exports | P | St | Explicit written type-only state captured (statement-level and per-specifier); binding named `type` is not misread as a modifier. |
| Declaration merging | U | — | Same-name same-file declarations converge; legal merging is not verified. |
| TSX | S | St | Separate grammar; JSX is structure, never invocations. |
| Semantic calls | N | — | `invokes-name` is Structural and cannot become `calls`. |
| Semantic references | N | — | No resolved references. |
| Type resolution | N | — | Written type names only; no compiler-equivalent resolution (TS/JS/Elixir cell `NI`). |
| Interface impact (EC-6D) | S (documented scope) | St join over St facts | `GetInterfaceImpactV1Async`: confirmed `implements` bindings (same-file or one-hop import route), importing consumers, classified unknowns, bounded budgets. Requires the `.p10` provider revision. |
| Declaration discovery | P | St | Classes, interfaces, namespaces, enums (node only), functions, methods, arrow/function-expression callables, file-level variables (EC-5). |
| Symbol identity | P | — | Path-scoped for classes/interfaces/variables; top-level functions, enums, namespaces, imports retain name-derived identity with cross-file convergence. |
| Qualified symbol lookup | C | — | Exact lookup succeeds for path-scoped identities; name-derived top-level symbols can converge across files. |
| Diagnostics | S | — | `typescript.parse-error` with partial coverage flags. |
| Partial-source handling | S | St | Valid facts retained; unsupported/missing regions reported, not fabricated. |
| Incremental indexing | S | — | File-unit replacement plus `{language}:modules` rebuild; profile revision bumps invalidate prior units. |
| Impact analysis | P | — | Interface impact V1 plus structural traversals; no resolved call/reference impact. |
| MCP query applicability | N | — | No MCP surface exists (see README common matrix). |

## 6. Language-specific capabilities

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