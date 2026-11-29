# AUTHORITATIVE-FINDINGS-REGISTER — S6.4 (updated by IMPL-01-R2)

Classifications retain the re-entry categories unless new evidence warrants a
separately documented change. No finding was closed, waived or downgraded.

## 1. Preserved findings (unchanged from re-entry)

| ID | Status after this commission | Note |
|---|---|---|
| **DF-1** | **Open** (Category B) | First implementation slice complete (C1/C3/variants, mirror census, lifecycle); remaining lanes and the full-campaign qualification continue |
| **F-S64E-03** | **Open** (Category B) | Traversal-order/mirror-multiplicity observation lanes still outstanding |
| **F-S64E-04** | **Open** (Category B) | Ledger gap resolved for C4 (R2 + exact re-verification); C1/C3 successor-domain occurrence ledgers outstanding (F-S64I-04); H1 outstanding |
| **F-S64E-05** | **Open** (Category B) | Exact-candidate Windows + hosted Linux execution now established (WP-07); independent reviewer replay outstanding |
| **R1-01** | **Supported** (Category D) | Resolved by R2; re-verified exactly through the durable-publication lane |
| **R1-02** | **Supported** (Category D) | Recorded expected deltas |
| **R1-03** | **Supported** (Category D) | Execution-relevant equivalence established |
| **R1-04** | **Open — storage-blocked** (Category C) | H1 historical stores; unchanged |
| **R1-05** | **Partially discharged** (Category B) | D3 implementation continued substantially this commission |
| **R1-06** | **Open — owner adjudication required** (Category E) | Unchanged |
| **F-S64W-01** | **OPEN — EXTERNAL STORAGE DEPENDENCY; Andirit remediation suspended** | Unchanged; no native storage remediation attempted |

## 2. New findings registered this commission

### F-S64I-01 — Relationship quality-label governance is not single-sourced

- **Violated contract:** none confirmed (no production defect); the *governance*
  of evidence-quality labels across documents is inconsistent.
- **Baseline:** candidate `f8c8a289`; feature matrix; frozen D3 ledgers.
- **Reproducer:** WP-01 (`QUALITY-LABEL-ADJUDICATION.md`): `depends-on`
  project→project is `resolved` in production (matrix-conformant,
  historically attested) but `structural` in the frozen ledger; `imports` is
  `resolved` in production and in the ledger while the matrix says Structural.
- **Consequence:** advisory comparison deltas only (quality is outside the
  D3-02 evidence tuple); no identity or semantic impact.
- **Owning layer:** documentation/oracle convention (owner adjudication).
- **Storage dependency:** none. **Implementation eligibility:** none required.
- **Qualification requirement:** adjudicate the advisory deltas when re-deriving
  expectations. **Closure prerequisite:** owner adjudication of the quality-label
  contract statement.

### F-S64I-02 — Oracle compile-scope and external-image conventions differ from production's documented semantics

- **Violated contract:** none confirmed; the frozen ledgers' input conventions
  differ from production's documented discovery semantics.
- **Reproducer:** WP-02: C1 `External/ExternalLib.cs` (oracle: compiled as a
  metadata reference — no nodes; production: loose source unit → 6 nodes/13
  edges extra); C3 `src/ALib/Anchor.cs`, `src/BLib/Anchor.cs` (oracle: explicit
  compile items replace default globs; production: default globs + explicit
  includes, the .NET SDK behavior → 6 nodes/8 edges extra).
- **Consequence:** C1/C3 ledger comparisons are exact-superset (all frozen
  records present, zero blocking conflicts) rather than exact-set-equal; no
  frozen record is missing or conflicting.
- **Owning layer:** oracle/fixture convention; owner adjudication.
- **Storage dependency:** none. **Implementation eligibility:** optional oracle
  correction (separately versioned ledgers; originals preserved) — a
  qualification-commission decision.
- **Closure prerequisite:** owner adjudication (accept the attributed extras or
  commission the versioned oracle correction).

### F-S64I-03 — Project-node display-name convention differs (advisory)

- Ledger `Name` = assembly name; production `Name` = project name (assembly name
  carried in the `assembly-name` property); canonical/qualified names agree;
  display name is outside the D3-02 evidence tuple. Advisory only.

### F-S64I-04 — Successor-domain occurrence ledgers exist only for C4

- C1/C3 occurrence lanes are executable but have **no frozen expected ledgers**
  in the generation-3 domain (the frozen `c1-occurrence-oracle.json` is the
  legacy `compctx1`/`usage4` domain). Independently derived successor ledgers
  are a qualification prerequisite. Related: the `symbols-core`/`symbols-leaf`
  variant constructions are not frozen in the corpus manifest.
- **Storage dependency:** none. **Implementation eligibility:** none (oracle
  derivation belongs to qualification).

## 3. Findings explicitly *not* registered as defects (recorded behavior)

- Cross-universe coverage-merge refusal on undeclared unit-set shrink
  (`CodeOccurrenceCoverage.Merge`): fail-safe production behavior; the
  production host's obsolete-unit deletion staging prevents it; recorded as
  behavioral evidence (`D3-04-STAGED-INVISIBILITY.md` §3).
- Platform-bound occurrence identities (reference-pack-content-bound): by-design
  (`HOSTED-EXECUTION-RECORD.md` §3).