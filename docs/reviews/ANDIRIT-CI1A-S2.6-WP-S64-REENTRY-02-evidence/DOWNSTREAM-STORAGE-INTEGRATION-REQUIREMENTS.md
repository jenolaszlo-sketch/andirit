# DOWNSTREAM-STORAGE-INTEGRATION-REQUIREMENTS — future LatticeDbSharp successor

A concise integration record for the eventual storage successor. **No
integration is implemented here and no API shape is selected**; the storage
architecture investigation (`LATTICEDB-STORAGE-ARCH-INV-01`) determines the
solution.

## 1. Current dependency and native baseline

| Item | Value |
|---|---|
| Dependency | LatticeDbSharp `0.2.0` (pinned; `src/Andirit.LatticeDb/Andirit.LatticeDb.csproj`; no central package management) |
| Managed assembly | SHA-256 `d803ca19fad1c0628558b0c8f6b5387471ef72d69db67a543e5b3e7c4555cf46` |
| Native (win-x64) | `lattice.dll` SHA-256 `3dec7386cf0adbf96962f89ab818a4236afc82bbf80086b30a87cecdbacfd6c1` (matches package `asset.json`) |
| Engine | LatticeDB v0.15.0 (`9800159e…`) + `latticedb-v0.15.0-durable-recovery` patch (`src/storage/database.zig`, `src/storage/wal.zig`) |
| Binding semantics relied on | `LatticeDatabaseOptions { Create, ReadOnly, CacheSizeMb, PageSize, EnableVector, VectorDimensions, EnableWal, EnableAdjacencyCache, Lock }` mapped to `lattice_open_options_v4`; `lattice_close` performs sync + truncate-checkpoint on writable WAL-enabled handles; read-only handles never initialize the WAL (`enable_wal and !read_only`) |
| Andirit release boundary | `v0.2.0-preview.7` (unchanged) |

## 2. Affected Andirit entry points

- `Andirit.LatticeDb.LatticeCodeGraphStore` constructor: preflight →
  writable open → schema init → replay → occurrence restore
  (`src/Andirit.LatticeDb/LatticeCodeGraphStore.cs:162-166`, `634-664`).
- `PreflightOccurrenceCompatibilityCore` (private): read-only
  `Create=false, ReadOnly=true, EnableWal=false` open reading
  `AndiritOccurrenceMeta` / `AndiritOccurrenceUnit` labels.
- `ToNativeOptions` (`LatticeCodeGraphStore.cs:1356-1369`): writable open
  defaults `Create=true`, `EnableWal=true` (from `LatticeDbStoreOptions.EnableWal`
  or the binding default).
- `RestoreOccurrences` (post-open re-validation and refusal).

## 3. Required storage capabilities (abstract; API shape not prescribed)

1. Authoritative committed-state inspection, **including applicable WAL
   content**, or explicit refusal when authoritative state cannot be established.
2. Non-mutating inspection of protected persistent database state.
3. Consumer-defined compatibility validation **before writable recovery is
   authorized**.
4. A correctness-preserving transition from successful validation to writable
   access.
5. Explicit failure when committed-state integrity or recovery authority is
   ambiguous.
6. Independently qualified recovery and checkpoint guarantees appropriate to
   Andirit's supported operating scope.

## 4. WAL reproductions that must be retained

The DELTA-INV-01 harness and fixtures (sealed in
`ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01-evidence/`, manifest
`9cb77cf1…`): W-01…W-10d, W-09, W-09b, and the ReadOnly-vs-EnableWal isolation
probe. A successor must reproduce and close at minimum: W-03, W-08, W-09
(stale-state authorization + mutation-before-refusal), W-04 (false-negative
staleness), W-07 (uncommitted rollback), W-10b/c/d (fail-closed on invalid WAL),
and W-09b (concurrent-writer exclusion).

## 5. Required targeted consumer qualification

- Re-run the retained WAL scenarios against the successor: preflight
  disposition, file-level before/after hashes, recovery/checkpoint effects,
  diagnostics.
- Re-run the Andirit compatibility contract: incompatible stores (generations
  1/2, wrong namespace/schema, units-without-manifest) refused without any
  observable persistent mutation.
- Re-run the campaign's accepted lanes (graph/occurrence ledgers, reopen) to
  confirm no regression in durable publication.
- Regression obligations: the affected subset of the qualified suites
  (occurrence identity, framework resolution, store durability); no full rerun
  unless a specific contract is affected.

## 6. Expected downstream sequence (when a successor exists)

1. Verify the independently qualified storage successor.
2. Owner authorizes the dependency upgrade.
3. Integrate the qualified inspection and writable-transition capabilities.
4. Reproduce the original WAL failure scenarios.
5. Independently qualify the non-mutation invariant.
6. Close F-S64W-01 through a separate owner decision.

Until step 6, F-S64W-01 remains open and the affected release gate stays gated.