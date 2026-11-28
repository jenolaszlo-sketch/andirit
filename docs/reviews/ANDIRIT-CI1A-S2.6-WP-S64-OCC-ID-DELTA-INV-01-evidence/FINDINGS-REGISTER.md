# FINDINGS-REGISTER — ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01

New findings from this investigation are recorded below; nothing previously open
was closed, waived, downgraded or redefined.

## 1. New findings from this commission

| ID | Finding | Evidence | Affected contract | Class |
|---|---|---|---|---|
| D-INV-01 | The preflight (`ReadOnly=true, EnableWal=false`) never initializes the WAL sidecar, so it observes only checkpointed state; with committed, uncheckpointed WAL content it can authorize a store whose authoritative recovered state is incompatible. Cause is `ReadOnly=true` (native open initializes WAL only when `enable_wal && !read_only`), not `EnableWal=false`. | W-03, W-08, W-09, E-1 (`wal-results.json`); source `database.zig:997` | Compatibility preflight decision basis | Qualification (Q-WAL-1/4); no incorrect authorization observed end-to-end |
| D-INV-02 | A refused writable open of a WAL-bearing store physically mutates persistent state before the incompatibility is detected (recovery redo folds committed frames into the main DB; close checkpoints and truncates the WAL). The mutation applies only the store's own committed durable intent and is identical to a successful writable open's mutation. | W-03 (main `4d3174a1→79832301`, WAL 8192→4096), W-08, W-09; contrast W-02/W-02b/W-06 (no mutation) | Strict reading of "refused before any observable mutation of persistent database state" | Qualification (Q-WAL-2); bounded to WAL-bearing stores |
| D-INV-03 | Unenforced prerequisites: clean checkpoint / absence of a WAL authored by predecessor or non-Andirit writers is assumed, not enforced; the exclusive writer lock excludes only *concurrent* intervening writers, not sequential ones (W-09 caught, W-09b fail-closed). | W-09, W-09b | Preflight/writable-open sequencing | Qualification (Q-WAL-3) |
| D-INV-04 | Preflight can refuse a store whose recovered authoritative state is compatible (stale main-DB view, W-04) — availability-side false negative, bounded to heterogeneous states. | W-04 | Availability | Qualification (Q-WAL-5) |
| D-INV-05 | `VerifyFrameworkList` enforces full inventory *presence* but not full inventory *consumption*: unlisted assemblies in `ref/<tfm>` silently enter the effective compilation context (marker probe compiled), and substituted file content is accepted; identity changes in every case (content-bound). | F-02/F-03 (refusal), F-04/F-05/F-06/F-07 (acceptance with identity change) | Framework reference-context integrity | Qualification (Q-FW-1/2); pack-content integrity rests on filesystem trust |
| D-INV-06 | The hosted seal run `46145138043` executed `bea32ec` (tree `73d2a835`), not the commissioned seal `f8d03fa` (tree `85886a8`); execution-relevant equivalence established independently (7 doc-only files; execution-input diff empty; CI binding guard scoped to `src tests .github`). | `hosted-provenance.json`, `git-identities.json`, hosted run metadata | Hosted provenance | Qualification (Q-PROV-1); matches recorded qualification Q-1 |

No DEFECT-CONFIRMED classification was reached for any commissioned case.

## 2. Preserved open findings (unchanged; release-gate implications intact)

DF-1, F-S64E-03, F-S64E-04, F-S64E-05, R1-04, R1-05 — see
`QUALIFICATION-CLASSIFICATION.md` §3. D3 remains suspended; S6.4 closure is not
granted by this commission.

## 3. Previously-supported results re-confirmed by this commission

- Preflight non-mutation for stores without uncheckpointed WAL (W-01/W-02/W-02b/
  W-06: byte-identical before/after) — consistent with the R2 evidence.
- net10.0 reference set hash `9973286b…` and reference counts
  163/164/167/121 reproduced independently — consistent with the R2 framework
  matrix.
- Distinct descriptors per TFM; unsupported/missing TFMs refused; unavailable
  APIs refused (`CS0234`) — reproduced.