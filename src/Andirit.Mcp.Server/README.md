# Andirit MCP Server

`Andirit.Mcp.Server` is a [Model Context Protocol](https://modelcontextprotocol.io/) server that
exposes [Andirit](https://github.com/jenolaszlo-sketch/Andirit)'s semantic code graph to coding
agents and other MCP clients. It ships as a .NET global tool.

## Installation

```bash
dotnet tool install --global Andirit.Mcp.Server
andirit-mcp
```

To install a specific version or update:

```bash
dotnet tool install --global Andirit.Mcp.Server --version 0.2.0-preview.10
dotnet tool update --global Andirit.Mcp.Server
dotnet tool uninstall --global Andirit.Mcp.Server
```

The command `andirit-mcp` starts the server over stdio. Runtime requirement: .NET 10.
Windows (x64/x86/arm64), Linux (x64/x86/arm/arm64) and macOS (x64/arm64) include the bundled
native grammars; installed-package qualification has been performed on Windows x64 and Linux
(WSL2 x64) at this version.

## Configuring repositories

The server has no configured repositories by default. Configure them through environment
variables or an `appsettings.json` next to the command:

| Variable | Meaning |
| --- | --- |
| `ANDIRIT_MCP_McpServer__Repositories__0__Location` | Absolute path of the first repository to index |
| `ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId` | Identifier used to address that repository in every query |

Increment the index (`__1__`, `__2__`, …) for additional repositories. `status` lists every
configured repository and its freshness state. A repository configured with a nonexistent
location reports `Uninitialized` rather than silently returning empty results.

**Always pass `repositoryId` explicitly in tool calls.** If it is omitted, the first registered
repository is selected; that implicit default is a documented limitation, not a guaranteed
selection.

## Tools

Seven tools are advertised, each schema-verified at runtime:

| Tool | Purpose |
| --- | --- |
| `explore` | Resolve a symbol and report declarations, references, callers and implementations |
| `impact` | Report the directly and transitively affected entities of a change target |
| `navigate` | Walk graph edges inbound/outbound from a callable or member |
| `search` | Find symbols by name in the indexed graph |
| `inspect` | Report the public surface of a type or namespace |
| `status` | List repositories with freshness, generation and last-observation timestamps |
| `refresh` | Trigger an incremental or full refresh, optionally waiting for completion |

## Freshness semantics

- `Current` — sources match the published graph and the provider analysis completed.
- `Stale` — the published state no longer matches the sources, **or the providers reported that
  their analysis was incomplete**. An incomplete analysis is never certified as current; the
  last usable graph remains queryable. Real repositories whose projects carry NuGet package
  references commonly reconcile as `Stale` under this contract: the analysis of those project
  files is bounded, and the server reports that honestly rather than claiming false currency.
- `Uninitialized` / `Degraded` — registration or indexing not yet complete, or failed.

Authoritative per-repository file counts are not available; `status` reports `indexedFiles: null`
rather than an estimated or store-wide number.

## Supported languages

C# (resolved calls, references and type-use relationships), and TypeScript, JavaScript and
Elixir (structural nodes and declarations), via bundled native grammars. A bounded, experimental
Verse frontend is included. The code graph answers structural questions about this repository's
own languages; it is not a general-purpose code search.

## Documentation and limitations

See the repository's operational guide (`docs/mcp-operational-guide.md`) for client
configuration, diagnostics and troubleshooting. Known limitations at this version: implicit
first-repository selection when `repositoryId` is omitted; `indexedFiles: null`; whole-repository
indexing of very large trees may not converge in a practical window — register scoped roots;
`search` matches symbol names, not source string literals.

## License

MIT. Source: <https://github.com/jenolaszlo-sketch/Andirit>.