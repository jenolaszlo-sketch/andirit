# Phase C — Canonical baseline qualification (D-CB08–D-CB11)

**Commission:** ANDIRIT-CANONICAL-BASELINE-01 · **Recorded:** 2026-12-11.

## Hosted qualification runs (candidate branch `commission/canonical-baseline-01`)

| Run | Event | Workflow | Result |
| --- | --- | --- | --- |
| `48833341373` | pull_request (#12) at `3fb8ff8` | ci | **failure** — two independent causes, both pre-existing (see below) |
| `48833341454` | pull_request (#12) | registry-assurance | success |
| `48837209607` | push | registry-assurance | success |
| `48837220443` | pull_request (#12) at `10d9f42` | registry-assurance | success |
| **`48837220911`** | pull_request (#12) at `10d9f42` | **ci** | **success** — `pack`, `test (windows-latest)`, `test (ubuntu-latest)`, `test (macos-latest)` all green |

### Two distinct pre-existing failures, both resolved

1. **`TreeSitterEcmaExportShapeTests.PublishedGraphAddsExportsWithoutChangingPreChangeP8Facts`**
   — the LA-F02/V-03/R-01 regression. Failing at the canonical baseline on all
   three OSes; fixed by `ce40b66` (D-CB05).
2. **`Verify S6.3 named-case evidence`** — *latent*, masked by failure 1 at the
   baseline. The step `verify-s63-results.ps1` failed with
   *"Expected exactly one bound TRX file for each of the four CI test projects"*
   on all three OSes even after failure 1 was fixed. Root cause: the hosted
   `test-results` artifact contains **six** TRX files (`core`, `csharp`,
   `treesitter`, `latticedb`, `refresh`, `refresh-native`) while the script's
   project list named only four — the `refresh` and `refresh-native` test steps
   were added to `ci.yml` after the S6.3 evidence script was written. Fixed by
   `10d9f42`, which aligns the script's project list with the workflow
   (strengthening the binding: all six CI test projects are now bound and
   structurally validated) and changes no S6.3 mandatory case.

## D-CB08 — Build and regression qualification matrix

| Platform | Workflow | Build | Tests | Coverage thresholds |
| --- | --- | --- | --- | --- |
| windows-latest | ci run `48837220911` | pass | 1,064 pass / 0 fail / 0 skip | enforced (55/75/60/70) |
| ubuntu-latest | ci run `48837220911` | pass | 1,064 pass / 0 fail / 0 skip | enforced |
| macos-latest | ci run `48837220911` | pass | 1,064 pass / 0 fail / 0 skip | enforced |
| `pack` (ubuntu) | ci run `48837220911` | pass | pack + pack-consume-load smoke | — |

Local (authoritative checkout `D:/projects/Andirit`, candidate head):

| Run | Result |
| --- | --- |
| `dotnet build Andirit.slnx -c Release` | succeeded, 0 warnings, 0 errors |
| Full solution suite, attempt 1 | 1,090 pass / **1 fail** — `Refresh.Native.Tests.NativeWatcherTests.GitCheckoutBranchSwitch_IsReconciled` (timing-sensitive filesystem-watcher + git-branch-switch test) |
| Full solution suite, attempt 2 | **1,091 pass / 0 fail**, exit 0 |
| `Refresh.Native.Tests` standalone suite (twice) | 9/9 pass |
| `GitCheckoutBranchSwitch_IsReconciled` in isolation (three times) | pass |
| Same test at canonical baseline `1a27331` | also fails in the full-solution run (reproduced in the predecessor commission's isolated checkout) and passes standalone on hosted CI |

The intermittent local failure is workstation test-host contention (watcher
timeouts under load), not a product defect: it passes standalone locally, passes
on all three hosted OSes, and is unaffected by the corrective change (which
touches only a TreeSitter test file). No test was skipped, disabled, filtered
out or weakened to obtain the green result.

## D-CB09 — Test inventory reconciliation

| Suite | Baseline (`1a27331`) | Candidate | Delta |
| --- | --- | --- | --- |
| Andirit.Tests | 345 | 345 | 0 |
| Andirit.CSharp.Tests | 372 | 372 | 0 |
| Andirit.TreeSitter.Tests | 157 | 157 | 0 |
| Andirit.LatticeDb.Tests | 131 | 131 | 0 |
| Andirit.Refresh.Tests | 50 | 50 | 0 |
| Andirit.Refresh.Native.Tests | 9 | 9 | 0 |
| Andirit.Verse.Tests | 27 | 27 | 0 |
| **Solution total** | **1,091** | **1,091** | **0** |

The predecessor inventory of 1,091 is reproduced exactly. The `ci` workflow
exercises 1,064 of them; the 27 `Andirit.Verse.Tests` are not part of `ci.yml`
(pre-existing workflow scope, unchanged by this commission). That gap is recorded
as a governance finding (D-CB17) rather than silently widened.

## D-CB10 — Registry assurance evidence

| Check | Result at candidate |
| --- | --- |
| `validate --root .` | 0 errors, 0 warnings |
| `generate --check` | 0 drifting regions |
| Validator `controls` | 29/29 passed |
| Hosted `registry-assurance` (windows + ubuntu) | success at `10d9f42` |
| Capability classifications changed | none |
| Generated documentation changed | none |
| Publication claims changed | none |
| Registry files changed | none |

The corrective change touched only a product test file and one CI script; no
registry record was edited to reconcile an implementation defect.

**Gates G-CB06, G-CB07, G-CB08: PASS.**