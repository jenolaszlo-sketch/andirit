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

| Capability | Status | Evidence | Notes |
| --- | --- | --- | --- |
| Classes and members | P | St | Constructor, methods, accessors, identifier-named fields with written metadata (EC-C/EC-F). |
| Prototype relationships | P | D | Four idioms assert Derived `inherits`: `Object.create`, `new Y()`, `util.inherits`, `Object.setPrototypeOf`. Arbitrary mutation, shadowed builtins, runtime prototype state are unresolved. |
| CommonJS | P | St | Literal `require` becomes an import to a placeholder `type`; resolution to a target file only under `relative-v1`. Export graph (`exports.x`, `module.exports`) is excluded. |
| ES modules | P | St | `import`/`export` written forms; export entries positive-only. |
| Module resolution | S (documented scope) | R (policy-scoped) | Relative literal specifiers, ordered suffixes, `index`; plugin inventory only. |
| Export intelligence | P | St | Allowlisted direct/type-only/default forms; no binding, no completeness claim. |
| JSX | S (structure only) | St | JSX elements are structure, never invocations; `.jsx` handled by the JavaScript grammar. |
| Dynamic language patterns | P | St | Arrow/function-expression callables, invocation spellings; `invokes-name` is Structural. Computed member names, dynamic require/template specifiers and unnameable targets are excluded. |
| Declarations | P | St | Classes, functions, file-level variables (EC-5), callables; no namespaces, no aliases, no enums. |
| Interfaces/type aliases | NA | — | ECMAScript constructs (not implemented for TS dialects either). |
| Semantic calls / references | N | — | Never emitted (negative assertions in fixtures). |
| Type intelligence | N | — | None for plain JavaScript. |
| Declaration merging | U | — | Same-name same-file functions/variables converge; merging not verified. |
| Diagnostics | S | — | `javascript.parse-error` with partial coverage. |
| Partial-source handling | S | St | Valid facts retained; `.mjs` pipeline covered. |
| Incremental indexing | S | — | File-unit replacement + `{language}:modules` rebuild. |
| Impact analysis | P | — | Structural traversals only (imports/heritage), no resolved impact. |
| MCP query applicability | N | — | No MCP surface exists. |

## 6. Language-specific capabilities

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