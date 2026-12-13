# D-CI21 — Operational limitations and documentation reconciliation

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13

## Documented standing limitations (consolidated in canonical guidance)

| Limitation | State after integration | Where documented |
|---|---|---|
| Incomplete analysis and freshness classification | P-CC01 Option A live: real C# scopes holding package references reconcile `Stale` with the explicit incomplete-analysis detail while queries remain served; never falsely `Current` | AGENTS.md discipline 1 (`Stale`/`Uninitialized`/`Degraded` ⇒ refresh) + operational guide §11; rationale in D-CI08 |
| Implicit repository selection | An omitted `repositoryId` still selects the first registered repository (minimum-graph behavior); discipline is to supply it explicitly; structured ambiguity contract = future roadmap | AGENTS.md discipline 5; operational guide; D-CI19 check 3 |
| Unavailable authoritative file counts | `indexedFiles` remains `null` (owner-ratified §4.4); no store-wide/estimated/fabricated substitutes | D-CI19 check 5; operational guide |
| Installed-server lifecycle / file locks | Running a server from **live build outputs** holds file handles and prevents rebuilding — terminate/disconnect before rebuilding; the qualified installed tool does not hold build-output locks | AGENTS.md discipline 10; guide; D-CI17 §lifecycle |
| Unpublished MCP package status | `Andirit.Mcp.Server`/`Andirit.Mcp.*` absent from public feeds; qualified unpublished local-feed tool; publication authorization withheld | guide §1 tool-package route; D-CI16 |
| Platform qualification boundaries | Installed-tool qualification: Windows x64 (native) + Linux WSL2 x64; hosted Ubuntu runs the full source qualification. osx/linux-arm native installed-payload not qualified | guide §1 + §11; D-CI18 |
| `shutdown` protocol tool not implemented | Recorded limitation (predecessor ratification decision 4); transport completeness is future roadmap | operational guide (pre-existing); D-CI06 |
| Search matches identifier names, not source string literals | Recorded contract boundary (D-CI19 obs.1); literal text queries return empty rather than literal matches | D-CI19; roadmap CONTRACT-ASSURANCE-01 |
| Whole-root indexing non-convergent | Scope repositories (`src`, `tests`); re-confirmed operationally during requalification | AGENTS.md; guide |
| Unrecovered predecessor governance requirements | Verbatim G-OA/D-OA/18-question text unrecoverable; historical governance qualification retained | D-CI05; D-CI24 |
| Historical worktrees awaiting safe retirement | 12 entries inventoried; owner-authorized retirement register; none removed | D-CI03; D-CI24 |

## Documentation reconciliation performed (Phase I)

| File | Narrow correction | Authorization |
|---|---|---|
| `AGENTS.md` §1 "How to enable it" | Presents both routes (build-output DLL and qualified unpublished tool package `andirit-mcp`) and states the package is not on any public feed; scoping/disciplines unchanged | charter §15 "narrow documentation corrections"; §13 |
| `docs/mcp-operational-guide.md` §1 | Added "Tool-package route (canonical, unpublished)": `dotnet pack` → local feed → `dotnet tool install --tool-path` → `andirit-mcp`; states qualified platforms (Windows x64, WSL2), and that publication/releases/tagging are not established | same |
| `opencode.json` | Left unchanged: it points at the local build-output DLL for THIS repository's agents, which remains a supported route; the tool route is additive (not silently replacing machine-local config beyond the documented boundary) | decision-6 reconciliation (D-CI06) |
| Registry (`capability-registry.json`) | DEV-01 wording reconciled to the measured distribution state (commit `d1ee95b`, D-CI11) | §4.5 authorization |

No competing policy documents were created; the standing guidance lives in `AGENTS.md` +
`docs/mcp-operational-guide.md` + `docs/agent-guidance.md`, with these corrections cross-
referenced to the commission evidence package.