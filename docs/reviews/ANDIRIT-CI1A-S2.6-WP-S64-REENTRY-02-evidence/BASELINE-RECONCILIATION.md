# BASELINE-RECONCILIATION — ANDIRIT-CI1A-S2.6-WP-S64-REENTRY-02

## 1. Canonical repository and active workstream

| Item | Verified value |
|---|---|
| Repository (canonical, local) | `C:/Users/Laszlos/source/repos/Solo/andirit-wp-s64-entry-01/.git` |
| Remote | `https://github.com/jenolaszlo-sketch/andirit.git` |
| Canonical branch (`main`) | `99b04c0ebb5dfa43065581bb6489fe2468d9a5aa` — "docs(stage6): seal S6.3 owner acceptance evidence" |
| Active workstream branch (R2) | `remediation/s64-occ-id-01-r2` at `f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f` |
| D3 implementation branch (blocked) | `origin/implementation/s64-d3-01` at `d79617727dcdcdbc0ed659c1c69dc0e175787806` |
| **R2 candidate integrated into `main`?** | **No** — `f8c8a289…` is not an ancestor of `main` (`git merge-base --is-ancestor` → not ancestor). The R2 work lives on its branch; the commission's caution is confirmed. |
| Investigation worktree (this commission) | `D:\opencode\s64-delta-inv\occ-id-delta-inv-01`, detached at `f8c8a289d3f8a828e87a9833e32dfa13d8044708` |

## 2. Baseline lineage (verified from Git objects)

| Object | Identity |
|---|---|
| R2 candidate commit / tree | `f8c8a289d3f8a828e87a9833e32dfa13d8044708` / `7dde06806d37f2b57f4464ee7adc7ffac14659ce` |
| Commissioned candidate seal / tree | `f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f` / `85886a840b8cac9fcbe2c19123df4067c9acdb96` |
| R2 qualification payload / seal | `55a841a193ad169dedce4e2dbcb0d3293390827c` / `0afd0fc2c49a876a0d0cb2eedc4bcab71c4d4f6e` |
| R2 qualification manifest SHA-256 | `dc2d2ef8b0d083c0b80aa4d001449e3a57114c76961ab8a08874f8c6fbe7cb33` |
| Delta investigation payload / seal | `e18e2cc2a87748b2368112b5fb537603632c0596` / `60c47dfcebb8219a3efdbe0e6411847fa2cf87c1` |
| Delta investigation manifest SHA-256 | `9cb77cf147fc9573a9a5cc411ba24c2997e4f1ce9ff4bdb086919b2cba2cc3fe` (200 entries) |
| Delta investigation tree sealed in this worktree | HEAD `60c47df…` verified: candidate tree + evidence package only, production files unchanged |
| Storage dependency (unchanged) | LatticeDbSharp `0.2.0` (managed `d803ca19…`, native win-x64 `3dec7386…`) |

All four identities quoted by the commission match the actual Git objects
(verified with `git cat-file`/`rev-parse` during the preceding delta
investigation; re-verified here by walking the worktree history).

## 3. S6.4 workstream lineage

| Stage | Identity / state |
|---|---|
| S6.4 entry (original) | `dda4358bc2588368efc6ab6a7bd774857d998026` |
| Accepted mirror remediation | `ec984bfe63e5fbe13047cee8920e00b634ab17b0` (tree `8ec0eb7a…`), producer seal `870b600…`, qualification seal `b3951c79…` |
| S6.4 re-entry assessment | `1776ea8ca12ba54dc85e817484711663480569a2` (`ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1`, disposition B) |
| D3 implementation attempt | `3d76779…` (blocker record) + `d796177…` (seal) on `implementation/s64-d3-01` — blocked by R1-01 occurrence-identity contract mismatch |
| R2 remediation | `b8a748e…` (implementation) → `f8c8a289…` (candidate) → `f8d03fa…` (seal) — resolved the R1-01 blocker via the `compctx3`/`compctx4` successor identity domains |
| This re-entry | `ANDIRIT-CI1A-S2.6-WP-S64-REENTRY-02` (this package) |

**Key reconciliation fact.** The R1-01 blocker (production `compctx2`
host-dependent descriptor vs oracle `compctx1` content-bound contract) is
resolved by the R2 remediation: production now emits `compctx3` with
content-bound `refctx1` references and the frozen target-framework C4 ledger
(`docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2-evidence/expected/`),
and the R2 qualification independently verified oracle agreement (target
`asmctx4:sha256:23ffa644…`, 51 facts, 50/1 contributors). This re-entry's
campaign re-demonstrated that agreement through the durable-publication lane
(§`EXECUTION-SUMMARY.md`).

## 4. Candidate execution environment

| Item | Value |
|---|---|
| Host | Windows 11 (10.0.26200) x64 |
| SDK / runtime | .NET SDK `10.0.401`, host runtime `10.0.12` |
| Reference packs (single patch per family) | `Microsoft.NETCore.App.Ref` 8.0.31 / 9.0.20 / 10.0.12; `NETStandard.Library.Ref` 2.1.0 |
| Storage | LatticeDbSharp `0.2.0`, native win-x64 `lattice.dll` SHA-256 `3dec7386…` (matches the package's `asset.json`) |
| Production code changed by this commission | **None** (tree diff candidate → re-entry seal: evidence package only) |