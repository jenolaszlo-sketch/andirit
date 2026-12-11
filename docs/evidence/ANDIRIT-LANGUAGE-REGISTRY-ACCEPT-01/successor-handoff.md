# Successor handoffs — D-LA127, D-LA128

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01 · **Recorded:** 2026-12-11.
Neither successor is commenced here.

## D-LA127 — ANDIRIT-LANGUAGE-COMPETITIVE-01 handoff

### Comparison dimensions available from the canonical registry

| Registry dimension | Use in comparison |
| --- | --- |
| `support` (S/P/N/C/NA/U) per capability × language | Direct capability grid rows, comparable against competitor capability claims |
| `evidence` (St/R/D/I) | Distinguishes structural from resolved claims before comparing "find implementations" answers |
| `qualification` (independently-qualified / accepted-with-qualifications / fixture-verified / inspected / negative-evidence / not-assessed) | Confidence tier for each claim; competitors' claims must be tiered the same way |
| `limitations` / `extent` | Scope-normalized comparisons (identical question, identical boundary) |
| `release` / `releaseStatus` | Only compare claims that are actually shipped in a published package |
| `commonCapabilities` (19) | The neutral question set a comparator can be probed against |
| `languageCapabilities` (22) | Language-specific claims (e.g. `csharp.call-hierarchy`, `verse.subscription`) |
| `evidence.reference` | Reproducible probe fixtures per capability |

### Capability semantics requiring normalization between products

1. "Find usages" — declaration-level occurrence, call-site, type-use, and
   string/comment mention are different answers; map each to Andirit's
   `relationship.references` (R) vs `invokes-name` (St) vs `verse-mentions-name`.
2. "Find implementations" — explicit adoption vs. structural satisfaction vs
   dispatched runtime target; Andirit's EC-6D join produces *confirmed
   same-publication* bindings with classified unknowns; a tool without unknown
   classification cannot be compared on precision alone.
3. "Module resolution" — file-level resolution (Andirit `relative-v1`) is not
   symbol binding; normalize before comparing "import resolution".
4. "Type intelligence" — written type names vs. compiler-resolved types.
5. "Export surface" — positive-only syntactic inventory vs. effective surface.

### Competitor claims requiring independent verification

All of them. No competitor capability may enter the inventory as "documented"
without a citation, or as "demonstrated" without a probe. Absence of
documentation remains "unknown", never "absent".

### Potential executable comparison fixtures

- Pinned TypeScript repository (the pinned website corpus already used by EC-4/EC-6D qualification) for interface-impact and module resolution probes.
- The controlled EC-6D corpus (`docs/planning/ec6d/corpus/ts-interface-impact`) for "find implementations" answer-class comparison.
- Multi-project C# solution for resolved calls/references oracle comparison (comp-01).
- Local `.verse` tree for comp-05 (no network, no vendor toolchain).

### Agent-oriented usefulness metrics

Time/context to answer a fixed question set (callers, implementations, impact,
dependency path, symbol discovery) against a pinned publication, with truncation
and unknown-classification held constant. Andirit's honesty properties
(publication-bound freshness refusal, truncation reporting) are part of the
answer contract and must be measured as such.

### Claims that must remain excluded

Any claim whose registry qualification is `inspected` or `not-assessed`; any
non-released capability; any performance or cost claim without baselines.

### Registry assessment records to start from

`comp-01` … `comp-06` (all `not-started`), each with `capabilityRefs`,
`methodConstraints` and `evidenceRequirements` already recorded.

## D-LA128 — ANDIRIT-ELIXIR-MODERNIZATION-01 reconciliation

The charter at
[`docs/languages/registry/successor-elixir-modernization.md`](../../../docs/languages/registry/successor-elixir-modernization.md)
is **preserved unchanged**; registry integration changed no prerequisite. Recorded
effects of integration:

| Item | Effect |
| --- | --- |
| Entry criterion "admit the canonical registry" | Now trivially satisfiable: `validate` is clean and the registry check is required on `main` |
| Current-support verification | `docs/languages/elixir.md` §5 is generated from the registry; the baseline cells are the claim set to verify (do not trust them as behavior) |
| Candidate work items | Bound to registry improvement ids `li-elx-01`…`li-elx-08` (dispositions: 6 improvement-candidate, 2 requires-feasibility-investigation) |
| Assurance obligations | Registry updates must accompany each shipped item; `validate`/`generate --check`/`controls` run in CI |
| Competitive-first guidance | Unchanged: the competitive commission precedes commitments; Elixir work must not presuppose feature parity with other languages |
| New constraint | Any Elixir change that alters emitted facts bumps the extraction-profile revision (existing rule); the registry cell then changes in the same commit |

No Elixir implementation is commenced by this commission.