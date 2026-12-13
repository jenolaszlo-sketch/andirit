# Elixir language profile

**Status:** current capability profile, recorded 2026-12-10.
**Baseline:** commit `9f64fe7`, released package `Andirit.TreeSitter` `0.2.0-preview.9`.
**Canonical catalogue:** [language feature matrix](../language-feature-matrix.md).
**Roadmap:** [language support roadmap](../language-support-roadmap.md).

## 1. Overview

`TreeSitterElixirPlugin` (plugin ID `penghou.hetu.tree-sitter.elixir`, language
`elixir`) parses `.ex`/`.exs` with the pinned official
`tree-sitter-elixir` grammar (v0.3.5, ABI 14, natives checked into the
repository) and extracts modules, functions (with written arity), imports and
invocation names. Elixir is the second-oldest supported language and remains
purely structural: no `calls`, no `references`, no inheritance facts — the
plugin deliberately does not advertise `Inheritance` because it emits none.
The [language roadmap](../language-support-roadmap.md) names Elixir
modernization the primary Elixir improvement theme.

## 2. Installation and configuration

```sh
dotnet add package Andirit --version 0.2.0-preview.9
dotnet add package Andirit.TreeSitter --version 0.2.0-preview.9
```

```csharp
await using var host = new AndiritHostBuilder()
    .AddTreeSitterElixirPlugin()   // Andirit.TreeSitter namespace
    .Build();
```

Natives (`tree-sitter-elixir` v0.3.5/ABI 14) are checked into the package for
`win-x64`, `linux-x64`, `osx-arm64`; the pinned ABI is validated at load and
unsupported runtimes report `ProviderUnavailable`.

## 3. Provider architecture and analysis approach

1. **Profile** (`ElixirExtractionProfile.cs`): module target set is
   `defmodule`/`defprotocol`; callable definitions are `def`, `defp`,
   `defmacro`, `defmacrop`, `defguard`, `defguardp`, `defdelegate`. Functions
   carry their written name and arity.
2. **Imports and aliases**: `alias`/`import`/`require`/`use` observe written
   module targets; aliases are not expanded into bound references.
3. **Invocations**: definition heads, attribute and control forms are skipped;
   ordinary call sites emit `invokes-name` with Structural evidence.
4. **Lifecycle**: per-file units; malformed regions keep valid facts and report
   `elixir.parse-error` with partial coverage; undecodable files are cleared
   with a warning; script (`.exs`) invocations scope to their file.

## 4. Supported file types

`.ex`, `.exs`.

## 5. Comprehensive capability matrix

Legend — **S**upported · **P**artial · **N**ot implemented · **C**ontext-dependent ·
**NA** · **U**. Evidence: **St**, **R**, **D**, **I**.

This table is generated from the canonical capability registry (capability-registry.json, schema 1.0.0) by dotnet run --project tools/Andirit.LanguageRegistry -- generate. Do not hand-edit it; edit the registry and regenerate. Legend — support: **S**upported within documented scope · **P**artially supported · **N**ot implemented · **C**ontext-dependent · **NA** not applicable · **U**nassessed. Evidence: **St**ructural, **R**esolved, **D**erived, **I**nferred, recorded independently of support.
<!-- registry:begin feature-matrix -->

**Common capabilities** (full legend and cross-language matrix: [README section B](../../README.md#b-common-language-capability-matrix)):

| Capability | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Source discovery (`source-discovery`) | S (supported within documented scope) | St | .ex/.exs with pinned ABI validation at load. |
| Declaration discovery (`declaration-discovery`) | P (partial) | St | Modules (defmodule/defprotocol) and named callables incl. macro/guard/delegate forms with written arity. Limitations: structs, typespecs, parameters and defimpl not mapped. |
| Symbol identity (`symbol-identity`) | P (partial) | St | Name-derived module/function identity with written arity metadata. |
| Qualified symbol lookup (`qualified-lookup`) | S (supported within documented scope) | St | Exact lookup over module/function names; Elixir symbols carry the language property for discovery filters. |
| Containment (`containment`) | S (supported within documented scope) | St | Module containment of function declarations; declarations cover whole definitions. |
| Invocation discovery (`invocation-discovery`) | S (supported within documented scope) | St | invokes-name excluding definition heads, attributes and control forms; .exs invocations scoped to their file. Limitations: never resolves to a callee. |
| Resolved calls (`resolved-calls`) | N (not implemented) | — | Not implemented. |
| Reference discovery and resolution (`reference-resolution`) | N (not implemented) | — | No resolved references. |
| Import discovery (`import-discovery`) | S (supported within documented scope) | St | alias/import/require/use observe written module targets. Limitations: aliases are not expanded into bound references. |
| Module resolution (`module-resolution`) | N (not implemented) | — | Module targets observed but never resolved. |
| Export intelligence (`export-intelligence`) | N (not implemented) | — | Not implemented. |
| Type intelligence (`type-intelligence`) | N (not implemented) | — | Typespecs and type definitions are skipped. |
| Dependency relationships (`dependency-relationships`) | N (not implemented) | — | mix.exs is not analyzed. |
| Project-level analysis (`project-analysis`) | N (not implemented) | — | Mix projects are not analyzed. |
| Diagnostics (`diagnostics`) | S (supported within documented scope) | St | elixir.parse-error; undecodable files warn and clear their units. |
| Partial-source handling (`partial-source`) | S (supported within documented scope) | St | Valid sibling facts retained; undecodable units clear with a warning. |
| Incremental indexing (`incremental-indexing`) | S (supported within documented scope) | St | Per-file units; undecodable units cleared. |
| Impact analysis (`impact-analysis`) | P (partial) | St | Structural traversals (imports/contains) only. |
| MCP query applicability (`mcp-query`) | P (partial) | St | Structural nodes and declarations over the MCP surface; no resolved call/reference relationships. |

**Catalogue features**:

| Feature | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Module declaration (`declaration.module`) | S (supported within documented scope) | St | defmodule/defprotocol map to type nodes. |
| Struct declaration (`declaration.struct`) | N (not implemented) | — | defstruct has no dedicated mapping. |
| Interface declaration (`declaration.interface`) | P (partial) | St | defprotocol maps to a type node. Limitations: defimpl not mapped; protocol implementation not established. |
| Type alias declaration (`declaration.type-alias`) | N (not implemented) | — | @type/@opaque skipped. |
| Callable declaration (`declaration.callable`) | S (supported within documented scope) | St | def/defp/defmacro/defguard/defdelegate forms with written arity. |
| Field declaration (`declaration.field`) | N (not implemented) | — | No field mapping. |
| Parameter declaration (`declaration.parameter`) | N (not implemented) | — | Parameters not emitted. |
| Nested declaration (`declaration.nested`) | P (partial) | St | Declarations cover whole definitions (enclosing-symbol support). Limitations: anonymous functions have no independent identity. |
| Anonymous function declaration (`declaration.anonymous-function`) | N (not implemented) | — | Anonymous functions have no identity (stoplist). |
| Merged declaration (`declaration.merged`) | P (partial) | St | Same name/arity function clauses are separate written occurrences. Limitations: clause-level semantics not extracted. |
| Containment relationship (`relationship.contains`) | S (supported within documented scope) | St | Module containment of functions. |
| Declares relationship (`relationship.declares`) | S (supported within documented scope) | St | Whole-definition spans. |
| Implements relationship (`relationship.implements`) | N (not implemented) | — | defimpl not mapped. |
| Module import (`module.import`) | S (supported within documented scope) | St | alias/import/require/use written module targets. |
| Module export (`module.export`) | N (not implemented) | — | Not implemented. |
| Depends-on relationship (`relationship.depends-on`) | N (not implemented) | — | mix.exs not analyzed. |
| Calls relationship (`relationship.calls`) | N (not implemented) | — | Never emitted. |
| Invokes-name relationship (`relationship.invokes-name`) | S (supported within documented scope) | St | Definition heads, attributes and control forms skipped; .exs scoping. |
| References relationship (`relationship.references`) | N (not implemented) | — | Never emitted. |
| Type reference (`type.reference`) | N (not implemented) | — | Typespecs skipped. |
| Alias relationship (`relationship.alias`) | P (partial) | St | alias/import/require/use written targets. Limitations: aliases not expanded. |
| Union type (`type.union`) | N (not implemented) | — | Specs skipped. |
| Macro declaration boundary (`language.macro-boundary`) | P (partial) | St | defmacro/defmacrop are callables; expansion is not modelled. |
| Annotation (`language.annotation`) | C (context-dependent) | — | Module attributes are skipped (dialect-dependent). |
| Callable overload (`callable.overload`) | P (partial) | St | Written arity distinguishes same-name functions. Limitations: not C# overload resolution. |

**Language-specific capabilities**:

| Capability | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Typespecs and type definitions (`elixir.typespecs`) | N (not implemented) | — | Module attributes are skipped. |
| Behaviour declarations (`elixir.behaviours`) | N (not implemented) | — | Attributes are skipped. |
| Protocol implementation (`elixir.protocol-implementation`) | N (not implemented) | — | defimpl is not mapped; protocol equivalence not established. |
| Pipeline invocation intelligence (`elixir.pipeline-invocations`) | N (not implemented) | — | Pipeline operators are not interpreted. |
| Mix project intelligence (`elixir.mix-projects`) | N (not implemented) | — | Not analyzed. |
| OTP architectural intelligence (`elixir.otp-intelligence`) | N (not implemented) | — | Not implemented. |
| Phoenix and Ecto intelligence (`elixir.phoenix-ecto`) | N (not implemented) | — | Not implemented. |

Not applicable to Elixir: Namespace declaration (`declaration.namespace`); Class declaration (`declaration.class`); Trait declaration (`declaration.trait`); Enum declaration (`declaration.enum`); Enum member declaration (`declaration.enum-member`); Constructor declaration (`declaration.constructor`); Property declaration (`declaration.property`); Generic parameter declaration (`declaration.generic-parameter`); Inheritance relationship (`relationship.inherits`); Trait implementation relationship (`relationship.trait-implementation`); JavaScript prototype inheritance (`javascript.prototype-inheritance`); JavaScript CommonJS (`javascript.commonjs`); Intersection type (`type.intersection`); Mapped type (`type.mapped`); Conditional type (`type.conditional`); Decorator (`language.decorator`); Go embedding (`go.embedding`); Go implicit interface satisfaction (`go.implicit-interface`); Callable extension (`callable.extension`); Kotlin companion object (`kotlin.companion-object`); Sealed type (`type.sealed`); TypeScript interface binding (EC-6D) (`typescript.interface-binding`).
<!-- registry:hash sha256:2ee5360d63b117ffc14257f262a1a678c9f1d5efa75f5b2a940feaabd6d92267 -->
<!-- registry:end feature-matrix -->

Particularly useful: module/function navigation with written arities is exactly
the shape of cross-module orientation questions an agent asks about an unfamiliar
Elixir codebase ("which module defines `handle_call/3`"), and script vs library
scoping keeps `.exs` invocations from leaking across files.

## 7. Symbol identity conventions

Modules and functions are name-derived with language qualifiers; Elixir symbols
carry the `language` property so discovery filters apply uniformly. A function's
arity is part of its written declaration metadata. Same-name declarations
converge per the shared structural identity rules.

## 8. Relationship and evidence classifications

| Fact | Edge | Evidence |
| --- | --- | --- |
| Modules, functions, containment, file links | `declares`, `contains` | Structural |
| `alias`/`import`/`require`/`use` targets | `imports` | Structural |
| Call sites | `invokes-name` | Structural |
| Nothing else | — | `calls`/`references`/`inherits`/`implements` never emitted; `exercised-by` not derived |

## 9. Representative source examples

```elixir
defmodule MyApp.Accounts do            # module -> type
  alias MyApp.Repo                     # imports edge (Structural)
  import Ecto.Query

  @spec find(String.t()) :: User.t() | nil   # skipped
  def find(email), do: Repo.get_by(User, email: email)   # function + invokes-name
  defp helpers(email), do: String.downcase(email)        # private function
end
```

## 10. Supported query examples

```csharp
var lookup   = await publication.FindSymbolAsync("MyApp.Accounts");
var decls    = await publication.GetDeclarationsInFileAsync("lib/my_app/accounts.ex");
var members  = await publication.GetNeighborhoodAsync(moduleNodeId, [CodeEdgeKinds.Contains]);
var imports  = await publication.GetNeighborhoodAsync(moduleNodeId, [CodeEdgeKinds.Imports]);
```

There are no resolved caller/callee queries for Elixir; `invokes-name`
traversal is available through the generic neighborhood query with explicit
edge kinds.

## 11. Partial and unsupported features

Partial: clause granularity, guard/macro/protocol declaration recognition
without semantics. Unsupported: behaviours, structs, typespecs, `defimpl`,
pipeline analysis, Mix/OTP/Phoenix/Ecto intelligence, aliases-as-references,
semantic calls/references.

## 12. Context-dependent functionality

- `.exs` scripts scope invocation facts to their file.
- A parse error makes produced relationship kinds Partial for the session;
  undecodable files warn and clear their units without setting the pre-existing
  parse-error flag for other kinds.

## 13. Inherent technical limitations

No semantic model: macro-generated code is invisible, aliases are unexpanded,
and dynamic dispatch (`apply`, `Kernel.apply`, protocol dispatch) is not
analysable. Coverage counts reflect emitted observations, not all grammar sites.

## 14. Future improvement opportunities

Tracked in the [improvement backlog](improvement-backlog.md) as the primary
Elixir modernization track: `defstruct`, typespecs, `defimpl`/protocol
implementation, behaviours, pipeline/`invokes-name` enrichment, alias
expansion, Mix project intelligence, then a separate semantic milestone.

## 15. Platform and dependency requirements

`net10.0`; `Andirit.TreeSitter` with per-RID Elixir natives; no other runtime
dependency.

## 16. Relevant tests and qualification evidence

- Catalogue anchors EL-D/EL-I with fixtures:
  `tests/Andirit.TreeSitter.Tests/TreeSitterElixirPluginTests.cs`
  (`ExtractAsync_ModelsModulesFunctionsAndContainment`,
  `ExtractAsync_EmitsImportsAndStructuralInvocationsOnly`,
  `ExtractAsync_PreservesValidFactsFromPartialFiles`,
  `ExtractAsync_ReportsCapabilitiesHonestly`,
  `ExtractAsync_ScopesScriptInvocationsToTheirFile`,
  `ExtractAsync_SkipsUndecodableSourcesButClearsTheirUnits`).
- `TreeSitterCapabilityContractTests` pins the honest (no `Inheritance`)
  capability set.

## 17. Released version availability

`0.2.0-preview.9` (verified present at tag `v0.2.0-preview.9`).
