# STORAGE-DEPENDENCY-RECORD — external storage dependency F-S64W-01

## 1. Finding registration

| Field | Value |
|---|---|
| **Identifier** | **F-S64W-01** — first identifier of the new S6.4 storage-scoped (`W`) series; continues the established `F-S64<X>-nn` governance pattern without colliding with the closed `F-S64E-*`/`F-S64R-*` series or the `DF-*` deferred-obligation series |
| Status | **OPEN — EXTERNAL STORAGE DEPENDENCY; ANDIRIT REMEDIATION SUSPENDED** |
| Severity | Preserved from the demonstrated violation: a mandatory correctness invariant is unsatisfied for the demonstrated scenarios (not downgraded by the ownership transfer) |
| Owning technical investigation | **LATTICEDB-STORAGE-ARCH-INV-01** (separate workstream; may run concurrently) |
| Affected correctness invariant | *"An incompatible store must be refused before any writable operation or observable mutation of persistent database state."* (R2-G9 / commission §4.1) |
| Andirit-side remediation | Suspended. No Andirit WAL parsing, interpretation, replay, checkpointing, truncation, repair, unconditional non-empty-WAL refusal, or replacement storage architecture is authorized |
| Evidence basis | `ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01` (seal `60c47df…`), cases W-03, W-08, W-09, W-09b, W-10b/c/d; native source: `database.zig:997` (`enable_wal and !read_only`), `c_api.zig lattice_close` (sync + truncate-checkpoint) |

## 2. Preserved established observations (from DELTA-INV-01)

1. Read-only compatibility preflight is **non-mutating** (file inventory
   byte-identical before/after in every tested case).
2. Read-only access does **not necessarily observe committed uncheckpointed WAL
   state**: a read-only handle never initializes the WAL sidecar, so it sees
   only checkpointed state. (`ReadOnly=true` alone causes this; `EnableWal=false`
   is not the cause — verified by isolation probe.)
3. W-03, W-08 and W-09 demonstrated **incorrect preflight authorization** based
   on checkpointed compatibility metadata: preflight accepted while the
   authoritative recovered state was generation-2 incompatible.
4. Subsequent writable recovery **discovers** the incompatible authoritative
   state and refuses before any Andirit-level write — no incompatible store is
   granted writable access end-to-end.
5. Recovery and close **can mutate persistent state before incompatibility
   refusal completes** (W-03: main DB SHA-256 `4d3174a1…→79832301…`, WAL
   8192→4096 bytes; the mutation applies the store's own committed durable
   intent, identical to a successful writable open).
6. The absence of Andirit-level writes does **not** establish persistent
   non-mutation.
7. Clean-checkpoint and WAL-ownership prerequisites are **not enforced**.
8. The original non-mutation requirement remains **unsatisfied** for the
   demonstrated scenarios.

## 3. Classification rationale (recorded, per the owner decision)

The delta investigator proposed disposition B with qualifications; the owner
**rejected the unrestricted WAL qualification** and registered the issue as an
open external storage dependency. Rationale, preserved for the storage
investigation and for any future requalification:

- The demonstrated failure is a *native storage capability gap*: a consumer
  cannot inspect the authoritative committed state (including applicable WAL
  content) without either a writable (mutating) open or a stale read.
- Defensive depth exists at the Andirit layer (writable-open re-validation),
  but it does not satisfy the stated invariant because mutation precedes
  refusal.
- The affected states are reachable at the engine level (any writer leaving
  committed uncheckpointed WAL content, e.g. an abnormal termination, or a
  predecessor-generation writer); whether they are reachable inside the
  *supported* Andirit contract is a writer-history question — which is exactly
  why an unenforced prerequisite cannot justify unrestricted acceptance.

## 4. Non-resolution statement

F-S64W-01 is not resolved until the required storage capabilities have been
**independently qualified and consumed by Andirit**. Completion of the storage
investigation alone does not close this finding; consumption + qualification +
a separate owner decision are required (§`DOWNSTREAM-STORAGE-INTEGRATION-REQUIREMENTS.md`).