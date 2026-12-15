# D-RIC20: PREDECESSOR REGRESSION RECONCILIATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase H)

## 1. Predecessor witness preservation

| Requirement | Status |
|---|---|
| All 28 predecessor witnesses (RI-01..RI-28) preserved in the harness | **yes**, defined unchanged |
| Executed on every run | **yes** |
| None removed, weakened, reclassified or silently replaced | **confirmed** — 45/45 includes all 28 |
| Results reported separately from the new witnesses | **yes** (D-RIC15 §1) |

## 2. Predecessor control behaviour re-verified

| Control | Predecessor claim | Re-verified here |
|---|---|---|
| Staged-file admission | rejects protected paths, unauthorized scope, abnormal populations | RI-01..RI-28 pass |
| Commit admission + reconciliation | a commit exit code is not content evidence | RI-21 passes |
| Outgoing-range publication admission | detects add-then-remove | **RI-24 passes — but see §3** |
| Post-publication verification | compares the published ref | RI-23 passes |
| The defective commit is rejected | via reconciliation (3.9 s) and via the tree path (1.4 s) | both re-verified |

## 3. A regression the predecessor's own witnesses could not see

The predecessor claimed outgoing-range admission "detects add-then-remove" and
witnessed it with RI-15. **That claim was false**, and RI-15 passed for the wrong
reason: the second commit in the fixture was independently rejected, masking the
fact that the range check discarded the first commit's rejection entirely.

This commission:

1. Corrected the control (rejections now accumulate across the range).
2. Added **RI-24**, whose fixture makes the second commit's removal explicitly
   authorized, so only the first commit's addition is inadmissible. RI-24 fails
   against the old behaviour and passes against the fixed behaviour.
3. Records the predecessor's claim as substantiated only after this correction.

This is the clearest example in the commission of a witness passing without
testing what it claimed to test.

## 4. No functional regression in Andirit itself

This commission's changes are confined to `tools/repo-integrity/`,
`tests/repo-integrity/`, `.githooks/`, `docs/` and the admission manifest. No
production C# source, project file, build configuration or existing workflow was
modified. Andirit's own `ci.yml` passed on the predecessor's terminal revision and
was not re-run against this candidate, because publishing it requires
authorisation (D-RIC19).