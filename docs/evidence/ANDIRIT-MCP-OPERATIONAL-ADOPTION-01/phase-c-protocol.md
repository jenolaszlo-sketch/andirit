# D-OA04 / D-OA05 / D-OA06 - MCP capability inventory and protocol qualification

**Commission:** ANDIRIT-MCP-OPERATIONAL-ADOPTION-01  -  **Recorded:** 2026-12-12.

## D-OA04 - MCP capability inventory

Live tool inventory from `tools/list` against the running server, reconciled
against `src/Andirit.Mcp.Abstractions/Tools/ToolDefinitions.cs` and the handler
implementations in `src/Andirit.Mcp.Tools/Handlers/`:

| Tool | Description (server) | Input essentials | Output | Scope and freshness | Error semantics | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| `explore` | Explore a symbol or component and its surrounding context | `Symbol`, `RepositoryId?`, `Depth`=1, `IncludeReferences/Callers/Implementations`, `FreshnessPolicy`, `ResponseBudget`, `Detail` | Symbol, declaration/reference/caller/implementation counts | Repository- and publication-bound | Missing symbol -> error envelope | The workhorse for discovery |
| `impact` | Analyze the impact of a potential change | `Target`, `ChangeType`, `Scope`, `IncludeTests` | Directly/transitively affected entities with severities, breaking changes, test impact, risk score | Publication-bound | Missing `target` -> `missing_parameter` | Highest-value output in dogfooding |
| `navigate` | Navigate semantic relationships | `From`, `Direction`, `Depth`=2, filters | Nodes and edges | Publication-bound | Missing `from` fails closed | Traverses from **members**; a type seed returns the node only |
| `search` | Search symbols, types or patterns | `Query`, `Kind`, `Namespace`, `Limit`=20 | Results plus total count | Publication-bound | Empty is a valid result | Excessive limits clamped |
| `inspect` | Inspect public API surface | `Target`, `IncludePrivate`, `IncludeInherited` | Public API summary and members | Publication-bound | Fails closed | Returns `no_public_surface` for namespace targets; see dogfooding L-01 |
| `status` | Report repository, index and freshness state | `RepositoryId?`, `IncludeFreshness`, `IncludeIndexStats` | Per-repository freshness, generations, timestamps | Any state | Unknown repository -> `not_registered` envelope | `indexedFiles` is null (hardcoded) |
| `refresh` | Trigger a repository refresh | `RepositoryId`, `Mode`, `WaitForCompletion`, `TimeoutSeconds` | Success, publication id, indexed files, duration, freshness | Coordinator-bound | Unregistered repository -> envelope; refresh failure -> `Degraded` | `indexedFiles` reported as 0 |

Resource behaviour: `MaxConcurrentRequests` (default 10) gates tool calls via a
semaphore; `RequestTimeout` defaults to 5 minutes; responses are bounded by the
response budget and report truncation. Authorization boundaries: the stdio
transport has no authentication surface (local child process only); no HTTP
listener is opened by default; no network interface is exposed.

## D-OA05 - Protocol qualification evidence

Executed by an independent raw JSON-RPC client (no shared server code):

| Check | Result |
| --- | --- |
| Initialization and capability negotiation | **PASS** - `protocolVersion` `2024-11-05`, `serverInfo`, `capabilities.tools` returned |
| Tool discovery | **PASS** - exactly the 7 expected tools, each with a description and an object `inputSchema`; no extras |
| Successful invocation of every exposed tool | **PASS** - all 7 invoked and returned content |
| Invalid input handling | **PASS** - missing required symbol fails closed with an error envelope |
| Missing and ambiguous symbol handling | **PASS** - missing symbol returns an error payload; no fabricated results |
| Unavailable graph handling | **PASS** - unknown repository returns `not_registered` |
| Stale graph behaviour | **PASS** - `status` reports the freshness state per repository; `Manual` mode fails closed via the bounded fingerprint verification |
| Refresh behavior | **PASS** - `refresh` returns a run-prefixed publication identity and post-refresh freshness |
| Cancellation and shutdown | **PARTIAL** - the MCP `shutdown` request is not implemented (`-32601`); the server exits on stdin EOF, which is the normal stdio shutdown path. Recorded as a limitation, not a defect |
| Repeated requests within one session | **PASS semantically** - identical requests returned identical content (differing only in the last-observation timestamp) |
| Concurrent requests within the supported model | **PASS** - four concurrent `status` calls all answered |
| Bounded result sizes | **PASS** - an excessive `limit` was clamped rather than rejected |
| Fail-closed unsupported operations | **PASS** - unknown tool returns a tool-not-found envelope |

## D-OA06 - Security and failure-boundary evidence

| Boundary | Behaviour | Evidence |
| --- | --- | --- |
| stdio transport | No listener; local child process only | server logs: "Starting MCP server on stdio transport"; no bind |
| Protocol stream purity | stdout carries protocol JSON only; all logs go to stderr | `Stdout_CarriesOnlyProtocolJson` regression test (10/10 transport suite) |
| No mutant activation in production builds | Production server ignores Stryker env vars | `MH_NC_01`/`MH_NC_02` (mutation-harness controls) |
| No orphan server processes after dispose | PID-scoped check | `MH_NC_04` |
| Source admission | Only streams opened by the repository provider | `CodeGraphSource` explored (DF-07); DI-mediated consumption is invisible to the graph and was verified from source |
| Repository isolation | Per-repository registration; cross-repository confusion refused | `IntegrationTests` multi-repository cases |
| Freshness fail-closed | Unverifiable or changed sources report `Stale`, never `Current` | `SemanticService` verification path; freshness adversarial suite (13 witnesses) |