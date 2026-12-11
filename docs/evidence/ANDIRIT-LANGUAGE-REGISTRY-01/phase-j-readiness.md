# Phase J — Readiness reassessment alignment

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-01 · **Recorded:** 2026-12-11.
Deliverables: **D-LR032** (readiness reassessment capability handoff),
**D-LR033** (capability qualification gap register).

ANDIRIT-READINESS-REASSESS-01 is a separate priority assurance commission. This
handoff describes how the registry supports it; the reassessment itself is not
executed here, and registry consistency validation does not imply readiness.

## D-LR032 — Handoff

### 1. Claims requiring behavioral qualification

All capability claims whose registry `qualification` is
`fixture-verified`/`inspected` are candidates for behavioral (not merely
consistency) qualification. The C# resolved-relationship claims
(`resolved-calls`, `reference-resolution`, `csharp.roslyn-semantic-binding`) and
the TypeScript EC-6D join carry the strongest admitted evidence
(`independently-qualified` / `accepted-with-qualifications`) and are the natural
starting points.

### 2. Evidence that may be admitted vs. evidence requiring freshness

| Evidence class | Admissibility for reassessment |
| --- | --- |
| Independent qualification records (EC6D-QUAL-02, EC6B-GLM-Q2, GLM-Q1 EC-6C.2, EC5-GLM-Q1, VERSE-QUAL-02, REFRESH-QUAL-01, stage 2 acceptance, public-feed recovery) | Admissible as recorded history, with their recorded qualifications |
| Fixture-verified cells | Admissible as *existence and scope* evidence; behavioural freshness requires re-execution if the referenced source changed |
| Inspected cells | Implementation inspection only; require behavioral qualification before any reliance |
| Availability claims | Verified by Git object inspection at `v0.2.0-preview.9`; freshness re-verification needed per future release |

### 3. Implementation-inspection-only features

Cells with `qualification: inspected` (e.g. `csharp.assembly-intelligence`,
`javascript.prototype-inheritance` for TypeScript, `declaration.struct` C#,
`language.macro-boundary` Elixir) are documentation-verified but not
behaviourally qualified.

### 4. Inadequate independent semantic witnesses

Populations whose evidence is structural-only with no independent semantic
witness: all tree-sitter and Verse capability cells (by construction —
structural providers), and the Java/Kotlin/Go/Rust-style catalogue rows which
are not applicable to any supported language.

### 5. Unqualified / unsupported capabilities

`qualification: not-assessed` cells (e.g. Verse `not-applicable` items,
not-implemented features) are out of behavioural scope. Explicitly unsupported
constructs (parameters for TS/JS, enum members, generics, TypeScript/JS
resolved calls) are recorded as not-implemented with negative evidence where
fixtures exist.

### 6. Risk flags for the reassessment

- **Language-specific:** Verse bounded grammar (complex forms, interpolation,
  concurrency); Elixir absence of structs/typespecs/behaviours/protocol impl;
  TypeScript name-derived top-level identity convergence; JavaScript dynamic
  module forms.
- **Cross-language graph consistency:** identity-convention divergence between
  semantic (Roslyn) and structural providers; evidence-quality vocabulary must
  stay comparable across providers.
- **Structural/semantic resolution boundaries:** `invokes-name` vs `calls`;
  policy-scoped file resolution vs symbol binding.
- **Published vs repository availability:** EC-6D ships in `v0.2.0-preview.9`
  but had no changelog entry (corrected retrospectively — the correction is a
  documentation event, not a release event); the registry `baseline` binding is
  the guard against treating repository-current state as released.
- **Interaction flags:** refresh/incremental behaviour (`ev.refresh-qual-01`),
  occurrence authority and conservative refusal (Stage 2), repository isolation
  (store/lock semantics), symbol identity stability across plugin-version bumps,
  traversal correctness and bounds, resource governance, concurrency/lifecycle
  (S6.1/S6.2/S6.3 limits).

## D-LR033 — Capability qualification gap register

| Gap id | Population | Current evidence | Gap | Suggested commission |
| --- | --- | --- | --- | --- |
| GAP-01 | `csharp.assembly-intelligence`, `javascript.prototype-inheritance` (TS), `declaration.struct` (C#), `language.macro-boundary` (Elixir) | `inspected` | No dedicated behavioural fixtures | ANDIRIT-READINESS-REASSESS-01 |
| GAP-02 | All tree-sitter `fixture-verified` cells | named fixtures | No independent semantic witness (by construction of structural providers) | successor language commissions (e.g. `li-ecm-07`) |
| GAP-03 | Verse profile beyond CV table | qualification record + fixtures | Real-project compatibility, compiler validation, production scale, platform qualification all remain separate gates | readiness reassessment |
| GAP-04 | C# unresolved/ambiguous/external boundaries | fixtures | Platform/durability/operational qualification inherited limits (Stage 2 qualifications) | readiness reassessment |
| GAP-05 | Registry-adjacent documentation claims (prose) | validator bindings | Prose accuracy is review-bound, not machine-checked | each capability commission |

**Gate G-LR15 (Readiness Handoff Integrity): PASS.**