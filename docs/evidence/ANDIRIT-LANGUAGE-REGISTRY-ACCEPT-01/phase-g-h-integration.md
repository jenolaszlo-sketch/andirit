# Phase G/H — Integration, enforcement and post-integration verification (D-LA121–D-LA126)

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01 · **Recorded:** 2026-12-11.

## D-LA121 — Promotion candidate diff and scope reconciliation

Promotion candidate: `8aa9e3f` on `commission/language-registry-01`
(diffed against canonical baseline `origin/main` = `9f64fe7`).

| Item | Result |
| --- | --- |
| Files changed | 49 (7,898 insertions, 32 deletions) |
| `src/` files | **0** |
| `tests/` files | **0** (the V-03 owner modification verified absent from the diff) |
| `.github/` files | 1 — the new `registry-assurance.yml` only; `ci.yml`, `publish.yml`, `benchmarks.yml` untouched |
| No product test weakened | Confirmed (no test file in the diff) |
| No capability claim upgraded | Confirmed: provider changes are documentation/tooling only; the two classification lowerings were preserved, none raised |
| No publication operation present | Confirmed (no tag, no release, no version bump, no publish workflow change) |
| Predecessor evidence recoverable | Confirmed: all predecessor commits reachable from the candidate |

Promotion history: `d49376d` (cross-platform hash fix) → `8aa9e3f`
(assurance workflow, entrypoint controls, reference reconciliation, contributor
guidance, nc-21).

## D-LA122 — Hosted CI qualification receipts

| Run | Event | Workflow | Result |
| --- | --- | --- | --- |
| `48777857177` | pull_request (#11) | registry-assurance | **success** (ubuntu-latest, windows-latest) |
| `48777857178` | pull_request (#11) | ci | failure — only `TreeSitterEcmaExportShapeTests.PublishedGraphAddsExportsWithoutChangingPreChangeP8Facts` on all three OS (pre-existing at baseline) |
| `48777786774` | push (branch) | registry-assurance | **success** |
| `48778715112` | push (main) | registry-assurance | **success** |
| `48778715216` | push (main) | ci | failure — same single pre-existing test |

PR #11 is recorded as merged (the base branch received the exact candidate
commits), so no merge commit was created; the fast-forward ancestry is preserved
end-to-end.

## D-LA123 — Canonical promotion and ancestry record

| Item | Value |
| --- | --- |
| Mechanism | Fast-forward (`git merge --ff-only`), then `git push origin main` (`9f64fe7..8aa9e3f`) |
| Local `main` after promotion | `8aa9e3f` |
| `origin/main` after promotion | `8aa9e3f` |
| Ancestry | `9f64fe7 → a22dbbd → 9956adf → d49376d → 8aa9e3f` — strictly linear, no merge commits, no rebases |
| Force-push | none |
| Tag/release mutation | none (verified after promotion) |

## D-LR124 — Required-check and branch-protection reconciliation

| Property | Before | After |
| --- | --- | --- |
| Branch protection | **none** (HTTP 404) | enabled, narrowly scoped |
| Required status checks | none | `registry-assurance (windows-latest)`, `registry-assurance (ubuntu-latest)` |
| `ci` required | no | **no** (deliberate: pre-existing baseline failure, LA-E02) |
| Required PR reviews | n/a | none added |
| Push restrictions | none | none added |
| `enforce_admins` | n/a | **false** (admins retain the existing direct-push workflow; R-03) |
| Force pushes / deletions | allowed | disabled |
| Strict status checks (branch must be up to date) | n/a | false |

Contexts are the exact check-run names reported at the canonical head, so the
requirement maps to real checks.

## D-LR125 — Post-integration canonical verification

From a **clean checkout of the final canonical remote identity**
(`D:\temp\ANDIRIT-CANONICAL-VERIFY`, detached at `origin/main` = `8aa9e3f`,
`git status` clean apart from pre-existing `.gitattributes`/`.gitignore`
autocrlf artifacts, zero non-attribute modifications):

| Check | Result |
| --- | --- |
| `validate` | 0 errors, 0 warnings |
| `generate --check` | 0 drifting regions |
| Validator `controls` | **29/29 passed** |
| Assurance `assure-controls` | **16/16 rejected as required** (exit 0) |
| README / all five profiles consistent | validator DOC checks clean (row order/count, region hashes, links) |
| Evidence link semantics | `validate` clean; off-branch references (EC-3D) documented as excluded from existence checks |
| Hosted CI reflects the canonical identity | run `48778715112` (registry-assurance, main) success |
| Publication history unchanged | 5 tags, no new tags, no GitHub releases, same 3 NuGet versions |
| Owner modification preserved | present and unmodified in the canonical checkout |
| No temporary negative-control fixtures or debug instrumentation in the repo | controls run only in `%TEMP%` and are removed; no `.log/.tmp/.bak` artifacts introduced by this commission in the tree (the few present belong to earlier sealed commissions) |

## D-LR126 — Publication and release invariance report

| Item | Before | After |
| --- | --- | --- |
| Git tags | 5 (`v0.2.0-preview.5..9`) | identical, same SHAs |
| Annotated tag objects | unchanged | unchanged |
| GitHub releases | none | none |
| NuGet versions (`andirit`, `.csharp`, `.treesitter`, `.verse`) | 0.2.0-preview.7/8/9 | identical |
| Package artifacts | untouched (no publish, no pack-version change) | untouched |
| `publish.yml` | unchanged | unchanged |
| `Directory.Build.props` version | 0.2.0-preview.9 | unchanged |

**Gates G-LA17, G-LA18, G-LA19, G-LA20: PASS** — G-LA19 qualified as *active and
mandatory for the registry check*, not for `ci` (LA-E02).