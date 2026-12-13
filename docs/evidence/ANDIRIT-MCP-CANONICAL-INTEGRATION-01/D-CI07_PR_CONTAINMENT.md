# D-CI07 — PR ancestry and containment analysis

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13

## Method (beyond ancestry)

Ancestry alone is insufficient (charter §7). Established by three independent checks:

1. **Commit ancestry:** `git merge-base --is-ancestor main 1ce271d` → exit 0; merge-base =
   `403fed9` = main itself → the candidate is strictly ahead of main (fast-forward-able, no
   divergence).
2. **Adoption-tip ancestry:** the PR #15 tip `56c8c6b` is a direct ancestor of `1ce271d`
   (merged at `12900a5`, --no-ff, history preserved).
3. **Tree comparison of the PR #15 file set:** `git diff --name-only 403fed9 56c8c6b` (20
   files) ∩ `git diff --name-only 56c8c6b 1ce271d` (18 files) = exactly 2 files; per-file
   diffs of the intersection reviewed (below). All other 18 PR #15 files are byte-identical
   between the adoption tip and the candidate.

## The 2 overlapping files — both authorized, both documented

| File | Change after adoption tip | Classification |
|---|---|---|
| `src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj` | `+PackAsTool=true`, `+ToolCommandName=andirit-mcp`, final newline | Required integration support (distribution configuration, charter-authorized) |
| `tests/Andirit.Mcp.Integration.Tests/HostConfigurationWitnesses.cs` | em-dash → `--` (hosted style analyzer) + Verse fixture corrected to provider-supported grammar with DEF-H03-E explanation comment | Documented fixture correction (DEF-H03-E prerequisite; §8.3 requires exactly this documentation) |

## Containment verdict per accepted scope item

| Scope item | Carrier | Contained |
|---|---|---|
| DEF-OA01 (plugin registration) | `src/Andirit.Mcp.Server/AndiritHostFactory.cs` + `HostConfigurationWitnesses.cs` (PR #15 set, unchanged after tip) | ✅ |
| DEF-OA02 (config availability + startup diagnostics) | `appsettings.json`, `Program.cs`, `McpServerHost.cs`, `ConfigurationWitnesses.cs` (unchanged) | ✅ |
| DEF-OA03 (developer-specific config removal) | same set (unchanged) | ✅ |
| DEF-OA04 (`repositoryId` advertisement) | `ToolDefinitions.cs` + `SchemaScopeWitnesses.cs` (unchanged) | ✅ |
| DEF-H03-E (freshness correction) | `CodeFreshness.cs`, `CodeGraphStoreModels.cs`, `CodeIndexingLifecycle.cs`, `RefreshCoordinator.cs`, `RefreshSnapshot.cs` + 3 test files (candidate commits) | ✅ |
| Operational documentation | `docs/mcp-operational-guide.md`, `docs/agent-guidance.md`, `AGENTS.md`, `opencode.json` (unchanged) | ✅ |
| Registry truth correction | `docs/languages/*`, `README.md` (candidate commits) | ✅ |
| Distribution configuration | csproj (above) | ✅ |
| Regression witnesses | Integration/Transport/Refresh witness files (both sets) | ✅ |
| Evidence + provenance | `docs/evidence/ANDIRIT-MCP-OPERATIONAL-ADOPTION-01/*` (unchanged, manifest-verified) | ✅ |

**Verdict: PR #16 (head `1ce271d`) contains all accepted PR #15 engineering scope. No PR #15
change was reverted or weakened. No unauthorized unrelated product change detected** — the
remaining candidate files (core freshness + tests + registry docs) are all within the
canonical-closure commission's authorized scope (classified: accepted predecessor scope =
adoption set; required integration support = csproj; documentation/governance = registry +
evidence; qualification infrastructure = witnesses).
