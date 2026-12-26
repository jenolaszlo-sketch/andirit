# SAR-D08 - Research brief: R-COMP-01

**Successor commission:** `ANDIRIT-COMPETITIVE-LANDSCAPE-AND-GRAPH-DRIVEN-COMPILER-INTELLIGENCE-FEASIBILITY-01`  
**Short ID:** R-COMP-01  
**Prepared by:** `ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01`  
**Status:** prepared, not commenced, not authorized by this commission  
**Independence:** may run in parallel with R-INT-01 (`SAR-D09`). Neither commission depends on the other.

## 1. Purpose

Establish evidence-based answers to two coupled questions:

1. **Comparative landscape:** where does Andirit's evidence-quality, publication-bound determinism and bounded
   agent-query position sit relative to comparable local code-intelligence approaches, using only locally
   verifiable facts and independently reviewable oracles?
2. **Compiler-intelligence feasibility:** can publication-bound compiler/analyzer diagnostics plus graph facts
   support deterministic, attributable, read-only corrective-context workflows that measurably help coding agents?

The commission must not make competitor-lacks or superiority claims. All comparative statements must be bound to
publicly documented, locally runnable behavior and recorded evidence.

## 2. Scope

### In scope

- Comparative assessment backlog questions `COMP-01`..`COMP-06` as scoped by the owner:
  - COMP-01 C# resolved-answer precision/recall versus an independently authored expected-answer oracle.
  - COMP-02 EC-6D interface-impact answer shape versus type-server find-implementations on a pinned TS repository.
  - COMP-03 measured indexing/query and end-to-end agent workflow cost baseline (pinned environments; no
    fabricated targets).
  - COMP-04 evidence-quality terminology mapping (Structural/Resolved/Derived/Inferred + coverage states).
  - COMP-05 Verse structural coverage versus publicly documented Epic-side tooling facts (non-affiliation stated).
  - COMP-06 minimal MCP surface evaluation, updated to reflect the now-existing MCP server and SAR-D12 findings.
- Graph-driven compiler-intelligence feasibility (hypotheses H-01..H-06 in `research-hypotheses.json`):
  - normalization of Roslyn compiler/analyzer diagnostics as publication-bound facts (AIC-01);
  - bounded diagnostic-localized corrective context packs (AIC-02);
  - post-edit diagnostic + graph delta verification loops (AIC-03);
  - paired evaluation harness discipline (AIC-04).
- Adoption/differentiation evidence that feeds Wave admission and roadmap reordering decisions (recorded, never
  automatic).

### Out of scope

- Implementing any feature; publishing packages; changing installed MCP configs; editing production code or tests.
- Any claim about competitor internals not publicly documented or not locally runnable.
- Autonomous fix application (AIC-05 is rejected by DEC-08; do not revive it as a research target).
- F#/VB.NET/native provider feasibility (that is R-INT-01). This commission's negative results must not be used to
  invalidate managed-language/interop work (see section 6).

## 3. Research questions and hypotheses

| ID | Question / hypothesis | Linked features | Verdict shape |
| --- | --- | --- | --- |
| H-01 | Is evidence quality/provenance/freshness refusal a meaningful differentiator versus comparable local tools? | COMP-01/02/04, OPS-02 | supported / partially supported / unsupported, with answer-class evidence |
| H-02 | Does graph-grounded corrective context materially improve agent repair outcomes over shell/compiler baselines? | AIC-01..04, OPS-04 | go / no-go for conditional track C0-C2 |
| H-03 | Can compiler/analyzer diagnostics be normalized as deterministic publication-bound facts without becoming a compiler/build orchestrator? | AIC-01, MGD-04 | feasible / infeasible / bounded-feasible |
| H-04 | Does landscape evidence support the roadmap's priority ordering (managed depth > TS/JS binding > native structural > interop depth)? | COMP-01/02/03/05 | confirm / reorder (recorded decision) |
| H-05 | Do corrective loops preserve determinism, attribution and read-only separation? | AIC-01..03, AIC-05 rejection check | pass / fail with evidence |
| H-06 | Do negative compiler-intelligence findings leave managed-language/interop/native/adoption roadmaps valid? | structural check of the DAG | must be confirmed |

## 4. Method constraints

1. **Independent oracles.** Expected answers must be independently reviewable; implementation-produced values are
   never ground truth (COMP-01 explicitly).
2. **Pinned environments and corpora.** Record commit, package versions, hardware and toolchain for every
   measurement; treat token/time measurements as noisy (ROADMAP Gate D discipline).
3. **No fabricated speedup or precision targets.** Establish baselines first; thresholds come later from recorded
   baselines.
4. **Local-only inputs.** No registry access, no downloading packages/sources as a side effect; cache by immutable
   artifact identity where metadata is read.
5. **Honest unknowns.** Stale, omitted, unsupported and unresolved relationships must remain explicit; an empty
   result never proves absence or safety.
6. **No competitor-lacks claims.** Compare only publicly documented, locally runnable facts; state non-affiliation
   for Verse (COMP-05).
7. **Read-only boundary.** Research may propose facts and context; it must not mutate source, apply fixes or
   introduce model reasoning into Andirit core.

## 5. Deliverables

1. Comparative evidence report answering the scoped COMP items, each with method, pins, counts (false-confirmed,
   false-omitted), and explicit unknowns.
2. Compiler-intelligence feasibility verdict for H-02/H-03/H-05 with a go/no-go recommendation for the conditional
   track, including the paired-harness design (AIC-04) if go.
3. Terminology mapping study (COMP-04) and updated minimal-MCP-surface evaluation (COMP-06) incorporating SAR-D12
   observations and predecessor limitations L-01..L-07.
4. Roadmap impact note: any wave reordering implied by evidence, expressed as a proposed decision for the owner,
   never as an executed change.
5. Evidence package under the successor commission's own evidence directory, with receipts and reproducibility pins.

## 6. Negative-result isolation (mandatory)

- If H-02/H-03/H-05 are negative or inconclusive: **do not fund AIC-01..AIC-04**; the conditional compiler track
  stops at the gate. This must not change Waves 0-6, managed .NET priorities (MGD-*), interop (INT-*), native
  structural candidates (NTV-*), operational adoption (OPS-*) or the research program of R-INT-01.
- H-06 is the structural assertion of this isolation: no core feature hard-depends on any AIC feature
  (`feature-dependencies.json` can be re-verified mechanically).
- If COMP evidence contradicts a priority assumption, the correct output is a recorded reordering decision
  (DEC pattern), not silent replacement of existing roadmap commitments.

## 7. Relationship to other work

- **R-INT-01:** parallel and independent; may share measurement methodology (pinned environments, oracle rules)
  but shares no hard dependency. Neither brief blocks the other.
- **OPS-04 / COMP-03:** this commission may consume or extend the adoption/cost baseline; if OPS-04 has not run,
  COMP-03 can start from benchmark harness baselines (`BENCHMARKS.md`).
- **CI-1A corpus:** R2 semantic corpus and CI-1A fixtures may be reused only where independent review already
  exists; otherwise author new oracles.
- **Conditional track admission:** a positive verdict opens C0 (AIC-04 + AIC-01) only after separate owner
  authorization; research verdicts are not implementation authorization.

## 8. Suggested first steps (for the successor commission, when authorized)

1. Confirm scope with the owner: which COMP items are mandatory vs optional; pin corpora.
2. Stand up the paired-task protocol and oracle review rules before any measurement.
3. Run COMP-03 baseline measurement first (cheapest, feeds everything).
4. Run COMP-01 oracle comparison on C# resolved answers.
5. Prototype diagnostic normalization feasibility (H-03) inside the research workspace only.
6. Write the go/no-go note for the conditional track with explicit negative branch.
