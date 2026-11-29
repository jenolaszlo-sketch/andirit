# PRODUCTION-CHANGE-INVENTORY — ANDIRIT-CI1A-S2.6-WP-S64-IMPL-01-R2

## 1. Production changes

**None.** The change inventory is empty:

| Area | Changed |
|---|---|
| `src/**` (production) | no |
| `tests/**` (production) | no |
| `.github/**` (workflows, scripts) | no |
| `Directory.Build.props`, package configuration | no |
| Dependency versions (`LatticeDbSharp 0.2.0`) | no |
| Public contracts | no |

Verified by tree diff: candidate `f8c8a289` → this package's tree differs only
under `docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-IMPL-01-R2-evidence/` and the
previously sealed evidence directories (machine-readable:
`machine-readable/git-identities.json`).

## 2. Evidence-only additions

| Artifact | Purpose |
|---|---|
| `harness/D3CampaignHarness.csproj`, `harness/Program.cs` | Independent campaign harness driving the production pipeline (analysis → durable publication → census → reopen → compare); assembly named `Andirit.CSharp.Tests` to use the production `InternalsVisibleTo` — no production change required |
| `harness/run-impl-r2.py`, `run-lifecycle.py`, `recompare-impl-r2.py` | Campaign drivers (corpus builds, publication sequencing, comparisons) |
| `machine-readable/**` | All censuses, comparison reports, mirror censuses, visibility probes, hosted-run captures |
| `logs/**` | Raw execution logs for every campaign step |

## 3. Implementation identities

| Item | Identity |
|---|---|
| Baseline commit / tree | `f8c8a289d3f8a828e87a9833e32dfa13d8044708` / `7dde06806d37f2b57f4464ee7adc7ffac14659ce` |
| Investigation worktree HEAD at start | `2e9e20dd3774c84713c1366e725a90b6c23e851a` (re-entry seal) |
| This package's payload commit / tree | reported after sealing (`evidence-manifest.sha256`, `SEAL-IDENTITY.txt`) |

## 4. Correctness statements preserved

- All previously accepted R2 framework/identity results remain in force; no
  accepted behavior was changed, reopened, or reinterpreted.
- The R2 compatibility preflight was not modified to accommodate any storage
  consideration.
- No Andirit-specific WAL handling of any kind was introduced (parsing,
  interpretation, replay, checkpointing, truncation, repair, or unconditional
  WAL refusal).
- Coverage floors are unchanged (no production code change).