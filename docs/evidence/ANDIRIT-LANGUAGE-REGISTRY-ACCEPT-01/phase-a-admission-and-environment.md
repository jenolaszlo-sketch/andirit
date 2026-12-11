# Phase A — Predecessor admission, topology and environment (D-LA101–D-LA105)

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01 · **Recorded:** 2026-12-11.

## D-LA101 — Commission charter and authority register

| Item | Value |
| --- | --- |
| Authorizing disposition | Owner acceptance of ANDIRIT-LANGUAGE-REGISTRY-01, terminal disposition A, with the ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01 commission text |
| Authorized work | Controlled integration of registry/documentation/tooling into canonical `main`; narrowly scoped CI enforcement; historical-reference and publication-state reconciliation; successor preparation |
| Not authorized | Provider modernization; competitive claims; package publication; release creation; unrelated implementation changes; production test changes; new runtime dependencies; remote pushes beyond qualification/promotion; destructive history operations |

## D-LA102 — Predecessor admission and integrity ledger

Every admission assertion was independently verified (hash recomputation, not
summary reliance):

| assertion | verification | result |
| --- | --- | --- |
| Candidate branch `commission/language-registry-01` at `9956adf` | `git branch -v`, `git rev-parse` | Admitted |
| Implementation commit `ab36c3a`; sealed head `9956adf` | ancestry: `9f64fe7 → a22dbbd → ab36c3a → 9956adf` (linear; each is an ancestor of the next, `git merge-base --is-ancestor`, exit 0) | Admitted |
| `main` = `a22dbbd`; `origin/main` = `9f64fe7` | `git rev-parse origin/main`, `git ls-remote` | Admitted |
| Registry schema `1.0.0`; counts 5/5/19/47/22/30/29/6/268 | parsed the shipped JSON and recounted populations and cells | Admitted (counts reproduced exactly) |
| 17/17 predecessor gates; 38/38 deliverables | artifact existence check under `docs/evidence/ANDIRIT-LANGUAGE-REGISTRY-01/` | Admitted |
| 28/28 controls; 0 drift; generation idempotent | re-executed from a clean worktree (Phase B) | Admitted (28/28 → 29/29 with the new nc-21) |
| Evidence manifest and seal receipt | recomputed SHA-256 of all 34 manifest-listed files | Verified (see D-LA132 recomputation) |
| 15 negative-evidence corrections; 2 classification lowerings | counted cells by qualification and inspected the two lowered cells | Admitted (15 `negative-evidence` cells; `csharp.test-identification` coverage lowered to `partial`; `callable.overload` JS lowered to `NA`) |
| No predecessor identifier renamed/removed | all 46 catalogue ids + `typescript.interface-binding` + 29 `li-*` + 6 `comp-*` present in the shipped registry | Admitted |
| V-01 corrected; V-03 preserved; D-F01 corrected; D-F02 open | CHANGELOG section inspection; working-tree status; profile inspection; roadmap inspection | V-01 closed, V-03 present (resolved this commission), D-F01 closed, D-F02 resolved |

## D-LA103 — Repository topology and remote reconciliation

| Item | Observed |
| --- | --- |
| Remote | `https://github.com/jenolaszlo-sketch/andirit.git` (public) |
| `origin/main` at admission | `9f64fe7` (unchanged from predecessor's report) |
| Local `main` | `a22dbbd`, 1 ahead of origin |
| Tags | `v0.2.0-preview.5/6/7/8/9` — unchanged, no new tags |
| GitHub releases | **none** (publication is tags + NuGet; verified via API) |
| NuGet feed | `andirit.csharp` versions 0.2.0-preview.7/8/9 only |
| Open PRs at admission | 3 DRAFT PRs (#8, #9, #10), all unrelated to this commission |
| Other commission branches/worktrees | `codex/andirit-verse-impl-01`, `remediation/andirit-verse-rem-01`, `feat/andirit-refresh-prod-01`, 9 worktrees — inspected read-only, untouched |
| Branch protection at admission | **none** ("Branch not protected", HTTP 404) |
| Ancestry conclusion | The reported `9f64fe7 → a22dbbd → ab36c3a → 9956adf` relationship remained accurate; no divergence, no rebases |

## D-LA104 — Owner modification preservation record

| Item | Value |
| --- | --- |
| Path | `tests/Andirit.TreeSitter.Tests/TreeSitterEcmaExportShapeTests.cs` |
| Nature of change | Two expected fingerprint assertions updated (`bfc70ecb…`→`6d859edb…`, `3751993b…`→`e9d24303…`) |
| Working-tree SHA-256 at admission | `b3b3c6626d7e3c9e3286282d8279ba7661c31fc81a3bdf66abe5d9f4e5357b14` |
| Blob SHA-256 (committed, both versions) | committed = `3b9b8338621c40d691573d1732720a1272c3fbf77e491e64188aa55404eec3fd` |
| Preservation | Never staged, never committed, never stashed; present and unmodified at commission end |
| Investigation | None (product semantics out of scope) |
| Isolation | All qualification ran in isolated worktrees; the promotion candidate was verified by `git diff origin/main..8aa9e3f` to exclude it (empty match for the path) |

## D-LA105 — Execution environment and resource admission

| Item | Value |
| --- | --- |
| .NET SDK (Windows host) | 10.0.401 |
| .NET SDK (WSL2 Ubuntu) | 10.0.114 |
| WSL2 distribution | Ubuntu (stopped at start; started for verification) |
| Storage | D: 538 GB used / 93.6 GB free; C: 273.9 GB used / 26.1 GB free — no cleanup needed |
| Worktrees created | `D:\temp\ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01\qualification` (requalification), `D:\temp\ANDIRIT-CANONICAL-VERIFY` (post-integration) — both preserved for owner inspection |
| Active workloads | None terminated; existing worktrees untouched |

**Gate G-LA01: PASS** (evidence admitted, hashes recomputed).
**Gate G-LA02: PASS** (topology reconciled; no drift).
**Gate G-LA03: PASS** (owner change isolated, diff and hash recorded, preserved).