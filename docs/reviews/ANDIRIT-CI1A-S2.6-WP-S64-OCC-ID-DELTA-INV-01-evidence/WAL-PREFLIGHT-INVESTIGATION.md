# WAL-PREFLIGHT-INVESTIGATION — INV-01

**Question.** Can the compatibility preflight authorize writable access based on
stale database state when committed, uncheckpointed WAL content exists — and
does refusal preserve the non-mutation invariant?

**Required invariant.** An incompatible store must be refused before any
writable operation or observable mutation of persistent database state.

## 1. Source and contract investigation (distinguishing documentation, implementation, and inference)

### 1.1 Call path (candidate `f8c8a289`, verified by reading source)

1. **Andirit preflight invocation** — `LatticeCodeGraphStore` constructor calls
   `PreflightOccurrenceCompatibilityCore(databasePath)` first
   (`src/Andirit.LatticeDb/LatticeCodeGraphStore.cs:162-166`).
2. **LatticeDbSharp connection configuration** — `Open(path, new
   LatticeDatabaseOptions { Create = false, ReadOnly = true, EnableWal = false })`
   plus default `Lock = true`. The binding maps options to the native
   `lattice_open_options_v4` (`Create, ReadOnly, CacheSizeMb=100, PageSize=4096,
   EnableVector=0, VectorDimensions=128, EnableWal, EnableAdjacencyCache, Lock`)
   — verified against both the shipped DLL strings and the binding source at the
   pinned commit `40bc81c` (`harness/framework` sources list; `NativeOpenOptionsV4.cs`).
3. **Native open and recovery** — upstream `src/storage/database.zig:997`
   (v0.15.0, hash-pinned): `if (options.config.enable_wal and !options.read_only)`
   initializes the WAL. WAL recovery (`RecoveryManager.recover`) runs only
   `if (self.wal)` — i.e. only for read-write, WAL-enabled handles. The shipped
   `durable-recovery` patch only tightens torn-tail and corruption handling in
   `wal.zig`; it does not change this condition.
4. **WAL visibility and checkpoint semantics** — commit appends records to the
   `-wal` sidecar and fsyncs; the main file is updated only by checkpoint
   (`passive`/`full`/`truncate`). `lattice_close` performs `db.sync()` +
   `checkpointWal(.truncate)` — but both are no-ops for read-only handles and for
   handles opened without a WAL (`sync()` returns immediately when `read_only`;
   `checkpoint()` returns `null` when `read_only` or `wal == null`).
5. **Compatibility metadata retrieval** — the preflight reads
   `MATCH (s:AndiritOccurrenceMeta) RETURN s.key, s.payload` and the occurrence
   unit label inside a read transaction.
6. **Transition to writable access** — the constructor then opens the database
   writable (`Create=true`, `EnableWal=true` default), which *does* initialize the
   WAL and run recovery, then `InitializeSchema` (writes only when no metadata
   exists), log replay, and `RestoreOccurrences` (re-validates generation and
   refuses).

### 1.2 Documented vs observed vs inferred

| Claim | Status |
|---|---|
| `EnableWal` default is `true` (binding) | **Documented** (XML doc + source at pinned commit) |
| Read-only handle never initializes/recovers the WAL | **Documented** (header option semantics) + **implemented** (database.zig:997) + **observed** (experiments E-1/E-2 below) |
| Read-only handle never checkpoints/writes on close | **Implemented** (`sync`/`checkpoint` early-return on `read_only`) + **observed** (all preflight runs: files unchanged) |
| A read-only handle sees only checkpointed state | **Inferred from implementation**, then **confirmed empirically** (E-2) |
| Committed WAL content is invisible to the preflight | **Confirmed empirically** (W-03/W-08/W-09) |
| Writable open recovers committed WAL content before Andirit-level checks | **Confirmed empirically** (W-03/W-05/W-07) |

## 2. Independent adversarial experiments

### 2.1 Method

Fixtures were built at the native level with the exact LatticeDbSharp 0.2.0
binary (native pinned by `LATTICEDBSHARP_NATIVE_LIBRARY`, SHA-256 verified),
writing the exact row shapes the production store persists
(`HetuMetadata{schema=2}`, `AndiritOccurrenceMeta{key,payload}` where payload is
the production `PersistedOccurrenceMeta` JSON, base64). Committed-uncheckpointed
WAL states were produced by a child writer process that commits and is then
**hard-killed** (`Stop-Process`/`TerminateProcess`, no clean close, no
checkpoint). Every measurement records the full file inventory (name, length,
SHA-256) before and after each operation. The production preflight is invoked
through its private entry point by reflection (no production code modified); the
writable path through the public constructor. Positive/negative controls are
listed per case. Raw logs: `logs/wal/` (111 files); machine-readable results:
`machine-readable/wal-results.json`; drivers: `harness/scripts/`.

### 2.2 Results

| Case | Main DB | WAL | Checkpointed view | Authoritative (recovered) view | Preflight | Writable open |
|---|---|---|---|---|---|---|
| W-01 | compatible (gen 3) | header-only | gen 3 | gen 3 | **accepted, files unchanged** | opened, files changed* |
| W-02 | incompatible (gen 2) | header-only | gen 2 | gen 2 | **refused** (`CodeOccurrenceSchemaException`), unchanged | not reached (preflight first), unchanged |
| W-02b | units without meta | header-only | — | — | **refused** (occurrence records without manifest), unchanged | not reached, unchanged |
| W-03 | compatible (gen 3) | **committed gen-2** (hard kill) | gen 3 (**stale**) | **gen 2** | **accepted, files unchanged** | **refused, files changed** |
| W-04 | incompatible (gen 2) | committed gen-3 (hard kill) | gen 2 | gen 3 | **refused** (conservative; authoritative state is compatible) | not reached, unchanged |
| W-05 | compatible | committed gen-3 | gen 3 | gen 3 | accepted, unchanged | opened, files changed* |
| W-06 | incompatible (gen 2) | committed gen-1/schema-1 | gen 2 | schema 1/gen 1 | refused, unchanged | not reached, unchanged |
| W-07 | compatible | **uncommitted** gen-2 frames | gen 3 | gen 3 (uncommitted rolled back) | accepted, unchanged | opened, files changed* |
| W-08 | compatible | committed gen-2 **+ torn tail frame** | gen 3 | gen 2 (tail repaired) | accepted, unchanged | **refused, files changed** |
| W-09 | compatible at preflight; intervening writer commits gen-2 then dies | — | gen 3 → gen 2 | gen 2 | accepted (before change), unchanged | **refused, files changed** |
| W-09b | lock held by another writer | — | — | — | **refused** (`LatticeException -16 Database is open in another process`), unchanged | **failed** (preflight fails closed), unchanged |
| W-10a | WAL deleted | — | gen 3 | gen 3 | accepted, unchanged | opened, files changed* |
| W-10b | WAL = garbage | — | gen 3 | open fails | accepted (blind to WAL), unchanged | **failed** (`CodeGraphStoreException`), unchanged |
| W-10c | WAL UUID mismatch | — | gen 3 | open fails | accepted, unchanged | **failed**, unchanged |
| W-10d | WAL path is a directory | — | gen 3 | open fails | accepted, unchanged | **failed**, unchanged |

\* A writable open of a **WAL-bearing** store rewrites files even when it
succeeds: recovery folds committed frames into the main file and close
checkpoints (main DB SHA-256 changes; WAL returns to 4 KiB). This is inherent
engine behavior, not refusal-specific. A writable open of a store with **no
uncheckpointed WAL** (W-01) still rewrote the main DB hash once (page-level
rewrite on open/close), while refused opens of non-WAL stores (W-02, W-02b,
W-06) left both files byte-identical.

E-1 (ReadOnly vs EnableWal isolation): read-only open with `EnableWal=**true**`
on the W-03 fixture still shows gen 3 — the blindness is caused by
`ReadOnly=true`, not by `EnableWal=false` (`machine-readable/wal-results.json`,
case `W-03-readonly-vs-enablewal`).

Positive control (experiment sensitivity): the W-03/W-08/W-09 divergence between
the checkpointed view (gen 3) and the recovered view (gen 2) demonstrates the
experiment detects the hypothesized stale-authorization state; W-02 demonstrates
refusal detection works when the state is in the main DB.

### 2.3 What the experiments establish

1. **The preflight is non-mutating in every case** — file inventory identical
   before/after, including with non-empty, committed, or corrupt WALs present.
2. **The preflight observes only checkpointed state.** With committed,
   uncheckpointed WAL content it can pass while the authoritative committed
   state is incompatible (W-03, W-08, W-09: preflight accepted; recovered state
   generation 2).
3. **No incompatible store is granted writable access end-to-end.** The writable
   open re-derives the authoritative state (recovery) and `RestoreOccurrences`
   refuses before any Andirit-level write in every heterogeneous case
   (W-03, W-06, W-08, W-09). Defense in depth works.
4. **Refusal of a WAL-bearing store is not physically non-mutating.** The refused
   writable open mutates the main DB (recovery redo of the store's own committed
   frames) and truncates the WAL (close checkpoint) before the incompatibility is
   detected (W-03: main `4d3174a1→79832301`, WAL 8192→4096 bytes). The mutation
   contains no new logical state; it is the engine's required consistency step
   for any writable open of a WAL database (successful opens mutate identically).
5. **Uncommitted WAL content is rolled back correctly** (W-07) — no false
   refusal, no corrupted recovery.
6. **Invalid WAL states fail closed at the writable open** with no mutation
   (W-10b/c/d); a missing WAL is harmless (W-10a).
7. **The locking contract excludes concurrent intervening writers**: while a
   writer holds the store, both the preflight and the writable open fail closed
   (`LatticeException -16`; W-09b). A *sequential* intervening change between
   preflight and writable open is possible (W-09) and is caught by the writable
   open's re-validation — with the mutation characteristics of point 4.
8. **Reachability**: state heterogeneous between checkpointed main DB and WAL
   cannot be produced by supported Andirt write paths (the store always writes
   schema 3 / namespace `andirit-occurrence-facts/3` / generation 3 in a single
   transaction). Such states require a predecessor-generation writer
   (R1-era Andirit) or direct native writes — the fixture generation used here.
   A *homogeneous* incompatible store (W-02/W-06) is always caught by the
   preflight itself, before any writable open.

## 3. INV-01 adjudication

**SUPPORTED WITH QUALIFICATIONS.**

- Authorization correctness holds end-to-end within the supported operational
  contract (stores written by the generation-3 store): observed in W-01, W-02,
  W-02b, W-05, W-06, W-07; no incompatible store is granted writable access in
  any case, including every heterogeneous case.
- Qualifications (explicit, bounded, and **not enforced by code** — they are
  assumptions about writer history, recorded here per the commission's rule that
  unenforced prerequisites cannot justify unrestricted acceptance):
  - **Q-WAL-1**: The preflight's compatibility decision is based on checkpointed
    state only. If a store's committed, uncheckpointed WAL content was authored
    by a predecessor-generation or non-Andirit writer, the preflight's acceptance
    is based on stale state; safety then depends on the writable open's recovery
    + re-validation (verified in W-03/W-08/W-09), not on the preflight.
  - **Q-WAL-2**: A refused writable open of a WAL-bearing store physically
    mutates persistent state (recovery fold + close checkpoint) before the
    incompatibility is detected. The strict reading of the required invariant
    ("refused before any observable mutation of persistent database state")
    therefore does not hold for stores with uncheckpointed WAL content; the
    mutation applies only the store's own committed durable intent and is
    identical to what a successful writable open performs.
  - **Q-WAL-3**: A clean checkpoint (or absence of a WAL) at preflight time is
    an unenforced prerequisite. No code path checkpoints or verifies WAL absence
    before the preflight; the exclusive writer lock only excludes *concurrent*
    writers, not sequential intervening changes (W-09).
  - **Q-WAL-4**: `EnableWal=false` in the preflight is not what produces the
    checkpointed-only view — `ReadOnly=true` alone does (E-1). Replacing
    `EnableWal=false` with the default would not change preflight behavior.
  - **Q-WAL-5**: A false-negative refusal (W-04: preflight refuses a store whose
    recovered state is compatible) is possible from stale state; availability-
    only impact, bounded to heterogeneous states.
- Not defects: no incorrect authorization, no logical corruption, no
  reinterpretation of predecessor records, and no mutation of a store refused by
  the preflight itself (W-02/W-02b/W-06 unchanged).