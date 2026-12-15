# D-RI09: CORRECTIVE AND PREVENTATIVE ACTION REGISTER

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01

Every action has a measurable acceptance criterion and an implementation status.
"No action" items are stated as such rather than omitted.

## 1. Corrective actions (this incident)

| ID | Action | Acceptance criterion | Status |
|---|---|---|---|
| C-01 | Restore the seven damaged `.gitattributes` files to their committed content | all seven byte-identical to their HEAD blobs (11 bytes each); `git status` reports no tracked modification | **DONE** (D-RI07) |
| C-02 | Remove the temporary Git index used by the repair | the file no longer exists | **DONE** (verified deleted) |
| C-03 | Preserve all 2,315 published owner files | 0 missing, 0 content-differs against the published blobs | **DONE** (D-RI03) |
| C-04 | Protect the newly observed `scratch-pub/` owner directory before anything is staged | present in the manifest's protected list | **DONE** |
| C-05 | Record the concurrent commission's advance of `main` | `0b69a84` recorded as the live baseline; its 3-file change verified not to repeat the incident | **DONE** |

## 2. Preventative actions

| ID | Action | Acceptance criterion | Status |
|---|---|---|---|
| P-01 | Staged-file admission control | rejects protected paths, unauthorized scope, abnormal populations, forbidden artifacts, unauthorized deletions and renames; fails closed on a missing/malformed manifest | **DONE** — `admit-staged.sh`, witnesses RI-01..RI-13, RI-17..RI-19 |
| P-02 | Commit admission + independent reconciliation | rejects a proposed tree before commit; rejects the actual commit if it contains unadmitted changes | **DONE** — `admit-commit.sh`, witness RI-21 |
| P-03 | Outgoing-range admission | rejects an earlier commit that added unauthorized content even when a later commit removed it | **DONE** — `admit-publication.sh`, witnesses RI-14, RI-15, RI-16 |
| P-04 | Post-publication verification | re-queries the remote and asserts the published ref equals the expected commit | **DONE** — witness RI-23 |
| P-05 | Line-ending-only change classification | detected and rejected in strict mode; reported in default mode | **DONE** — witness RI-17 |
| P-06 | Owner-asset protection rules | `fixtures/`, `scratch-cc/`, `scratch-pub/`, `docs/reviews/` reject any staged change | **DONE** — witness RI-04 |
| P-07 | Narrow local exclusion for the active manifest | the active manifest is ignored; no broad pattern introduced | **DONE** — one line in `.git/info/exclude` |
| P-08 | Git hooks chained to existing identity hooks | enabling the control does not disable identity enforcement | **DONE** — witnessed by RI-22 on synthetic repos |
| P-09 | Hosted CI admission job | the deny rules are re-applied on every push, on ubuntu and windows | **DONE** — `.github/workflows/repo-integrity.yml` |
| P-10 | Qualification witnesses in CI | 23/23 pass on hosted runners | **DONE** — `witnesses` job |
| P-11 | Agent governance in `AGENTS.md` | ten mandatory rules present, not contradicting workstation instructions | **DONE** |
| P-12 | Portable portfolio governance specification | suitable for adoption by other portfolio repositories | **DONE** — D-RI17 |

## 3. Deliberately NOT done (owner decisions, recorded not executed)

| ID | Action | Why not |
|---|---|---|
| N-01 | No Git history rewrite, no force-push | prohibited by the commission and by branch protection; owner decision |
| N-02 | No credential revocation or rotation | no credential material was identified; owner decision regardless |
| N-03 | No repository visibility change | owner decision |
| N-04 | No branch-protection change | owner decision |
| N-05 | No external incident notification | owner decision |
| N-06 | No removal of owner files or worktrees | prohibited |
| N-07 | No broad ignore rules added | would conceal owner work |
| N-08 | No change to `core.autocrlf` | workstation-level setting, affects other repositories |
| N-09 | No deletion of the `correction` local branch | branch deletion is prohibited |

## 4. Residual risk after these actions

1. **Historical exposure is not undone.** All 2,315 files remain publicly
   fetchable from the defective commit in `origin/main` history. Preventative
   controls stop recurrence; they do not retract publication.
2. **Local hooks remain bypassable.** Accepted and documented rather than
   overstated.
3. **Strict per-commission scope is enforced locally only.** CI enforces the
   deny-list. A commission that needs remote scope enforcement must adopt it
   deliberately.
4. **Concurrent commissions share this checkout.** `scratch-pub/` appeared
   during this commission, and at 00:37 a concurrent commission retired eight of
   the twelve worktrees (see D-RI02 §4). The protected-path list is by explicit
   name, so a new scratch directory is not automatically protected — a commission
   must add it. Likewise, an inventory taken at admission can be stale by the
   time the commission ends, so state *when* a fact was true.