# Phases F/G — Protected integration governance and final qualification (D-CA17–D-CA23)

**Commission:** ANDIRIT-CONTINUOUS-ASSURANCE-01 · **Recorded:** 2026-12-11.

## D-CA17 — Protected integration policy reconciliation

Repository instructions (the workstation repository-lifecycle standard referenced
by `AGENTS.md`) prefer strict fast-forward integration and forbid bypassing
protection. GitHub's actual capabilities for this repository (all three merge
methods enabled) were inspected, and the owner-authorized policy for this
commission is recorded as:

1. Strict fast-forward remains preferred where protection permits.
2. Protected pull-request integration is authorized when mandatory checks apply.
3. Protection was never bypassed or temporarily disabled.
4. A linear-history-preserving PR mechanism is preferred where compatible with
   the evidence model.
5. Where the chosen mechanism produces a different canonical commit identity,
   the resulting history and source-tree equivalence are documented explicitly.

**Mechanism selected: squash-and-merge of PR #13.**

| Property | Consequence |
| --- | --- |
| Required checks | integration passed through all six mandatory checks (no bypass) |
| Canonical commit identity | the qualified candidate `7b0f139` was squashed into canonical `083d911` |
| History | strictly linear append to `main`'s tip; no merge commit introduced by this commission |
| Source-tree equivalence | the squash content equals the merge result hosted CI qualified (GitHub `pull_request` runs check out the synthetic merge commit `cc4c9f08`, which was green); verified again by post-integration hosted CI on `083d911` |
| Evidence identity | the candidate SHA and both hosted run sets are recorded here; the canonical SHA's own hosted qualification is recorded below |
| Rejected alternatives | direct push / force-push (would bypass protection and violate the standard); merge commit (breaks the linear preference); rebase-merge (would rewrite the qualified candidate's SHAs, so the qualified identity would not be the canonical one) |

**Gate G-CA13: PASS.**

## D-CA18 — Continuous enforcement and non-masking analysis

| Mandatory check | Executes for | Covers the complete inventory? | Fails on missing/failing constituents? |
| --- | --- | --- | --- |
| `test (windows-latest)` | pushes to `main`, all PRs | yes — all seven regression projects, including Verse (163+27) | yes — a failing step fails the job (no `continue-on-error`) |
| `test (ubuntu-latest)` | same | yes | yes |
| `test (macos-latest)` | same | yes | yes |
| `pack` | same | pack + consume-load smoke | yes |
| `registry-assurance (windows-latest)` / `(ubuntu-latest)` | same | registry validation + drift + 29 controls | yes |

- **Stable, unambiguous identities:** the six context names are exactly those the
  workflows emit; no new or ambiguous check names were introduced.
- **No path filters:** `ci` triggers on every push/PR, so a required check can
  never be permanently pending.
- **Workflow permissions unchanged:** `ci` (`contents: read`) and
  `registry-assurance` (`contents: read`) were not modified in their permission
  blocks.
- **No required-check change was necessary:** Verse now runs inside the existing
  `test (…)` jobs, so the existing four product checks already enforce the
  complete regression inventory. Branch protection was **read back and left
  unchanged** — the narrowest possible action.

### Non-masking demonstrations

| Control | Method | Result |
| --- | --- | --- |
| A failing Verse test cannot be silently accepted | local reversible negative control: inject one failing Verse assertion → the exact CI command exits 1; restore → 27/27 pass | **demonstrated** |
| Missing Verse execution cannot be silently accepted | structural: the executed-project list is the single edit point; a missing project means a missing TRX against the derived expected set, and the four S6.3 evidence projects are mandatorily required | structural |
| Registry assurance masking | predecessor control suite (16/16) plus structural inspection (no masking constructs) | established |
| Product regression masking | predecessor control (defect → exit 1) plus this commission's Verse control | established |
| Hosted negative controls | **not executed** — no deliberate defect was pushed to GitHub; explicitly not claimed | bounded |

## D-CA19 — Repository governance amendments

Three amendments, all in the commission's authorized scope, and none duplicating
an existing standard:

1. `.github/workflows/ci.yml` — Verse step and the executed-project record.
2. `.github/scripts/verify-s63-results.ps1` — derived project set with a
   mandatory-project guard (removes a recurring drift defect).
3. `tests/Andirit.Refresh.Native.Tests/NativeWatcherTests.cs` — deterministic
   baseline capture, documented in the test itself.

No portfolio-wide governance change, no change to `AGENTS.md`, no competing
standard introduced. The workstation repository-lifecycle standard is referenced
as authoritative for worktree/clone/preservation rules and was followed
(0 worktrees created, 0 clones created, 12 before and after).

## D-CA20 — Final candidate qualification matrix

| Requirement | Result |
| --- | --- |
| Successful solution build | pass (0 warnings) |
| Complete local regression suite | **1,097/1,097** pass (Verse 27, core 345, CSharp 372, TreeSitter 163, LatticeDb 131, Refresh 50, Refresh.Native 9) |
| Hosted Windows/Ubuntu/macOS product CI | pass at the candidate (`48874631397`) and at canonical `083d911` (`48877030679`) |
| Hosted pack | pass |
| Hosted registry assurance (Windows, Ubuntu) | pass |
| Test-count differences explained | +27 Verse moved into hosted CI; +6 new fingerprint controls; both attributable to this commission and recorded |
| Unexpected failing/skipped tests | none |
| Weakened assertions | none (sensitivity controls added; watcher assertions unchanged) |
| Unsupported capability upgrades | none (registry validation 0 errors, 29/29 controls; no registry file changed) |
| Fingerprint invariance and sensitivity | 3 versions × 7 tests; six sensitivity controls |
| Verse evidence inventory | 7 projects × 3 platforms bound with SHA-256 receipts |
| Watcher qualification | 20/20 targeted + 9/9 suite + full-suite green |
| Published package state | unchanged |
| `dotnet format` on changed projects | pass |

## D-CA21 — Hosted CI execution receipts

| Run | Event | Workflow | Result |
| --- | --- | --- | --- |
| `48874619753` | push (candidate) | registry-assurance | success |
| `48874630727` | pull_request #13 | registry-assurance | success |
| `48874631397` | pull_request #13 | ci | **success** (4 jobs × 3 platforms; 1,097/platform; 7 evidence bindings/platform) |
| `48877030598` | push (canonical `083d911`) | registry-assurance | success |
| `48877030679` | push (canonical `083d911`) | ci | **success** (4 jobs × 3 platforms) |

## D-CA22 — Protected integration and canonical qualification receipt

| Item | Value |
| --- | --- |
| Mechanism | squash-and-merge of PR #13 (protected, no bypass) |
| Qualified candidate | `7b0f139` |
| Hosted-qualified merge result | GitHub synthetic merge commit `cc4c9f08` (green) |
| **Final canonical `origin/main`** | **`083d911`** |
| Post-integration hosted qualification | `48877030679` (ci) and `48877030598` (registry-assurance), both success on the canonical revision |
| Registry validation at canonical HEAD | 0 errors, 0 warnings; 29/29 controls (read-only export of `origin/main`) |
| Ancestry | `1a27331 → … → e929965 (predecessor merge) → 083d911` — linear append; the only merge commit in the chain is the predecessor's, documented there |
| Concurrent canonical advancement during the commission | none (verified before merging) |

## D-CA23 — Final branch-protection readback

Required contexts (unchanged from before this commission, verified by API
readback after integration):
`registry-assurance (windows-latest)`, `registry-assurance (ubuntu-latest)`,
`test (windows-latest)`, `test (ubuntu-latest)`, `test (macos-latest)`, `pack`.
`enforce_admins: false`; no reviews; no restrictions; force-push and deletion
disabled. **No branch-protection change was made** — the existing checks already
enforce the complete regression inventory once Verse runs inside the `test` jobs.

**Gates G-CA14, G-CA15, G-CA16, G-CA17: PASS.**