# D-RIE02: ADMISSION AND PREDECESSOR VERIFICATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01

## 1. Predecessor assertions verified directly

| Reported | Independently verified | Verdict |
|---|---|---|
| Local `main` `88b49cc` | local HEAD `6609b4a` after qualification tooling commits; `88b49cc` is an ancestor | **CONFIRMED** (advanced) |
| Remote `origin/main` `58055e7` | confirmed | **CONFIRMED** |
| Three local unpushed commits | later five, all preserved and pushed to the candidate branch | **CONFIRMED** (superseded) |
| Windows qualification 51/51 | re-executed as committed-artifact qualification: **52/52** with identity verified | **CONFIRMED and strengthened** |
| Linux qualification 51/51 | same | **CONFIRMED and strengthened** |
| Hosted qualification not performed | performed on PR #17: 50 passed / 0 failed / 2 skipped on both platforms | **COMPLETED** |
| Mutation ownership released | released; reacquired and released per mutation | **CONFIRMED** |
| Independent review completed, findings addressed | the review file is committed and its findings drove the closure commission's corrections | **CONFIRMED** |

## 2. A material predecessor limitation found and corrected

The predecessor reported "committed-artifact qualification" as a procedure but the
qualification it recorded executed against the **working tree**, and its own
independent review found a blocker in which the committed artifact differed from
the certified working tree. This commission implemented the stronger procedure
(D-RIE05) and qualified the **committed** revision. This is the single most
important correction carried forward.

## 3. Repository identity established

| Item | Value |
|---|---|
| Canonical checkout | `<canonical-checkout>` |
| Git common directory | `.git` (single; 4 worktrees share it) |
| Remote | `https://github.com/jenolaszlo-sketch/andirit.git` |
| Default branch | `main` |
| Visibility | public |
| Remote main | `58055e72b583d2c3d7f83895f2abf8dc53c662f1` |
| Candidate branch | `integrity-enforcement-candidate` |
| Worktrees | 4 (none created by this commission) |

## 4. Working-tree state at admission and since

No tracked modifications were discarded, overwritten or reset. The three untracked
owner directories (`fixtures/`, `scratch-cc/`, `scratch-pub/`) are preserved and
ignored by narrow local exclusion rules only.

## 5. Branch protection at admission

Six required checks (`registry-assurance` ×2, `test` ×3, `pack`),
`strict:false`, `enforce_admins:false`, force-push and deletion disabled, no PR
requirement, no repository rulesets. Recorded in full before any change.