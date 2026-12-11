# D-LR030 — ANDIRIT-ELIXIR-MODERNIZATION-01 execution package

**Status:** execution-ready successor charter, prepared 2026-12-11 · **Not
authorized for execution by ANDIRIT-LANGUAGE-REGISTRY-01.**

## 1. Objective

Raise the Elixir provider from the current structural subset (modules,
functions with arities, imports, invocation names, diagnostics) to a materially
more useful structural intelligence for developers and agents, with the
assurance obligations of the Penghou standard applied. This is the first
language-specific modernization priority, per the predecessor improvement
backlog tier 1 and the [language roadmap](../language-support-roadmap.md).

## 2. Entry criteria (must be verified at commission start)

1. Admit the canonical capability registry (`capability-registry.json`, schema
   `1.0.0`) and confirm `validate` is clean at the then-current baseline.
2. Independently verify current Elixir support from source and fixtures — do not
   trust the registry as behavioural evidence; it is the claim set to verify.
3. Inspect the pinned `tree-sitter-elixir` v0.3.5 (ABI 14, commit `e2d9e6e…`)
   grammar capabilities for the constructs in §4 and record what the grammar can
   and cannot expose.
4. Record the exact analysis boundaries for dynamic and compile-time constructs
   (macros, `use`/`import` side effects, protocol dispatch, metaprogramming).

## 3. Scope: investigation requirements

1. **Prioritized use cases.** For each candidate construct, name the developer
   or agent question it answers (e.g. "which module defines `handle_call/3`",
   "which modules implement this protocol", "what does this project depend on").
   Rank by usefulness, not feature count.
2. **Cross-file and cross-module relationships.** Evaluate what a bounded,
   deterministic join over existing facts could establish (the EC-6D precedent
   is the model: a structural join with witness proofs and classified unknowns).
3. **Symbol identity and module resolution.** Evaluate alias expansion,
   module-qualified name resolution and same-name module handling across files.
4. **Aliases, imports, requirements and `use`.** Distinguish written targets
   from resolved bindings; never fabricate resolution.
5. **Protocol, behaviour and macro-related limitations.** Define what is
   statically determinable (`@behaviour` wiring, `defimpl` blocks, macro
   declaration sites) and what is not (expansion effects, dynamic dispatch).
6. **Feasibility boundaries for dynamic and compile-time constructs.** Where a
   construct cannot be statically determined, record "not statically
   determinable" rather than an approximation.

## 4. Candidate work items (from the registry improvement records)

| Registry id | Candidate | Complexity | Prerequisites |
| --- | --- | --- | --- |
| `li-elx-01` | `defstruct` declarations with field containment | low | field identity convention |
| `li-elx-02` | typespecs (`@spec`, `@type`, `@opaque`) as structural facts | medium | property design |
| `li-elx-03` | `defimpl` blocks and protocol↔implementation association | medium | `implements` representation choice |
| `li-elx-04` | `@behaviour` wiring facts | low | none |
| `li-elx-05` | within-file alias expansion | medium | identity convention |
| `li-elx-06` | `mix.exs` project/dependency facts | medium | Elixir project model |
| `li-elx-07` | pipeline invocation observations | medium | feasibility investigation (grammar-shape survey) |
| `li-elx-08` | bounded OTP/Phoenix/Ecto pattern inventory | high | `li-elx-04`; scope decision |

Evaluation criteria (from the commission): developer usefulness, agent
usefulness, language semantics, navigation quality, symbol identity
correctness, cross-file resolution, graph correctness, impact analysis quality,
query expressiveness, engineering feasibility, assurance and maintenance cost.
Absolute feature parity is not the objective.

## 5. Required assurance obligations

1. **Independent semantic witness fixtures** for every shipped fact class: exact
   expected nodes, declarations, locations, edges, identities and omissions.
2. **Differential or reference-oracle testing** where a reference implementation
   exists (e.g. Elixir's own compiler data or an independent parser), with the
   oracle independently reviewable — never implementation-produced values as
   ground truth.
3. **Penghou test-quality obligations** proportionate to scope: negative
   controls for each contract boundary, mutation evidence for changed logic
   where the standard's thresholds apply, and honest unsupported/partial-state
   fixtures.
4. **Capability honesty updates:** each shipped item updates the registry cells
   (coverage, evidence, qualification), regenerates documentation, and records
   the qualification evidence. No capability claim may precede its fixtures.

## 6. Explicit non-goals

- No full Elixir semantic analysis (no typespec checking, no expansion
  simulation, no dialyzer-equivalent analysis).
- No change to the shared ECMAScript or C# providers.
- No publication, release tag or remote push.
- No MCP surface.

## 7. Exit criteria

Registry and documentation reflect demonstrated (not intended) capability; the
improvement dispositions moved from candidate to shipped with evidence records;
residual limitations are explicit and accepted or tracked; the terminal report
reconciles every capability claim.