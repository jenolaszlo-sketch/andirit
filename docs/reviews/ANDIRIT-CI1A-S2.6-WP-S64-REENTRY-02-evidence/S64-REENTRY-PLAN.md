# S64-REENTRY-PLAN — ANDIRIT-CI1A-S2.6-WP-S64-REENTRY-02

## 1. Selection of the resumed work package

Candidate Category A packages and the selection rationale (commission §10
priority order):

1. Mandatory Andirit correctness defects — none open (DF/F-S64E/F-S64R/R2
   findings are either closed, acceptance-scoped, or storage-dependent).
2. Remaining identity and mirror consistency requirements — the D3
   identity-ledger lanes: the R2 successor contract must now be demonstrated
   through the durable publication lane against the frozen ledgers. **Selected.**
3. Work that unblocks other Andirit activities — the same slice discharges the
   R1-01 remnant in the durable lane and unblocks F-S64E-04's ledger gap.
4. Independently qualifiable under current storage conditions — yes: fresh
   stores, clean close/reopen, homogeneous generation-3 state (the conditions
   under which the R2 qualification already demonstrated correctness).
5. Existing roadmap priorities — the S6.4 re-entry assessment's own proposed
   successor (`ANDIRIT-CI1A-S2.6-WP-S64-IMPL-01` continuation), whose identity
   blocker R2 has removed.

**Resumed package: D3-01/D3-02/D3-04/D3-08-reopen lane for the C2 and C4
frozen corpora**, executed as an independent evidence harness (no production
code change).

Explicitly excluded from this slice: C1/C3/variant corpora (D3-05/06),
raw-mirror census (D3-03), known-failure (D3-07), H1 historical copies
(Category C), and all storage-recovery claims under adverse conditions.

## 2. Boundaries honored

- Exact candidate `f8c8a289d3f8a828e87a9833e32dfa13d8044708`; production source,
  tests, package configuration and workflows unchanged (verified by tree diff).
- Storage dependency unchanged (`LatticeDbSharp 0.2.0`); no speculative
  abstraction; no WAL workaround; no competing storage investigation.
- Frozen corpus and ledgers read-only; no previously sealed evidence modified.
- No merge, tag, release, publication, or credential acquisition.
- No full regression rerun: targeted subset only (`EXECUTION-SUMMARY.md` §4).

## 3. Completion criteria (independently definable, all met)

1. Exact node-ID and edge-ID set equality with the frozen graph ledgers for C2
   and C4, including per-record evidence comparison (kind, source, target,
   location) and counts by kind.
2. Occurrence lane: `Available` with exact ledger identity equality (cardinality
   and per-fact IDs) and contributor distribution.
3. Fresh-process reopen reproduces the census identically.
4. Analysis refusals: none (`Universe.IsComplete` for all projects).
5. Any residual delta recorded and root-caused rather than silently accepted.

## 4. Remaining S6.4 implementation scope (for the next slices)

- Extend the campaign harness to C1 (118/350 + variants) and C3 (14/22) —
  Category A.
- D3-03 raw mirror census receipts (enabled/disabled/enable rebuild) —
  Category A implementation.
- D3-05/06 replacement and deletion lanes on frozen variants — Category A.
- D3-07 known-failure with the managed fault injector, bounded to S6.2's
  accepted scope — Category B (adverse-condition qualification deferred).
- D3-08 H1 historical copies — Category C (suspended with F-S64W-01).
- Exact-candidate hosted Linux run of the completed campaign — Category A
  (CI work; no storage dependency), then a separate independent qualification
  commission.