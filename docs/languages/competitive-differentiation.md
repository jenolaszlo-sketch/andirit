# Potential competitive differentiation inventory (D-LI012, D-LI013)

**Status:** initial inventory, recorded 2026-12-10, commission
ANDIRIT-LANGUAGE-INTELLIGENCE-01 (Amendment 01).
**Baseline:** commit `9f64fe7`, released package set `0.2.0-preview.9`.

This document is documentation only. It performs no competitive research or
benchmarking, and makes no claim that any other product lacks functionality.
Classifications are about Andirit's own evidence position, not about competitors:

- **Existing verified capability** — implemented and bound to fixtures,
  qualification records or accepted decisions in this repository.
- **Potential differentiator** — a design point that plausibly distinguishes
  Andirit; requires a comparative investigation to substantiate.
- **Requires comparative investigation** — plausible but unverified as a
  differentiator; priority to investigate before any external use.
- **Future opportunity** — not implemented; a candidate once built.

Section 2 (D-LI013) is the backlog for the future comparative assessment.

## 1. Inventory

### 1.1 Existing verified capabilities

| Candidate | Evidence position | Notes |
| --- | --- | --- |
| Embedded local-first operation | Runtime guide; in-memory and LatticeDb stores; no network calls during indexing (resolver policy `relative-v1`, no registry access) | The whole query path works on a local database file with no service. |
| Persistent code knowledge graphs | `Andirit.LatticeDb` durable reopen evidence; schema-2 conformance; pre-release compatibility policy | Embedded database file; single-owner native file lock is a documented constraint. |
| Language-neutral query contracts | Query API (`FindSymbolAsync`, traversals, presets, coverage) is provider-neutral; five languages on one vocabulary | Same consumer code queries different languages; capability set per plugin is explicit. |
| Evidence quality and provenance | Accepted ADR (`docs/evidence-quality-and-provider-strategy.md`): Structural/Resolved/Derived/Inferred; `CodeFactOrigin`; publication-bound provenance | Evidence classification is a first-class concept, not documentation prose. |
| Deterministic queries | Bounded traversals with truncation reporting; deterministic identity schemes; exact lookup returning all candidates | "No usage found" is never "unused" is enforced by contract. |
| Incremental indexing and refresh | Source hashes + plugin-version planning; `Andirit.Refresh` coordinator with refresh-v1 qualification (disposition A) | Unchanged plugins skip extraction; refresh is opt-in and freshness states are explicit. |
| Publication consistency | Atomic publication, freshness checks, stale-query refusal, publication-bound views fail on movement | Consistent or explicitly qualified states (EC-6D `consistent`/`qualified` marker). |
| Semantic code intelligence (C#) | Resolved calls/references/heritage/imports with fixtures; occurrence authority with conservative refusal; `exercised-by` derivation | Bounded by the constructed compilation context; documented, not presumed. |
| Language-specific capabilities | EC-6D interface impact (witness-backed); structural export publication; prototype Derived edges; Elixir arity-aware modules; Verse revision comparison | See the language profiles for scope and limits. |
| Unusual language support | Verse experimental frontend (`verse-structural-v1`), independently qualified (ANDIRIT-VERSE-QUAL-02) | A bounded, honest niche-language frontend without the vendor toolchain. |
| Agent context retrieval (library surface) | Query surface returns evidence-backed symbols/locations with bounds and unknowns, designed for agent consumption (agent roadmap) | Andirit is embedded by a host; the agent-facing operations remain candidates. |

### 1.2 Potential differentiators (require comparative investigation)

| Candidate | Why plausible | What is missing |
| --- | --- | --- |
| Evidence quality as an enforced contract | Few embedded indexes make Structural vs. Resolved a validated runtime distinction with coverage honesty states. | Comparison against how other tools expose (or omit) confidence and partial-state signals. |
| Publication-bound determinism with freshness refusal | Stale-query refusal and fail-on-movement query views are unusual engineering commitments. | Whether comparable guarantees exist elsewhere and at what cost. |
| Honest bounded analysis with classified unknowns (EC-6D) | A deterministic answer that enumerates its own unknowns and barriers is a distinctive answer shape. | Comparative study of answer shapes for interface-implementation questions. |
| Niche-language honesty (Verse) | Experimental support that documents exactly what it cannot know is a distinctive posture. | How other tools handle unsupported dialects/native toolchains. |
| Incremental refresh with freshness states | Explicit freshness vocabulary plus opt-in automatic refresh. | Comparative refresh/freshness semantics. |
| Coverage reporting (per-kind, per-unit counts) | Distinguishing empty results from incomplete analysis at the API level. | Comparable coverage-reporting surfaces. |

### 1.3 Requires comparative investigation (claimed design point, unverified differentiation)

| Candidate | Note |
| --- | --- |
| Local-first cost position | The agent roadmap requires measured baselines before any performance claim; none exist yet. |
| Language-neutral vocabulary value | The claim "one query API across languages" is verifiable internally; its comparative value is not. |
| Four-language breadth vs. depth trade | No conclusion drawn about breadth-first vs. depth-first positioning. |

### 1.4 Future opportunities (not implemented)

| Candidate | Note |
| --- | --- |
| MCP integration | ROADMAP records MCP exposure behind a future gate; no MCP surface exists today. Forward-compatible embedding by a host is the current story. |
| Resolved TypeScript/JavaScript calls and references | Backlog `LI-ECM-07`; provider feasibility undecided. |
| Occurrence-level public Find Usages | Backlog `LI-CS-01`; architecture decided, scope unauthorized. |
| Dependency intelligence (DI-1/DI-2/DI-3) | Backlog items; declared-vs-evaluated separation is the design core. |
| Multi-repository workspace publications | ROADMAP Gate B; hierarchical identity work. |
| Refactoring preflight | Agent roadmap RF-1; read-only preflight contract. |
| Test impact beyond the allowlist | Agent roadmap TI-1. |

## 2. Future comparative assessment backlog (D-LI013)

Each item: identifier, question, method constraints, required prerequisites,
evidence to produce. No item authorizes external claims before its evidence
exists. No competitor-lacks claims are permitted anywhere in this program.

| ID | Question | Method constraints | Prerequisites | Evidence to produce |
| --- | --- | --- | --- | --- |
| `COMP-01` | For a fixed repository corpus, how do Andirit's C# resolved-answer precision/recall and honest-omission reporting compare with an independently authored expected-answer oracle? | Use independently reviewable expected answers, never implementation-produced values as ground truth. | `LI-CS-01` scoped; corpus selection. | Oracle-bound comparison report with false-confirmed and false-omitted counts. |
| `COMP-02` | How does the EC-6D interface-impact answer shape compare with type-server tools' "find implementations" answers on the same pinned TypeScript repository? | Pinned commit; recorded answer classes; no speed claims. | Pinned website corpus already in use. | Answer-class comparison with witness availability per answer. |
| `COMP-03` | What is Andirit's measured indexing/query cost on representative corpora versus local alternatives? | Establish real baselines first; the agent roadmap forbids fabricated targets. | Pinned environments; benchmark harness exists (`BENCHMARKS.md`). | Baseline measurements with environment pins; only then thresholds. |
| `COMP-04` | Does the evidence-quality contract (Structural/Resolved/Derived/Inferred + coverage states) map onto concepts users of comparable tools already rely on? | User study or documentation analysis; no marketing conclusions. | Survey instrument design. | Mapping study with terminology reconciliation. |
| `COMP-05` | How does Verse structural coverage compare with Epic-side tooling availability for local `.verse` files? | Compare only against publicly documented, locally runnable facts. | Verse profile stability. | Coverage comparison with explicit non-affiliation statement. |
| `COMP-06` | What minimal MCP surface would an agent host need from Andirit, and what does it cost to keep Andirit an embeddable library? | Design-only; MCP exposure stays behind its ROADMAP gate. | ROADMAP Gate D review. | Surface proposal with bounds, freshness and refusal semantics. |

## Governance

- Any external use of these classifications requires the corresponding COMP
  evidence first.
- Classifications must be revisited when a backlog item lands (an item moves
  from "future opportunity" to "existing verified capability" only with
  fixtures/qualification, never with intent).