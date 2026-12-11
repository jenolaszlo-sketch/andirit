# Phase D — Canonical integration and continuous enforcement (D-CB12–D-CB16)

**Commission:** ANDIRIT-CANONICAL-BASELINE-01 · **Recorded:** 2026-12-11.

## Integration method

The candidate is integrated by **merging the qualification pull request #12**
(`commission/canonical-baseline-01` → `main`) rather than by a direct push.
This routes integration through the branch-protection required checks, which
the candidate satisfies, and preserves the repository's existing governance.
The merge is a fast-forward-compatible linear merge; no rebase, no force-push
and no history rewriting is used.

## D-CB12 — Integration admission and diff report

Candidate `commission/canonical-baseline-01` vs canonical baseline
`origin/main` (`1a27331`):

| Item | Value |
| --- | --- |
| Files changed | 6 |
| `src/` | **0** |
| `tests/` | 1 — `TreeSitterEcmaExportShapeTests.cs` (fingerprint re-pin + witness comment) |
| `.github/` | 1 — `scripts/verify-s63-results.ps1` (project-list alignment) |
| `docs/evidence/ANDIRIT-CANONICAL-BASELINE-01/` | 4 receipts |
| Product test weakening | none — the corrected assertions are stricter in documentation and identical in count; no skip/disable/filter change |
| Capability inflation | none — no registry, classification, generated document or publication claim changed |
| Owner-owned changes lost | none — preserved at `ddcb7d0` before correction (D-CB03) and reconciled in `ce40b66` (D-CB07) |
| Publication state | unchanged — no tag, release, version or package change |
| Concurrent canonical advancement | none — `origin/main` remained `1a27331` throughout |

## D-CB13 — Canonical integration receipt

Recorded after the merge (see the terminal report for the final identity and
ancestry).

## D-CB14 — Canonical hosted qualification receipts

Run identities for the integrated canonical head are recorded in the terminal
report once the post-merge runs complete (product CI + registry assurance).

## D-CB15 — Before-and-after branch-protection configuration

| Required check context | Before | After |
| --- | --- | --- |
| `registry-assurance (windows-latest)` | required | required (preserved) |
| `registry-assurance (ubuntu-latest)` | required | required (preserved) |
| `test (windows-latest)` | not required | **required** |
| `test (ubuntu-latest)` | not required | **required** |
| `test (macos-latest)` | not required | **required** |
| `pack` | not required | **required** |
| `enforce_admins` | false | false (unchanged; separate owner authorization required to change) |
| Required PR reviews / restrictions / force-push / deletion | none / none / disabled / disabled | unchanged |

Rationale for the chosen contexts: `ci.yml` produces exactly the check-run
contexts `test (windows-latest)`, `test (ubuntu-latest)`, `test (macos-latest)`
and `pack`; the two registry-assurance matrix contexts already existed. Requiring
the four product contexts alongside the two registry contexts is the smallest
narrowly scoped extension that closes the enforcement gap without inventing
check names. No workflow path filter was introduced, so no required check can be
permanently pending; the existing `ci` triggers (`pull_request` on all
branches, `push` to `main`) already cover the canonical integration path.

## D-CB16 — Continuous enforcement and non-masking evidence

| Demonstration | Method | Result |
| --- | --- | --- |
| Registry-assurance non-masking | structural inspection of the workflow (no `continue-on-error`, no `Out-Null`/`2>$null` swallowing, failures accumulated) plus 16/16 orchestration controls | established (predecessor commission) |
| **Product regression non-masking (new)** | local reversible negative control: re-introduce the obsolete fingerprint expectation in a scratch copy and confirm the product check fails, then restore | see below |
| Workflow-level enforcement | branch-protection readback | to be recorded after integration |
| Hosted negative control | **not executed** — no deliberate defect was pushed to GitHub; the distinction is stated explicitly rather than claimed | bounded |

Local non-masking control for the product CI (executed against the committed
candidate, reversible, in the pre-existing verification checkout):

1. Revert the corrected TypeScript pin to the obsolete `bfc70ecb…` value in
   `D:\temp\ANDIRIT-CANONICAL-VERIFY` (no canonical commit involved).
2. Run the same `dotnet test` command the `ci` workflow runs for the TreeSitter
   project → **fails** with exit code 1, proving the check detects the defect
   and that the process exit status propagates.
3. Restore the corrected file → the suite passes again.

This demonstrates that a real product regression causes the corresponding
qualification step to fail, i.e. the enforcement is not masked by orchestration.