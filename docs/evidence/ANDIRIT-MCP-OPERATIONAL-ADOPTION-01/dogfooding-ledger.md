# D-OA14 — Self-dogfooding investigation ledger

**Commission:** ANDIRIT-MCP-OPERATIONAL-ADOPTION-01
**Method:** the live server over stdio, repositories `andirit-src`
(`D:\projects\Andirit\src`) and `andirit-tests`
(`D:\projects\Andirit\tests`), both reporting `Current` before investigation.
An independent raw JSON-RPC client (no shared server code) drove every call.
**Not agent-level adoption:** no compatible coding agent was configured during
this commission, so this ledger is protocol-level dogfooding. See D-OA15.

## Summary

| Investigation | Graph materially assisted? | Principal tool behaviour |
| --- | --- | --- |
| DF-01 entry point + tool registration | **Yes** | `search` located `McpServerHost`, `CreateMcpServer()` and `McpServerHost` members with qualified names; `explore` returned declarationCount=1, callerCount=1, implementationCount=1 |
| DF-02 interface implementations and consumers | Partially | `search` located `ICodeGraphPlugin` and `CodeGraphPluginRegistry` constructors; `navigate` from the interface **returned no edges** (see L-02) |
| DF-03 refresh request path | Partially | `explore` on `RefreshCoordinator` gave declaration/caller counts; the call path still required source reading |
| DF-04 impact of an interface change | **Yes** | `impact` on `ISemanticService` returned `SemanticService` and the `McpServerHost` constructor as `directlyAffected` with `PotentiallyBreaking` severity |
| DF-05 provider abstraction and implementations | Partially | `search` found the abstraction; `inspect` returned `no_public_surface` (see L-03) |
| DF-06 extraction/storage/query dependencies | Partially | `navigate` from `CodeIndexingService` returned the node only (see L-02) |
| DF-07 security-sensitive boundary | Partially | `explore` on `CodeGraphSource` returned `referenceCount=0, callerCount=0`, an honest signal that DI-mediated consumption is invisible to the graph; the boundary itself was then read from source |
| DF-08 test coverage relationships | Partially | `explore` with `includeReferences`/`includeCallers` returned the symbol and counts; concrete test relations required source inspection |
| DF-09 maintenance target | **Yes** | `search` found `InterfaceImpactQueryV1` and its `Associate` member |
| DF-10 refresh observation | **Yes** | `status` reported both repositories `Current` with generations and last-observation timestamps; a controlled change was then made outside the indexed scope and the lifecycle verified through the tool-level tests instead |

## Incorrect, incomplete or misleading results

- **L-01 — `inspect` returns an empty public surface.** For `Andirit`,
  `Andirit.Mcp.Server.Host` and `Andirit.InterfaceImpactQueryV1`, `inspect`
  returned `namespaces: []`, `types: []`, `members: []` with
  `truncationReason: "no_public_surface"`. The response is honest (it does not
  fabricate a surface) but provides no value for C# project files; the
  `GetPublicSurfaceAsync` runtime surface is project-scoped and the MCP layer
  does not yet translate a namespace target into a project path.
- **L-02 — `navigate` on a type returns no edges.** Traversal from a *type*
  node returns the node with an empty edge set; resolved edges exist between
  callables and members. Agents must navigate from members, not types. The
  tool description does not state this.
- **L-03 — `indexedFiles` is always null.** `status` reports
  `indexedFiles: null`, `indexSizeBytes: null` because the semantic service
  hardcodes `IndexedFiles = 0` ("not available in CodeGraphPublication"). A
  consumer cannot tell a large index from an empty one without `search`.

## Fallback mechanisms required

Conventional source inspection was required for: exact implementation bodies
(DF-03, DF-07, DF-08), interface-implementation discovery (DF-02), public API
surface (DF-05, DF-09), and any answer depending on `implements`/`inherits`
edges between types rather than callables.

## Preliminary usefulness assessment (D-OA16)

- **Highest value:** `search` (qualified-name discovery) and `impact`
  (change-radius with severities) answered real questions in one call.
- **Insufficient output:** `inspect` (empty surfaces), `navigate` on types
  (no edges), `status` (`indexedFiles` null).
- **Excessive output:** none observed — responses were bounded and truncation
  was reported.
- **Missing graph relationships:** interface→implementation and
  type→member traversal for C# types; DI-mediated consumption.
- **No productivity claim is made** from this preliminary exercise; the formal
  controlled study remains a separately authorized activity (D-OA21).