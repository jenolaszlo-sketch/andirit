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
  equivalent). Two routes exist: the published .NET tool package
  (`dotnet tool install --global Andirit.Mcp.Server` â†’ `andirit-mcp`, on
  nuget.org since 0.2.0-preview.10), or the locally built
  `src/Andirit.Mcp.Server/bin/Release/net10.0/Andirit.Mcp.Server.dll`. Both
  are stdio-only and reach no network interface.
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

## 5. Repository integrity â€” mandatory agent rules

Established by `ANDIRIT-REPOSITORY-INTEGRITY-01`, whose incident was an agent's
broad `git add -A` committing 2,315 pre-existing owner files to a **public**
repository. The executable controls are in `tools/repo-integrity/` and run from
`.githooks/`; the hosted workflow `.github/workflows/repo-integrity.yml` re-applies
them on every push. The workstation-level instruction files remain authoritative;
nothing here overrides them.

1. **No Git worktrees.** Do not create one. Any pre-existing worktrees are
   protected: never remove, prune, move or re-create them. Do not assume a fixed
   count â€” a concurrent commission may have retired some, and a hard-coded number
   in a rule is wrong the moment the repository changes.
2. **Single active workstream.** Work in the primary checkout. A branch other
   than `main` requires explicit commission authorization.
3. **Owner files are property, never material.** Anything untracked, modified or
   staged that you did not create belongs to the owner. Do not stage, delete,
   move, rename, normalize, relocate or tidy it. `fixtures/` and `scratch-cc/`
   are protected paths; the controls reject any staged change under them.
4. **Stage explicitly, by path.** Never `git add -A`, `git add .`,
   `git commit -a` or any equivalent indiscriminate mechanism. Name every file
   you intend to commit.
5. **Commit admission is mandatory.** Before committing run
   `bash tools/repo-integrity/admit-commit.sh admit --manifest <manifest>`, or
   `admit-staged.sh --default-policy` when no commission manifest is configured.
   A rejection means stop and re-scope; it never means bypass.
6. **Post-commit reconciliation is mandatory.** After committing run
   `admit-commit.sh reconcile`. A successful `git commit` exit code is not
   evidence that the commit contains what you intended.
7. **Outgoing-range verification is mandatory.** Before pushing run
   `admit-publication.sh check`. It examines the whole outgoing range, so an
   earlier commit that added unauthorized content is rejected even when a later
   commit removed it.
8. **Verify publication after the fact.** After pushing run
   `admit-publication.sh verify-remote`. A push exit code is not publication
   evidence.
9. **No unauthorized history rewriting.** Never force-push, never
   `git reset --hard` to escape a mistake, never rewrite published history, and
   never use a temporary Git index to work around repository safeguards. Correct
   a mistake forward in a new commit and disclose it.
10. **Escalate incidents.** If unauthorized content was committed or pushed:
    stop, preserve the working tree exactly as it is, record the facts, and
    report before taking any corrective action. History rewriting, credential
    rotation, visibility and protection changes are owner decisions.
