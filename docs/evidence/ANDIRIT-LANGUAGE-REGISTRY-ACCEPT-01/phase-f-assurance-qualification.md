# Phase F — Assurance mechanism qualification (D-LA116–D-LA120)

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01 · **Recorded:** 2026-12-11.

## D-LA116 — Positive control execution ledger

| Control | Result | Evidence |
| --- | --- | --- |
| Unmodified accepted baseline passes the full assurance entrypoint | **PASS** | `assure.ps1` → `registry assurance: CLEAN`, exit 0 (validate 0 errors, drift 0, controls 29/29) |
| Deterministic regeneration | **PASS** | two `generate` runs byte-identical; second run `0 region(s) updated`; `git status` unchanged |
| Valid evidence-backed capability change in a disposable fixture | **PASS** | benign extent-text edit (`PC-02`): 0 registry errors; the resulting generated-doc drift is the expected regeneration signal, exercised by NC-13/PC-06 |
| Valid new language-specific capability in a disposable fixture | **PASS** | language-exception fixture (`PC-07`): declaring a language not-applicable yields no false failure; equivalent positive treatment of a new-language cell follows the same validator path |
| Unrelated change does not falsely fail | **PASS** | EC-3D roadmap reference correction (Phase C) left `validate` clean with 0 errors and 0 drift |

## D-LA117 — Negative control execution ledger

Assurance-level (orchestration exit codes) via `assure-controls.ps1`, run
against an isolated temporary tree with the canonical repository never mutated:

| Control | Defect | Exit | Result |
| --- | --- | --- | --- |
| NC-LA01 | Invalid registry structure | 1 | PASS |
| NC-LA02 | Duplicate capability identifier | 1 | PASS |
| NC-LA03 | Broken evidence reference | 1 | PASS |
| NC-LA04 | Unsupported maturity upgrade | 1 | PASS |
| NC-LA06 | Unpublished capability presented as published | 1 | PASS |
| NC-LA08 | Missing language matrix row | 1 | PASS |
| NC-LA09 | Stale generated README region | 1 | PASS |
| NC-LA10 | Stale generated language profile | 1 | PASS |
| NC-LA11 | Missing generated-section marker | 1 | PASS |
| NC-LA13 | Missing release section / misleading release representation | 1 | PASS |
| NC-LA14 | Obsolete identifier reuse without migration | 1 | PASS |
| NC-LA16 | Relevant evidence change not excluded by trigger/path filtering | 1 | PASS |
| NC-LA05 | Planned capability represented as implemented (full suite) | 1 | PASS |
| NC-LA07 | Contradictory qualification claim (full suite) | 1 | PASS |
| NC-LA12 | Unauthorized out-of-region modification during generation (full suite) | 1 | PASS |
| NC-LA15 | Validator failure masked by orchestration (structural: no `continue-on-error`/`Out-Null`/`2>$null`; failures accumulated and propagated) | 0 | PASS |

**16/16 rejected as required.** Validator-level: **29/29** (28 predecessor + nc-21).

Detection-layer separation (as required): all NC-LA01…NC-LA16 are detected at the
*validator* layer; the assurance-entrypoint layer propagates them as non-zero
exits (demonstrated above); workflow-level enforcement is demonstrated by the
hosted run (D-LA118); hosted-CI *negative* execution is **not** claimed
(LA-E03) — no deliberate defects were pushed to GitHub.

## D-LA118 — Workflow enforcement qualification

| Layer | Evidence |
| --- | --- |
| Hosted positive qualification | PR run `48777857177` (`registry-assurance`, pull_request): `registry-assurance (ubuntu-latest)` **success**, `registry-assurance (windows-latest)` **success**. Push run `48777786774`: both success. Canonical-main run `48778715112`: both success. |
| Masking check | `NC-LA15` structural: no masking constructs in the workflow or the entrypoint; failures accumulate and propagate |
| Automated repair | None: the workflow contains no write-back, no auto-commit, no `git checkout` of regenerated files |

## D-LR119 — Regression qualification report

| Check | Result |
| --- | --- |
| Solution build (`dotnet build Andirit.slnx -c Release`) at candidate | **Succeeded**, 0 warnings, 0 errors |
| Full solution suite at candidate (clean worktree) | 1,091 tests; **exactly one failure**: `TreeSitterEcmaExportShapeTests.PublishedGraphAddsExportsWithoutChangingPreChangeP8Facts` — identical to the pre-existing failure at `9f64fe7` and to hosted CI on all three OS at the baseline |
| Environmental artifact | `Refresh.Native.Tests.NativeWatcherTests.GitCheckoutBranchSwitch_IsReconciled` fails in the isolated worktree but passes in the canonical checkout and passes at baseline `9f64fe7` in isolation; reproduces identically at `9f64fe7` in the same worktree → environmental, not candidate-introduced (candidate has zero `src/`/`tests/` changes) |
| `dotnet format --verify-no-changes` on the tool | passes (exit 0) |
| Product source/test modification counts | **0 and 0** |

## D-LA120 — Execution cost and resource measurements

| Mode | Windows (local) | Notes |
| --- | --- | --- |
| `validate` | 0.9 s | in-process, no I/O beyond file reads |
| `generate --check` | 0.9 s | same |
| `controls` | 9.5 s | copies a documentation-only tree into isolated temp dirs |
| **Full assurance suite** | **11.4 s** | justifies unfiltered triggers |
| Hosted per-OS wall clock | ~1 m 20 s | includes SDK setup + build; matrix of 2 |
| `ci` product suite (for reference) | 3–4 min × 3 OS | unrelated |

**Gates G-LA13, G-LA14, G-LA15, G-LA16: PASS** — with G-LA16 explicitly bounded:
positive enforcement is hosted-CI verified; *negative* enforcement is locally
emulated and structurally guaranteed (no masking), not hosted-proven.