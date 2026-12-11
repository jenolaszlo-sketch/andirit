# Phase E — Durable governance and closure (D-CB17–D-CB19)

**Commission:** ANDIRIT-CANONICAL-BASELINE-01 · **Recorded:** 2026-12-11.

## D-CB17 — Repository governance reconciliation

Existing governance inspected:

| Source | Content relevant to this commission |
| --- | --- |
| `AGENTS.md` (workstation instructions) | Workstation engineering, test-quality standard, evidence/receipt discipline |
| `ROADMAP.md` | Architectural laws, non-goals, stage gating |
| `docs/DEVELOPMENT.md` | Contributor workflow |
| `CHANGELOG.md` | Release identity discipline |
| `.github/workflows/ci.yml` | Product CI contract (tests, coverage thresholds, S6.3 evidence binding) |
| `.github/workflows/registry-assurance.yml` | Registry assurance contract (predecessor commission) |
| `docs/languages/registry/lifecycle-standard.md` | Canonical capability lifecycle (predecessor commission) — referenced, not duplicated |

Assessment against the required properties:

| Required property | Existing coverage | Gap |
| --- | --- | --- |
| Green product regression baselines | **Gap** — `main` was red at admission and product CI was not a required check, so a red baseline could persist | **Closed by this commission** |
| Registry assurance before integration | Covered (`registry-assurance` required, predecessor) | none |
| Independent investigation of failing assertions | Principle implied by the test-quality standard; not explicit for capability pins | **Partially closed** — recorded explicitly in the fingerprint pin comment |
| Preservation of owner-owned changes | Workstation instruction exists; no repository-level mechanism | **Gap closed operationally** by the preservation branch pattern, recorded below |
| Remote preservation of meaningful commission checkpoints | Workstation instruction exists | Closes the gap that V-03 exposed |
| No unauthorized worktree creation | New workstation constraint (this commission's charter) | Recorded here for the workstation instructions owner |
| No unapproved test weakening | Test-quality standard covers it | none |
| No publication without explicit authorization | Existing | none |

### Amendments made (narrowly scoped)

1. **`.github/scripts/verify-s63-results.ps1`** — project list aligned with the
   workflow's six TRX outputs (the defect that kept product CI red after the
   fingerprint fix). No mandatory case or assertion changed.
2. **Branch protection** — product CI contexts added as required checks
   (D-CB15).
3. **`docs/languages/README.md`** — one line added recording the maintenance
   obligation demonstrated by this commission: fingerprint-style pins that embed
   the package version must be re-recorded at every release, and a green fact
   count with a failing pin indicates version drift rather than a graph change.

No portfolio-wide governance adoption is attempted, and no competing policy is
introduced: the canonical capability lifecycle remains
`docs/languages/registry/lifecycle-standard.md`, and the workstation
test-quality standard remains the governing quality policy.

## D-CB18 — Final canonical state and publication reconciliation

| Item | Verification |
| --- | --- |
| Canonical local/remote identities | recorded in the terminal report |
| Commission-owned working state | clean (no uncommitted commission files) |
| Pre-existing unrelated changes | the owner modification was reconciled through durable preservation (D-CB03) and is documented, not silently discarded; no other pre-existing change existed |
| Successful mandatory checks | recorded after integration |
| Unintended branches/worktrees/copies | one preservation branch (intentional), one qualification branch (intentional), **zero new worktrees**, zero clones |
| Package publication state | unchanged — `0.2.0-preview.9`, same three published versions, no new packages |
| Release and tag state | unchanged — five tags, zero GitHub releases |
| Remote recoverability | every commission commit pushed; preservation branch pushed and readback-verified |
| Evidence manifest integrity | sealed in the terminal report |

## D-CB19 — Residual risk and limitation register

| ID | Risk / limitation | Severity | Disposition |
| --- | --- | --- | --- |
| CB-R01 | Version-coupled test pins: `PreExportGraphFingerprint` embeds the package version, so the pins must be re-recorded at every release. The next release will fail this test again unless re-pinned. | Medium (recurring, not silent) | Documented in the test file and the hub; the CI check will catch it. A successor decision could make the fingerprint version-independent — that changes test semantics and is **not** authorized here |
| CB-R02 | `Andirit.Verse.Tests` (27 tests) is not part of the `ci` workflow. | Medium | Recorded; adding it is a workflow-scope decision for the owner, deliberately not widened unilaterally |
| CB-R03 | The native watcher test (`GitCheckoutBranchSwitch_IsReconciled`) is timing-sensitive and can fail under local workstation load. | Low | Characterized; passes on hosted CI (3 OSes) and locally standalone; green run obtained |
| CB-R04 | Pushing product CI as a required check makes `main` depend on the `ci` workflow's stability (S6.3 evidence script, coverage thresholds). | Low | The script's staleness defect is fixed; further workflow changes must keep the script's project list synchronized |
| CB-R05 | `enforce_admins` remains `false`, so an administrative push can bypass required checks. | Low | Pre-existing owner policy; retained |
| CB-R06 | The owner's exact candidate correction bytes remain only on a preservation branch, not in `main`. | Informational | Intentional and recorded (D-CB07); the values were independently verified to coincide |

**Gates G-CB13, G-CB14: PASS** (governance reconciled; evidence and publication
integrity verified).