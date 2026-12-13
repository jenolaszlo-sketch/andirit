# D-CI03 — Historical worktree inventory and retirement register

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Mandatory outcome: zero NEW worktrees created by this commission.** No existing worktree was
deleted, pruned, unlocked, relocated or modified (charter §2.2). Inventory = `git worktree list`
at admission.

## Inventory (12 registered entries)

| # | Path | Revision | Branch | Classification |
|---|---|---|---|---|
| 1 | `D:/projects/Andirit` | `1ce271d` | `commission/canonical-closure-01-01` | **ACTIVE canonical checkout** (this commission's workspace) |
| 2 | `C:/Users/Laszlos/source/repos/Solo/andirit-consolidation-readme-01` | `4ef34b5` | detached | Historical (outside D:) — retirement candidate |
| 3 | `C:/Users/Laszlos/source/repos/Solo/andirit-verse-impl-01-work` | `82367aa` | `codex/andirit-verse-impl-01` | Historical, branch checked out — retirement candidate (potential unique work) |
| 4 | `D:/m54b-stage6/baseline-wt` | `2d1e8ec` | detached | Historical, outside Andirit commission tree — retirement candidate |
| 5 | `D:/temp/ANDIRIT-CANONICAL-VERIFY` | `1a27331` | detached | Historical verification workspace — retirement candidate |
| 6 | `D:/temp/ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01/qualification` | `8aa9e3f` | detached | Historical acceptance workspace — retirement candidate |
| 7 | `D:/temp/ANDIRIT-REFRESH-ACCEPT-01/integration` | `05db29c` | detached | Historical acceptance workspace — retirement candidate |
| 8 | `D:/temp/ANDIRIT-REFRESH-PROD-01/worktree` | `05db29c` | `feat/andirit-refresh-prod-01` | Historical production workspace, branch checked out — retirement candidate |
| 9 | `D:/temp/ANDIRIT-REFRESH-QUAL-01/candidate` | `05db29c` | detached | Historical qualification workspace — retirement candidate |
| 10 | `D:/temp/ANDIRIT-VERSE-REM-01-WIN/linux` | `400f8ca` | detached | Historical remediation workspace — retirement candidate |
| 11 | `D:/temp/ANDIRIT-VERSE-REM-01-WIN/rejected` | `82367aa` | detached | Historical rejected-candidate workspace — retirement candidate |
| 12 | `D:/temp/ANDIRIT-VERSE-REM-01-WIN/repo` | `400f8ca` | `remediation/andirit-verse-rem-01` | Historical remediation workspace, branch checked out — retirement candidate |

## Retirement register (actionable; requires owner decisions — NOT executed here)

| Item | Preservation status | Outstanding risk | Required owner decision |
|---|---|---|---|
| #1 | Active; becomes the standing checkout on `main` after integration | none | none (retained by policy §2.1) |
| #3, #8, #12 | Branches `codex/andirit-verse-impl-01` (`82367aa`), `feat/andirit-refresh-prod-01` (`05db29c`), `remediation/andirit-verse-rem-01` (`400f8ca`) checked out; branch tips also exist in the local repo (and #8's tip on origin per its tracking) | Potentially unique unmerged work (Verse frontend, refresh prod, Verse remediation) | Confirm each branch is either merged/preserved upstream or safe to retire; only then remove worktree + branch (owner-authorized disposition) |
| #2, #4–#7, #9–#11 | Detached HEADs at historical revisions; revisions also reachable via branches/tags or archived refs unless noted | `4ef34b5` (#2) and `2d1e8ec` (#4) and `1a27331` (#5) — verify reachability before any removal | Authorize retirement of each; removal is NOT performed by this commission |
| Stashes | none in the canonical checkout; other worktree stashes not inspected (out of scope; recorded as unknown) | unrecorded local stashes in historical worktrees may hold unique work | If desired, inspect per-worktree before retirement |

## Compliance statement

- New worktrees created by this commission: **0**.
- Existing worktrees modified/deleted/pruned/unlocked by this commission: **0**.
- Remote preservation: branch tips #8 (`feat/andirit-refresh-prod-01` → origin `05db29c`),
  and all `commission/*` + `archive/*` refs verified on origin via ls-remote (D-CI02).
  Branches #3 and #12's tips: local-only unless separately pushed — recorded as preservation
  risk requiring the owner decisions above.
