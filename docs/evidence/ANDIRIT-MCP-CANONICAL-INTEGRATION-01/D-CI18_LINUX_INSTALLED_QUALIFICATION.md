# D-CI18 — Linux installed-tool qualification

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Package:** the same canonical `Andirit.Mcp.Server 0.2.0-preview.9` (SHA-256 `c3098952…5df`)
from `fbd9e06`.
**Environment (charter §11.3 environment distinction):** **WSL2** (Ubuntu 26.04.1 LTS,
Linux 6.6.114.1-microsoft-standard-WSL2, x86-64), .NET SDK 10.0.114 at `/usr/lib/dotnet`
(`dotnet` not on the non-login PATH — exported explicitly). This is **WSL2 execution, NOT
native Linux and not hosted Linux runner qualification**; the hosted `test (ubuntu-latest)`
CI job independently qualifies the same source tree on a hosted Ubuntu runner.

## Isolation and preflight

- Install into an isolated tool path (`/root/canonical-tool-qual`) from the local feed
  (`/mnt/d/...`), fail-open isolated fixture at `/root/canonical-fixture`.
- WSL2 `/tmp` does not survive instance restarts — all state on `/root` (recorded operational
  note).
- **Fixture-integrity preflight:** byte-exact 111-byte fixture written via `printf` and
  verified (`grep -q 'public sealed class Greeter'` + byte count) — PASSED.

## Results — 14/14 PASS

| # | Check | Result |
|---|---|---|
| 1 | fixture-integrity preflight | PASS |
| 2 | `dotnet tool install` from the local feed | PASS (0.2.0-preview.9) |
| 3 | command shim `andirit-mcp` | PASS |
| 4 | initialize (serverInfo present) | PASS |
| 5–7 | `tools/list` exposes all seven tools (explore, impact, navigate, search, inspect, status, refresh) | PASS ×7 |
| 8 | status lists the repository | PASS |
| 9 | complete analysis certified Current | PASS |
| 10 | search finds `Demo.Tool.Greeter` (fresh process, blocking refresh first) | PASS |
| 11 | stderr free of unhandled exceptions | PASS |

Harness notes (recorded; not product findings): client probes must hold stdin open while the
host initializes (an immediately-closed stdin produces a client-side
`McpTransportException: Transport is not connected`); `tools/call` responses embed JSON with
`\u0022` escapes so raw grep patterns must be encoding-agnostic.

## Environment qualification boundaries

- WSL2 x64 Linux installed-payload only; native Linux and hosted-runner installed-payload
  verification belong to a future production qualification commission (roadmap,
  ANDIRIT-MCP-PUBLICATION-01), but the hosted CI `test (ubuntu-latest)` + `pack` jobs run the
  full source qualification on hosted Ubuntu for the same revision.
- Windows x64 and WSL2-x64 installed-tool qualification are both green (D-CI17, D-CI18);
  other RIDs (osx, linux-arm, win-arm64) ship native tree-sitter binaries but were not
  installed-qualified — recorded as a qualification boundary.