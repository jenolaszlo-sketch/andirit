# D-CI17 — Windows installed-tool qualification

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Package:** `Andirit.Mcp.Server 0.2.0-preview.9` (SHA-256 `c3098952…5df`) from canonical
`fbd9e06`; **platform:** Windows x64, executed natively (not WSL2/CI) from an isolated tool
directory.

## Isolation

- Install: `dotnet tool install --tool-path D:\projects\Andirit\scratch-cc\canonical-tool-install
  --add-source <local feed> --version 0.2.0-preview.9 Andirit.Mcp.Server` → "successfully
  installed"; shim `andirit-mcp.exe` present.
- No developer-machine paths, no project build-output directories, no source-checkout
  dependency in the run (fixture lives in a scratch directory; env-var configuration only).
- **Fixture-integrity preflight (charter §11.3):** the fixture is written byte-exactly
  (`[IO.File].WriteAllText`, UTF-8 no BOM) and verified before use (111 bytes, contains
  `public sealed class Greeter`, no `Greete{` corruption). Preflight PASSED — this prevents
  recurrence of the predecessor's corrupted-fixture false alarm.

## Results

| Check | Result |
|---|---|
| Tool installation | PASS (version 0.2.0-preview.9) |
| Shim handshake (`initialize`) | PASS — `serverInfo.name = "andirit-mcp"`, version `0.2.0-preview.9` |
| Clean-room probe against the **installed payload** | **ALL CHECKS PASSED** (exit 0): artifact version, initialize, `tools/list` all seven tools (explore, impact, navigate, search, inspect, status, refresh), status lists repository (`Current`), explore finds `Demo.Tool.Greeter` with declarations, refresh returns publicationId, search finds the symbol, **stdout carries only protocol JSON** (noise=0), exits cleanly on stdin EOF |
| Invalid configuration diagnostics | PASS — (a) **no repositories configured**: `status` → `{"totalRepositories":0}` and stderr warning "No repositories are configured. Set McpServer:Repositories …"; (b) **nonexistent location**: registered with `freshness.state = "Uninitialized"`, `lastObservation: null` (distinguishable from genuine empty / from Current) |

## Transport integrity (charter §11.4)

Verified through the installed payload over stdio: protocol traffic on stdout only, diagnostics
on stderr only (clean-room stdout-purity check PASS; stderr diagnostics captured separately
for the invalid-config cases). Transport behavior was NOT qualified through direct method
invocation.

## Lifecycle notes (charter §11.3 lifecycle / reopen)

- The shipped stdio server uses the **in-memory store**: a restart re-indexes (documented
  limitation). Durable graph reopen (LatticeDb) is qualified at the store layer by
  `Store_RestoresAnalysisCompletenessAcrossReopen` and the CC-W07 restoration witness — the
  hosted stdio server does not wire persistent storage in this baseline.
- The qualification used the qualified installed payload for every session; the stale
  build-output server process noted at admission (PID 21208) was terminated before build
  activity; no server from build outputs was used in any qualification result.