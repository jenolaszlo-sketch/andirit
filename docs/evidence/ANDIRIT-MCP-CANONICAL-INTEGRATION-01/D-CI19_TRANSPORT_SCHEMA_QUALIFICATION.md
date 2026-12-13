# D-CI19 — MCP transport and advertised-schema qualification

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Subject:** the **installed canonical payload** (`andirit-mcp` 0.2.0-preview.9 from
`Andirit.Mcp.Server`), exercised as a real MCP client over stdio (never via direct method
invocation for transport conclusions — charter §11.4/§12.3).

## Transport integrity (stdio)

| Check | Evidence | Result |
|---|---|---|
| Protocol traffic on stdout only; diagnostics on stderr only | clean-room probe stdout-purity check PASS (noise=0) across full sessions including initialize/tools-list/status/explore/refresh/search; stderr captured separately and inspected | PASS |
| `initialize` handshake returns `serverInfo.name = "andirit-mcp"`, version `0.2.0-preview.9` | shim + installed-payload sessions (Windows; WSL2) | PASS |
| Graceful termination on stdin EOF | probe `exits cleanly on stdin EOF` PASS; interactive sessions exit after close | PASS |
| Server startup banner + transport init on WSL2 (`Starting Andirit MCP Server…`) | Linux qualification stderr | PASS |
| Diagnostics for invalid configuration | (a) no config: `status` → `totalRepositories:0` + stderr warning naming `McpServer:Repositories`; (b) nonexistent location: `state:"Uninitialized"`, `lastObservation:null` | PASS |

## Advertised-schema qualification (independent inspection, charter §12.3)

| # | Requirement | Evidence | Result |
|---|---|---|---|
| 1 | Explicit repository selection available in advertised relevant tool schemas | `tools/list` parsed from a live session: **all seven tools** (explore, impact, navigate, search, inspect, status, refresh) advertise `repositoryId` in their input schemas (DEF-OA04 preserved on canonical) | PASS |
| 2 | Two distinct registered repositories can be queried correctly | single server configured with `andirit-src` + `tool-fixture`: `status` returns both (totalRepositories=2); `search` with explicit `repositoryId` returns the correct per-repo result for each | PASS |
| 3 | Implicit repository-selection behavior honestly documented | `docs/mcp-operational-guide.md` + AGENTS.md discipline: supply `repositoryId` explicitly; the first-repository default remains a documented limitation (D-CI21); future structured ambiguity contract recorded (D-CI23) | PASS (documentation), limitation retained |
| 4 | Incomplete analysis not falsely represented as current | live `status`: canonical `src` scope → **Stale** (DEF-H03-E + P-CC01 Option A live in the installed payload) while the complete fixture scope → **Current** | PASS |
| 5 | Unavailable telemetry remains unavailable | live `status`: `indexedFiles: null`, `indexSizeBytes: null`, `lastIndexed: null` on both repositories — no store-wide/estimated/fabricated substitutes | PASS |
| 6 | Genuine empty distinguishable from diagnosed registration/index failure | genuine empty (`NoSuchSymbolAnywhere` on a Current repo → `totalCount:0, truncated:false, truncationReason:null`) vs diagnosed failure (Uninitialized + null lastObservation) vs no-config warning | PASS (to the extent the current contract supports) |

## Discovered contract observations (not defects — recorded for CONTRACT-ASSURANCE-01)

1. `search` matches identifier/qualified-name **names**, not string literals: querying the
   warning-code text `unsupported` returns only `…GraphBuilder.CountUnsupported(string)` —
   source string literals such as `verse.syntax.unsupported` are not discoverable via this
   contract (the tool surfaces graph identifiers, not literal-text search).
2. `inspect` on `Andirit.Mcp.Server.Host.AndiritHostFactory` returns `truncated:true` with
   `truncationReason:"no_public_surface"` and `hasMore:true`, while `explore` resolves the
   same type with `declarationCount:1` — the two tools' contracts are asymmetric for
   non-`Andirit.*`-assembly public surfaces; outcome retained honestly (charter §12.2).
3. Tool parameter names differ per tool (`target` for impact/inspect, `from` for navigate,
   `symbol` for explore) — discoverable from the advertised schemas, which is the intended
   discovery path (an uninspected call fails with an actionable `missing_parameter` error,
   which the server reports cleanly).
4. A JSON-RPC notification sent **with** an `id` field is rejected with `-32601` and the
   session remains healthy — correct strict behavior; recorded as a client-side lesson.