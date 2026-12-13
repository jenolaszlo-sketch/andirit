# D-CI08 — Accepted defect remediation reconciliation

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13

Each accepted defect was reconciled against its actual implementation in the candidate tree
(`1ce271d`) and its qualifying witness.

| Defect | Implementation site (verified in candidate) | Qualifying witness | Witness status on candidate |
|---|---|---|---|
| DEF-OA01 — language plugin registration | `src/Andirit.Mcp.Server/AndiritHostFactory.cs` (all five language frontends registered in one auditable place) | `tests/Andirit.Mcp.Integration.Tests/HostConfigurationWitnesses.cs::DEF_OA01_ProductionHostIndexesEverySupportedLanguage` | PASS (17/17 suite, run in this commission's candidate verification) |
| DEF-OA02 — configuration availability + startup diagnostics | `Program.cs` / `McpServerHost.cs` / `appsettings.json` | `ConfigurationWitnesses.cs` (shipped appsettings reaches build output; no absolute path) | PASS |
| DEF-OA03 — developer-specific configuration / unintended path indexing | same set | same witnesses (schema/content assertions) | PASS |
| DEF-OA04 — `repositoryId` advertisement | `src/Andirit.Mcp.Abstractions/Tools/ToolDefinitions.cs` | `tests/Andirit.Mcp.Transport.Tests/SchemaScopeWitnesses.cs` (98 lines) | PASS (in hosted `test` checks on `1ce271d`) |
| DEF-H03-E — false-current on incomplete analysis | `CodeFreshness.cs` (`IncompleteAnalysis`, `CodeAnalysisCompleteness`), `CodeGraphStoreModels.cs` (`AnalysisComplete`/`AnalysisWarningCodes`), `CodeIndexingLifecycle.cs` (`CreateState`/`CheckFreshnessAsync`), `RefreshCoordinator.cs`/`RefreshSnapshot.cs` (terminal branch) | `FreshnessAnalysisCompletenessWitnesses.cs` CC-W01..W10 | 10/10 PASS (re-executed on the candidate in this commission) |

## Controlled-defect-reintroduction evidence (predecessor, preserved)

The canonical-closure commission executed the reintroduction twice (initial and final code):
reverting `CreateState`'s limiting-code propagation (`analysisComplete: warningCodes.Length == 0`
→ `true`) failed CC-W01, CC-W02, CC-W03, CC-W06, CC-W07 with the semantic reason
("incomplete analysis certified Current"); restored → 10/10. Evidence:
`ANDIRIT-MCP-CANONICAL-CLOSURE-01/package/D-CC05_CORE_FRESHNESS_CORRECTION.md` (manifest-sealed),
script `scratch-cc/reintroduce-cc.ps1` (untracked, referenced by identity).

Per charter §8.2 the reintroduction is NOT re-executed against the integration candidate —
the historical negative control stands; the positive witnesses were re-executed instead.

## P-CC01 — owner ratification honored (Option A)

The completeness condition is NOT weakened anywhere in the candidate:
`CodeAnalysisCompleteness.LimitsAnalysis` token set unchanged
(`incomplete`, `unsupported`, `undecodable`, `parse-error`, `unavailable`, `fallback`);
`CreateState` still marks `analysisComplete=false` when any limiting code is present; the
coordinator still refuses `Current` on `IncompleteAnalysis`. Measured consequence (real C#
scopes with `PackageReference`s reconcile Stale while queries serve) is documented as a
standing limitation (D-CI21), with the future Option C architecture recorded — NOT
implemented (charter §4.2).
