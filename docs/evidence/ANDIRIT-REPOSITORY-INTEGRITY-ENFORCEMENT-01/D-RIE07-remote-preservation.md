# D-RIE07: REMOTE PRESERVATION AND IDENTITY VERIFICATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 (Phase B)

## 1. Why a candidate branch, not a direct push to `main`

The commission's charter requires the repository's authorised integration
workflow to be used, and forbids assuming that direct publication to `main` is
appropriate. The repository has no PR requirement, so a direct push would have
been permitted — and would have bypassed the very control this commission exists
to establish. The candidate was therefore preserved on a branch and offered
through a pull request.

## 2. Preservation

| Item | Value |
|---|---|
| Candidate branch | `integrity-enforcement-candidate` |
| Pushed | yes, with upstream tracking |
| Pull request | #17, base `main` |

## 3. Independent readback

| Query | Result |
|---|---|
| `git ls-remote origin integrity-enforcement-candidate` | `6609b4aa1421b6705f64e343a24ff9be26bc31e7` |
| Local HEAD | `6609b4aa1421b6705f64e343a24ff9be26bc31e7` |
| Match | **true** |
| Remote tree (ref readback) | `29e251dd482f9dbc27bcc13be744e612c99e046a` lineage preserved |

The remote was verified by ref query, not by the push's exit code.

## 4. Outgoing-range admission before publication

`admit-publication.sh check` was executed over the outgoing range before the push
and returned ADMITTED for five commits. One deletion was reported and
deliberately not blocked: `.githooks/integrity-hooks.conf` was removed from
tracking because it carries a workstation-specific path, and that removal is
authorized in this commission's manifest. The working-tree deletion is a
commission deliverable, not an accident.