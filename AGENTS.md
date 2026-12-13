# Andirit repository guidance

**Commission:** ANDIRIT-MCP-OPERATIONAL-ADOPTION-01 (deliverables D-OA18, D-OA19)
**Scope:** repository-level guidance for coding agents and contributors working
in this repository. The workstation-level instruction files remain authoritative
for workstation, governance and lifecycle rules; nothing here overrides or
duplicates them.

## 1. Andirit is available in this repository

This repository runs Andirit on itself. An agent working here can use the
Andirit MCP server for structural questions about this codebase instead of
grepping.

- **How to enable it:** add the `mcp.servers.andirit` entry from
  `docs/mcp-operational-guide.md` to `opencode.json` (or your agent's
  equivalent). Two routes exist: the locally built
  `src/Andirit.Mcp.Server/bin/Release/net10.0/Andirit.Mcp.Server.dll`, and the
  qualified-but-unpublished .NET tool package (`dotnet tool install` →
  `andirit-mcp`, see the guide's tool-package route; it is not on any public
  feed). Both are stdio-only and reach no network interface.
- **What to index:** register `src` and `tests` as two repositories. Do not
  register the repository root - whole-root indexing does not converge in a
  usable window (see the limitation below).
- **Full reference:** [docs/mcp-operational-guide.md](docs/mcp-operational-guide.md)
- **Full agent guidance:** [docs/agent-guidance.md](docs/agent-guidance.md)

## 2. Required disciplines (summary)

1. **Freshness first.** Check `status` (or `refresh`) after source changes
   before treating any answer as current. `Stale`, `Uninitialized` or
   `Degraded` means read the source or refresh.
2. **Graph results are evidence, not truth.** Verify any material finding
   against the authoritative source before acting on it, especially before
   editing code. Report a wrong or stale graph fact as a finding.
3. **Know the capability boundaries.** C# is the only language with resolved
   call, reference and type-use relationships. TypeScript, JavaScript and Elixir
   are structural; Verse is bounded and experimental. For those languages an
   empty result is never proof that nothing exists.
4. **Seed `navigate` from a qualified type name.** Navigating from a member name
   returns `symbol_not_found`, and navigating from a type returns the node with
   no edges - resolved edges join callables and members, not types.
5. **Pass `repositoryId` explicitly whenever more than one repository is
   registered.** The query tools accept it, but their default is the first
   registered repository - so an unscoped search of `tests` answers from `src`
   and returns a zero result that looks exactly like "does not exist". DEF-OA04
   made the parameter discoverable; it did not remove the default, so the
   discipline stands.
6. **`indexedFiles` is unavailable.** `status` reports `null` for it by design;
   it is not a fault. Use `search` to judge whether an index has content.
7. **Do not spam equivalent queries.** Repeated identical `status`/`search`
   calls in one session are unnecessary; reuse the answer.
8. **Fail open on absence.** If the graph is unavailable or stale and a refresh
   is impractical, fall back to source inspection. Andirit being unavailable
   must never block the task.
9. **Never weaken the graph.** Do not edit source, tests or configuration to
   make a graph answer look correct. Correct the code or record the defect.
10. **Disconnect the server before rebuilding.** While it is connected it holds
    its own build outputs and the rebuild fails with a file-lock error.

## 3. Known limitations of the self-hosted graph

- Whole-repository-root indexing does not reach `Current` in a tested window,
  while `src` and `tests` reconcile in roughly 46 s combined.
- `inspect` returns `no_public_surface` for namespace targets.
- Configuration files (for example `appsettings.json`) are not indexed, so
  configuration questions always require source reading.
- The shipped stdio server uses the in-memory store; a restart re-indexes.

## 4. If you change the MCP server

The three defects remediated under this commission (empty language-plugin
registration, missing configuration copy, machine path in shipped defaults) are
guarded by regression witnesses in
`tests/Andirit.Mcp.Integration.Tests/`:

| File | Guards |
| --- | --- |
| `HostConfigurationWitnesses.cs` | the production host factory registers every supported language and produces a discoverable publication |
| `ConfigurationWitnesses.cs` | the shipped `appsettings.json` reaches the build output and names no absolute path |

Keep them passing, and prove a new witness fails before you fix a new defect.