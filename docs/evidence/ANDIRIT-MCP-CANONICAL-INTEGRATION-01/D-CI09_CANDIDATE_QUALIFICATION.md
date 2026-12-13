# D-CI09 — Candidate source qualification report

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Candidate revision:** `d1ee95b8b0f11e1413aa151ded86f6960c684bd2` (PR #16 head; = `1ce271d`
plus the owner-authorized DEV-01 registry wording correction `d1ee95b`)

## Source qualification (executed locally on the exact candidate)

| Activity | Result |
|---|---|
| Full solution restore + Release build (`dotnet build Andirit.slnx -c Release`) | **Build succeeded, 0 warnings, 0 errors** |
| Complete test suite pass (21 test projects, sequential, resource-disciplined) | **1,338 passed / 0 failed** (per-project table below) |
| `Andirit.LatticeDb.Tests.Worker` (console harness, not a test project) | **exit 0** with documented arguments (`--db --unit --node --mode publish-complete --occurrences 5`; PUBLISHED + READ verified) |
| Registry assurance (`validate` / `generate --check` / `controls`) | **0 errors / 0 drift / 29 of 29 controls** |
| Package generation | deferred to Phase G (frozen canonical source, per charter §11) |

## Hosted CI on the exact candidate head `d1ee95b`

`test (windows/ubuntu/macos)` SUCCESS ×3, `registry-assurance (windows/ubuntu)` SUCCESS ×2,
`pack` SUCCESS — **all six required checks green** (GitHub statusCheckRollup, verified).

## Test population reconciliation (charter §8.1)

| Population | Count | Reconciliation |
|---|---|---|
| Adoption predecessor (full solution) | 1,327 passed / 0 failed | reported baseline |
| Closure predecessor (local scoped re-run) | 1,159 passed / 0 failed | subset (scoped suites; full matrix hosted) |
| **This commission (full solution, exact candidate)** | **1,338 passed / 0 failed** | = 1,327 + **exactly 11 new tests** (CC-W01..W10 freshness witnesses + 1 LatticeDb durable-reopen witness) |

- Single execution, one population — no double counting of overlapping predecessor runs.
- **No removed, skipped or materially changed tests.** The only changed tests are the two
  documented fixture corrections inside existing witnesses (mixed-language Verse fixture,
  DEF-OA01 Verse fixture — both corrected to provider-supported grammar with in-file
  explanations; D-CI08 §fixture) and the intentional public-API snapshot addition of
  `Andirit.CodeAnalysisCompleteness`.
- The `Worker` project produces no `dotnet test` result by design (console harness); it is
  exercised by hosted CI and re-run here with exit 0.

## Scope integrity (charter §8.3)

- Analyzers: **not suppressed** (hosted style analyzers actively enforced — run 1 of the
  predecessor failed on them and was fixed).
- No tests disabled or skipped; no weakened assertions (the only assertion changes are the
  two documented fixture corrections and the intentional API snapshot update).
- No artificial thresholds; no mock substitution for the real integration surfaces.
- Resource discipline: sequential execution; one full-test campaign at a time; no
  workstation-cache-dependent results (NuGet packages from the canonical user cache,
  `NUGET_PACKAGES=C:\Users\Laszlos\.nuget\packages`; hosted CI independently equivalent).
