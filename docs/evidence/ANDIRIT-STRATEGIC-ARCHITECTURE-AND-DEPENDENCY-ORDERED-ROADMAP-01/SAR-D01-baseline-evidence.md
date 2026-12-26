# SAR-D01 - Baseline evidence and classification

**Commission:** `ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01`  
**Baseline:** `1cc294898add89b2019442945b2280a7f6ed265d` (`main`, equals `origin/main` at recording)  
**Recorded:** 2026-12-26  
**Method:** read-only Git/source/document inspection, existing accepted records, MCP dogfood calls, toolkit state.
No build, test run, package publication or source mutation was performed by this commission.

## 1. Baseline identity and workspace state

| Item | Observed |
| --- | --- |
| Repository | the canonical Andirit checkout (repository root) |
| Branch / HEAD | `main` / `1cc294898add89b2019442945b2280a7f6ed265d` |
| `origin/main` | matched HEAD at recording |
| Tracked working tree | clean (no staged or modified tracked files) |
| Untracked owner files (untouched) | `FINAL-OWNER-HANDOFF-REPORT.md`, `STATE_RECOVERY_REPORT.md`, `TestNuGetResolver.cs`, `mutation-artifact.zip` |
| Protected existing worktrees (untouched) | three pre-existing registered worktrees; paths recorded in repository/workstation state, not repeated here (sanitizer) |
| Prior branch preserved | `commission/andirit-mcp-windows-operational-path-normalization-remediation-01` at `578e61e` (not on `main`) |
| Toolkit workspace | `ANDIRIT-SAR01` (workspace path recorded in the toolkit state record), state `Prepared` before run |

## 2. Classification vocabulary

The `baseline_status` on each candidate classifies the **current evidence position of the candidate outcome**:

| Status | Meaning |
| --- | --- |
| `verified` | The capability/contract exists and is backed by source evidence and/or accepted qualification records in this repository. Roadmap/backlog prose alone never qualifies. |
| `partial` | A documented subset exists, or a foundation is accepted with explicit qualifications while the candidate outcome is incomplete. |
| `proposed` | Recorded candidate or design; no implementation evidence for the outcome. |
| `deferred` | Recorded candidate intentionally postponed or awaiting a consumer/research gate. |
| `unsupported` | Not represented or not possible under current contracts/plugins without new provider or architecture work; also used for explicit non-goals. |

This is a classification of current baseline, not of candidate quality or desirability. A `proposed` candidate can
score highly; a `verified` foundation still has limits. Roadmap statements, backlog identifiers and ADR intentions
are **not** implementation evidence.

## 3. Verified baseline facts

| Fact | Classification | Evidence |
| --- | --- | --- |
| Atomic publication, run identity, source state, freshness checks and publication-bound query envelopes exist | verified | `src/Andirit/CodeFreshness.cs`, `CodeIndexingLifecycle.cs`, `CodeGraphQueryService.cs`, `ROADMAP.md` |
| Integrity-checked publication snapshot export/import exists (store-agnostic, bounded, schema-versioned) | verified | `src/Andirit/CodePublicationSnapshot.cs`; `ROADMAP.md` Tier C |
| In-memory and LatticeDb stores share conformance/durability coverage; `LatticeDbSharp 0.2.0` | verified | `src/Andirit/InMemoryCodeGraphStore.cs`, `src/Andirit.LatticeDb/Andirit.LatticeDb.csproj`, `ROADMAP.md` |
| C# plugin uses Roslyn `Microsoft.CodeAnalysis.CSharp 5.9.0`, emits resolved calls, references, heritage, imports, coverage and test-method/package/attribute properties | verified | `src/Andirit.CSharp/Andirit.CSharp.csproj`, `CSharpCodeGraphPlugin*.cs`; `ROADMAP.md` Milestone 7.5 |
| C# plugin handles `project.assets.json` currency and emits `PackageReference` syntax nodes with bounded diagnostics | verified (subset) | `CSharpProjectDiscovery.cs`, `CSharpCodeGraphPlugin.Compilation.cs`; recent commits `05f28b9`..`1cc2948` |
| TS/JS/Elixir structural providers exist with pinned tree-sitter grammars; Verse frontend is bounded/experimental | verified | `src/Andirit.TreeSitter`, `src/Andirit.Verse`, `docs/language-support-roadmap.md` |
| EC-6D bounded TypeScript interface/import binding accepted and closed with qualifications; does **not** provide resolved TS/JS calls/references | verified (bounded) | `docs/decisions/ec6d-owner-02-acceptance.md`, `docs/agent-code-intelligence-roadmap.md` |
| CI-1A Stage 2 accepted with qualifications; Stage 2.6 S6.3 accepted with qualifications and closed at `a96c19a8...` | verified (bounded) | `docs/decisions/adr-ci1-01-ci1a-stage2-acceptance-owner-01.md`, `docs/reviews/ANDIRIT-CI1A-S2.6-WP-S63-ACCEPT-01.md` |
| MCP server exists over stdio with seven tools (`explore`, `impact`, `navigate`, `search`, `inspect`, `status`, `refresh`); published .NET tool and repository-local `opencode.json` registration exist | verified | `src/Andirit.Mcp.Server`, `src/Andirit.Mcp.Tools`, `opencode.json`, `docs/mcp-operational-guide.md`, predecessor evidence |
| No GremlinSharp reference exists in current source; package references include `ModelContextProtocol 0.1.0-preview.5`, `Microsoft.Extensions.* 9.0.0`, `TreeSitter.DotNet 1.3.0` | verified | project files (grep/inspection) |

## 4. Partial baseline facts

| Fact | Classification | Boundary / missing part |
| --- | --- | --- |
| CI-1 / public Find Usages | partial | Internal occurrence foundation accepted (Stage 2/S6.3 with qualifications); public Find Usages / WP-S24-3 and Stage 6 implementation remain unauthorized; S6.4 real-fixture D3 corpus (CI1A-DF-1 residual risk) is the next eligible entry assessment |
| DI-1 evaluated NuGet dependency intelligence | partial | Declared `PackageReference` nodes and assets currency diagnostics exist; no evaluated direct/transitive dependency query with per-TFM/RID context, lock evidence or inclusion paths |
| TI-1 test impact | partial | `exercised-by` derives only from resolved calls to allowlisted test-framework methods; no candidate test relevance beyond that |
| MCP self-hosted freshness/currentness | partial | Both repositories reported `Stale` with reason `published analysis is incomplete; the graph must not be certified as current`; default `require_current` queries refused with `freshness_not_met`; an earlier incremental refresh returned `success:true, outcome:"no-changes"` while state stayed `Stale` |
| MCP answer contract | partial | `search`/`navigate`/`inspect`/`explore`/`impact` operational but with observed anomalies (kind vocabulary, qualified member seed failure, truncation flags, empty public surface, config not indexed) |
| Package/version/default consistency | partial | Version drift between package projects, README and tool install (see section 6); shipped defaults registries empty with InMemory storage |
| Capability catalog and publication-bound coverage | partial | Runtime coverage and hand-maintained matrices exist; no versioned machine-readable catalog binding or publication-bound catalog version |
| Workspace / multi-repository composition / graph delta | partial/proposed | Workspace design documented; snapshot/freshness foundations exist; overlay experiment, immutable composition and bounded `GraphChangeSet` are unimplemented |
| Multi-TFM/BCL reference context | partial | ROADMAP records host-runtime `TRUSTED_PLATFORM_ASSEMBLIES` limitation; lightweight project model handles some assets currency but context-correct target resolution is not established |
| C# compiler diagnostics as queryable facts | partial | Roslyn diagnostics are collected internally for unresolved/currency coverage counts; no publication-bound diagnostic fact/query surface |

## 5. Proposed, deferred and unsupported outcomes

- **Proposed (no implementation evidence):** DI-2 external .NET API metadata; CI-2 resolved TS/JS calls and
  references; RF-1 refactoring preflight/verification; DI-3 npm/workspace dependency intelligence; DI-4 upgrade
  impact; DF-1 bounded data flow; LI-ELX-01..08; LI-ECM-01..06, 08..10; LI-CS-04/05; LI-VRS-01..03; LI-ALL-01/02;
  new SG/MGD/INT/NTV/AIC/LTI candidates; COMP research questions.
- **Deferred:** approved language roadmap's uncommitted candidates include PHP, C++, C, Swift, Ruby, Dart and Scala;
  Python/Java/Go/Rust/Kotlin are approved future phases without plugins; Verse items are bounded/experimental.
  This roadmap additionally defers DF-1, LI-ELX-08 and LI-VRS-01..03 pending consumer evidence.
- **Unsupported at baseline:** any F# plugin; any VB.NET plugin; cross-language .NET semantic resolution;
  managed-side P/Invoke/native-boundary extraction; C/C++/Rust/Zig/native providers and native semantic resolution;
  publication-bound compiler-intelligence query facts; SCIP/LSIF interchange; LSP adapter; cross-repository evidenced
  federation; embeddings/vector search and textual query DSL (explicit non-goals).
- **Rejected/abandoned by this roadmap:** AIC-05 autonomous fix application, LTI-05 embeddings/vector search,
  LTI-06 textual query DSL.

## 6. Version and configuration inventory observed

| Artifact | Observed value | Classification |
| --- | --- | --- |
| `Directory.Build.props` / `Andirit.Mcp.Server` / `Andirit.Mcp.Tools` | `0.2.0-preview.12` | verified |
| `Andirit.Mcp.Abstractions.csproj` | `<Version>0.2.0-preview.11</Version>` | verified version skew |
| `README.md` advertised NuGet release | `0.2.0-preview.10` (with preview.10 instructions and package table) | stale relative to project versions |
| Repository-local `opencode.json` MCP server | local `dotnet .../src/Andirit.Mcp.Server/bin/Release/net10.0/Andirit.Mcp.Server.dll` with `andirit-src` (`src`) and `andirit-tests` (`tests`) via environment variables | verified |
| Local Release server DLL product version | `0.2.0-preview.12+bac2ab8a8f9f83a4281069339551dc6fe6fcca02` (commit `bac2ab8`; HEAD `1cc2948` is a later test-only reconciliation) | verified |
| Global .NET tool | `andirit.mcp.server 0.2.0-preview.12-wpnr01`; commands `andirit-mcp`; packaged `appsettings.json` has empty repositories, `DefaultRefreshMode: Manual`, `Transport: Stdio`, `Storage.Mode: InMemory` | verified |
| Repo server shipped `src/Andirit.Mcp.Server/appsettings.json` | `Repositories: []`, `DefaultRefreshMode: Manual`, `Transport: Stdio`, `Storage.Mode: InMemory` | verified |
| `docs/languages/competitive-differentiation.md` | baseline preview.9; states "no MCP surface exists today" | stale claim (recorded in SAR-D11) |
| `docs/mcp-operational-guide.md` | published package `0.2.0-preview.12`, baseline `c730c83...`; documents 7-tool server and registration | verified operational documentation, older than baseline HEAD |

## 7. MCP dogfood baseline summary

Detailed in `SAR-D12-mcp-dogfood-report.md`. At baseline:

- Both `andirit-src` and `andirit-tests` reported status `Stale` with reason
  `published analysis is incomplete; the graph must not be certified as current`; `indexedFiles` and
  `indexSizeBytes` were `null`; distinct publication identities and generations were reported.
- `search` without `allow_stale` returned zero results with `truncationReason: "freshness_not_met"`.
- `search` with `allow_stale` located `Andirit.CodeGraphQueryService` with `kind: "type"`, but reported
  `truncated: true`, `truncationReason: "node_limit"`, `totalCount: 1`, `hasMore: true`.
- `search` with `kind: "method"` returned zero; `kind: "symbol"` returned five `FindSymbolAsync` callables reported
  as `kind: "callable"`. The advertised kind vocabulary does not match returned/expected kinds.
- `explore` on the type returned declaration/reference/caller counts with node-limit truncation.
- `navigate` containment returned a large node set including namespace and contained callables/fields with
  node-limit truncation; member-seed navigation returned `symbol_not_found`; type seeds return no edges (predecessor L-02).
- `impact` on a type returned five `directlyAffected` with `PotentiallyBreaking` severity and `riskScore: 25`,
  empty `testImpact`, node-limit truncation.
- `inspect` on namespace `Andirit` returned `no_public_surface` with empty `publicApi`.
- Predecessor ledger limitations L-01..L-07 remain relevant; DEF-OA04 (`repositoryId` discoverability) was
  remediated before this commission, and explicit `repositoryId` was used where needed.

## 8. Existing roadmap commitments and stale claims

`SAR-D11-roadmap-reconciliation.md` records the detailed reconciliation. Key points:

- Existing `ROADMAP.md` architectural laws, decisions, Stage 2.6, Marang/Hongxian boundaries, V2 deferral,
  Milestone 7.5/8/8A/8B, provider/evidence ADR and language roadmap remain authoritative historical context.
- `docs/agent-code-intelligence-roadmap.md` and `docs/languages/improvement-backlog.md` candidate IDs are imported;
  six duplicate labels are mapped as aliases (DEC-09).
- The CI-1A residual-risk register uses labels `DF-1..DF-8` that collide with agent-roadmap `DF-1` (data flow);
  this record cites the former as `CI1A-DF-*`.
- Stale claims outside the authorized edit scope are recorded for correction, not edited: notably
  `competitive-differentiation.md` "no MCP surface exists today" / preview.9 baseline; README preview.10; version
  skew on `Andirit.Mcp.Abstractions`; ROADMAP summary phrases that predate later accepted states (for example
  "Milestone 7.5 complete ... `0.2.0-preview.5`" remains historical baseline context, not current package state).

## 9. What this baseline does not claim

- No fresh build/test result; no verification that committed source compiles or tests pass in this session.
- No comparative claim that other tools lack any capability.
- No claim that a roadmap/backlog item is feasible, scheduled, authorized or delivered.
- No claim that the MCP server's `Stale` state is fixed by this commission.
