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

| Capability | Status | Evidence | Notes |
| --- | --- | --- | --- |
| Module declarations | S | St | `defmodule`/`defprotocol` map to `type` nodes with containment. |
| Function names and arities | S | St | Written name and arity on `callable` declarations. |
| Multiple function clauses | P | St | Each `def` clause is its own written occurrence; same name/arity clauses converge on one symbol (catalogue `declaration.merged`, Partial, EL-D). Per-clause guard/pattern semantics are not extracted. |
| Guards | P | St | `defguard`/`defguardp` are callables; guard *expressions* are not analysed. |
| Public and private functions | P | St | `defp` is declared like `def`; no accessibility modelling or public-surface analysis. |
| Macros | P | St | `defmacro`/`defmacrop` are callables; expansion is not modelled (macro boundary remains an open design). |
| Protocols | P | St | `defprotocol` maps to a `type` node; `defimpl` is not mapped; protocol implementation is not established. |
| Behaviours | N | — | `@behaviour` attributes are skipped. |
| Structs | N | — | `defstruct` has no dedicated mapping. |
| Typespecs | N | — | `@spec`/`@type` are skipped; no type facts. |
| Alias and import resolution | P | St | Written targets observed; no expansion or binding. |
| Pipeline invocation intelligence | N | — | Pipeline operators are not interpreted. |
| Mix projects | N | — | `mix.exs` is not analysed; no project or dependency graph. |
| OTP architectural intelligence | N | — | No supervision-tree or application-structure facts. |
| Phoenix and Ecto intelligence | N | — | No framework knowledge; plain syntax only. |
| Containment / declarations | S | St | Modules contain functions with exact spans. |
| Import discovery | S | St | `alias`/`import`/`require`/`use` as `imports` edges. |
| Invocation discovery | S | St | `invokes-name` to declaration-less callables. |
| Resolved calls / references / inheritance | N | — | Never emitted; negative assertions pin this. |
| Diagnostics | S | — | `elixir.parse-error` with partial coverage. |
| Partial-source handling | S | St | Partial files retain valid facts; undecodable units clear. |
| Incremental indexing | S | — | File-unit replacement; plugin-version bumps invalidate units. |
| Impact analysis | P | — | Structural traversals only (imports/contains); no resolved impact. |
| MCP query applicability | N | — | No MCP surface exists. |

## 6. Language-specific capabilities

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