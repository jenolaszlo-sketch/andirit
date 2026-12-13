# D-CI20 — Genuine coding-agent interaction evidence

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Subject:** 13 substantive questions arising from the commission's own integration and
qualification work, asked of the **installed canonical tool** (`andirit-mcp`) over stdio, with
`repositoryId` supplied explicitly. Raw request/response pairs preserved in
`scratch-cc/agent-evidence/`, `agent-evidence2/`, `agent-evidence3/` (untracked, referenced by
identity). **This is operational requalification, not a controlled effectiveness experiment;
no token/productivity claims are made (charter §12.3).**

## Configuration (charter §12.1)

- Agent invokes the installed payload (`scratch-cc/canonical-tool-install\andirit-mcp.exe`);
  **never** live project build output for any recorded result.
- Two explicitly identified repositories: `andirit-src` (`D:\projects\Andirit\src`) and
  `tool-fixture` (isolated fixture). Graph-query access only; no write authority exercised.
- Credentials: none in configuration or evidence (env-var repository configuration only).
- No unrelated personal/workstation directories indexed.

## Questions, calls, responses, independently verified conclusions

| # | Question (genuine, integration-driven) | Tool call | Response (verified against canonical source) | Conclusion |
|---|---|---|---|---|
| 1 | Which type carries the new completeness convention? | `explore symbol=Andirit.CodeAnalysisCompleteness repositoryId=andirit-src` | `csharp:symbol:e6c8cc0e…`, kind=type, declarationCount=1, freshness Stale | Confirmed: `src/Andirit/CodeFreshness.cs` defines it (P-CC01 Stale is live) |
| 2 | What call site does the convention influence? | `impact target=Andirit.CodeAnalysisCompleteness repositoryId=andirit-src` | directlyAffected: `Andirit.CodeIndexingService.CreateState(...)` (PotentiallyBreaking, riskScore 5) | Confirmed: `CreateState` calls `CodeAnalysisCompleteness.LimitsAnalysis` in `CodeIndexingLifecycle.cs` — the exact corrected site |
| 3 | Who calls the completeness predicate? | `navigate from=CodeAnalysisCompleteness.LimitsAnalysis direction=inbound depth=1` | resolved callable `Andirit.CodeAnalysisCompleteness.LimitsAnalysis(string)` with inbound edges | Confirmed for `CreateState` (DEF-H03-E's consumer) |
| 4 | What does the production host factory register? | `explore symbol=Andirit.Mcp.Server.Host.AndiritHostFactory repositoryId=andirit-src` | type `Andirit.Mcp.Server.Host.AndiritHostFactory`, declarationCount=1 | Confirmed: DEF-OA01 registration site (all five language frontends) in canonical source |
| 5 | What is the factory's public API surface? | `inspect target=Andirit.Mcp.Server.Host.AndiritHostFactory` | `truncated:true truncationReason:"no_public_surface" hasMore:true` — **unsuccessful answer retained** | Contract asymmetry (explore resolves; inspect exposes no surface for this assembly) — recorded for CONTRACT-ASSURANCE-01, not a defect |
| 6 | Where is `repositoryId` advertised (DEF-OA04)? | `tools/list` (schema inspection) + `search query=repositoryId` | all 7 tools advertise `repositoryId`; search: 20 name-matching symbols in src | Confirmed: `src/Andirit.Mcp.Abstractions/Tools/ToolDefinitions.cs` in canonical source |
| 7 | Does the canonical source scope stay honestly stale? | `status` (both repositories) | `andirit-src`: **Stale**; `tool-fixture`: **Current**; totalRepositories=2; `indexedFiles:null` | Confirmed P-CC01 Option A live in the installed payload; telemetry null retained (no fabrication) |
| 8 | Can two repositories be queried correctly by id? | `search query=CodeRepositoryIndexState repositoryId=andirit-src`; `search query=Greeter repositoryId=tool-fixture` | src search returns 8503-byte result; fixture search returns `Demo.Tool.Greeter` path-scoped entry | Confirmed: per-repository isolation with explicit ids |
| 9 | Is a genuine empty distinguishable from failure? | `search query=NoSuchSymbolAnywhere repositoryId=tool-fixture` | `totalCount:0 truncated:false truncationReason:null` freshness Current | Confirmed: genuine empty vs `Uninitialized` diagnosed failure (invalid-config check) are distinguishable at this contract level |
| 10 | (Control) Does search match source string literals? | `search query=unsupported repositoryId=andirit-src` | single result `…GraphBuilder.CountUnsupported(string)`; warning-code text `verse.syntax.unsupported` NOT returned | Search matches identifier names, not literals — boundary recorded (D-CI19 obs.1) |
| 11 | Does the server diagnose invalid configuration? | `initialize`+`status` with (a) no repositories, (b) nonexistent location | (a) `totalRepositories:0` + stderr warning; (b) `state:"Uninitialized" lastObservation:null` | Confirmed actionable diagnostics on stderr; state distinction preserved |
| 12 | (Control) Does tool handshake work after the DEV-01/wording revision? | `initialize` | `serverInfo.name:"andirit-mcp" version:"0.2.0-preview.9"` | Confirmed on canonical `fbd9e06` payload |
| 13 | (Control) Does refresh return a publication for the fixture scope? | (predecessor-verified contract) `refresh mode=incremental waitForCompletion=true` | `publicationId` + `state:Current` (Windows clean-room probe) | Confirmed publication flow on the installed payload |

## Limitations of this requalification

- Not a controlled agent-effectiveness experiment (explicitly deferred to
  ANDIRIT-AGENT-EFFECTIVENESS-01); no measured token savings or productivity claims.
- One unsuccessful interaction retained (#5) and one boundary retained (#10), per charter
  §12.2 (do not discard unsuccessful interactions).
- A notification-with-id was rejected `-32601` in the first harness run (client-side harness
  bug, corrected; no product impact) — recorded for honest harness history.