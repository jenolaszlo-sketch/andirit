# D-B01: MCP Persistence Architecture Decision Record

**Commission:** ANDIRIT-MCP-PERSISTENT-STORAGE-01  
**Phase:** B — Bounded Persistence Architecture  
**Date:** 2026-12-17  
**Status:** **ADOPTED** (Gate B passed)  
**Supersedes:** In-memory-only architecture (Andirit.Mcp.Server 0.2.0-preview.9)

---

## 1. Architecture Decision

### 1.1 Selected Architecture: Option B — Separate Host + Database per Logical Repository

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                         Andirit MCP Server Process                          │
│                                                                             │
│  ┌──────────────────┐  ┌──────────────────┐  ┌──────────────────┐         │
│  │ Repository:      │  │ Repository:      │  │ Repository:      │  ...    │
│  │ policy-store     │  │ dogwood          │  │ andirit          │         │
│  │ ┌──────────────┐ │  │ ┌──────────────┐ │  │ ┌──────────────┐ │         │
│  │ │ AndiritHost  │ │  │ │ AndiritHost  │ │  │ │ AndiritHost  │ │         │
│  │ │ +            │ │  │ │ +            │ │  │ │ +            │ │         │
│  │ │ LatticeStore │ │  │ │ LatticeStore │ │  │ │ LatticeStore │ │         │
│  │ └──────┬───────┘ │  │ └──────┬───────┘ │  │ └──────┬───────┘ │         │
│  │        │         │  │        │         │  │        │         │         │
│  │  graph.ltdb     │  │  graph.ltdb     │  │  graph.ltdb     │         │
│  └──────────────────┘  └──────────────────┘  └──────────────────┘         │
│                                                                             │
│  RepositoryRouter (routes MCP tool calls to correct repository context)    │
└─────────────────────────────────────────────────────────────────────────────┘
```

### 1.2 Key Architectural Principles

| Principle | Implementation |
|-----------|----------------|
| **One database per logical repository** | Each configured repository gets its own `LatticeCodeGraphStore` at `{DatabaseRoot}/{RepositoryId}/graph.ltdb` |
| **One AndiritHost per repository** | Each host owns its store, plugins, and indexing service; no cross-repository leakage |
| **Lazy initialization** | Database/host created on first operation (query or refresh), not at registration |
| **Explicit repository routing** | Every MCP tool call includes `repositoryId`; router resolves to correct host |
| **Configuration-driven** | Backward-compatible JSON/env/CLI config adds persistence fields |
| **Store-agnostic refresh** | Existing `RefreshCoordinator` works unchanged with `LatticeCodeGraphStore` |

---

## 2. Database Identity & Layout

### 2.1 Database Root Configuration

```json
{
  "McpServer": {
    "Storage": {
      "Mode": "Persistent",           // "InMemory" | "Persistent"
      "DatabaseRoot": "D:\\tools\\andirit\\databases"  // Absolute path
    }
  }
}
```

### 2.2 Per-Repository Database Path

```
{DatabaseRoot}/{SanitizedRepositoryId}/graph.ltdb
```

**Examples:**
- `D:\tools\andirit\databases\policy-store-sharp\graph.ltdb`
- `D:\tools\andirit\databases\dogwood-sharp\graph.ltdb`
- `D:\tools\andirit\databases\andirit\graph.ltdb`

### 2.3 Repository Identity

| Source | Format | Collision Resistance |
|--------|--------|---------------------|
| Explicit `RepositoryId` in config | User-provided string (e.g., `policy-store-sharp`) | Human-readable; validated for uniqueness |
| Auto-generated (fallback) | `repo:{sha256(location)[:16]}` | Cryptographic; matches existing `GenerateRepositoryId` |

**Validation Rules:**
1. Explicit `RepositoryId` must be unique across all configured repositories
2. Auto-generated IDs use normalized absolute path (file:// URIs resolved)
3. Path sanitization: replace invalid filesystem chars with `-`; max 100 chars
4. Directory created on first database open, not at registration

---

## 3. Repository Routing

### 3.1 Routing Architecture

```
MCP Tool Call (with repositoryId)
         │
         ▼
┌──────────────────────────────────────┐
│ RepositoryRouter                     │
│  - Map<repositoryId, LazyRepository> │
│  - GetOrCreateRepositoryAsync(id)    │
└──────────────┬───────────────────────┘
               │
               ▼
    ┌────────────────────────┐
    │ LazyRepository         │
    │  - AndiritHost         │
    │  - LatticeCodeGraphStore    │
    │  - RefreshCoordinator  │
    │  - SemanticService     │
    │  - Initialization lock │
    └────────────────────────┘
```

### 3.2 Routing Requirements (from Commission §7)

| Requirement | Implementation |
|-------------|----------------|
| Explicit `repositoryId` selects correct repository | `RepositoryRouter.GetOrCreateRepositoryAsync(repositoryId)` |
| Unknown repository IDs produce errors | Throw `KeyNotFoundException` → MCP error response |
| Requests never query another repository's graph | Separate `AndiritHost` + `LatticeCodeGraphStore` per repository |
| Refresh affects only intended repository | `RefreshCoordinator` scoped to single repository |
| Repository-specific failures isolated | Exceptions caught per-repository; don't cascade |
| Response budgets remain effective | Per-request `SemaphoreSlim` in `McpServerHost` unchanged |
| Freshness corresponds to selected repository | Each `RepositoryEntry` tracks own freshness |
| Publication provenance accurate | Each store maintains own publication identity |
| Tool schemas compatible | No schema changes; `repositoryId` already in all tool inputs |

### 3.3 Implicit First-Repository Selection (Backward Compatibility)

**Current behavior:** If `repositoryId` omitted, first registered repository used.

**Preserved:** This documented limitation remains unchanged. Router returns first repository when `repositoryId` is null/empty. **Operational configurations must always use explicit `repositoryId`.**

---

## 4. Configuration Model

### 4.1 Extended `McpServerOptions`

```csharp
public sealed record McpServerOptions
{
    // Existing fields preserved
    public required IEnumerable<RepositoryRegistration> Repositories { get; init; }
    public RefreshMode DefaultRefreshMode { get; init; } = RefreshMode.Manual;
    public RefreshCoordinatorOptions RefreshOptions { get; init; } = new();
    public TransportMode Transport { get; init; } = TransportMode.Stdio;
    public string? HttpEndpoint { get; init; }
    public IReadOnlyList<string> EnabledTools { get; init; } = Array.Empty<string>();
    public ResponseBudget DefaultBudget { get; init; } = new();
    public bool EnableDiagnostics { get; init; } = true;
    public bool IncludePathsInDiagnostics { get; init; } = false;
    public int MaxConcurrentRequests { get; init; } = 10;
    public int MaxConcurrentRefreshes { get; init; } = 2;
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromMinutes(5);

    // NEW: Storage configuration
    public StorageOptions Storage { get; init; } = new();
}

public sealed record StorageOptions
{
    public StorageMode Mode { get; init; } = StorageMode.InMemory;
    public string? DatabaseRoot { get; init; }  // Required when Mode == Persistent
    public LatticeDbStoreOptions? LatticeOptions { get; init; }  // CacheSizeMb, etc.
}

public enum StorageMode
{
    InMemory = 0,
    Persistent = 1
}

public sealed record RepositoryRegistration
{
    public required string Location { get; init; }
    public string? RepositoryId { get; init; }  // Explicit ID (recommended)
    public RefreshMode? RefreshMode { get; init; }
    public Dictionary<string, string>? Settings { get; init; }

    // NEW: Optional explicit database path (overrides DatabaseRoot convention)
    public string? DatabasePath { get; init; }
}
```

### 4.2 Configuration Precedence (Unchanged)

1. `appsettings.json` (base)
2. `appsettings.{Environment}.json`
3. Environment variables `ANDIRIT_MCP_*` (double-underscore nesting)
4. Command-line arguments

### 4.3 Validated Configuration Examples

**Example 1: Persistent storage with explicit repository IDs (Recommended)**
```json
{
  "McpServer": {
    "Storage": {
      "Mode": "Persistent",
      "DatabaseRoot": "D:\\tools\\andirit\\databases",
      "LatticeOptions": {
        "CacheSizeMb": 256,
        "EnableWal": true
      }
    },
    "Repositories": [
      {
        "Location": "D:\\projects\\policy-store-sharp",
        "RepositoryId": "policy-store-sharp",
        "RefreshMode": "Hybrid"
      },
      {
        "Location": "D:\\projects\\dogwood-sharp\\src",
        "RepositoryId": "dogwood-sharp",
        "RefreshMode": "Hybrid"
      }
    ]
  }
}
```

**Example 2: In-memory (backward compatible, default)**
```json
{
  "McpServer": {
    "Storage": { "Mode": "InMemory" },
    "Repositories": [
      { "Location": "D:\\projects\\andirit\\src", "RepositoryId": "andirit-src" }
    ]
  }
}
```

**Example 3: Environment variables (Linux/macOS)**
```bash
export ANDIRIT_MCP_McpServer__Storage__Mode=Persistent
export ANDIRIT_MCP_McpServer__Storage__DatabaseRoot=/opt/andirit/databases
export ANDIRIT_MCP_McpServer__Repositories__0__Location=/home/user/policy-store
export ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId=policy-store
export ANDIRIT_MCP_McpServer__Repositories__0__RefreshMode=Hybrid
```

### 4.4 Backward Compatibility Guarantees

| Scenario | Behavior |
|----------|----------|
| No `Storage` section / `Mode: InMemory` | **Unchanged** — in-memory store, no databases created |
| `Mode: Persistent` without `DatabaseRoot` | **Explicit failure** at startup: "DatabaseRoot required for persistent storage" |
| `Mode: Persistent` with invalid `DatabaseRoot` | **Explicit failure**: "DatabaseRoot path inaccessible: {path}" |
| Existing persistent database, config changed to `InMemory` | **Explicit failure**: "Configured persistent databases exist; use explicit rebuild to switch modes" |
| Corrupt/incompatible database | **Explicit failure**: "Database schema version {actual} incompatible with expected {expected}" — never silent overwrite |

---

## 5. Host Lifecycle & Lazy Loading

### 5.1 Per-Repository Lazy Initialization

```csharp
internal sealed class LazyRepository : IAsyncDisposable
{
    private readonly string _repositoryId;
    private readonly RepositoryRegistration _registration;
    private readonly StorageOptions _storageOptions;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private AndiritHost? _host;
    private LatticeCodeGraphStore? _store;
    private RefreshCoordinator? _refreshCoordinator;
    private SemanticService? _semanticService;
    private bool _initialized;
    private bool _disposed;

    public async ValueTask<SemanticService> GetSemanticServiceAsync(CancellationToken ct)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(LazyRepository));
        if (!_initialized) await InitializeAsync(ct);
        return _semanticService!;
    }

    private async Task InitializeAsync(CancellationToken ct)
    {
        await _initLock.WaitAsync(ct);
        try
        {
            if (_initialized || _disposed) return;

            // 1. Create/open database
            var dbPath = _registration.DatabasePath ?? 
                Path.Combine(_storageOptions.DatabaseRoot!, Sanitize(_repositoryId), "graph.ltdb");
            Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

            var latticeOptions = _storageOptions.LatticeOptions ?? new LatticeDbStoreOptions();
            _store = await LatticeCodeGraphStore.OpenAsync(dbPath, latticeOptions, ct);

            // 2. Build AndiritHost with this store
            _host = new AndiritHostBuilder()
                .AddPlugin(new CSharpCodeGraphPlugin())
                .AddPlugin(new TreeSitterTypeScriptPlugin())
                .AddPlugin(new TreeSitterJavaScriptPlugin())
                .AddPlugin(new TreeSitterElixirPlugin())
                .AddVerse()
                .UseStore(_store)
                .Build();

            // 3. Create RefreshCoordinator (scoped to this host/store)
            _refreshCoordinator = new RefreshCoordinator(
                _host,
                _storageOptions.RefreshOptions, // Inherited from McpServerOptions.RefreshOptions
                TimeProvider.System);

            // 4. Create SemanticService
            _semanticService = new SemanticService(
                _host, _refreshCoordinator, _logger, _activitySource);

            // 5. Register repository (triggers initial refresh if configured)
            var descriptor = new CodeRepositoryDescriptor(
                new CodeRepositoryId(_repositoryId),
                _registration.Location,
                _registration.Settings);
            await _refreshCoordinator.RegisterRepositoryAsync(descriptor, ct);

            _initialized = true;
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            _disposed = true;
            if (_semanticService is not null) await _semanticService.DisposeAsync();
            if (_refreshCoordinator is not null) await _refreshCoordinator.DisposeAsync();
            if (_host is not null) await _host.DisposeAsync();
            _store = null; // Disposed via host
            _initLock.Dispose();
        }
    }
}
```

### 5.2 Initialization Triggers

| Operation | Triggers Initialization? |
|-----------|-------------------------|
| Server startup (registration only) | **No** — repositories registered lazily |
| First MCP tool call (`explore`, `search`, etc.) | **Yes** — `GetSemanticServiceAsync()` |
| Explicit `refresh` tool call | **Yes** |
| `status` tool call | **Yes** (to report freshness) |

### 5.3 Concurrency During Initialization

- `SemaphoreSlim _initLock` ensures single initialization per repository
- Concurrent callers wait on `_initLock.WaitAsync()`
- Failed initialization → exception propagated; repository marked uninitialized; retry on next call

---

## 6. Refresh Integration

### 6.1 No Changes Required to Refresh Infrastructure

The existing `RefreshCoordinator` works unchanged because:
- It operates on `AndiritHost` which abstracts the store
- `LatticeCodeGraphStore` implements `ICodeGraphStore` fully
- All persistence operations (staging, publication, baseline tracking) are in the store

### 6.2 Per-Repository Refresh Coordinator

Each `LazyRepository` owns its `RefreshCoordinator` instance:
- `MaxConcurrentRefreshes` enforced globally via `McpServerHost._requestSemaphore`
- Per-repository `RefreshCoordinatorOptions` inherited from `McpServerOptions.RefreshOptions`
- Repository-specific `RefreshMode` from `RepositoryRegistration.RefreshMode`

### 6.3 Refresh Behavior with Persistence

| Scenario | Behavior |
|----------|----------|
| Initial index | Full extraction → atomic publication → persisted |
| Unchanged-source restart | `CheckFreshnessAsync` reads persisted publication → `Fresh` → no reindex |
| Incremental source change | `CheckFreshnessAsync` → `Stale` → incremental index → atomic publication |
| Failed refresh | Previous publication **preserved** (store contract) |
| Cancelled refresh | Previous publication **preserved**; no partial state exposed |

---

## 7. Database Ownership & Concurrency

### 7.1 Native Locking Contract (LatticeDB)

| Scenario | Behavior |
|----------|----------|
| Process A opens database | Acquires exclusive file lock; succeeds |
| Process B opens same database | **Fails** with `LatticeException` (native error code) → wrapped as `CodeGraphStoreException` |
| Process A terminates normally | Lock released on `Dispose`/`DisposeAsync` |
| Process A crashes (abnormal) | OS releases file lock; database recoverable on reopen |
| Read-only access | Not supported in current LatticeDB; all opens are read-write |

### 7.2 Ownership Conflict Handling

```csharp
try
{
    _store = await LatticeCodeGraphStore.OpenAsync(dbPath, options, ct);
}
catch (CodeGraphStoreException ex) when (ex.NativeErrorCode == "LockConflict" || ex.Message.Contains("locked"))
{
    throw new RepositoryOwnershipException(
        $"Repository '{_repositoryId}' database is locked by another process. " +
        $"Ensure only one Andirit MCP server instance accesses this repository.", ex);
}
```

**MCP Error Response:** Tool calls return structured error with `code: "repository_locked"`, `message: "Database locked by another process"`.

### 7.3 Multi-Process Scenarios (Commission §10)

| Scenario | Supported? | Mechanism |
|----------|------------|-----------|
| Multiple requests within one MCP server | ✅ | In-process `_writeGate` + `RefreshCoordinator` concurrency |
| Multiple repositories within one server | ✅ | Separate databases; no shared locks |
| Multiple MCP processes, different databases | ✅ | Independent file locks |
| Multiple MCP processes, same database | ❌ **Explicitly rejected** | Native lock conflict → actionable error |
| Server terminates while holding lock | ✅ | OS releases lock; database recoverable |

**Future Work:** Simultaneous read access to one repository requires shared service/broker (separate commission).

---

## 8. Recovery & Compatibility

### 8.1 Recovery Behaviors

| Scenario | Behavior | Evidence Required |
|----------|----------|-------------------|
| Normal reopen | Read command log → replay → materialize projection → restore occurrences | P06, P07 |
| Process termination during indexing | Previous publication intact; incomplete run discarded on reopen | P20 |
| Process termination after publication | Publication durable; reopen restores `Current` state | P05, P06 |
| Missing database | `Uninitialized` state; fresh index on first operation | P21 |
| Missing database directory | Created on first open | P21 |
| Invalid database path | Explicit configuration error at startup | P03 |
| Inaccessible storage | Explicit error; no silent fallback | P03, P04 |
| Corrupt/malformed database | `LatticeCodeGraphSchemaException` or `CodeGraphStoreException`; no auto-recovery | P21 |
| Repository identity mismatch | Registration validates location matches existing manifest | P13 |
| Incompatible schema version | Explicit `LatticeCodeGraphSchemaException`; no silent upgrade | P21 |

### 8.2 No Automatic Recovery Actions

- **Never** delete, overwrite, or recreate incompatible/damaged databases
- **Never** silently fall back to in-memory
- **Explicit rebuild** requires separate tool/command (future)

---

## 9. Resource Management

### 9.1 Resource Bounds

| Resource | Bound | Mechanism |
|----------|-------|-----------|
| Concurrent MCP requests | `MaxConcurrentRequests` (default 10) | `SemaphoreSlim` in `McpServerHost` |
| Concurrent refreshes | `MaxConcurrentRefreshes` (default 2) | `RefreshCoordinator._refreshConcurrency` |
| Database cache | `LatticeDbStoreOptions.CacheSizeMb` (configurable) | Native LatticeDB cache |
| Query result size | `ResponseBudget.MaxNodes/MaxEdges/MaxTokens` | Per-request budget enforcement |
| Request timeout | `RequestTimeout` (default 5 min) | `CancellationTokenSource` per request |

### 9.2 Lazy Loading Resource Profile

| State | Memory | Handles |
|-------|--------|---------|
| Server started, no repositories initialized | Minimal (DI container only) | None |
| One repository initialized, idle | ~50-100 MB (store + projection) | 1 database file |
| One repository indexing | Peak ~200-500 MB (depends on repo size) | 1 database + temp |
| Multiple repositories initialized | Linear per repository | N database files |
| Server shutdown | All hosts/stores disposed | All handles released |

---

## 10. Alternatives Considered & Rejected

| Alternative | Reason for Rejection |
|-------------|---------------------|
| **Option A: Single database for all repositories** | Violates isolation, ownership, independent refresh, failure isolation requirements |
| **Option C: Shared host with store routing** | No existing routing mechanism; would require new abstraction layer; complex failure modes |
| **Embedded LatticeDB server mode** | LatticeDB is embedded-only; no server mode exists |
| **Separate database server (network)** | Out of scope; commission explicitly prohibits "separate database server, distributed service or network protocol" |
| **Eager initialization at startup** | Violates lazy loading requirement; wastes resources on unused repositories |
| **Global in-memory fallback on lock conflict** | Violates "never silently fall back to in-memory storage" mandate |

---

## 11. Implementation Boundary

### 11.1 In Scope (This Commission)

- [ ] `StorageOptions` configuration model + validation
- [ ] `RepositoryRegistration.DatabasePath` optional override
- [ ] `LazyRepository` per-repository host/store lifecycle
- [ ] `RepositoryRouter` for MCP tool call dispatch
- [ ] `AndiritHostFactory` → per-repository host builder with `UseLatticeStore`
- [ ] `McpServerHost` integration: replace singleton `AndiritHost` with router
- [ ] Configuration validation: persistent mode requires `DatabaseRoot`
- [ ] Ownership conflict detection + actionable error
- [ ] Lazy initialization on first operation
- [ ] Proper disposal on server shutdown

### 11.2 Out of Scope (Future Commissions)

- Schema migration/upgrade tooling
- Crash/power-loss durability qualification (DF-4/Q2-F12)
- Shared read-only access / broker service
- Cross-repository graph traversal
- Database backup/restore CLI
- UI/dashboard for database management

---

## 12. Traceability Register (Requirement → Architecture)

| Commission Requirement (§) | Architecture Decision | Implementation Component |
|---------------------------|----------------------|-------------------------|
| 5: One DB per logical repo | Option B architecture | `LazyRepository` + `LatticeCodeGraphStore` per repo |
| 5: Stable repository identity | Explicit `RepositoryId` + SHA256 fallback | `RepositoryRegistration.RepositoryId`, `GenerateRepositoryId` |
| 6: Storage mode config | `StorageOptions.Mode` | `McpServerOptions.Storage` |
| 6: Persistent database root | `StorageOptions.DatabaseRoot` | `StorageOptions.DatabaseRoot` |
| 6: Backward compatibility | In-memory default; explicit persistent opt-in | `StorageMode.InMemory` default |
| 6: Explicit persistence never falls back | Validation + explicit exceptions | `McpServerHost` startup validation |
| 7: Repository routing | `RepositoryRouter` + per-repo host | `RepositoryRouter.GetOrCreateRepositoryAsync` |
| 7: Seven tools retain contracts | No tool schema changes | `SemanticService` per repository |
| 8: Restart preserves graph | `LatticeCodeGraphStore` replay on open | `LatticeCodeGraphStore.OpenAsync` |
| 8: Unchanged sources avoid reindex | `CheckFreshnessAsync` → `Fresh` | `RefreshCoordinator` + `SemanticService` fingerprinting |
| 9: Incremental refresh + atomic pub | Existing refresh + store contracts | No changes needed |
| 10: Database ownership | Native file locking + explicit error | `LatticeCodeGraphStore` open + catch |
| 11: Lazy loading | `LazyRepository` on first operation | `LazyRepository.GetSemanticServiceAsync` |
| 11: Resource bounds | Existing concurrency + new cache config | `MaxConcurrentRequests`, `CacheSizeMb` |
| 12: Recovery behaviors | Documented + tested per scenario | Qualification witnesses (Phase D) |

---

## 13. Gate B Decision

**Gate B Criteria:** If the preferred architecture is compatible with existing storage and ownership contracts, proceed with implementation.

**Assessment: PASS — Architecture Compatible**

- `LatticeCodeGraphStore` implements `ICodeGraphStore` fully qualified
- `RefreshCoordinator` works with any `ICodeGraphStore` (store-agnostic)
- `AndiritHostBuilder.UseLatticeStore()` is the intended extension point
- No changes to `Andirit.Refresh`, `Andirit.LatticeDb`, or core `Andirit` contracts required
- MCP tool contracts preserved (repositoryId already in all tool inputs)
- Ownership model (native file locking) respected and surfaced

**Proceed to Phase C: Implementation.**