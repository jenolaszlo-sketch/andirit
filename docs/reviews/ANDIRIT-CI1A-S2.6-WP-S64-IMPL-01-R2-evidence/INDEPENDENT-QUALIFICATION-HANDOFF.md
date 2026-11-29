# INDEPENDENT-QUALIFICATION-HANDOFF — ANDIRIT-CI1A-S2.6-WP-S64-IMPL-01-R2

Prepared by the producer. **No self-qualification is claimed**: the producer's
verification is implementation evidence only.

## 1. Candidate identities

| Item | Identity |
|---|---|
| Production candidate (under test) | `f8c8a289d3f8a828e87a9833e32dfa13d8044708` / tree `7dde06806d37f2b57f4464ee7adc7ffac14659ce` |
| Producer evidence package | this package (seal identity in `evidence-manifest.sha256` / `SEAL-IDENTITY.txt`) |
| Prior sealed lineage | delta investigation `60c47df`; re-entry `2e9e20d`; R2 qualification `0afd0fc`; producer seal `f8d03fa` |
| Dependencies | LatticeDbSharp `0.2.0`; .NET SDK `10.0.401`; host runtime `10.0.12` (Windows anchor) |

## 2. What the independent qualification must re-derive

1. **Ledger comparisons** (WP-02): independently re-derive or re-validate the
   frozen ledgers (`expected/*-graph.json` from the S6.4 entry evidence) and
   replay the producer campaign outputs (`machine-readable/ledger-comparisons.json`,
   censuses, comparisons) — not the producer's comparator alone.
2. **Quality-label adjudication** (WP-01 / F-S64I-01): adjudicate the advisory
   `depends-on`/`imports` quality deltas against the feature matrix and the
   frozen ledgers.
3. **Compile-scope / external-image conventions** (F-S64I-02): adjudicate the
   attributed C1/C3 extras; decide whether a separately versioned oracle
   correction is commissioned (originals preserved byte-identical).
4. **Mirror census** (WP-03): replay the physical census mechanism and verify
   the invariants independently.
5. **Lifecycle lanes** (WP-04): replay replacement/deletion/repeat sequences and
   the deletion wiring (obsolete-unit deletion staging per the production host).
6. **Staged invisibility** (WP-05): replay the discriminating visibility probe.
7. **Reopen** (WP-06): replay fresh-process reopens; do **not** extend any claim
   to adverse recovery (F-S64W-01).
8. **Hosted execution** (WP-07): reference run `46143882731` (exact candidate,
   ubuntu-latest success) and the WSL Linux lane; note host-bound occurrence
   identities.

## 3. Frozen expectations relied upon

- S6.4 entry evidence (`1776ea8`): `corpus-manifest.json` (52 source/project
  files, 14 expected ledgers, byte-bound), `d3-oracle/` (independent graph
  oracle), `expected/` ledgers.
- R2 remediation evidence (`f8d03fa`): the frozen successor C4 occurrence ledger
  (`expected/c4-occurrences-target-framework.json`, target
  `asmctx4:sha256:23ffa644…`, 51 facts, 50/1).
- No expectation was regenerated from production output by the producer.

## 4. Required tests and obligations

- Targeted regression (affected contracts): `OccurrenceIdentityTransitionTests`,
  `FrameworkReferenceResolutionTests`,
  `IncompatibleGenerationStore_IsRefusedWithoutPersistentMutation`,
  `S64D3C4SuccessorTests` — all pass on the exact candidate (producer run:
  21 + 4 passed; logs retained).
- Coverage floors unchanged (no production change): Core 55% / CSharp 75% /
  TreeSitter 60% / LatticeDb 70% (line+branch).
- Any qualification expansion beyond the affected subset requires its own
  justification; a full campaign rerun is not justified by an evidence-only
  change.

## 5. Unresolved findings and storage exclusions to carry

F-S64W-01 (open, external), R1-04 (storage-blocked), F-S64E-04/05, DF-1,
F-S64E-03, R1-05 (partially discharged), R1-06 (owner adjudication), and the new
F-S64I-01…04 (adjudication/prerequisites). Storage exclusions are enumerated in
`STORAGE-DEPENDENCY-BOUNDARY.md` §3 and must be preserved in any closure
decision.