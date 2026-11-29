# D3-03-RAW-MIRROR-CENSUS — WP-03

## 1. Method

Physical mirror census, performed **independently of the projection**: after
publishing with the native traversal mirror enabled
(`LatticeDbStoreOptions.UseNativeTraversal = true`), the campaign opens the store
file read-only through LatticeDbSharp directly and enumerates:

- physical mirror nodes: label `HetuGraphNode` via `GetNodesByLabel` (native IDs),
  reading the `hetu_json` property for the logical record;
- physical mirror edges: `GetOutgoingEdges` per physical node (native IDs, type,
  endpoints) with the `hetu_json` edge property;
- the manifest: `HetuMirror` rows (`key` = repository, payload = manifest JSON
  binding logical ID → native identity, decoded through the store's durable
  record convention).

This is a physical inspection: duplicates and orphans are detected by counting,
not filtered by a logical query. Invariants checked per state: every logical
record has exactly one physical row; no duplicate logical identity; no orphan
physical row (every physical row is manifest-referenced); no manifest entry
without a physical row; every edge endpoint is a physical mirror node; and the
manifest node/edge counts equal the physical counts. The census is repeated
after a fresh-process reopen (mirror rebuild from the authoritative command log).

## 2. Results (machine-readable: `machine-readable/*-mirror.json`, `machine-readable/lifecycle-physical.json`)

| State | Physical nodes | Physical edges | Manifest N/E | Duplicates | Orphans | Manifest-missing | Invalid endpoints | Physical IDs == logical | After reopen |
|---|---|---|---|---|---|---|---|---|---|
| C2 (census-mirror) | 37 | 97 | 37/97 | 0 | 0/0 | 0 | 0 | ✅ | ✅ identical |
| C4 (census-mirror) | 42 | 107 | 42/107 | 0 | 0/0 | 0 | 0 | ✅ | ✅ identical |
| C1 (census-mirror) | 124 | 363 | 124/363 | 0 | 0/0 | 0 | 0 | ✅ | ✅ identical |
| Post-lifecycle (C1 after replacement+deletion+repeat) | 113 | 343 | 113/343 | 0 | 0/0 | 0 | 0 | ✅ | n/a (same process sequence) |

All invariants hold in every state: one physical object per canonical logical
identity, no duplicate or orphaned physical records, full manifest agreement,
valid endpoints, and a canonical rebuild after reopen.

## 3. Exclusions

- D3-03's traversal-order and truncation comparisons (projection order vs native
  traversal routes) are not covered by this physical census; they remain with
  the independent qualification commission (the production behavior was
  qualified in S6.2/S6.3 within scope).
- H1 historical-store mirror inspections are storage-blocked (F-S64W-01 /
  F-S64E-03) and out of this commission.