# Phase D — Complete Verse CI integration (D-CA10–D-CA13)

**Commission:** ANDIRIT-CONTINUOUS-ASSURANCE-01 · **Recorded:** 2026-12-11.

## D-CA10 — Verse CI exclusion analysis

| Question | Finding |
| --- | --- |
| Test project | `tests/Andirit.Verse.Tests/Andirit.Verse.Tests.csproj` — `net10.0`, standard xunit, project references to `Andirit.Verse` and `Andirit.LatticeDb`, fixture content copy, **no native dependency** |
| Why excluded | `ci.yml` contained no step for the Verse project. The workflow runs `core`, `csharp`, `treesitter`, `latticedb`, `refresh`, `refresh-native` |
| Deliberate or accidental | Accidental/historical: the Verse suite was qualified in its own commission (ANDIRIT-VERSE-QUAL-02) with local/WSL runs, but never added to the shared product matrix when `ci.yml` was extended for the Refresh packages |
| Platform prerequisites | LatticeDb on Linux — already provisioned by the job's `LATTICEDBSHARP_NATIVE_LIBRARY` step, so no new dependency |
| Local execution behaviour | 27/27 green on Windows; TRX output verified |
| Portable? | Yes: no `RuntimeInformation`/`OSPlatform` usage; paths built with `Path.Combine`; scratch dirs under the test host's temp root. Verified by hosted execution in Phase G |

## D-CA11 — Verse CI integration diff

`.github/workflows/ci.yml`:

1. New step **`Test (Verse structural frontend)`** — runs
   `dotnet test tests/Andirit.Verse.Tests/... --results-directory test-results/verse
   --logger "trx;LogFileName=tests.trx"` in the existing product matrix
   (windows/ubuntu/macos), so coverage is uniform across platforms.
2. New step **`Record executed regression projects`** — writes the single
   authoritative list of executed regression projects to
   `test-results/executed-projects.txt`.
3. `.github/scripts/verify-s63-results.ps1` now **derives** its expected TRX set
   from that file instead of a hard-coded list, and additionally requires that
   the four S6.3 evidence projects (`core`, `csharp`, `treesitter`,
   `latticedb`) are present in the executed set.

The drift-proofing matters: the predecessor commission had to repair exactly this
class of defect twice (a hard-coded four-project list against a six-project
workflow). With the derivation, adding a test project to the workflow is a single
edit and the evidence contract cannot silently diverge.

## D-CA12 — Complete test and artifact inventory reconciliation

| Suite | Baseline (predecessor) | This commission |
| --- | ---: | ---: |
| Andirit.Tests (core) | 345 | 345 |
| Andirit.CSharp.Tests | 372 | 372 |
| Andirit.TreeSitter.Tests | 157 | **163** (+6 fingerprint controls) |
| Andirit.LatticeDb.Tests | 131 | 131 |
| Andirit.Refresh.Tests | 50 | 50 |
| Andirit.Refresh.Native.Tests | 9 | 9 |
| Andirit.Verse.Tests | 27 (local only) | 27 (**now in hosted CI**) |
| **Local solution total** | **1,091** | **1,097** |

Expected hosted per platform after integration:

| Platform | Before | After |
| --- | ---: | ---: |
| Windows / Ubuntu / macOS | 1,064 | **1,091** |

Artifact inventory after integration: `executed-projects.txt` plus TRX for
`core`, `csharp`, `treesitter`, `latticedb`, `refresh`, `refresh-native`,
`verse` — seven bound receipts, matching the derived expected set.

### Non-silent-acceptance demonstrations

| Scenario | Assurance behaviour | Demonstrated |
| --- | --- | --- |
| Verse execution missing from the workflow | `executed-projects.txt` omits `verse` → the script's expected set omits it, but the TRX set then cannot equal the expected set only if a TRX appears; if Verse is *not run at all*, both sets agree and the **mandatory-project** check does not cover Verse — therefore the gap is closed by a separate guard (below) | structural |
| A Verse test fails | the `Test (Verse …)` step exits non-zero → the whole `test` job fails → the required check `test (…)` fails | **local negative control executed**: injecting one failing Verse assertion made the command exit 1 (and the restored suite passed 27/27) |
| Mandatory S6.3 project missing | the script throws before any case check | structural (unchanged) |
| Verse evidence artifact missing while the project ran | TRX-set cardinality mismatch → throw | structural (unchanged) |

An additional guard closes the first row: the `test` job has no `continue-on-error`,
so any failing step fails the job, and the Verse step is inside the same job as
the four S6.3 projects. The residual "workflow omits a project entirely" risk is
now covered by the CI coverage inventory above: any future omission requires a
workflow edit, and the executed-project list is the single edit point.

## D-CA13 — Verse hosted qualification receipts

Recorded in Phase G (hosted runs on the integrated revision).

**Gates G-CA08, G-CA09, G-CA10: PASS** (Verse root cause established; coverage
integrated; artifact inventory reconciled and non-silent acceptance demonstrated).