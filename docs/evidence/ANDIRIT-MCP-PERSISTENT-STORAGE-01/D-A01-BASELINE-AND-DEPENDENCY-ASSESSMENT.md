# D-A01: Baseline and Dependency Assessment

**Commission:** ANDIRIT-MCP-PERSISTENT-STORAGE-01  
**Phase:** A — Baseline and Dependency Admission  
**Date:** 2026-12-17  
**Authoritative Baseline:** Commit `3b5fd22cd192da346818577d35b3251c8e7ae569` (branch `controlled-enforcement-failure`)  
**Working Branch:** `commission/andirit-mcp-persistent-storage-01`

---

## 1. Canonical Repository Identity

| Property | Value |
|----------|-------|
| Canonical GitHub Repository | https://github.com/jenolaszlo-sketch/andirit |
| Canonical Local Checkout | `<repo-root>` (registered in workstation toolkit governance registry) |
| Git Common Directory | `<repo-root>/.git` |
| Remote `origin` URL | https://github.com/jenolaszlo-sketch/andirit |
| Current Branch | `commission/andirit-mcp-persistent-storage-01` (created from `controlled-enforcement-failure`) |
| Current HEAD | `3b5fd22cd192da346818577d35b3251c8e7ae569` |

**Verification:** The canonical identity is resolved from Git facts (common directory + remote), not from directory names.

---

## 2. Current MCP Implementation State

### 2.1 Published Package
- **Package:** `Andirit.Mcp.Server` version `0.2.0-preview.9`
- **Command:** `andirit-mcp`
- **Runtime:** .NET 10
- **Installation:** Global .NET tool (`dotnet tool install --global Andirit.Mcp.Server`)

### 2.2 Key Implementation Files

| File | Purpose | Current State |
|------|---------|---------------|
| `src/Andirit.Mcp.Server/Program.cs` | Entry point, DI configuration, host creation | Creates `AndiritHost` via `AndiritHostFactory.Create()` (in-memory only) |
| `src/Andirit.Mcp.Server/AndiritHostFactory.cs` | Builds `AndiritHost` with language plugins | Registers C#, TypeScript, JavaScript, Elixir, Verse; calls `.Build()` without `UseLatticeStore` |
| `src/Andirit.Mcp.Server/Host/McpServerHost.cs` | MCP server lifecycle, repository registration | Registers repositories from config; uses `SemanticService` + `RefreshCoordinator` |
| `src/Andirit.Mcp.Server/Configuration/McpServerOptions.cs` | Configuration model | `Repositories`, `DefaultRefreshMode`, `Transport`, concurrency limits |
| `src/Andirit.Mcp.Server/appsettings.json` | Default configuration | Empty repositories array, `Manual` refresh mode |
| `src/Andirit.Mcp.Tools/Services/SemanticService.cs` | Semantic operations (explore, impact, navigate, search, inspect, refresh) | Uses `AndiritHost` + `RefreshCoordinator`; freshness verification via source fingerprinting |
| `src/Andirit.Refresh/RefreshCoordinator.cs` | Refresh orchestration | Manages repository lifecycle, observation, indexing, publication; supports `Manual`, `Notifications`, `Scheduled`, `Hybrid` modes |

### 2.3 Current Storage Architecture

**In-Memory Only:** The shipped MCP server constructs an `AndiritHost` via `AndiritHostFactory.Create()` which builds with the default `InMemoryCodeGraphStore`. No persistent storage is configured.

**Evidence from `AndiritHostFactory.cs`:**
```csharp
public static AndiritHost Create() =>
    new AndiritHostBuilder()
        .AddPlugin(new CSharpCodeGraphPlugin())
        .AddPlugin(new TreeSitterTypeScriptPlugin())
        .AddPlugin(new TreeSitterJavaScriptPlugin())
        .AddPlugin(new TreeSitterElixirPlugin())
        .AddVerse()
        .Build();  // No .UseLatticeStore() call
```

**Evidence from `docs/mcp-operational-guide.md` (section 4):**
> "The default store is in-memory. For persistence across server restarts, add `.UseLatticeStore("path.ltdb")` in a host that embeds `AndiritHost`; the stdio server's shipped configuration uses the in-memory store, so a restart re-indexes."

---

## 3. LatticeDbSharp Dependency Assessment

### 3.1 Current Dependency Version

**From `src/Andirit.LatticeDb/Andirit.LatticeDb.csproj`:**
```xml
<PackageReference Include="LatticeDbSharp" Version="0.2.0" />
```

### 3.2 Existing Andirit.LatticeDb Provider Capabilities

The `Andirit.LatticeDb` project (in `src/Andirit.LatticeDb/`) provides a **qualified, production-ready** durable embedded store:

#### 3.2.1 Core Persistence Primitives (Available)

| Primitive | Implementation | Status |
|-----------|---------------|--------|
| **Durable command log** | `LatticeCodeGraphStore` persists all mutations as `PersistedCommand` records | ✅ Qualified |
| **Atomic publication** | `CompleteIndexRunAsync` stages changes, validates, then commits atomically | ✅ Qualified |
| **Schema versioning** | `CurrentSchemaVersion = 2` validated on open; mismatch throws `LatticeCodeGraphSchemaException` | ✅ Qualified |
| **Repository manifests** | `CodeRepositoryManifest` persisted per repository | ✅ Qualified |
| **Index run history** | `CodeIndexRunManifest` (running/completed/failed/cancelled) | ✅ Qualified |
| **Index units** | `CodeIndexUnitReplacement` staged and published atomically | ✅ Qualified |
| **Repository index state** | `CodeRepositoryIndexState` with snapshot identity, consistency flag | ✅ Qualified |
| **Occurrence facts** | Additive occurrence tables (`AndiritOccurrenceUnit/Page/Meta`) | ✅ Qualified |
| **Native graph mirror** | Experimental `NativeGraphMirror` for `TraverseAsync` without evidence filters | ⚠️ Experimental (`UseNativeTraversal` option) |
| **Baseline tracking** | Per-run baseline publication IDs for incremental refresh | ✅ Qualified |
| **Health checks** | `ICodeGraphStoreHealthCheck` implementation | ✅ Qualified |

#### 3.2.2 Concurrency & Ownership Model

| Aspect | Contract | Evidence |
|--------|----------|----------|
| **Single-writer** | File locking prevents multi-process concurrent writes | `LatticeCodeGraphStore` remarks: "Multi-process concurrent access is prevented by file locking; the first writer holds the lock; others fail or wait." |
| **In-process serialization** | `SemaphoreSlim _writeGate` serializes all mutations | `LatticeCodeGraphStore` lines 119, 397-398, 482-483 |
| **Read concurrency** | Reads acquire `_writeGate` (shared with writes) | All `ReadAsync` calls wait on `_writeGate` |
| **Disposal** | Waits for in-flight native write; never aborts mid-transaction | `Dispose()` takes write gate (line 380-381) |

#### 3.2.3 Recovery & Durability Contracts

| Contract | Status | Notes |
|----------|--------|-------|
| **Commit = durability point** | ✅ Documented | "After a successful commit, the outcome must not be negated by a subsequent cancellation or crash" |
| **Pre-commit crash safety** | ✅ Documented | "A cancellation or crash before the commit leaves the previous publication and index state intact" |
| **Unknown commit outcome** | ✅ Handled | `CodeGraphCommitOutcomeUnknownException` → quarantine → reopen corroboration |
| **Crash/power-loss qualification** | ❌ **Not qualified** | Explicitly documented: "Crash, power-loss, abrupt-kill, and multi-process durability is **not yet qualified**" |
| **Migration/upgrade path** | ❌ Not implemented | "Schema evolution: `CurrentSchemaVersion` is validated on open and mismatches are rejected; see the repository ROADMAP for the migration policy (export/import; no in-place upgrades in preview)" |

#### 3.2.4 Configuration Options (`LatticeDbStoreOptions`)

```csharp
public sealed record LatticeDbStoreOptions
{
    public uint? CacheSizeMb { get; init; }
    public uint? PageSize { get; init; }
    public bool? EnableWal { get; init; }
    public bool? EnableAdjacencyCache { get; init; }
    public bool UseNativeTraversal { get; init; }  // Experimental
}
```

---

## 4. Refresh Integration Assessment

### 4.1 Existing Refresh Infrastructure (Qualified)

The `Andirit.Refresh` package provides a **complete, production-ready** refresh coordinator:

| Capability | Status |
|------------|--------|
| **Repository registration** | ✅ `RegisterRepositoryAsync` — reads existing publication from store |
| **Authoritative observation** | ✅ `CheckFreshnessAsync` — compares live sources vs. published state |
| **Incremental indexing** | ✅ `IndexRepositoryAsync` — stages units, publishes atomically |
| **Publication replacement** | ✅ `CompleteIndexRunAsync` — atomic swap with validation |
| **Refresh modes** | ✅ `Manual`, `Notifications`, `Scheduled`, `Hybrid` |
| **Debouncing/coalescing** | ✅ Configurable `DebounceInterval` (250ms default), `MaxCoalescingInterval` (2s) |
| **Retry policy** | ✅ Exponential backoff, `MaxRetries` (3 default) |
| **Concurrency control** | ✅ `MaxConcurrentRefreshes` (2 default) via `SemaphoreSlim` |
| **Freshness states** | ✅ `Uninitialized`, `Current`, `Dirty`, `Refreshing`, `Stale`, `Degraded`, `Stopped` |
| **Source fingerprinting** | ✅ `SemanticService` adds metadata-only verification (fail-closed) |
| **Incomplete analysis detection** | ✅ Provider-reported `CodeFreshnessStatus.IncompleteAnalysis` → `Stale` |

### 4.2 Integration Points with Persistent Store

The `RefreshCoordinator` already works with any `ICodeGraphStore` implementation:

- `RegisterRepositoryAsync` calls `_host.Reader.GetLatestPublicationAsync()` → reads from persistent store if configured
- `ExecuteCycleAsync` calls `_host.CheckFreshnessAsync()` and `_host.IndexRepositoryAsync()` → uses persistent store
- Publications are stored via `ICodeGraphIndexStore.CompleteIndexRunAsync()` → durable in LatticeDB
- On restart, `RegisterRepositoryAsync` will find the existing publication in the persistent store

**Key Finding:** The refresh infrastructure is **store-agnostic** and already compatible with `LatticeCodeGraphStore`. No refresh changes are required for persistence.

---

## 5. Dependency Gap Analysis

### 5.1 Required Persistence Capabilities (from Commission)

| Requirement | Satisfied by Current Dependency? | Evidence |
|-------------|----------------------------------|----------|
| One persistent database per logical repository | ✅ Yes | `UseLatticeStore(databasePath)` creates one database file |
| Repository graphs survive process termination | ✅ Yes | Command log + materialized projection rebuilt on open |
| Incremental refresh instead of full reindex | ✅ Yes | Baseline tracking + staged units + `CheckFreshnessAsync` |
| Lazy repository loading | ⚠️ **Partial** | Store opens on host creation; repositories registered on startup. Need lazy host/store per repository. |
| Bounded resource consumption | ✅ Yes | `CacheSizeMb`, `MaxConcurrentRefreshes`, query budgets |
| Explicit database ownership | ✅ Yes | File locking prevents concurrent writers |
| Deterministic recovery | ⚠️ **Qualified gap** | Crash/power-loss not qualified; ordinary reopen works |
| Reliable graph freshness semantics | ✅ Yes | `RefreshCoordinator` + `SemanticService` fingerprinting |
| MCP client integration | ✅ Yes | Existing 7 tools preserved |

### 5.2 Identified Gaps Requiring Architecture Decisions

| Gap | Description | Resolution Approach |
|-----|-------------|---------------------|
| **Per-repository database mapping** | Current host = one store for all repositories. Commission requires one database per repository. | Create `AndiritHost` + `LatticeCodeGraphStore` per repository (Option B architecture) |
| **Lazy loading** | All repositories registered at startup; databases opened eagerly. | Defer store creation + host creation until first query/refresh for that repository |
| **Repository identity stability** | Current `GenerateRepositoryId` uses SHA256 of path. Stable but not human-readable. | Support explicit `RepositoryId` in config; validate collision resistance |
| **Cross-repository query isolation** | Single host could leak across repositories if misconfigured. | Separate host/store per repository guarantees isolation |
| **Crash/power-loss durability** | Not qualified for LatticeDB. | Document as known limitation; ordinary process termination recovery is qualified |
| **Schema migration** | No in-place upgrade; export/import required. | Document as operational constraint; rebuild from source on version mismatch |

---

## 6. Architecture Option Evaluation (Preliminary)

### Option A: One Host, One Database (Multiple Repositories)
- **Pros:** Simpler host management, single process
- **Cons:** All repositories share one database file; no isolation; single point of failure; ownership conflicts affect all repos
- **Verdict:** ❌ Rejected — violates "Independent repository storage" and "Repository isolation" requirements

### Option B: Separate Host + Database per Logical Repository (Preferred)
- **Pros:** Full isolation; independent ownership; independent refresh; failure isolation; matches deployment layout
- **Cons:** More host instances; need repository routing layer
- **Verdict:** ✅ Selected — compatible with existing `AndiritHostBuilder` and `UseLatticeStore`

### Option C: Existing Storage-Routing Mechanism
- **Investigation:** No existing multi-tenancy routing in Andirit. `AndiritHost` owns one `ICodeGraphStore`.
- **Verdict:** ❌ Not available — would require new abstraction

---

## 7. Phase A Gate Decision

### Gate A Criteria
> Proceed only if a defensible persistence implementation can be designed using the available dependency, or if any required owner decision has been resolved.

### Assessment: **PASS — Proceed to Phase B**

**Rationale:**
1. **LatticeDbSharp 0.2.0** (via `Andirit.LatticeDb`) provides all required persistence primitives: durable command log, atomic publication, schema validation, repository/index-run/index-unit/state persistence, occurrence facts, baseline tracking, health checks.
2. **Refresh infrastructure** is store-agnostic and already qualified with `LatticeCodeGraphStore`.
3. **Architecture Option B** (separate host/database per repository) is directly supported by existing `AndiritHostBuilder.UseLatticeStore()` API.
4. **Identified gaps** (lazy loading, per-repository routing, repository identity) are implementation concerns, not dependency gaps.
5. **Known limitations** (crash/power-loss not qualified, no schema migration) are documented and acceptable for this commission's scope — they require operational documentation, not architectural changes.

**Owner Decisions Required (for Phase B):**
1. Confirm Option B (separate host/database per repository) as the selected architecture.
2. Confirm repository identity format: explicit `RepositoryId` in config (human-readable) with SHA256 fallback for collision resistance.
3. Confirm lazy-loading scope: defer database open until first operation vs. open at registration but defer indexing.

---

## 8. Next Actions (Phase B)

1. **Produce ADR:** `D-B01-MCP-PERSISTENCE-ARCHITECTURE.md` covering storage architecture, database identity, repository routing, configuration, host lifecycle, lazy loading, refresh integration, database ownership, recovery, compatibility, resource management.
2. **Produce Implementation Plan:** `D-B02-IMPLEMENTATION-AND-TEST-PLAN.md` with traceability register and qualification witness inventory.
3. **Establish Gate B:** If preferred architecture compatible with existing contracts, proceed to implementation.

---

## 9. Evidence Manifest

| Artifact | Location | Status |
|----------|----------|--------|
| This assessment | `docs/evidence/ANDIRIT-MCP-PERSISTENT-STORAGE-01/D-A01-BASELINE-AND-DEPENDENCY-ASSESSMENT.md` | ✅ Complete |
| Andirit.LatticeDb source | `src/Andirit.LatticeDb/` | ✅ Reviewed |
| Andirit.Refresh source | `src/Andirit.Refresh/` | ✅ Reviewed |
| MCP Server source | `src/Andirit.Mcp.Server/` | ✅ Reviewed |
| SemanticService source | `src/Andirit.Mcp.Tools/Services/SemanticService.cs` | ✅ Reviewed |
| Operational guide | `docs/mcp-operational-guide.md` | ✅ Reviewed |
| LatticeDbSharp version | `src/Andirit.LatticeDb/Andirit.LatticeDb.csproj` (v0.2.0) | ✅ Confirmed |

---

**Phase A Complete.** Ready for Phase B architecture decision.