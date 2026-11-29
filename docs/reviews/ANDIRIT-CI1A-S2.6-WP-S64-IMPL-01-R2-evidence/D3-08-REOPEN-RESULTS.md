# D3-08-REOPEN-RESULTS — WP-06

## 1. Method and separation of categories

The commission requires an explicit separation of reopen categories. This
package covers only the first two:

| Category | Covered here | Basis |
|---|---|---|
| **Ordinary supported reopen** (fresh process, ordinary open) | ✅ | All campaign lanes: census → close → reopen in a fresh process → re-census |
| **Reopen following clean shutdown** | ✅ | Publication completes and the store handle is disposed (production `lattice_close`: sync + truncate-checkpoint) before the fresh-process reopen |
| Reopen under independently qualified storage conditions | — | Not exercised; would require the qualified storage successor |
| Adverse recovery after interrupted/ambiguous native operations | — | **Out of scope**: F-S64W-01 / `LATTICEDB-STORAGE-ARCH-INV-01` |

No claim is made that ordinary reopen proves general WAL recovery correctness;
the delta investigation (DELTA-INV-01) established precisely why that inference
is invalid.

## 2. Results

| Lane | Fresh-process reopen census vs original | Result |
|---|---|---|
| C1 baseline / source-changed / no-solo / reference-missing | identical node and edge ID sets, counts, descriptors | ✅ (machine-readable: `*-reopen-report.json`) |
| C3 baseline / no-ALib | identical | ✅ |
| C2 / C4 (re-entry campaign) | identical | ✅ |
| C4 on WSL Linux | identical | ✅ |

Additionally verified after reopen: the physical mirror rebuild is canonical
(physical == logical == manifest, no duplicates/orphans —
`D3-03-RAW-MIRROR-CENSUS.md` §2), and the occurrence authority-bound query
remains `Available` with exact ledger equality for C4.