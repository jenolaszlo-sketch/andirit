# D-B02: Implementation and Test Plan

**Commission:** ANDIRIT-MCP-PERSISTENT-STORAGE-01  
**Phase:** B — Bounded Persistence Architecture  
**Date:** 2026-12-17  
**Status:** **PLANNED** (Gate B passed)  
**Architecture Reference:** `D-B01-MCP-PERSISTENCE-ARCHITECTURE.md`

---

## 1. Implementation Work Breakdown

### 1.1 Phase C: Persistent Storage Implementation

| Task ID | Component | Description | Files to Modify/Create | Estimated Effort |
|---------|-----------|-------------|------------------------|------------------|
| **C-01** | Configuration Model | Add `StorageOptions`, `StorageMode`, extend `RepositoryRegistration` | `src/Andirit.Mcp.Server/Configuration/McpServerOptions.cs` | 2h |
| **C-02** | Configuration Validation | Startup validation: persistent mode requires `DatabaseRoot`; in-memory default | `src/Andirit.Mcp.Server/Program.cs`, `McpServerHost.cs` | 1h |
| **C-03** | LazyRepository | Per-repository host/store lifecycle with lazy initialization | `src/Andirit.Mcp.Server/Host/LazyRepository.cs` (new) | 4h |
| **C-04** | RepositoryRouter | Routes MCP tool calls to correct `LazyRepository` | `src/Andirit.Mcp.Server/Host/RepositoryRouter.cs` (new) | 3h |
| **C-05** | AndiritHostFactory Extension | Per-repository host builder with `UseLatticeStore` | `src/Andirit.Mcp.Server/Host/AndiritHostFactory.cs` (modify) | 2h |
| **C-06** | McpServerHost Integration | Replace singleton `AndiritHost` with `RepositoryRouter`; update DI | `src/Andirit.Mcp.Server/Host/McpServerHost.cs` | 4h |
| **C-07** | SemanticService Adaptation | Accept `AndiritHost` + `RefreshCoordinator` per repository (already supported) | `src/Andirit.Mcp.Tools/Services/SemanticService.cs` (minimal) | 1h |
| **C-08** | Tool Registry Integration | Ensure tools receive correct `SemanticService` per repository | `src/Andirit.Mcp.Tools/Registry/ToolRegistry.cs` | 2h |
| **C-09** | Ownership Conflict Handling | Catch native lock exceptions; return actionable MCP errors | `LazyRepository.cs`, error handling in handlers | 2h |
| **C-10** | Disposal/Shutdown | Proper async disposal of all `LazyRepository` instances | `McpServerHost.StopAsync`, `LazyRepository.DisposeAsync` | 1h |

**Total Phase C Estimate: ~22 hours**

---

### 1.2 Phase D: Restart, Incremental Refresh & Ownership Qualification

| Task ID | Witness | Description | Test Type | Evidence Artifact |
|---------|---------|-------------|-----------|-------------------|
| **D-01** | P01 | In-memory config remains compatible | Integration | `D-D01-PERSISTENCE-AND-RESTART-QUALIFICATION.md` |
| **D-02** | P02 | Valid persistent config opens intended database | Integration | |
| **D-03** | P03 | Invalid persistence config rejected at startup | Unit/Integration | |
| **D-04** | P04 | Explicit persistence never silently falls back to memory | Integration | |
| **D-05** | P05 | Initial index persists correct graph + publication state | Integration | |
| **D-06** | P06 | Independent server process reopens existing graph | Integration (multi-process) | |
| **D-07** | P07 | Unchanged-source restart avoids unnecessary full extraction | Integration | |
| **D-08** | P08 | Modified source correctly reconciled | Integration | |
| **D-09** | P09 | Added/removed/renamed files reconciled | Integration | |
| **D-10** | P10 | Failed refresh does not expose partial authoritative graph | Integration | |
| **D-11** | P11 | Cancelled refresh preserves consistency contract | Integration | |
| **D-12** | P12 | Explicit repository routing selects correct database | Integration | |
| **D-13** | P13 | Repository identity collision/mismatch rejected | Unit | |
| **D-14** | P14 | Multiple repository databases remain isolated | Integration | `D-D02-REPOSITORY-ISOLATION-AND-OWNERSHIP.md` |
| **D-15** | P15 | Refresh of one repo doesn't replace another's graph | Integration | |
| **D-16** | P16 | Concurrent requests within one server remain correct | Integration | |
| **D-17** | P17 | Separate processes can use separate databases | Integration (multi-process) | |
| **D-18** | P18 | Conflicting database ownership explicitly rejected | Integration (multi-process) | |
| **D-19** | P19 | Database reopens after legitimate ownership release | Integration (multi-process) | |
| **D-20** | P20 | Abnormal termination recovers per provider contract | Integration | `D-D03-INCREMENTAL-REFRESH-AND-RECOVERY.md` |
| **D-21** | P21 | Incompatible/corrupt storage not silently overwritten | Integration | |
| **D-22** | P22 | Lazy loading avoids unnecessary repository initialization | Integration | |
| **D-23** | P23 | Native handles/repository contexts correctly disposed | Integration | |
| **D-24** | P24 | All seven MCP tools retain compatible behaviour | Integration | |
| **D-25** | P25 | Freshness reporting honest after restart | Integration | |
| **D-26** | P26 | Native-backed candidate package operates correctly | Integration (packaging) | `D-F01-CANDIDATE-PACKAGE-QUALIFICATION.md` |

**Phase D: Multi-process tests require separate staging directories and process orchestration.**

---

### 1.3 Phase E: Regression, Compatibility & Test Quality

| Task ID | Activity | Tool/Framework | Target |
|---------|----------|----------------|--------|
| **E-01** | Unit tests (new + existing) | xUnit | 100% pass |
| **E-02** | Storage provider conformance tests | `Andirit.Tests` + `Andirit.LatticeDb.Tests` | All pass |
| **E-03** | MCP protocol tests | `Andirit.Mcp.Protocol.Tests` | All pass |
| **E-04** | Refresh tests | `Andirit.Refresh.Tests` (if exists) / integration | All pass |
| **E-05** | Native-backed integration tests | `Andirit.LatticeDb.Tests` + `Andirit.Mcp.Integration.Tests` | All pass |
| **E-06** | Regression tests | Full test suite | No regressions |
| **E-07** | Supported platform qualification | Windows x64, Linux x64 (WSL2) | Build + test pass |
| **E-08** | API compatibility check | `Microsoft.NET.ApiCompat` | No breaking changes |
| **E-09** | Mutation testing (Stryker.NET) | `Andirit.Mcp.MutationHarness.Tests` | ≥60% new code; ≥40% modified |
| **E-10** | Negative controls execution | `Andirit.Mcp.NegativeControls` | All detect defects |

**Phase E Deliverables:** `D-E01-REGRESSION-AND-COMPATIBILITY.md`, `D-E02-TEST-QUALITY-AND-MUTATION.md`

---

### 1.4 Phase F: Operational Qualification & Packaging

| Task ID | Activity | Target |
|---------|----------|--------|
| **F-01** | Create private candidate package | `dotnet pack` → `.nupkg` in local feed |
| **F-02** | Qualify installation to <tools-root>\andirit-staging | `dotnet tool install --tool-path <tools-root>\andirit-staging` |
| **F-03** | Verify executable resolution + native assets | `andirit-mcp --version` |
| **F-04** | MCP stdio handshake + tool discovery | Connect via test client |
| **F-05** | Persistent configuration + database creation | Config from §4.3 examples |
| **F-06** | Restart + database reopening | Stop/start server process |
| **F-07** | Multiple repository registration | 3+ repos in config |
| **F-08** | Explicit repository routing | Tool calls with `repositoryId` |
| **F-09** | Storage ownership behavior | Multi-process lock conflict test |
| **F-10** | Clean shutdown + uninstall | `dotnet tool uninstall` preserves databases |
| **F-11** | Resource measurements | Memory, startup latency, DB size |
| **F-12** | Real-repo: Policy Store Sharp | `<repo-root>\..\policy-store-sharp` → staging DB |
| **F-13** | Real-repo: Dogwood Sharp (scoped) | `<repo-root>\..\dogwood-sharp\src` → staging DB |
| **F-14** | Update operational documentation | `README.md`, `mcp-operational-guide.md` |
| **F-15** | OpenCode configuration handoff | Example config for `<tools-root>\andirit\andirit-mcp.exe` |

**Phase F Deliverables:** `D-F01-CANDIDATE-PACKAGE-QUALIFICATION.md`, `D-F02-REAL-REPOSITORY-AND-RESOURCE-QUALIFICATION.md`, `D-F03-OPERATIONAL-DEPLOYMENT-AND-OPENCODE-HANDOFF.md`

---

### 1.5 Phase G: Independent Review & Corrective Closure

| Task ID | Activity |
|---------|----------|
| **G-01** | Prepare review package: ADR, diff, config, evidence, test results |
| **G-02** | Execute independent review (separate model/agent) |
| **G-03** | Classify findings: BLOCKER/MAJOR/MINOR/OBSERVATION |
| **G-04** | Correct material findings via bounded increments |
| **G-05** | Re-verify corrections independently |
| **G-06** | Document review verdict + closure |

**Phase G Deliverables:** `D-G01-INDEPENDENT-REVIEW.md`, `D-G02-CORRECTIVE-CLOSURE.md`

---

### 1.6 Phase H: Candidate Preservation & Formal Disposition

| Task ID | Activity |
|---------|----------|
| **H-01** | Verify repository identity, branch, commit SHA, local/remote HEAD |
| **H-02** | Evidence manifest with SHA-256 hashes |
| **H-03** | Dependency identity + native artifact identities |
| **H-04** | Formal disposition (A/B/C/D per §26) |
| **H-05** | Publication + operational handoff documentation |

**Phase H Deliverables:** `D-H01-FORMAL-DISPOSITION-AND-PRESERVATION.md`, `D-H02-PUBLICATION-AND-OPERATIONAL-HANDOFF.md`

---

## 2. Requirement-to-Implementation Traceability

| Req ID | Commission Section | Architecture Decision | Implementation Tasks | Qualification Witnesses |
|--------|-------------------|----------------------|---------------------|------------------------|
| R-01 | §5: One DB per repo | Option B: Separate host+DB per repo | C-03, C-04, C-05 | P02, P12, P14 |
| R-02 | §5: Stable repo identity | Explicit `RepositoryId` + SHA256 fallback | C-01, C-03 | P13 |
| R-03 | §6: Storage mode config | `StorageOptions.Mode` (InMemory/Persistent) | C-01, C-02 | P01, P02, P03, P04 |
| R-04 | §6: Database root | `StorageOptions.DatabaseRoot` | C-01, C-03 | P02 |
| R-05 | §6: Backward compat | InMemory default; explicit persistent opt-in | C-02 | P01, P04 |
| R-06 | §6: No silent fallback | Validation + explicit exceptions | C-02, C-09 | P03, P04 |
| R-07 | §7: Repository routing | `RepositoryRouter` + per-repo `SemanticService` | C-04, C-06, C-08 | P12 |
| R-08 | §7: Seven tools compatible | No tool schema changes | C-07, C-08 | P24 |
| R-09 | §8: Restart preserves graph | `LatticeCodeGraphStore` replay on open | C-03, C-05 | P05, P06, P07 |
| R-10 | §8: Unchanged sources no reindex | `CheckFreshnessAsync` → `Fresh` | (Existing) | P07, P25 |
| R-11 | §9: Incremental refresh + atomic pub | Existing refresh + store contracts | (Existing) | P08, P09, P10, P11 |
| R-12 | §10: Database ownership | Native file locking + explicit error | C-09 | P18, P19 |
| R-13 | §11: Lazy loading | `LazyRepository` on first operation | C-03 | P22 |
| R-14 | §11: Resource bounds | Existing concurrency + `CacheSizeMb` | C-01, C-06 | P16, P23 |
| R-15 | §12: Recovery behaviors | Documented + tested per scenario | C-03, C-09 | P20, P21 |

---

## 3. Test Inventory by Type

### 3.1 Unit Tests (Fast, Isolated, No External Dependencies)

| Test Project | New Tests Needed | Existing Tests |
|--------------|------------------|----------------|
| `Andirit.Mcp.Server.Tests` (new) | `StorageOptions` validation, `RepositoryRegistration` validation, `RepositoryRouter` routing logic, `LazyRepository` initialization logic | — |
| `Andirit.Tests` | — | `InMemoryCodeGraphStoreTests`, `CodeGraphQueryServiceTests`, etc. |
| `Andirit.LatticeDb.Tests` | — | `LatticeCodeGraphStoreTests`, `NativeDurabilityTests`, etc. |

### 3.2 Integration Tests (Real Dependencies, Test Contract Boundaries)

| Test Project | New Tests Needed | Existing Tests |
|--------------|------------------|----------------|
| `Andirit.Mcp.Integration.Tests` | Full MCP server with persistent config; multi-repo; restart; lazy init; ownership conflict | `IntegrationTests.cs`, `HostConfigurationWitnesses.cs` |
| `Andirit.LatticeDb.Tests` | — | `LatticeDbPublicApiContractTests`, `NativePublicationCorrectnessTests`, etc. |

### 3.3 Negative Controls (Deliberate Defect Injection)

| Control ID | Defect Injected | Detection Mechanism | Test Location |
|------------|-----------------|---------------------|---------------|
| NC-01 | Corrupt database file (truncated) | `LatticeCodeGraphSchemaException` on open | `Andirit.LatticeDb.Tests` / new |
| NC-02 | Incompatible schema version (v1) | `LatticeCodeGraphSchemaException` with version mismatch | `Andirit.LatticeDb.Tests` / new |
| NC-03 | Repository ID collision in config | Startup validation exception | `Andirit.Mcp.Server.Tests` / new |
| NC-04 | Database lock conflict (2nd process) | `RepositoryOwnershipException` with actionable message | `Andirit.Mcp.Integration.Tests` / new |
| NC-05 | Missing `DatabaseRoot` in persistent mode | Startup configuration exception | `Andirit.Mcp.Server.Tests` / new |
| NC-06 | Silent fallback to in-memory (attempt) | Verify exception thrown, not fallback | `Andirit.Mcp.Integration.Tests` / new |
| NC-07 | Partial publication exposed after failed refresh | Verify previous publication retained | `Andirit.Mcp.Integration.Tests` / new |
| NC-08 | Cross-repository query leakage | Verify separate hosts return isolated results | `Andirit.Mcp.Integration.Tests` / new |

### 3.4 Mutation Tests (Stryker.NET)

| Target Assembly | Minimum Score | Critical Paths |
|-----------------|---------------|----------------|
| `Andirit.Mcp.Server` | ≥60% (new code) | `LazyRepository`, `RepositoryRouter`, configuration validation |
| `Andirit.Mcp.Tools` | ≥40% (modified) | `SemanticService` per-repo adaptation, tool registry |
| `Andirit.LatticeDb` | ≥40% (existing) | No changes expected; verify no regression |

---

## 4. Qualification Witness Inventory

### 4.1 Mandatory Acceptance Witnesses (Commission §24)

| Witness ID | Description | Phase | Evidence Location |
|------------|-------------|-------|-------------------|
| P01 | In-memory config compatible | D | `D-D01` |
| P02 | Persistent config opens database | D | `D-D01` |
| P03 | Invalid config rejected | D | `D-D01` |
| P04 | No silent fallback | D | `D-D01` |
| P05 | Initial index persists graph | D | `D-D01` |
| P06 | Independent process reopens graph | D | `D-D01` |
| P07 | Unchanged sources no reindex | D | `D-D01` |
| P08 | Modified source reconciled | D | `D-D01` |
| P09 | Added/removed/renamed files | D | `D-D01` |
| P10 | Failed refresh no partial graph | D | `D-D01` |
| P11 | Cancelled refresh consistent | D | `D-D01` |
| P12 | Explicit routing correct | D | `D-D01` |
| P13 | Identity collision rejected | D | `D-D02` |
| P14 | Multiple DBs isolated | D | `D-D02` |
| P15 | Refresh isolation | D | `D-D02` |
| P16 | Concurrent requests correct | D | `D-D01` |
| P17 | Separate processes, separate DBs | D | `D-D02` |
| P18 | Ownership conflict rejected | D | `D-D02` |
| P19 | Reopen after ownership release | D | `D-D02` |
| P20 | Abnormal termination recovery | D | `D-D03` |
| P21 | Corrupt storage not overwritten | D | `D-D03` |
| P22 | Lazy loading effective | D | `D-D01` |
| P23 | Native handles disposed | D | `D-D01` |
| P24 | Seven tools compatible | D | `D-D01` |
| P25 | Freshness honest after restart | D | `D-D01` |
| P26 | Candidate package qualified | F | `D-F01` |
| P27 | Failed commands rejected | E | `D-E01` |
| P28 | Platform qualification | E/F | `D-E01`, `D-F01` |
| P29 | Mutation/test quality | E | `D-E02` |
| P30 | Independent review | G | `D-G01` |

---

## 5. Resource Admission Plan

### 5.1 Pre-Qualification Checks (Before Expensive Operations)

```powershell
# Check available memory
Get-CimInstance Win32_OperatingSystem | Select-Object FreePhysicalMemory, TotalVisibleMemorySize

# Check disk space on system drives
Get-PSDrive C, D | Select-Object Name, Used, Free

# Check concurrent workloads
Get-Process | Where-Object { $_.ProcessName -match "dotnet|code|opencode" } | Select-Object Id, ProcessName, CPU, WS
```

### 5.2 Admission Thresholds

| Resource | Minimum | Action if Below |
|----------|---------|-----------------|
| Free physical memory | 4 GiB | DEFER Phase D/F multi-process tests |
| Free disk space (staging drive) | 10 GiB | DEFER real-repo qualification |
| CPU headroom | < 80% sustained | DEFER concurrent tests |

### 5.3 Staging Directories (Staging Drive)

| Purpose | Path |
|---------|------|
| Candidate package output | `<temp-root>\andirit-mcp-candidate\` |
| Staging installation | `<tools-root>\andirit-staging\` |
| Staging databases | `<tools-root>\andirit-staging\databases\` |
| Policy Store DB (staging) | `<tools-root>\andirit-staging\databases\policy-store-sharp\` |
| Dogwood DB (staging) | `<tools-root>\andirit-staging\databases\dogwood-sharp\` |
| Temporary test outputs | `<temp-root>\andirit-mcp-tests\` |

---

## 6. Continuation Checkpoint

**Current State:** Phase B complete (Architecture ADR + Implementation Plan)  
**Next Action:** Begin Phase C Implementation (Task C-01: Configuration Model)  
**Branch:** `commission/andirit-mcp-persistent-storage-01`  
**Base Commit:** `3b5fd22cd192da346818577d35b3251c8e7ae569`  
**Modified Files (Planned):**
- `src/Andirit.Mcp.Server/Configuration/McpServerOptions.cs`
- `src/Andirit.Mcp.Server/Program.cs`
- `src/Andirit.Mcp.Server/Host/McpServerHost.cs`
- `src/Andirit.Mcp.Server/Host/AndiritHostFactory.cs`
- `src/Andirit.Mcp.Server/Host/LazyRepository.cs` (new)
- `src/Andirit.Mcp.Server/Host/RepositoryRouter.cs` (new)
- `src/Andirit.Mcp.Tools/Services/SemanticService.cs` (minimal)
- `src/Andirit.Mcp.Tools/Registry/ToolRegistry.cs` (minimal)

**Outstanding Requirements:** None (all traced)  
**Open Findings:** None  
**Resource Limitations:** Staging drive space; multi-process test admission  
**Owner Decisions Required:** None (architecture adopted at Gate B)

---

**Plan Status:** Ready for Phase C execution.