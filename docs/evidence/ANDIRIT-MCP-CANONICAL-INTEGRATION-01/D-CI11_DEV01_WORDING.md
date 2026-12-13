# D-CI11 — Registry and DEV-01 wording reconciliation

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Gate:** G-CI09 — **Authorization boundary:** charter §4.5 (narrow registry correction;
six distinctions; no implication of public MCP package availability or general production
qualification).

## The proposed wording (recovered)

The predecessor's amendment (commit `28737da` on the candidate, part of PR #16) reads:

> "Andirit ships an MCP server in canonical source (src/Andirit.Mcp.Server): seven tools over
> raw JSON-RPC stdio, executably qualified by the in-repository suites. Local framework-
> dependent distribution is qualified; public NuGet distribution is not established."

## Verification against the six required distinctions

| Distinction | In the proposed wording | Verdict |
|---|---|---|
| Implementation availability | "ships an MCP server in canonical source (src/Andirit.Mcp.Server): seven tools over raw JSON-RPC stdio" | ✅ accurate |
| Operational demonstration | "executably qualified by the in-repository suites" (demonstration detail lives in the referenced evidence, not overclaimed) | ✅ accurate |
| Canonical integration | "in canonical source" (accurate both pre- and post-integration) | ✅ accurate |
| Package qualification | "Local framework-dependent distribution is qualified" — **STALE**: predates the tool packaging; the measured state is a qualified unpublished .NET tool package (`andirit-mcp`, Windows + Linux installed-payload qualification) | ⚠️ corrected |
| Public distribution | "public NuGet distribution is not established" | ✅ accurate (and admission verified `Andirit.Mcp.Server` absent from nuget.org) |
| Production readiness | not claimed anywhere | ✅ accurate; made explicit in the correction |

**Excess check:** the proposed wording makes no public-availability or production claim, so it
did NOT exceed the authorization; no wording had to be withheld as an outstanding owner
decision. It was, however, materially stale on the distribution clause — a within-boundary
correction was applied rather than silently accepted.

## Applied correction (commit `d1ee95b`, on the integrated candidate)

> "…Local distribution is qualified as an unpublished .NET tool package (command
> andirit-mcp) whose installed payload passed Windows and Linux qualification; public NuGet
> distribution is not established and production qualification is not established."

- All six distinctions now explicitly represented; the production-readiness non-claim is
  stated outright.
- Registry tooling after the edit: `validate` 0 errors, `generate --check` 0 drift,
  `controls` 29/29. Derived documentation did not drift (the scope sentence is not inside a
  generated region).
- The evidence record `ev.mcp-qual-01` (limitations: "public package distribution is not
  established"; "non-C# languages are structural only over MCP") remains accurate and was
  left untouched.
- Hosted CI re-ran green on `d1ee95b` (the wording commit) — all six required checks SUCCESS.
