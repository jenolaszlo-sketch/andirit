# SAR-D02 - Scoring model and decision-use rules

**Machine-readable application:** `feature-register.json` (every scored entry carries all seven scores and a
rationale string per score).  
**Recorded:** 2026-12-26.

## 1. Dimensions and direction

Every stable-ID candidate feature receives seven integer scores from 1 to 5. Directions differ deliberately:

| Dimension | Direction | What it measures |
| --- | --- | --- |
| `usefulness` | higher is better (5=highest) | How valuable the outcome is to an actual consumer/agent question. |
| `adoption` | higher is better (5=highest) | Breadth/likelihood of real use across repositories and workflows. |
| `differentiation` | higher is better (5=highest) | Potential to distinguish Andirit through evidence-backed design; a hypothesis for comparative research, never a verified claim. |
| `leverage` | higher is better (5=highest) | How much the outcome unlocks other roadmap capabilities or foundations. |
| `complexity` | higher is worse (5=highest burden) | Implementation and maintenance complexity. |
| `cost` | higher is worse (5=highest burden) | Research/engineering calendar effort and coordination cost. |
| `risk` | higher is worse (5=highest burden) | Correctness, evidence-integrity, contract or false-confidence risk. |

## 2. Anchors

### Positive dimensions (usefulness, adoption, differentiation, leverage)

- **1:** Little demonstrated utility / narrow experimental audience / table stakes or unlikely to differentiate /
  isolated with almost no other capability depending on it.
- **2:** Useful niche or ancillary value; limited audience; modest leverage.
- **3:** Clear value for a meaningful subset; standard or plausible differentiation; supports several features.
- **4:** Strong value, broad use or strong leverage; distinctive evidence-backed design point worth investigation.
- **5:** Core, high-frequency consumer/agent outcome; broad mainstream adoption; compelling candidate
  differentiator and/or unlocks many capabilities.

### Negative dimensions (complexity, cost, risk)

- **1:** Minimal complexity/cost/risk; localized deterministic change with small fixtures.
- **2:** Low-to-moderate; bounded change in an existing provider or contract.
- **3:** Moderate; multiple components, fixtures and review.
- **4:** High; substantial new model/surface or cross-provider coordination, or serious false-fact exposure.
- **5:** Very high; deep semantic/provider/toolchain work, long research/implementation horizon, or severe risk of
  misleading evidence or contract violation.

## 3. Rationale and confidence requirements

- Every dimension score has a non-empty rationale in `feature-register.json`.
- Every feature has a `confidence` value (`high`, `medium`, `low`) describing confidence in the **scoring
  evidence**, not the candidate's importance.
- No aggregate priority score, weighted total, rank, or opaque numeric priority is produced. A consumer may compare
  profiles but must use wave placement, dependency gates and rationale for decisions.
- Scores are judgments from baseline evidence; they must be revisited when a successor research commission lands, a
  hard dependency changes state, or consumer evidence appears.

## 4. Baseline status, disposition, track and wave are independent fields

- `baseline_status` answers "what exists/evidence today?" (`verified`, `partial`, `proposed`, `deferred`,
  `unsupported`).
- `disposition` records roadmap treatment (`near_term`, `conditional`, `research_track`, `deferred`, `abandoned`).
- `track` says where the entry is scheduled/evaluated (`core`, `conditional-compiler-intelligence`, `research`,
  `deferred`, `abandoned`).
- `wave` (0-6) applies only to core-track canonical entries; conditional/research/deferred/abandoned entries carry
  `null` and are ordered by their track definitions.
- `alias_of` marks the six duplicate stable IDs that defer to a canonical feature (DEC-09) and carry no independent
  delivery.

## 5. Decision-use rules (not a composite formula)

1. **Hard dependency order and evidence gates dominate scoring.** A high-scoring feature cannot enter a wave before
   its hard dependencies, authorization and research prerequisites.
2. **Operational trust first.** A feature whose evidence is unusable (for example stale MCP state blocking default
   queries) must be repaired before adoption measurements or agent-facing claims rely on it.
3. **Prefer vertical slices with measurable consumer value.** High usefulness+adoption+leverage with manageable
   complexity/cost/risk and clear witnesses is the preferred pattern (for example CI-1, DI-1, INT-01/OPS fixes).
4. **Beware high leverage with high risk/cost.** Such items (for example MGD-03, INT-03, LTI-04, NTV-02) stay late
   and research/consumer gated.
5. **Differentiation is unproven until comparative evidence exists.** A score of 4-5 on differentiation is a
   hypothesis to test (COMP-* and R-COMP-01), not a marketing claim.
6. **Explicitly reject architectural violations regardless of utility.** Autonomous fix application (AIC-05),
   embeddings/vector search (LTI-05) and textual query DSL (LTI-06) are rejected because they conflict with
   read-only, deterministic, typed/ bounded boundaries or explicit non-goals.
7. **Defer candidates with high cost and no consumer evidence.** Deferred items (DF-1, LI-ELX-08, LI-VRS-01..03)
   need a recorded consumer question and evidence gate to return.
8. **Do not double count aliases.** Backlog `LI-*` aliases inherit the canonical feature score and rationale basis;
   delivery is tracked once.

## 6. Score profile observations from this register

- **High-value, manageable-burden Wave 0/Wave 1 items:** OPS-01, OPS-02, OPS-05, CI-1, DI-1, INT-01, LI-CS-04.
- **Valuable but heavier or dependency-gated:** DI-2, RF-1, SG-04, MGD-04, CI-2, MGD-01/02/03.
- **High risk/cost, late/research-gated:** NTV-02 (C/C++ semantic), INT-03, LTI-04, MGD-03.
- **Niche or low-leverage deferred items:** LI-VRS-02/03, LI-ELX-08, DF-1, NTV-04.
- **Rejected despite some utility:** AIC-05, LTI-05, LTI-06.

These observations are descriptive; the authoritative decisions are the wave, dependency and decision records.
