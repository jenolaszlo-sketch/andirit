# SAR-D13 - Research hypotheses and independence

**Machine-readable source of truth:** `research-hypotheses.json`  
**Recorded:** 2026-12-26  
**Status:** all hypotheses **untested**; this commission prepared the research program only (DEC-13). No
successor commission is commenced or authorized by this record.

## 1. The two successor commissions

| Short ID | Commission | Brief | State |
| --- | --- | --- | --- |
| R-COMP-01 | `ANDIRIT-COMPETITIVE-LANDSCAPE-AND-GRAPH-DRIVEN-COMPILER-INTELLIGENCE-FEASIBILITY-01` | `SAR-D08-research-brief-competitive-compiler-intelligence.md` | prepared, not commenced |
| R-INT-01 | `ANDIRIT-FSHARP-VBNET-AND-MANAGED-NATIVE-SEMANTIC-INTEROPERABILITY-FEASIBILITY-01` | `SAR-D09-research-brief-fsharp-vbnet-managed-native-interop.md` | prepared, not commenced |

**Independence (mandatory):** neither commission depends on the other; both may run in parallel starting from this
roadmap. R-COMP-01 may run while R-INT-01 is still being scoped, and vice versa.

**Isolation rules:**

1. Negative R-COMP-01 findings (compiler intelligence) must not invalidate the managed-language, interop, native
   structural or operational/adoption roadmap. No core feature hard-depends on any AIC feature (H-06;
   `feature-dependencies.json` is mechanically checkable).
2. Negative R-INT-01 findings on F# or VB.NET must not block managed-side interop (INT-01), MGD-04, C# waves, or
   operational work; a negative cross-language verdict limits MGD-03 to metadata-only facts.
3. The conditional compiler-intelligence track (AIC-01..AIC-04) is admitted only on a positive R-COMP-01 verdict
   plus separate owner authorization; its stop rule is recorded in `roadmap-waves.json`.

## 2. Hypothesis index

### R-COMP-01 (competitive landscape and compiler intelligence)

| ID | Hypothesis (abridged) | Linked features | Negative branch |
| --- | --- | --- | --- |
| H-01 | Evidence quality/provenance/freshness refusal is a meaningful differentiator versus comparable local tools | COMP-01/02/04, OPS-02 | Downgrade differentiation scoring; keep correctness requirements |
| H-02 | Graph-grounded corrective context materially improves agent repair outcomes over shell/compiler baselines | AIC-01..04, OPS-04 | Do not fund AIC-01..04; core waves unchanged |
| H-03 | Compiler/analyzer diagnostics can be normalized as deterministic publication-bound facts without becoming a compiler/build orchestrator | AIC-01, MGD-04 | Keep diagnostics outside the graph |
| H-04 | Landscape evidence supports the roadmap's priority ordering | COMP-01/02/03/05 | Record a reordering decision; never silent replacement |
| H-05 | Corrective loops preserve determinism, attribution and read-only separation | AIC-01..03, AIC-05 check | Stop track before C1 or limit to diagnostic facts |
| H-06 | Negative compiler-intelligence findings leave the other roadmaps valid | structural DAG check | Correct the DAG before commissions launch |

### R-INT-01 (F#/VB.NET and managed/native semantic interoperability)

| ID | Hypothesis (abridged) | Linked features | Negative branch |
| --- | --- | --- | --- |
| H-07 | An F# provider can deliver useful bounded facts within the plugin contract at acceptable cost | MGD-01, MGD-03 | Metadata-only F# or unsupported; other work unaffected |
| H-08 | VB.NET can reuse Roslyn language services sufficiently without assuming C# parity | MGD-02, MGD-03 | Metadata-only VB or unsupported; F#/interop unaffected |
| H-09 | Cross-language .NET interop can preserve provenance and context validity without silent name-matching | MGD-03, LI-CS-05 | Limit MGD-03 to metadata-only facts |
| H-10 | Managed-side P/Invoke extraction is useful and independently deliverable before full cross-language .NET support | INT-01, INT-02 | Re-sequence INT-01 with recorded reason; validates DEC-05 if positive |
| H-11 | Native ABI/marshalling compatibility can be modeled conservatively with honest unknowns | INT-02, INT-03 | Declarations/attributes only, no compatibility judgments |
| H-12 | Managed-to-native target binding can use compile-database/build metadata with evidence and no vendor source | INT-03, INT-04, NTV-01/02 | Keep managed and native boundary facts separate |
| H-13 | Multi-TFM/RID/BCL context correctness can improve for existing C# without new language providers | MGD-04, DI-1, DI-2 | Keep documented host-runtime limitation with explicit warnings |
| H-14 | Consumer demand justifies F#/VB/native interop over the approved language expansion order | MGD-01/02, NTV-01/03/04 | Keep approved order; no promotion without evidence |

Full statements, test methods, evidence needs, positive/negative consequences and isolation rules are in
`research-hypotheses.json`.

## 3. How hypotheses feed the roadmap

- **Wave admission:** H-02/H-03 gate the conditional compiler track (C0-C2). H-07/H-08 gate MGD-01/MGD-02 entry
  into Wave 3 implementation scope. H-09 gates MGD-03 (Wave 4). H-11/H-12 gate INT-02/INT-03 depth. H-13 makes
  MGD-04 actionable in Wave 2 regardless of provider outcomes.
- **Prioritization:** H-04 and H-14 produce proposed reordering decisions for the owner; they never automatically
  rewrite `ROADMAP.md` or this roadmap.
- **Scoring refresh:** differentiation scores (COMP-01/02/04, H-01) and adoption assumptions (H-14) are revisited
  when research lands; `feature-register.json` is the place to record updated scores with rationale.

## 4. What is explicitly not a hypothesis here

- Feasibility of operational repairs (OPS-01/02/03/05) — these are engineering tasks with witnesses, not research
  questions.
- Feasibility of CI-1/DI-1/TI-1 — their foundations are accepted with qualifications; the work is scoped
  implementation behind separate authorization.
- Any claim that a candidate is original, superior, or competitor-absent — differentiation remains a hypothesis
  until COMP/R-COMP-01 evidence exists.
