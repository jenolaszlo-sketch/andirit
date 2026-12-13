# JavaScript language profile

**Status:** current capability profile, recorded 2026-12-10.
**Baseline:** commit `9f64fe7`, released package `Andirit.TreeSitter` `0.2.0-preview.9`.
**Canonical catalogue:** [language feature matrix](../language-feature-matrix.md).
**Related canonical documents:** [ECMAScript symbol identity](../ecmascript-symbol-identity.md) ·
[ECMAScript module resolution](../ecmascript-module-resolution.md).

TypeScript is documented separately in [typescript.md](typescript.md). Both
plugins share one extraction profile, but they are distinct plugins, languages,
grammars and capability cells.

## 1. Overview

`TreeSitterJavaScriptPlugin` (plugin ID `penghou.hetu.tree-sitter.javascript`,
language `javascript`) parses `.js`/`.mjs`/`.cjs`/`.jsx` with the pinned
JavaScript grammar (v0.25.0/ABI 15) and extracts the same structural subset as
TypeScript — declarations, containment, written imports, invocation spellings,
heritage, export names, relative module resolution — plus JavaScript-only
Derived prototype-inheritance facts. Class identity and member rules match the
shared path-scoped policy.

## 2. Installation and configuration

```sh
dotnet add package Andirit --version 0.2.0-preview.9
dotnet add package Andirit.TreeSitter --version 0.2.0-preview.9
```

```csharp
await using var host = new AndiritHostBuilder()
    .AddTreeSitterJavaScriptPlugin()   // Andirit.TreeSitter namespace
    .Build();
```

Natives (`tree-sitter-javascript` v0.25.0/ABI 15) ride in the package for
`win-x64`, `linux-x64`, `osx-arm64` through the pinned `TreeSitter.DotNet`
binding; no runtime downloads. JSX is handled by this grammar — the TypeScript
plugin does not index `.js`/`.jsx` files.

## 3. Provider architecture and analysis approach

Same shared ECMAScript profile and session as TypeScript (see
[typescript.md §3](typescript.md)). Differences:

1. One `EcmaScriptExtractionProfile` implementation runs under both plugins;
   capability and extension selection differ, not the walker.
2. The resolver (`relative-v1`) is per-plugin-inventory: a JavaScript import
   never resolves into the TypeScript plugin's files and vice versa.
3. Prototype idioms are emitted as `inherits` with **Derived** evidence from
   shared code that TypeScript can also reach (without a dedicated TS fixture).

## 4. Supported file types

`.js`, `.mjs`, `.cjs`, `.jsx`.

## 5. Comprehensive capability matrix

Legend — **S**upported · **P**artial · **N**ot implemented · **C**ontext-dependent ·
**NA** · **U**. Evidence: **St**, **R**, **D**, **I**.

This table is generated from the canonical capability registry (capability-registry.json, schema 1.0.0) by dotnet run --project tools/Andirit.LanguageRegistry -- generate. Do not hand-edit it; edit the registry and regenerate. Legend — support: **S**upported within documented scope · **P**artially supported · **N**ot implemented · **C**ontext-dependent · **NA** not applicable · **U**nassessed. Evidence: **St**ructural, **R**esolved, **D**erived, **I**nferred, recorded independently of support.
<!-- registry:begin feature-matrix -->

**Common capabilities** (full legend and cross-language matrix: [README section B](../../README.md#b-common-language-capability-matrix)):

| Capability | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Source discovery (`source-discovery`) | S (supported within documented scope) | St | .js/.mjs/.cjs/.jsx via the JavaScript grammar. |
| Declaration discovery (`declaration-discovery`) | P (partial) | St | Classes, functions, constructor/methods/accessors, identifier-named fields, file-level variables. Limitations: identifier-named members only; parameters and generics not emitted. |
| Symbol identity (`symbol-identity`) | P (partial) | St | Path-scoped class/interface identity with owner-derived members. Limitations: name-derived top-level identities converge across files. |
| Qualified symbol lookup (`qualified-lookup`) | C (context-dependent) | St | Exact lookup for path-scoped class identities. Limitations: name-derived top-level identities converge across files. |
| Containment (`containment`) | S (supported within documented scope) | St | Class and file containment for emitted members. |
| Invocation discovery (`invocation-discovery`) | S (supported within documented scope) | St | invokes-name for call/new spellings; literal require becomes an import, not an invocation. Limitations: never resolves to a callee; JSX elements and dynamic targets excluded. |
| Resolved calls (`resolved-calls`) | N (not implemented) | — | Not implemented; negative fixture assertions pin this. |
| Reference discovery and resolution (`reference-resolution`) | N (not implemented) | — | No resolved references. |
| Import discovery (`import-discovery`) | S (supported within documented scope) | St | ESM imports and literal require as imports to placeholder type nodes. Limitations: dynamic require cannot establish an import; import binding names not retained pre-EC-6D. |
| Module resolution (`module-resolution`) | S (supported within documented scope) | R | relative-v1 policy incl. literal require. Limitations: bare specifiers and packages never resolve; escaped specifiers rejected. |
| Export intelligence (`export-intelligence`) | P (partial) | St | Same structural export publication allowlist; EC-5 direct-export modifier metadata on file variables. Limitations: CommonJS export assignment excluded; no declaration attribution or binding. |
| Type intelligence (`type-intelligence`) | N (not implemented) | — | No type intelligence for plain JavaScript. |
| Dependency relationships (`dependency-relationships`) | N (not implemented) | — | No package or project dependency facts. |
| Project-level analysis (`project-analysis`) | N (not implemented) | — | No project-level join beyond per-file units. |
| Diagnostics (`diagnostics`) | S (supported within documented scope) | St | javascript.parse-error with partial coverage flags. |
| Partial-source handling (`partial-source`) | S (supported within documented scope) | St | Valid facts retained incl. the .mjs pipeline. |
| Incremental indexing (`incremental-indexing`) | S (supported within documented scope) | St | Per-file units plus the modules unit. |
| Impact analysis (`impact-analysis`) | P (partial) | St | Structural traversals (imports/heritage) only. |
| MCP query applicability (`mcp-query`) | P (partial) | St | Structural nodes and declarations over the MCP surface; no resolved call/reference relationships. |

**Catalogue features**:

| Feature | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Module declaration (`declaration.module`) | P (partial) | St | File nodes act as module boundaries. |
| Class declaration (`declaration.class`) | S (supported within documented scope) | St | Path-scoped class identity incl. constructors and combined static accessors. |
| Callable declaration (`declaration.callable`) | S (supported within documented scope) | St | Functions, methods, accessors and named expression callables. |
| Constructor declaration (`declaration.constructor`) | S (supported within documented scope) | St | Constructor methods. |
| Field declaration (`declaration.field`) | S (supported within documented scope) | St | Class fields and .mjs/.js file-level variables. Limitations: computed and private names skipped. |
| Property declaration (`declaration.property`) | S (supported within documented scope) | St | Class fields as property members. |
| Parameter declaration (`declaration.parameter`) | N (not implemented) | — | Parameters not emitted. |
| Nested declaration (`declaration.nested`) | P (partial) | St | Nested class declarations retain their owner. Limitations: inline callbacks attributed to the surrounding scope. |
| Generic parameter declaration (`declaration.generic-parameter`) | N (not implemented) | — | Generics are not a JavaScript construct; TypeScript generic handling is the capability. |
| Anonymous function declaration (`declaration.anonymous-function`) | P (partial) | St | Named function expressions receive callables. Limitations: no independent identity for inline callbacks. |
| Merged declaration (`declaration.merged`) | P (partial) | St | Same-file same-name variables share a candidate identity. Limitations: conflicting same-file modifiers are a documented limitation. |
| Containment relationship (`relationship.contains`) | S (supported within documented scope) | St | Class and file containment. |
| Declares relationship (`relationship.declares`) | S (supported within documented scope) | St | Per-declaration locations. |
| Inheritance relationship (`relationship.inherits`) | S (supported within documented scope) | St+D | Structural extends plus Derived prototype idioms. Limitations: prototype mutations and dynamic bases unresolved. |
| Module import (`module.import`) | S (supported within documented scope) | St | ESM imports and literal require as imports to placeholder nodes. Limitations: dynamic require cannot establish an import. |
| Module export (`module.export`) | P (partial) | St | Same allowlist; EC-5 direct-export modifier on file variables. Limitations: CommonJS export assignment excluded. |
| Depends-on relationship (`relationship.depends-on`) | N (not implemented) | — | Not implemented. |
| Calls relationship (`relationship.calls`) | N (not implemented) | — | Never emitted; negative assertions pin this. |
| Invokes-name relationship (`relationship.invokes-name`) | S (supported within documented scope) | St | call/new spellings; literal require becomes an import. |
| References relationship (`relationship.references`) | N (not implemented) | — | Never emitted. |
| Type reference (`type.reference`) | N (not implemented) | — | Applies only to optional TypeScript-in-JavaScript dialects. |
| Alias relationship (`relationship.alias`) | N (not implemented) | — | Not implemented. |
| JavaScript prototype inheritance (`javascript.prototype-inheritance`) | S (supported within documented scope) | D | Object.create, new Y(), util.inherits and Object.setPrototypeOf idioms emit inherits with Derived evidence. Limitations: dynamic bases, shadowed builtins and runtime prototype state unresolved. |
| JavaScript CommonJS (`javascript.commonjs`) | C (context-dependent) | St | Literal require becomes an import; relative literal require can resolve to a target file. Limitations: dynamic/template require excluded; exports/module.exports excluded. |
| Union type (`type.union`) | N (not implemented) | — | Applies only to optional typed dialects. |
| Intersection type (`type.intersection`) | N (not implemented) | — | Applies only to optional typed dialects. |
| Decorator (`language.decorator`) | C (context-dependent) | — | Depends on configured dialect. |
| Callable overload (`callable.overload`) | NA (not applicable) | — | JavaScript has no overload declaration construct. |

Not applicable to JavaScript: Namespace declaration (`declaration.namespace`); Struct declaration (`declaration.struct`); Interface declaration (`declaration.interface`); Trait declaration (`declaration.trait`); Enum declaration (`declaration.enum`); Enum member declaration (`declaration.enum-member`); Type alias declaration (`declaration.type-alias`); Implements relationship (`relationship.implements`); Trait implementation relationship (`relationship.trait-implementation`); Mapped type (`type.mapped`); Conditional type (`type.conditional`); Go embedding (`go.embedding`); Go implicit interface satisfaction (`go.implicit-interface`); Macro declaration boundary (`language.macro-boundary`); Annotation (`language.annotation`); Callable extension (`callable.extension`); Kotlin companion object (`kotlin.companion-object`); Sealed type (`type.sealed`); TypeScript interface binding (EC-6D) (`typescript.interface-binding`).
<!-- registry:hash sha256:e10ec2a261f8fdadec55dc862ea4ddc5fef3afc0d6f6c67bb82006a46ae27ff3 -->
<!-- registry:end feature-matrix -->

Particularly useful: the Derived prototype-inheritance observations — a
structural plugin can honestly report *some* inheritance facts while every name
match stays explicitly non-resolved. The prototype set is the clearest example
of Derived evidence inside a structural provider.

## 7. Symbol identity conventions

Path-scoped class/interface identity with owner-derived member identity;
file-level variables use the `variable` discriminator with path + written name;
top-level functions, imports and invocation placeholders retain name-derived
identity (cross-file convergence). See the [identity document](../ecmascript-symbol-identity.md).

## 8. Relationship and evidence classifications

| Fact | Edge | Evidence |
| --- | --- | --- |
| Declarations, containment, imports, export entries/edges, invocations | `declares`, `contains`, `imports`, `exports`, `invokes-name` | Structural |
| Relative module files | `resolves-to` | Resolved (policy-scoped, file target) |
| Prototype idioms | `inherits` | Derived |
| Semantic calls/references | — | never emitted |

## 9. Representative source examples

```javascript
// src/button.js
export class Button { constructor(label) { this.label = label; } }   // class + member

const Button2 = class { };            // class expression: name-based form only
export const version = "1.0";          // file-level variable with export modifier

// src/app.js
const { Button } = require("./button");        // literal require -> import
const b = new Button("go");                     // invokes-name (Structural)

// src/legacy.js
LegacyButton.prototype = Object.create(Button.prototype);  // inherits (Derived)
```

## 10. Supported query examples

```csharp
var lookup = await publication.FindSymbolAsync("Button");   // candidates; path-scoped where applicable
var decls  = await publication.GetDeclarationsInFileAsync("src/button.js");
var deps   = await publication.GetNeighborhoodAsync(fileNodeId, [CodeEdgeKinds.Imports, CodeEdgeKinds.ResolvesTo]);
```

Traversals (`FindCallersAsync`/`FindCalleesAsync`) return no resolved call edges
for this plugin; structural `imports`/`inherits` traversal remains available via
the graph query API with explicit edge-kind selection.

## 11. Partial and unsupported features

Partial: member subset; CommonJS `require` capture (dynamic/template forms
excluded); export surface; prototype idioms. Unsupported: parameters, generics,
semantic resolution of any kind, `module.exports` modelling, decorators,
computed member names, anonymous class identity, package (`node_modules`)
resolution.

## 12. Context-dependent functionality

- Module resolution is policy-scoped (`relative-v1`) and plugin-local; escaped
  specifiers are rejected rather than truncated (EC-6B-R1).
- Whether a construct counts as import vs. invocation depends on written form
  (literal `require` inside `export =` is captured as a separate site while the
  outer form stays unsupported).
- `.mjs` variables are indexed through the JavaScript pipeline.

## 13. Inherent technical limitations

No symbol table, no runtime evaluation, no bundler semantics; dynamic
`require`, prototype mutation and shadowing are out of reach; same-name
top-level declarations converge; a resolved module file is not a resolved symbol
binding.

## 14. Future improvement opportunities

Tracked in the [improvement backlog](improvement-backlog.md): parameters,
anonymous/class-expression ownership, CommonJS export modelling, decorators,
CI-2 resolved calls/references, DI-3 npm/workspace intelligence.

## 15. Platform and dependency requirements

`net10.0`; `Andirit.TreeSitter` with per-RID natives; no other runtime
dependency.

## 16. Relevant tests and qualification evidence

- Catalogue anchors EC-D/I/H/C/F/5/6B/6C, JavaScript fixtures in
  `tests/Andirit.TreeSitter.Tests/` (class identity, members, exports, module
  resolution, lifecycle).
- Derived prototype assertions:
  `TreeSitterJavaScriptPluginTests.ExtractAsync_DerivesPrototypeInheritanceAsDerivedEvidence`.

## 17. Released version availability

`0.2.0-preview.9` (verified present at tag `v0.2.0-preview.9`).
