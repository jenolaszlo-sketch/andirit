# BASELINE-RECONCILIATION — ANDIRIT-CI1A-S2.6-WP-S64-IMPL-01-R2

## 1. Commission baseline verification

All identities stated by the commission were verified against actual Git objects
before any work; results (machine-readable: `machine-readable/git-identities.json`):

| Object | Stated | Verified |
|---|---|---|
| Canonical Git store | `C:/Users/Laszlos/source/repos/Solo/andirit-wp-s64-entry-01/.git` | ✅ |
| Published main | `99b04c0ebb5dfa43065581bb6489fe2468d9a5aa` | ✅ |
| R2 candidate commit / tree | `f8c8a289…` / `7dde06806d37f2b57f4464ee7adc7ffac14659ce` | ✅ |
| Commissioned seal commit / tree | `f8d03fa…` / `85886a840b8cac9fcbe2c19123df4067c9acdb96` | ✅ |
| Re-entry payload commit / tree | `50b6d06c…` / `1f2c88d9fcc2c233396bb839a93ed7941d257660` | ✅ |
| Re-entry seal commit / tree | `2e9e20dd…` / `0a8c503b81b06e43246d0e20562ba6419d93cfd4` | ✅ |
| Re-entry manifest SHA-256 | `985c1de6fd461fc010439184d79fcbc7d571cade63ea52d9269aa3e90c01bf0f` | ✅ (recomputed from the sealed manifest blob; 41 entries re-verified) |

**Integration boundary preserved:** the R2 candidate is *not* an ancestor of
`main` (`git merge-base --is-ancestor` → not an ancestor); it lives on
`remediation/s64-occ-id-01-r2` (head `f8d03fa`). Development for this commission
did **not** start from published main or any stale clone.

## 2. Successor baseline for this commission

| Item | Value |
|---|---|
| Successor baseline (production tree) | R2 candidate `f8c8a289d3f8a828e87a9833e32dfa13d8044708` / tree `7dde068…` |
| Worktree | `D:\opencode\s64-delta-inv\occ-id-delta-inv-01` (detached at the baseline; single worktree, no new branches) |
| Lineage at commission start | `f8c8a28 → 60c47df (delta investigation seal) → 2e9e20d (re-entry seal)` |
| Production files changed by this commission | **None** (change inventory: zero; verified by tree diff candidate → this package: evidence directory only) |
| Storage dependency | LatticeDbSharp `0.2.0` unchanged (managed SHA-256 `d803ca19…`, native win-x64 `3dec7386…` matching `asset.json`) |

The relationship between the baseline production tree and the sealed evidence
lineage: the candidate tree contains only production/test/CI inputs; the delta
investigation and re-entry seals each add exactly one evidence directory
(`docs/reviews/…-evidence/`) plus a self-excluding manifest, verified as the
only deltas. This commission's evidence package continues that lineage.

## 3. Execution environment

| Item | Value |
|---|---|
| Host | Windows 11 (10.0.26200) x64; .NET SDK `10.0.401`, host runtime `10.0.12` |
| Reference packs (Windows) | `Microsoft.NETCore.App.Ref` 8.0.31 / 9.0.20 / **10.0.12**; `NETStandard.Library.Ref` 2.1.0 |
| Linux (WSL Ubuntu) | SDK/runtime `10.0.114`; `Microsoft.NETCore.App.Ref` **10.0.14** / 8.0.31 / 9.0.20 |
| Storage | LatticeDbSharp `0.2.0`; native pinned per-run (`LATTICEDBSHARP_NATIVE_LIBRARY` where required) |
| Repository scope for ledger comparability | `review:s64:d3-c4` (descriptor identities embed the repository id) |
| Loose-source TFM convention | `csharp.targetFramework = net10.0` (qualified `FrameworkTestSettings` convention) |

## 4. Prior sealed evidence relied upon

- R2 qualification seal `0afd0fc` (manifest `dc2d2ef8…`) — R2 results accepted by
  the owner within scope; not reopened (no regression demonstrated).
- Delta investigation seal `60c47df` (manifest `9cb77cf1…`) — INV-01 evidence
  accepted; WAL finding transferred to F-S64W-01.
- Re-entry seal `2e9e20d` (manifest `985c1de6…`) — re-entry findings
  classification and C2/C4 campaign evidence.
- S6.4 entry/re-entry evidence `1776ea8` — frozen corpus, independent D3 graph
  oracle, and the 14 frozen expected ledgers used as the comparison baseline.
No previously sealed evidence was modified.