# Andirit MCP - operational guide

**Commission:** ANDIRIT-MCP-OPERATIONAL-HOTFIX-RELEASE-01 (closure)
**Baseline:** `c730c83d64b512963652968de9a35a31627c2b69` - `.NET 10` - published package
`Andirit.Mcp.Server 0.2.0-preview.12` on nuget.org

This guide is sufficient for an engineer to build, launch, configure and
troubleshoot the Andirit MCP server against a local repository.

## 1. Quick start

```powershell
# from the repository root (<path-to>/Andirit)
dotnet build src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj -c Release
```

Launch the server over stdio (config via environment variables shown for
PowerShell; the server reads stdout as the protocol stream and writes logs to
stderr only):

```powershell
$env:ANDIRIT_MCP_McpServer__Repositories__0__Location = "<path-to>/Andirit/src"
$env:ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId = "andirit-src"
dotnet src/Andirit.Mcp.Server/bin/Release/net10.0/Andirit.Mcp.Server.dll
```

Recommended scoping for this repository: register `src` and `tests` as two
repositories rather than the repository root (see section 11 Limitations).

### Tool-package route (published)

The server ships as a .NET tool package, `Andirit.Mcp.Server`, which installs the command
`andirit-mcp`. It is **published on nuget.org** (current public version `0.2.0-preview.12`):

```powershell
# install (latest)
dotnet tool install --global Andirit.Mcp.Server
# install version-pinned
dotnet tool install --global Andirit.Mcp.Server --version 0.2.0-preview.12
# upgrade / uninstall
dotnet tool update --global Andirit.Mcp.Server
dotnet tool uninstall --global Andirit.Mcp.Server
andirit-mcp
```

Linux/macOS: the same commands (`dotnet tool install --global Andirit.Mcp.Server`); the
installed command is `~/.dotnet/tools/andirit-mcp` (ensure `~/.dotnet/tools` is on `PATH`).
Point client `command` entries at the installed `andirit-mcp` executable. The published
payload was qualified by real installation from nuget.org on Windows x64 and Linux (WSL2 x64)
at this version.

Troubleshooting: startup diagnostics go to stderr; stdout is protocol-only. If no repositories
are configured the server logs `No repositories are configured …` on stderr and `status`
returns an empty list. A configured location that does not exist reports `Uninitialized`.
Running a server from `bin/Release` build outputs holds file locks — prefer the tool route, or
disconnect the server before rebuilding.

## 2. Client configuration

### OpenCode

OpenCode V2 reads local MCP servers from `mcp.servers` in the global
`~/.config/opencode/opencode.json` or a project `opencode.json(c)`. Add the
installed tool as a local server, preserving all unrelated settings:

```jsonc
{
  "$schema": "https://opencode.ai/config.json",
  "mcp": {
    "servers": {
      "andirit": {
        "type": "local",
        "command": ["andirit-mcp"],
        "protocol": "legacy",
        "codemode": true
      }
    }
  }
}
```

`andirit-mcp` must resolve on `PATH` (normally `~/.dotnet/tools`). The command
inherits the OpenCode workspace as its working directory, so a repository-local
`appsettings.json` is discovered there; alternatively use repeated `ANDIRIT_MCP_`
environment variables in the server's `environment` object. Set `cwd` explicitly
only when that is intentional. Configuration changes apply live; `/reload` forces
a full reload, and `/mcps` or `opencode mcp list` shows connection state. Use
`disabled: true` to keep the registration without connecting it.

The repository-local `opencode.json` in this checkout registers `src` and
`tests` for this repository's agents. It remains valid V2 configuration and is
not a substitute for the workstation's global registration when working in other
repositories.

### Codex

Codex reads MCP servers from `~/.codex/config.toml`. Preserve every existing
setting and merge only the `[mcp_servers.andirit]` table:

```toml
[mcp_servers.andirit]
command = "andirit-mcp"
```

The installed tool must resolve on `PATH`. Codex starts it in the active project
directory, so a repository-local `appsettings.json` is discovered there. For
explicit registration instead, add the environment table below (paths must be
absolute):

```toml
[mcp_servers.andirit.env]
ANDIRIT_MCP_McpServer__Repositories__0__Location = "<path-to>/Andirit/src"
ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId = "andirit-src"
ANDIRIT_MCP_McpServer__Repositories__1__Location = "<path-to>/Andirit/tests"
ANDIRIT_MCP_McpServer__Repositories__1__RepositoryId = "andirit-tests"
```

The configuration is stdio-only and reaches no network interface. Configuration
inspection and direct protocol checks establish registration and discoverability;
actual use by a separate Codex coding agent is a separate observation, not
something configuration alone proves.

### Other agents

Any MCP client that can spawn a process over stdio works: set the command to
`dotnet` with the server DLL as the argument and provide the same
`ANDIRIT_MCP_*` environment variables. Prefer the client's project-scoped or
workspace-scoped configuration file over a machine-global one; keep the
configuration reversible.

## 3. Configuration reference

| Setting | Meaning | Default |
| --- | --- | --- |
| `McpServer:Repositories` | List of `{Location, RepositoryId?, RefreshMode?, Settings?}`. `Path` is accepted as an alias for `Location` (useful for configuration documents authored against an earlier schema); `Location` takes precedence when both are present. | **empty** |
| `McpServer:DefaultRefreshMode` | `Manual` / `Notifications` / `Scheduled` / `Hybrid` | `Manual` |
| `McpServer:Transport` | `Stdio` or `Http` | `Stdio` |
| `McpServer:MaxConcurrentRequests` | Concurrent tool-call bound | 10 |
| `McpServer:RequestTimeout` | Per-request timeout | 00:05:00 |
| `Logging:LogLevel:*` | Structured console diagnostics go to stderr only (never stdout, which carries the protocol stream) | Information / Debug for `Andirit` and `Andirit.Mcp` |

Environment variables use the `ANDIRIT_MCP_` prefix; a `__` separates
configuration levels (`ANDIRIT_MCP_McpServer__Repositories__0__Location`).
Command-line arguments are also accepted.

## 4. Graph storage

The default store is in-memory. For persistence across server restarts, add
`.UseLatticeStore("path.ltdb")` in a host that embeds `AndiritHost`; the
stdio server's shipped configuration uses the in-memory store, so a restart
re-indexes. Operational deployments that want durable restart should host the
same plugin set in-process with `Andirit.LatticeDb` - see
[docs/runtime-guide.md](runtime-guide.md).

**Shared persistent storage (single-writer limitation).** A persistent
`graph.ltdb` database has a single owner process while it is open. Concurrent
writing or concurrent opening of the same repository database by multiple
Andirit MCP server processes is **not supported**: the first process owns the
database lock and a second process fails to initialize that repository (the
repository is reported as `Degraded` with an initialization-failure reason in
`status`, without affecting other repositories). Each process must use its own
`DatabaseRoot`, or only one process may be configured for a given repository
database at a time. Serialized writes inside one process are coordinated by the
store's write gate; this is separate from multi-process sharing, which is
unsupported.

**Generation counter scope.** The `generation` value in `status` is a
process-scoped observation/publication counter; it starts again in a new
process. Durable identity across restarts is carried by `publicationId`, and
freshness is decided from an authoritative source observation, not from the
numeric generation. A restarted process adopting an existing durable
publication therefore reports `generation: "gen:1"` together with the retained
`publicationId`.

## 5. Tool reference

Seven tools are exposed (`Andirit.Mcp.Abstractions/Tools/ToolDefinitions.cs`):

| Tool | Input | Returns |
| --- | --- | --- |
| `explore` | `Symbol`, optional `RepositoryId`, `Depth`, `IncludeReferences/Callers/Implementations`, `FreshnessPolicy`, `ResponseBudget`, `Detail` | Symbol, declarations, references, callers, implementations, freshness, truncation |
| `impact` | `Target`, `ChangeType`, `Scope`, `IncludeTests`, `FreshnessPolicy`, `ResponseBudget`, `Detail` | Directly/transitively affected entities, breaking changes, test impact, risk score |
| `navigate` | `From`, `Direction` (callers/callees/both), `Depth`, `FilterKind`, `FilterNamespace` | Nodes and edges of the traversal |
| `search` | `Query`, `Kind`, `Namespace`, `Limit` | Matching results plus total count and truncation |
| `inspect` | `Target`, `IncludePrivate`, `IncludeInherited` | Public API surface and members |
| `status` | optional `RepositoryId`, `IncludeFreshness`, `IncludeIndexStats` | Per-repository freshness state |
| `refresh` | `RepositoryId`, `Mode` (incremental/full), `WaitForCompletion`, `TimeoutSeconds` | Success, publication id, indexed files, duration, freshness |

Every response carries freshness and truncation information. Results are bounded
by the response budget; excessive limits are clamped rather than rejected.

**Seed, kind and truncation rules (RFQR-01 / OPS-02).**

- **Seeds** (`explore.symbol`, `navigate.from`, `impact.target`, `inspect.target`)
  are resolved against the index by qualified name. A callable's stored
  qualified name includes its signature (`Ns.Type.Method(TArg, ...)`); a member
  seed written without the signature (`Ns.Type.Method`) resolves when the member
  is unambiguous. An unresolvable or ambiguous seed is reported explicitly
  (`symbol_not_found`, or the `partial_graph` source fallback for `explore`), never
  as a fabricated graph identity.
- **`search.kind`** values are the graph node kinds: `type`, `interface`,
  `callable`, `property`, `field`, `parameter`, `namespace`, `file`, `project`,
  `repository`, `package`, `export`; `symbol` (default) applies no kind filter.
  The legacy aliases `method` (→ `callable`) and `class` (→ `type`) are accepted.
- **Truncation metadata** is internally consistent: a truncated result reports
  `truncated: true`, the actual reason (`node_limit`, `edge_limit`, `depth_limit`
  or `token_limit`), `totalCount: null` (unknown) and `hasMore: true`; a complete
  result reports `truncated: false`, `totalCount` equal to `returnedCount` and
  `hasMore: false`.
- **`inspect`** resolves a type, interface, namespace, file or project target and
  returns the public members transitively contained in it (a project target keeps
  the project-scoped surface). `includePrivate: true` includes non-public
  contained nodes. An empty surface is reported unverified (`no_public_surface`,
  `hasMore: false`) and an unresolved target is `symbol_not_found`.

## 6. Graph freshness model

- `Manual` mode never observes filesystem changes on its own; the semantic
  service adds a bounded, rate-limited source-fingerprint verification that
  fails closed to `Stale` when the live tree differs.
- `Notifications`/`Scheduled`/`Hybrid` add a watcher and/or authoritative
  reconciliation backstop.
- A refresh reports `Current` only when the index fully represents the sources;
  a provider publishing partial coverage (for example a Verse file that could
  not be fully parsed) must never be presented as authoritative.
- A configured repository whose lazy initialization fails (for example an
  invalid/unavailable storage path, missing repository configuration or invalid
  persistent storage configuration) is **not silently omitted** from `status`.
  It is reported as `Degraded` with a truthful reason containing
  `repository initialization failed` and a null `publicationId`. Healthy
  repositories remain unaffected, repeated `status` calls keep reporting the
  same failure (no disposed/lock poisoning), and the repository recovers on a
  later `status` call once the cause is removed and initialization succeeds.
  Invalid persistent storage configuration without `DatabaseRoot` fails server
  startup explicitly with a non-zero exit and a `DatabaseRoot` diagnostic.
- Check `status` before trusting graph answers after any source change, or set
  the refresh mode to `Hybrid`.

### Incomplete analysis, `reasonCode` and refresh outcomes (RFQR-01 / OPS-01, OPS-05)

`FreshnessInfo` carries, besides the human-readable `reason`, additive
machine-readable fields:

| Field | Meaning |
| --- | --- |
| `reasonCode` | `current`, `stale`, `analysis_incomplete`, `not_indexed`, `refreshing`, `dirty`, `refresh_failed`, `degraded` or `stopped` |
| `analysisComplete` | Provider-published analysis completeness of the current publication (`false` means the graph must not be certified current) |
| `analysisWarningCodes` | Bounded provider warning codes that limited the published analysis (identifiers only; no paths) |

- `Stale` + `reasonCode: analysis_incomplete` + `reason` containing
  `published analysis is incomplete; the graph must not be certified as current`
  means the live sources match the publication, but a provider flagged the
  published analysis as incomplete. `require_current` stays fail-closed
  (`truncationReason: freshness_not_met`); `allow_stale` returns the legitimately
  available graph with that freshness metadata.
- For C#, the limiting code is `csharp.provenance.incomplete`, accompanied by
  one or more bounded category codes (`csharp.provenance.incomplete.<category>`,
  for example `csharp.provenance.incomplete.missing-restored-assets` or
  `csharp.provenance.incomplete.unsupported-project-evaluation`). The category
  names the refusal kind; per-project paths are not embedded in the code.
  Benign MSBuild metadata (for example `<NoWarn>$(NoWarn);1591</NoWarn>` or a
  conditional `AssemblyMetadata` item) does not refuse a project; conditions or
  expressions that can change an analyzed input (`Compile`, `ProjectReference`,
  `PackageReference`, `DefineConstants`, `LangVersion`, `Nullable`, ...) and
  `Import`/`Reference` elements still refuse (fail-closed).
- `refresh` outcomes: `published` (new current publication), `no-changes`
  (sources unchanged and current), `analysis-incomplete` (the cycle completed but
  the published analysis is incomplete, so freshness stays `Stale`; the graph is
  not certified current), `no-publication`, `failed`. A refresh of an incomplete
  analysis therefore reports `analysis-incomplete`, never `no-changes`.

### Freshness policy argument contract (R-01)

The five query tools (`search`, `explore`, `impact`, `navigate`, `inspect`)
accept `freshnessPolicy` as a **textual** value and share one parser:

| Input | Result |
| --- | --- |
| `require_current` | `RequireCurrent` |
| `allow_stale` | `AllowStale` |
| `reconcile` | `Reconcile` |
| Textual aliases in any case, with or without underscores (`RequireCurrent`, `ALLOW_STALE`, `AllowStale`, `RECONCILE`) | Same policy (documented compatibility alias; surrounding whitespace ignored) |
| Missing, `null`, empty or whitespace-only | `RequireCurrent` (conservative default) |
| Unknown or malformed text (e.g. `require-current`, `unknown_policy`) | `RequireCurrent` (conservative default; never a more permissive policy) |
| Numeric strings (`"0"`, `"1"`, `"2"`, `"+1"`, `" 1 "`) | **Rejected as invalid** â†’ `RequireCurrent` (conservative default). CLR enum-ordinal parsing is never used. |

The contract is identical across all five tools; invalid input can never
silently downgrade to `allow_stale`. No public numeric-ordinal compatibility
exists or is promised.

## 6.5 Structured diagnostics and error model

The server emits structured diagnostic events on **stderr only**; stdout carries
the MCP protocol stream and is never polluted with application diagnostics.
Every request is assigned a correlation identifier (the current OpenTelemetry
activity id, or a short random id when no activity is active) that connects the
related events across the request lifecycle:

| Event | Meaning |
| --- | --- |
| `mcp.request` receipt | Tool selected, requested repository id, request received |
| `mcp.tool` select | Tool dispatched to its handler |
| `mcp.tool` validation | Argument validation outcome (`missing_parameter`, `not_registered`, `no_repositories`, `cross_repository`) |
| `repo.router` select/resolve | Repository selection, cache hit/miss, repository not found |
| `repo.router` resolve (initializing) | Lazy repository initialization started |
| `mcp.request` completion/failure | `success`/`failure` classification plus elapsed duration |
| `mcp.request` cancellation | Request cancelled by the client |

Each event logs timestamp, severity, server version, protocol method, tool name,
requested vs resolved repository id, validation outcome, phase, result
classification, elapsed duration, and — for failures — the exception type and a
diagnostic correlation identifier. Diagnostic severity is configurable via
`Logging:LogLevel:*`; optional diagnostic destinations never fail server
operation when unavailable.

No credentials, tokens, environment secrets, source code contents, or arbitrary
sensitive request values are logged by default. Argument names, presence, types,
validation outcomes and sanitized metadata are preferred.

Tool execution failures return classified errors rather than unhandled
exceptions:

| Error code | Meaning | Corrective action | Retry? |
| --- | --- | --- | --- |
| `missing_parameter` | A required argument is absent or whitespace-only | Supply the required argument (see the tool schema) | Yes, with the argument |
| `not_registered` | The `repositoryId` is not configured | Use a configured `repositoryId`, or omit it when one repository is registered | Yes |
| `no_repositories` | No repositories are configured | Configure `McpServer:Repositories` before querying | Yes, after configuring |
| `internal_error` | Unexpected server failure | Note the `diagnosticCorrelationId` and match it to the server stderr log; retry once the cause is cleared | Yes, once |

An unexpected server failure returns an `internal_error` carrying a
`diagnosticCorrelationId` (never a stack trace or implementation detail) and
does not compromise subsequent requests.

## 7. Storage and retention

- Keep graph databases, logs and scratch output out of source control; the
  repository's `.gitignore` already covers `bin/`, `obj/`, `StrykerOutput/` and
  `scratch/`.
- Delete disposable graph databases and fixture directories created during
  qualification; the tests clean their own temporary directories.

## 8. Troubleshooting

| Symptom | Cause and fix |
| --- | --- |
| No repositories reported by `status` | No `McpServer:Repositories` configured. Set the location or the environment variables. |
| Empty results for every tool | The host registered no language plugins (DEF-OA01, fixed) or the repository location is wrong. Verify with `status` that the repository is `Current`, then `search` for a known symbol. |
| Server exits immediately when launched from a directory with no configuration | Pre-fix behaviour (DEF-OA02); the current build warns and serves `status` with zero repositories instead. |
| Server ignores the configured repository | Environment variables and command-line arguments override `appsettings.json`; check for a stale `appsettings.json` in the launch directory. |
| Server crashes at startup with `NullReferenceException` in `NormalizeLocation` | The repository was configured only via `Path` while the released model bound only `Location` (ANDIRIT-MCP-OPERATIONAL-ROBUSTNESS-AND-DIAGNOSTICS-01). `Path` is now accepted as an alias for `Location`; a missing location fails fast with an actionable configuration error instead of a null reference. Regenerate or reinstall the server candidate containing the fix. |
| `explore`/`search` return `missing_parameter` | A required argument (`symbol`, `query`, `target`, `from`) is absent or whitespace-only. Supply the required argument per the tool schema. |
| Tool returns `not_registered` | The `repositoryId` is not configured. Use `status` to list configured repository ids, or omit `repositoryId` when one repository is registered. |
| Tool returns `no_repositories` | No repositories are configured. Configure `McpServer:Repositories` (appsettings.json, `ANDIRIT_MCP_*` env vars, or command line) before querying. |
| Tool returns `internal_error` | Unexpected server failure. Note the `diagnosticCorrelationId` and match it to the server stderr log; retry once the cause is cleared. Stack traces are never sent to the client. |
| Refresh takes a long time and never reaches `Current` | Repository scope is too large (see section 11). Register `src` and `tests` instead of the root. |
| `status` shows `Stale` with `reasonCode: analysis_incomplete` | The provider flagged the published analysis incomplete; see `analysisWarningCodes`. For C# refusal categories check missing/stale restored NuGet assets, missing declared project/source, or an unevaluated project input (conditions/expressions on analyzed items). |
| `refresh` returns `outcome: analysis-incomplete` | Same cause as above: the graph is published but not certified current. |
| `search` with `kind: method` returns 0 | Legacy alias mapping is supported (`method` → `callable`); if a custom build omits that, use `kind: callable` or the default `symbol`. |
| `inspect` returns `no_public_surface` | The resolved target contains no public members under the index. For a C# type target use its qualified name (`Namespace.Type`); `symbol_not_found` means the target did not resolve. |
| `dotnet build` / `dotnet test` fails with `MSB3027: file locked by ".NET Host (PID)"` | A running MCP server holds its own build outputs, so the project cannot rewrite them. Disconnect the server first - in OpenCode set `"disabled": true` under `mcp.servers.andirit`, or disconnect it in `/mcps` - wait for the process to exit, then rebuild. Verified during this commission: the locks were released immediately and the full suite then passed 1,324/1,324. |

## 9. Upgrade

### NuGet tool package (published release)

The server ships as the .NET tool package `Andirit.Mcp.Server` (command
`andirit-mcp`). To upgrade an existing OpenCode installation:

1. Close OpenCode completely (the commission does not close it for you; a
   running server holds its own build/output files).
2. Run the transition script with the public release:
   ```powershell
   pwsh -File tools/andirit-mcp-upgrade.ps1 -PerformUpgrade
   ```
   This uninstalls `andirit.mcp.server` and installs `0.2.0-preview.12` from
   nuget.org, preserves your existing OpenCode MCP configuration and any
   persistent graph databases under `D:`, verifies version identity, and logs a
   transition record next to the script.
3. Restart OpenCode so it loads the upgraded server.
4. Run the MCP preflight against your repository (`<policy-store-root>`):
   initialize succeeds, `tools/list` returns the seven Andirit tools, `status`
   resolves the repository, `explore`/`search` return meaningful results, and
   invalid input returns actionable classified errors.

### Source build

Alternatively, build and launch the server project directly (see section 1):

```powershell
dotnet build src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj -c Release
dotnet src/Andirit.Mcp.Server/bin/Release/net10.0/Andirit.Mcp.Server.dll
```

### Rollback

To roll back to `0.2.0-preview.10`, run the same script with `-Rollback`.
Persistent graph databases are unaffected by either direction, and storage
compatibility is unchanged (no schema or format change in this hotfix).

## 10. Removal

1. Remove the `[mcp_servers.andirit]` table from the client configuration.
2. Delete any graph database files created by the deployment.

## 11. Known limitations

- **Repository-root scale.** Indexing the complete Andirit repository root did
  not reach `Current` within the tested window during qualification, while the
  `src/` and `tests/` subtrees reconciled in roughly 46 s total. Scope
  repositories to source directories until whole-repository indexing is
  qualified.
- The shipped stdio server uses the in-memory store; durable restart requires
  an in-process host with `Andirit.LatticeDb` (or `Storage.Mode=Persistent` with
  `Storage.DatabaseRoot`, as qualified with the packaged tool).
- **Linux native library resolution.** The tool package ships `liblattice.so` at
  the tool content root as well as under `runtimes/linux-x64/native`, so Linux
  hosts whose runtime identifier is distro-specific (for example
  `ubuntu.26.04-x64`) resolve the bundled library without setting
  `LATTICEDBSHARP_NATIVE_LIBRARY`. Qualification is bounded to the demonstrated
  Linux x64 environment; other distributions and architectures are not claimed.
- **Shared persistent storage is single-writer.** Multiple Andirit MCP server
  processes must not open the same repository database concurrently; see
  section 4.
- **A running server blocks its own rebuild.** While an agent is connected, the
  server process holds the files under
  `src/Andirit.Mcp.Server/bin/Release/net10.0/`, and rebuilding fails with a
  file-lock error. Disconnect the server, then rebuild (see section 8).
- The MCP `shutdown` request is not implemented by the server transport; the
  server exits on stdin EOF, which is the normal stdio shutdown path.
- Code intelligence follows the language capability profiles: TypeScript and
  JavaScript are structural (no resolved calls/references), Elixir is
  structural, Verse is bounded and experimental.
- **Solution scope is canonical.** When a `.sln`/`.slnx` is present in the
  indexed scope, only projects listed in the solution are compiled and added to
  the graph; other project files on disk are skipped with the warning
  `csharp.solution.unlisted-project` (their source files remain in the source
  manifest but contribute no graph nodes). Add the project to the solution or
  index without the solution to include it.
- **MSBuild evaluation is deliberately bounded.** Property values are read
  literally; conditions and property/item expressions are refused (marking the
  analysis incomplete) only when they can affect an analyzed input, and
  `Import`/`Reference` elements always refuse. The `UnsupportedProjectEvaluation`
  refusal category appears as
  `csharp.provenance.incomplete.unsupported-project-evaluation`.
- **`inspect` does not model inherited members.** `includeInherited` is accepted
  for compatibility; only members explicitly contained in the indexed target are
  returned.
- **In-memory mode leaves process-local store files.** With `Storage.Mode=InMemory`
  the server writes a process-scoped database under
  `%TEMP%/andirit-inmemory/<pid>/<repositoryId>/graph.ltdb`; it is not reused
  across processes and is not reclaimed automatically. Use a temporary-file
  cleaner for that directory, or configure `Storage.Mode=Persistent` with
  `Storage.DatabaseRoot` for durable storage.
- **First access to a repository is slow.** Repository hosts are initialized
  lazily on the first tool call that touches them (including `status`), and that
  initialization performs the initial index of the repository. For a
  ~200-source C# repository the first call took about 60-70 s in qualification;
  size client request timeouts accordingly (for example 120 s or more) and call
  `status` after `refresh` to observe the settled state.
