# D-OA15 / D-OA17 - Coding-agent integration and self-dogfooding record

**Commission:** ANDIRIT-MCP-OPERATIONAL-ADOPTION-01
**Recorded:** 2026-12-12
**Deliverables:** D-OA15 (agent integration evidence), D-OA17 (repository-local
build and deployment record), D-OA20 (Terminal A disposition evidence)

## 1. Integration performed

Andirit was configured as a real MCP server for the coding agent that executed
this commission, not exercised only through a test harness or a bespoke probe.

| Item | Value |
| --- | --- |
| Coding agent | OpenCode (the agent that performed this commission) |
| Integration mechanism | project configuration `D:\projects\Andirit\opencode.json`, `mcp.servers.andirit`, `type: local` |
| Server artifact | `dotnet D:\projects\Andirit\src\Andirit.Mcp.Server\bin\Release\net10.0\Andirit.Mcp.Server.dll` |
| Transport | MCP stdio (local child process; no listener, no network surface) |
| Repositories registered | `andirit-src` (`D:\projects\Andirit\src`), `andirit-tests` (`D:\projects\Andirit\tests`) |
| Protocol negotiation | legacy revision; `initialize` answered `protocolVersion 2024-11-05`, `serverInfo.name = andirit-mcp` |
| Tools exposed to the agent | 7 (`explore`, `impact`, `navigate`, `search`, `inspect`, `status`, `refresh`) |
| Investigations performed | 11 (A-01..A-11); three changed engineering decisions, one produced a fourth remediation |
| Connection state | connected; `list_mcp_resources` on the server returned an empty resource list (the server exposes tools only) |

Both repositories reported `Current` at `gen:0` before the agent relied on any
answer, which is the freshness-first discipline the guidance file prescribes.

## 2. Investigations performed by the agent, with the answers actually used

Each question below was a real question this commission needed answered. The
tool responses shaped the work that followed.

| # | Question the agent needed answered | Tool used | Answer obtained | How it was used |
| --- | --- | --- | --- | --- |
| A-01 | Are the indexed repositories fresh enough to trust? | `status` | both `Current`, `gen:0`, pendingInvalidations 0; `indexedFiles: null` | Gate for every later answer; `indexedFiles: null` fed limitation L-03 |
| A-02 | Where is the indexed-file statistic produced, so L-03 can be dispositioned? | `search "IndexedFiles"` | `totalCount: 0` | Prompted a source check; see below |
| A-03 | Where is `SemanticService.RefreshAsync` called from? | `navigate` (callers, depth 2) | `symbol_not_found`, no nodes | Established limitation L-02 for member-level navigation |
| A-04 | Is the MCP host actually indexed (sanity check on A-02/A-03)? | `search "McpServerHost"` | 5+ symbols with qualified names, `kind: type` and `callable` | Confirmed the index was live, so A-02/A-03 were tool behaviour, not an empty index |
| A-05 | Are contract record fields searchable? | `search` for `IndexSizeBytes`, `PendingInvalidations`, `IndexedFiles`, `LastObservation` | 0, 0, 0, 1 | Established limitation L-05: positional record parameters are inconsistently indexed |
| A-06 | Are non-source files (configuration) visible to the graph? | `search "appsettings"` / `search "appsettings.json"` / `search "ToolContracts" kind=file` | 0, 0, and `ToolContracts` returned only a `.cs` file | Established limitation L-05 extension: configuration files are not indexed |
| A-07 | What is the blast radius of the empty-repository-list handling this commission introduced? | `impact` on `McpServerHost.RegisterRepositoriesAsync` (transitive, includeTests) | `StartAsync` directly affected, `PotentiallyBreaking`, riskScore 5; `testImpact: []` | Confirmed the remediation is contained to the startup path and that its tests exercise it only through file reads (no call edge), which is why the witnesses read the shipped file directly |
| A-08 | Which symbols does the tool registry wire up? | `search "ToolRegistry"` | registry type plus `GetToolDefinitions`, `GetToolNames`, `GetHandler`, `InitializeHandlers` | Cross-checked the seven advertised tools against the registry during D-OA04 |
| A-09 | Are the two witnesses this commission added actually in the index? | `search "HostConfigurationWitnesses"`, `search "ConfigurationWitnesses"` | 0 results | **Led to DEF-OA04** - see below |
| A-10 | Is the second repository genuinely empty, or are queries being narrowed? | five known test-class searches, unscoped; then the same searches with explicit `repositoryId` | 0 unscoped, resolved when scoped | Proved the repository was healthy and the queries were being truncated |
| A-11 | Does the parameter the handler honours appear in the advertised schema? | `tools/list` (already captured) versus `ToolSchemas.cs` | contracts carry `RepositoryId`; the five query schemas did not publish it; `status`/`refresh` did | Confirmed the root cause and produced the fix |

## 3. A finding that changed the commission's engineering decision

A-02 returned no results for `IndexedFiles`. Two readings were possible: the
symbol is not indexed, or the statistic does not exist. The agent resolved it
against the authoritative source rather than trusting the empty answer:

- `src/Andirit/CodeGraphStoreModels.cs` defines `CodeGraphPublication` with
  `RepositoryId`, `IndexRunId`, `SnapshotIdentity`, `IsConsistentSnapshot` and
  `IndexIdentity` only. **The publication identity carries no unit count.** The
  in-source comment `IndexedFiles not available in CodeGraphPublication` is
  therefore accurate, not a placeholder.
- `src/Andirit/AndiritHealth.cs` exposes `IndexUnitCount`, but
  `InMemoryCodeGraphStore` populates it from `_units.Count`, which is the count
  across **all** repositories in the store. Reporting that value per repository
  would have produced a convincing but wrong number.

**Decision:** the field stays `null` and the limitation is recorded rather than
filled with a misleading value. This is the concrete instance of the guidance
rule "graph results are evidence, not truth", and it is why `status` documents
`indexedFiles` as unavailable.

## 3b. The finding that produced this commission's fourth remediation

A-09 and A-10 are the reason DEF-OA04 exists. The agent searched for the two
regression-witness classes this commission had itself written, received nothing,
and refused to conclude that its own tests were missing. The sequence was:

1. Unscoped searches for five well-known test classes returned zero results,
   while a `src`-side control resolved normally, and `status` reported both
   repositories `Current`.
2. The identical searches issued with an explicit `repositoryId` returned the
   expected symbols, which isolated the fault to query scoping rather than
   indexing.
3. `tools/list` was compared against `ToolSchemas.cs` and `ToolDefinitions.cs`:
   the request contracts carry `RepositoryId`, the handlers honour it (proven by
   (2)), and `status`/`refresh` publish it, but the five query tools did not.

Two things are worth stating plainly about this episode. First, the defect was
**only reachable because a real agent used the tool for a real question** - the
in-process test suites exercise `repositoryId` through the C# contract and never
consult the advertised schema, so they could not see it. Second, the visible
symptom of a correct index plus a silent scope default is identical to the
symptom of an empty index, which is precisely the class of failure the
commission's DEF-OA01 remediation was about.

## 4. What the agent still had to read from source

Honest accounting: the graph did not answer every question, and the commission
was not blocked by that. Source reading was required for:

- the exact body of `CodeGraphPublication` (A-02);
- which surfaces the `impact` analysis cannot see (DI-mediated consumption);
- configuration files, which are not indexed (A-06);
- any answer requiring positional-record-member identity (A-05).

Fallback behaved exactly as the guidance prescribes: no investigation was
blocked, and no answer was fabricated to fill a gap.

## 5. Deployment record (D-OA17)

| Step | Command | Result |
| --- | --- | --- |
| Restore and build | `dotnet build src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj -c Release` | succeeded, 0 warnings, 0 errors |
| Configuration copy | build output contains `appsettings.json` | confirmed (the DEF-OA02 fix) |
| Launch | `dotnet .../Andirit.Mcp.Server.dll` with `ANDIRIT_MCP_*` environment variables | server started, stdio protocol on stdout, logs on stderr |
| Repository registration | env-configured `andirit-src`, `andirit-tests` | both registered and reconciled to `Current` |
| Agent integration | `opencode.json` `mcp.servers.andirit` | connected; 7 tools available to the agent |
| Remote preservation | pushed to `commission/mcp-operational-adoption-01`; PR #15 | required checks `registry-assurance` (windows, ubuntu) green |

No package was published, no release tag was created, and no network listener
was opened at any point.