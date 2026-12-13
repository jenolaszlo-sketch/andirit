# D-CI10 — Semantic witness qualification report

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Candidate revision:** `d1ee95b8b0f11e1413aa151ded86f6960c684bd2`

## Positive witnesses re-executed on the candidate

| Witness family | Location | Result on candidate |
|---|---|---|
| CC-W01..CC-W10 (analysis completeness: false-current prevention, last-usable-graph retention, terminal incomplete handling, persisted restoration, cross-consumer agreement, stale-vs-incomplete distinction, anti-vacuous control) | `tests/Andirit.Refresh.Tests/FreshnessAnalysisCompletenessWitnesses.cs` | **10/10 PASS** (re-executed; 538 ms) |
| DEF-OA01 (production host registers every supported language) | `tests/Andirit.Mcp.Integration.Tests/HostConfigurationWitnesses.cs` | **PASS** (17/17 suite) |
| DEF-OA02/03 (configuration availability; no unintended indexing) | `tests/Andirit.Mcp.Integration.Tests/ConfigurationWitnesses.cs` | **PASS** |
| DEF-OA04 (`repositoryId` advertised in query-tool schemas) | `tests/Andirit.Mcp.Transport.Tests/SchemaScopeWitnesses.cs` | **PASS** (13/13 Transport suite; also green in hosted checks on `d1ee95b`) |
| Durable reopen (DEF-H03-E restoration across LatticeDb reopen) | `tests/Andirit.LatticeDb.Tests/LatticeCodeGraphStoreTests.cs::Store_RestoresAnalysisCompletenessAcrossReopen` | **PASS** (LatticeDb 132/132) |
| MCP compensating coverage gate (defense-in-depth) | `tests/Andirit.Mcp.SemanticAssurance.Tests` | **33/33 PASS** |

Full-suite population: 1,338/0 (D-CI09) — every witness family above passed inside it.

## Reconciliation with sealed predecessor evidence

- CC-W01..W10 identities and outcomes match
  `ANDIRIT-MCP-CANONICAL-CLOSURE-01/package/D-CC05_CORE_FRESHNESS_CORRECTION.md` (manifest-sealed):
  same ten witnesses, same semantic reasons, same fixture grammar facts.
- The two corrected Verse fixtures inside pre-existing witnesses are documented in-file and in
  D-CC05/D-CI08; they correct provider-unsupported fixture syntax, not assertions about product
  behavior.

## Negative controls (charter §8.2)

- The predecessor's controlled defect reintroduction (5 witnesses fail / 10-10 restored,
  executed twice) is **preserved as historical evidence** and was NOT re-executed against the
  integration candidate or canonical branch — re-introducing known defects into the candidate
  is prohibited by charter §8.2.
- Standing negative-control suites remain green on the candidate:
  `Andirit.Mcp.NegativeControls` 16/16, `Andirit.Mcp.FreshnessAdversarial.Tests` 13/13,
  `Andirit.Mcp.IsolationAdversarial.Tests` 13/13, `Andirit.Mcp.Security.Tests` 16/16.
- No new negative controls were required: no new defense boundary was introduced by this
  integration (the integration adds no product code beyond the already-witnessed candidate).
