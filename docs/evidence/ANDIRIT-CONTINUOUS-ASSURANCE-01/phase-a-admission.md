# Phase A — Predecessor admission (D-CA01–D-CA03)

**Commission:** ANDIRIT-CONTINUOUS-ASSURANCE-01 · **Recorded:** 2026-12-11.

## D-CA01 — Predecessor admission report

| Predecessor claim | Verification | Result |
| --- | --- | --- |
| Canonical `origin/main` = `e929965` | `git ls-remote --heads origin`; no canonical advancement | **Confirmed** — no reconciliation required |
| Local regression suite 1,091/1,091; hosted 1,064/1,064 per platform | full solution suite at candidate (1,097 after this commission's additions); hosted runs at `e929965` | Confirmed; inventories reconciled below |
| Verse tests outside hosted CI: 27 | `ci.yml` inspection; Verse test project has no workflow step | **Confirmed** (CB-R02) |
| Registry validation 0 errors / 0 drift; 29/29 controls | re-executed on the candidate | Confirmed |
| Mandatory checks: registry-assurance (windows, ubuntu); product (windows, ubuntu, macos, pack) | protection API readback | **Confirmed** |
| Owner-change preservation branch `preservation/canonical-baseline-01-owner-change` @ `ddcb7d0` | `git ls-remote`; blob identity verified in the predecessor receipt | Confirmed present on the remote |
| Fingerprint correction `ce40b66`; S6.3 reconciliation `10d9f42` | `git log` ancestry from `e929965` | Confirmed |
| Predecessor evidence manifest `b8d4c3c8…` | predecessor seal receipt referenced | Admitted (not re-verified in full) |
| Published version `0.2.0-preview.9` | tags, GitHub releases (0), NuGet flat container | Confirmed unchanged |
| Integration vehicle PR #12 | `gh pr view 12` (merged) | Confirmed |

## D-CA02 — Execution safety and repository inventory

| Item | Observation |
| --- | --- |
| Authoritative checkout | `D:/projects/Andirit` (registered canonical checkout) |
| Local state | `commission/canonical-baseline-01` at `02ef8a7`; working tree carried only commission-owned changes |
| Worktrees | **12 before, 12 after** — none created by this commission |
| Clones | none created |
| Disk | D: 90.2 GB free; C: 38.1 GB free |
| Concurrent work | a **Stryker mutation-testing campaign running in an unrelated repository** (`D:\projects\gremlin-sharp`) — 18 dotnet/testhost processes present. Its CPU saturation was initially low (7%) but process contention was material; all qualification was therefore designed to prefer hosted CI and bounded local runs |
| Other open PRs | #8, #9, #10 (DRAFT, unrelated) |
| Protection | required checks as admitted; `enforce_admins: false` |
| Tag/release/publication | 5 tags, 0 GitHub releases, NuGet 7/8/9 |

## D-CA03 — Residual finding traceability register

| Finding | Origin | Disposition in this commission |
| --- | --- | --- |
| CB-R01 version-coupled fingerprint pins | ANDIRIT-CANONICAL-BASELINE-01 | **Resolved** — Phases B/C |
| CB-R02 27 Verse tests outside hosted CI | ANDIRIT-CANONICAL-BASELINE-01 | **Resolved** — Phase D |
| CB-R03 intermittent native watcher failure | ANDIRIT-CANONICAL-BASELINE-01 | **Resolved with evidence** — Phase E (test-synchronization defect corrected) |
| CB-R04 fast-forward vs protected-PR integration governance | ANDIRIT-CANONICAL-BASELINE-01 | **Resolved** — Phase F (policy reconciled and recorded) |

**Gate G-CA01: PASS.**