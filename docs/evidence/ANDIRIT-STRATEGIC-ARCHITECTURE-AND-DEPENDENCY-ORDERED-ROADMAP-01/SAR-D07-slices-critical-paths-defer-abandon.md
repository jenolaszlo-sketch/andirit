# SAR-D07 - Vertical slices, critical paths, parallelism, deferred and abandoned candidates

**Commission:** `ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01`  
**Baseline:** `1cc294898add89b2019442945b2280a7f6ed265d`  
**Recorded:** 2026-12-26  
**Related records:** `feature-dependencies.json`, `roadmap-waves.json`, `SAR-D04`, `SAR-D06`.

## 1. Vertical slices (candidate end-to-end value slices)

Each slice is deliberately bounded, evidence-honest and independently measurable. A slice is not an authorization;
each still requires its wave gates and separate implementation scope where noted.

| Slice | Consumer question | Features | Entry gate | Exit evidence |
| --- | --- | --- | --- | --- |
| **VS-01 Currentness-first agent trust loop** | "Is the answer current, and can I query the self-hosted repositories without misleading empty/stale results?" | OPS-01, OPS-02, OPS-05 (OPS-03 supports) | Wave 0 authorization | Both repos reach truthful `Current` or refusal explains incompleteness; regression witnesses for Stale/refusal; kind/seed/truncation/inspect anomalies corrected or documented; no weakening of fail-closed freshness |
| **VS-02 C# usage-to-impact slice** | "Who uses this method, what could break, which tests are relevant, and what changed?" | SG-01 (gate), CI-1, TI-1, SG-04, RF-1 | Separate Stage 6/Find Usages authorization; SG-04 delta | Occurrence-level bounded Find Usages; proven vs candidate test separation; read-only preflight and before/after graph delta; explicit unknown/truncation |
| **VS-03 NuGet provenance slice** | "Who resolves package X@Y, directly or transitively, and which local source usages touch its APIs?" | DI-1, DI-2, DI-4 | Local restore-artifact policy; DI-1 in Wave 1 | Declared vs evaluated separation; per-TFM/RID context; external API usage without third-party source; upgrade impact with static-compatibility limits |
| **VS-04 Managed-side interop declaration slice** | "Which native libraries/entry points does this C# code declare, and are any ABI facts visibly risky?" | INT-01, INT-02 | Wave 1 (INT-01); ABI study for INT-02 | Declared P/Invoke/LibraryImport facts with no guessed native target; conservative ABI/unknown classification; works with no F#/VB or native provider |
| **VS-05 TypeScript/JavaScript semantic identity slice** | "Which symbol does this TS/JS import or invocation bind to?" | LI-ECM-04 (gate), EC-6D foundation, CI-2, LI-ECM-06 | Identity policy ratification + provider feasibility evidence | Fail-closed resolved calls/references on named import/export forms; shadowing/alias/dynamic negatives; honest one-hop vs closure limits |
| **VS-06 Native boundary chain** | "Which native definitions connect to managed P/Invoke declarations, and what is affected across the boundary?" | NTV-01, INT-03, INT-04 | Recorded native consumer use case + compile-database fixtures | Structural C/C++ facts + explicit target binding with platform/library evidence; unmatched states preserved |
| **VS-07 Conditional compiler-intelligence correction slice** | "Can bounded diagnostic+graph context improve agent repair outcomes without violating evidence law?" | AIC-04, AIC-01, AIC-02, AIC-03 (RF-1 core input) | R-COMP-01 positive gate + separate authorization | Paired evaluation harness; publication-bound diagnostics; bounded context; before/after verification never certifying behavioral safety |

## 2. Critical paths

Computed from `feature-dependencies.json` (longest hard-dependency chains have 3 edges / 4 nodes):

1. **Managed/native boundary chain:** `INT-01 -> INT-02 -> INT-03 -> INT-04`.
   The longest core chain. INT-01 is intentionally early (Wave 1) and managed-only; each later step adds
   significant evidence and provider requirements without blocking earlier managed value.
2. **Conditional verification chain:** `SG-01 -> CI-1 -> RF-1 -> AIC-03`.
   Crosses core into the conditional track; the conditional edge is not a core dependency. If R-COMP-01 is
   negative, AIC-03 stops and core RF-1 remains.
3. **Alternative interop prefix:** `LI-ALL-01 -> NTV-01 -> INT-03 -> INT-04` (and via NTV-01/NTV-03/NTV-04 to
   native dependency work). Shows that capability catalog and native structural provider facts are on the path to
   end-to-end interop.
4. **Managed usage/impact path:** `SG-01 -> CI-1 -> TI-1` and `SG-01 -> CI-1 -> RF-1`.
   CI-1 is the highest-leverage managed semantic gate; SG-01 is its evidence prerequisite.
5. **NuGet/API path:** `DI-1 -> DI-2 -> DI-4` and `DI-1 -> DI-2 -> LTI-04`.
   Stable identity of evaluated packages is prerequisite for external API binding, upgrade impact and evidenced
   federation.
6. **TS/JS identity path:** `LI-ECM-04 -> CI-2 -> DI-3`.
   Resolved binding and npm intelligence cannot bypass the ECMAScript identity decision and provider feasibility.
7. **Operational adoption path:** `OPS-01 -> OPS-04`, `OPS-02 -> OPS-04` (soft measurement link COMP-03).
   The recommended immediate action targets the head of this path.

## 3. Parallelism opportunities

- **Operational Wave 0** (`OPS-01/02/03/05`) can run beside the separately authorized `SG-01` evidence stream and
  beside both research commissions.
- **Managed C# Wave 1/2** (`CI-1`, `DI-1`, `DI-2`, `TI-1`, `MGD-04`, `SG-04`, `INT-01/02`) splits into:
  - occurrence/impact stream (CI-1, TI-1, SG-04, RF-1);
  - package/source-metadata stream (DI-1, DI-2, DI-4, MGD-04);
  - interop stream (INT-01, INT-02) with its own fixtures.
  Share Roslyn/context reviews; do not serialize independent items.
- **Research streams:** R-COMP-01 and R-INT-01 are independent and may run concurrently. Neither blocks Wave 0 or
  C# Waves 1-2.
- **Language/provider tracks (Wave 4-5):** TS/JS binding (CI-2/DI-3), Elixir Tier 1, native structural
  (NTV-01/03/04), and managed cross-language interop (MGD-03) are separate streams after their own gates.
- **Conditional compiler track:** only after R-COMP-01; its phases C0-C2 can run beside core Waves 2-4 without
  gating them.

## 4. Deferred candidates

| ID | Title | Reason | Revisit trigger |
| --- | --- | --- | --- |
| `DF-1` | Bounded data-flow/value-origin queries | High semantic cost and false-confidence risk; no consumer evidence | Concrete consumer question + bounded intraprocedural contract study; avoid confusing with CI1A-DF-1 residual risk |
| `LI-ELX-08` | OTP supervision/framework architecture facts | High complexity, heuristic scope risk, unproven demand | Named consumer need + scope/provider study after LI-ELX-04 |
| `LI-VRS-01` | Verse external-declaration observations | Niche experimental frontend; semantic-enrichment gate | Consumer demand + profile semantic gate |
| `LI-VRS-02` | Verse enumerator declarations | Niche; deferred with Verse family | Consumer demand for Verse |
| `LI-VRS-03` | Verse extension-method observations | Niche; depends on LI-VRS-01 scope | LI-VRS-01 decision + consumer demand |

## 5. Abandoned / rejected candidates

| ID | Title | Reason | What remains |
| --- | --- | --- | --- |
| `AIC-05` | Autonomous automated fix application | Violates read-only fact-provider boundary; source mutation belongs to agent/host; high authority/safety risk | Agents/hosts apply edits; Andirit supplies evidence and (conditionally) verification |
| `LTI-05` | Embeddings and vector search | Explicit non-goal; non-deterministic probabilistic retrieval conflicts with evidence law and reproducibility | Deterministic name-pattern candidate search and bounded graph queries |
| `LTI-06` | Textual query DSL | Explicit first-release non-goal; parser/planner burden and risk of bypassing bounds/evidence envelopes | Narrow typed query operations |

## 6. Explicit non-goals preserved

From `ROADMAP.md` and reinforced by this roadmap: universal compiler/giant AST; exhaustive data-flow analysis;
embeddings/vector search; runtime AI parsing, architectural labeling or plugin generation; automatic plugin/NuGet
downloading; distributed graph persistence; provider query languages in ordinary consumer APIs; automatic source
mutation. These are not candidates for Waves 0-6.

## 7. Sequencing cautions

- Do not let research-gated candidates (F#/VB, native, TS/JS resolved binding, compiler intelligence) implicitly
  authorize implementation; each needs its recorded gate and owner scope.
- Do not use an empty query or an uncatalogued capability claim as evidence of absence; publication-bound coverage
  and honest unknowns remain mandatory.
- Do not start successor research or implementation from this roadmap automatically (DEC-13).
