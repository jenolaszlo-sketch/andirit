# D-CI15 — Canonical source qualification report

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Canonical revision:** `fbd9e0676ae3b08fbed6c2b43d513c0d84b38614` (post-merge `main`)

## Fresh canonical qualification (charter §10 — fresh evidence on the exact integrated revision)

| Activity | Result on `fbd9e06` |
|---|---|
| Full solution restore + Release build | **Build succeeded, 0 warnings, 0 errors** |
| Complete test pass (21 test projects, sequential) | **1,338 passed / 0 failed** — identical population and outcomes to the candidate run (trees are byte-identical: merge tree `7960f016…` = candidate tree) |
| `Andirit.LatticeDb.Tests.Worker` harness | exit 0 with documented arguments (invoked separately; no `dotnet test` result by design) |
| Registry assurance | validate 0 errors / 0 drift / controls 29/29 (re-verified after the DEV-01 commit) |
| Hosted CI on canonical `main` @ `fbd9e06` | workflow `ci` run 49110517958 **success** (`test` windows/ubuntu/macos + `pack`), workflow `registry-assurance` run 49110518003 **success** (windows + ubuntu) — run identities recorded |

## Qualification applicability

- The canonical tree is byte-identical to the qualified candidate (`d1ee95b`); fresh local and
  hosted evidence was nevertheless obtained on the canonical revision itself (charter §10:
  historical green checks do not qualify a different revision — here the revision-specific
  evidence exists).
- Exact commit identities: every result above was produced with the checkout at `fbd9e06`
  (verified via `git rev-parse HEAD` before execution and a clean tracked tree after).

## Post-merge failure handling state (charter §9.4)

No canonical post-merge qualification failure occurred; no revert, reset or rewrite was
considered. Main's history: `403fed9` → merge `fbd9e06` (parents `403fed9` + `d1ee95b`).
