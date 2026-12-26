# SAR-D10 - Decision: managed-side interop extraction precedence

**Commission:** `ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01`  
**Decision ID:** DEC-05 (see `decision-register.json`)  
**Question:** Can managed-side interop extraction precede full cross-language .NET support?  
**Answer:** **Yes.** Recorded 2026-12-26 at baseline `1cc294898add89b2019442945b2280a7f6ed265d`.

## 1. The decision

`INT-01` (declared managed-side P/Invoke and native-boundary extraction) is admitted to **Wave 1** as a
managed-only vertical slice. It does **not** depend on:

- `MGD-01` (F# provider), `MGD-02` (VB.NET provider) or `MGD-03` (cross-language .NET semantic interoperability);
- `NTV-01`..`NTV-05` (native language providers);
- R-INT-01 research completion (research refines scope; it does not gate the declared-fact slice);
- R-COMP-01 (compiler-intelligence track) in any direction.

The dependency graph in `feature-dependencies.json` encodes this: `INT-01` has no hard feature dependencies;
`INT-02` depends only on `INT-01`; `INT-03` depends on `INT-01`, `INT-02` and `NTV-01`; `INT-04` depends on
`INT-03`.

## 2. Why this is technically sound

1. **Existing substrate.** The C# Roslyn plugin already parses declarations, attributes and compilation context.
   `DllImport`/`LibraryImport` attributes, entry-point spellings, calling conventions, marshalling attributes and
   native-library strings are syntax/metadata facts inside the existing analysis context. No new language provider,
   native parser or build orchestrator is required.
2. **Declared facts are deterministic.** Extraction records what the managed source declares. It does not resolve
   native targets, evaluate builds, or execute native code, so the evidence class is honest and bounded
   (structural/declared, never resolved-until-INT-03).
3. **Useful without the rest.** "Which native libraries and entry points does this C# codebase declare, with which
   signatures and marshalling metadata?" is answerable today-shaped work and is valuable on its own for
   change-impact, review and onboarding in mixed managed/native estates.
4. **It de-risks the later chain.** INT-02 (ABI/marshalling modeling) and INT-03 (target binding over compile
   databases) consume INT-01 facts. Building the declared layer first produces fixtures and vocabulary that make
   the expensive later stages cheaper and testable.
5. **No architectural-law conflict.** The fact stays attributable (plugin/version/index-unit provenance), bounded,
   publication-bound and explicit about unknowns. Unmatched native targets remain unknown, never guessed.

## 3. Boundaries and prohibited claims

INT-01 must not:

- claim a resolved native target, symbol, library load or call edge before INT-03 evidence exists;
- execute builds, run native code, download packages or contact registries;
- ingest third-party/native implementation source;
- infer runtime behavior (lazy loading, D/Invoke dispatch, reflection, generated P/Invoke wrappers) beyond what
  the declared syntax/metadata proves; those remain explicit unknowns;
- present a declared boundary as evidence of ABI compatibility (that is INT-02's scoped, conservative job).

## 4. Relationship to cross-language .NET support

"Full cross-language .NET support" in this roadmap means `MGD-03`: resolved semantic interoperability across
C#/VB.NET/F# projects with provenance and context validity. That requires the MGD-01/MGD-02 provider entries and
LI-CS-05 signature-role semantics, all research-gated and later (Waves 3-4). Preceding it with INT-01 does not
weaken MGD-03; it supplies the native-boundary vocabulary that INT-03/INT-04 and eventually cross-language
interop queries will compose with.

The reverse is also true and was checked: **MGD-03 does not depend on INT-01..INT-04** in the hard DAG. The two
interop families are parallel branches that converge only at query-surface composition time.

## 5. Risks and mitigations

| Risk | Mitigation |
| --- | --- |
| Declared facts mistaken for resolved native calls | Evidence labels and response envelopes must classify declared/structural vs resolved; INT-03 introduces binding only with explicit platform/library/version evidence and unmatched states |
| Scope creep into ABI analysis inside INT-01 | ABI/marshalling compatibility judgment is INT-02, gated by R-INT-01 H-11; INT-01 records written attributes only |
| False confidence from attribute spellings (e.g., conditional compilation, generated wrappers) | Honest coverage reporting; generated-source and conditional cases are fixtures; unresolved forms yield unknowns |
| Delaying value until native providers exist | DEC-05 explicitly separates the slices; INT-01 ships in Wave 1 regardless of NTV status |
| Research later contradicts usefulness | H-10 in R-INT-01 validates the slice; a negative verdict re-sequences INT-01 with a recorded reason (SAR-D09 section 6) |

## 6. Conditions that would revisit this decision

- R-INT-01 H-10 returns negative (managed-side declared facts lack consumer value) → re-sequence with recorded reason.
- A consumer requirement demands cross-language resolved interop before Wave 3 → would require reordering Waves
  3-4 with a recorded decision, not an automatic change.
- The C# plugin's attribute/metadata handling proves insufficient (e.g., source-generated P/Invoke dominates a
  target corpus) → record the limitation and scope INT-01 to what is provable.

## 7. Authorization status

This decision records roadmap ordering only. Implementation of INT-01 remains unauthorized until separately
scoped and authorized; no code, tests or packages are changed by this commission.
