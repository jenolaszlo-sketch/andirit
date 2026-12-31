# Provider-neutral GremlinSharp code-graph store

**Commission:** ANDIRIT-GSI-01 — A1
**Status:** opt-in production component and opt-in composition route; existing
default behaviour and all SQLite/Hybrid/WASM security holds are unchanged.

## 1. What this is

Andirit owns a provider-neutral `ICodeGraphStore` adapter over the existing
GremlinSharp neutral mutation contracts:

- `src/Andirit.Gremlin` — `GremlinCodeGraphStore`, implementing
  `ICodeGraphStore`, `ICodeGraphStoreHealthCheck` and `IDisposable`. It consumes
  only `GremlinSharp.Providers.Abstractions` (+ transitive `Core`/`IR`) and the
  existing Andirit contracts. It contains no InMemory cast, reflection, SQL or
  concrete provider reference.
- `src/Andirit.Gremlin.InMemory` — composition boundary only. It constructs and
  owns the GremlinSharp `InMemoryGraph` reference provider and the adapter, and
  exposes `UseGremlinInMemoryStore()` for `AndiritHostBuilder`.
- `samples/Andirit.Gremlin.Sample` — security-independent runnable composition
  target using the real `RefreshCoordinator` and `CSharpCodeGraphPlugin` through
  `UseStore(store)` over the InMemory reference backend.

Graph facts, index-unit contributions, run completion and the publication/index
state commit in one provider unit of work. Run-status metadata (`running`,
`failed`, `cancelled`) is written in separate small provider units per the
Andirit run-history contract. `RequireCurrent` / `ReturnLastKnown` freshness
behaviour is owned by Andirit's coordinator and is unchanged.

### What it is not

- **Volatile.** The InMemory reference backend is process-local and discarded on
  disposal. There is no persistence, reopen, crash-recovery, durability or
  multi-process claim.
- **Not a production store.** It is for development, tests and isolated
  demonstrations. Successful InMemory runs do not demonstrate SQLite/Hybrid
  equivalence or production readiness.
- **No held providers.** SQLite, Hybrid, SQLitePCL and WASM remain on security
  hold; the composition route rejects them before provider construction and
  never falls back.

## 2. Opt-in configuration (MCP server)

Existing defaults are unchanged. Select the new route with one setting:

```jsonc
{
  "McpServer": {
    "Storage": {
      "Backend": "GremlinInMemory"
    }
  }
}
```

or with the environment variable:

```powershell
$env:ANDIRIT_MCP_McpServer__Storage__Backend = "GremlinInMemory"
```

Accepted values for `McpServer:Storage:Backend`:

| Value | Meaning |
| --- | --- |
| `Default` (default when absent/empty) | Existing `Storage:Mode`-driven store selection, unchanged. |
| `GremlinInMemory` | Volatile GremlinSharp InMemory reference backend (one provider/adapter per repository scope, reused across requests and disposed with the repository host). |

Validation happens before any provider or store is constructed:

- `GremlinInMemory` rejects `Storage:Mode=Persistent`, `Storage:DatabaseRoot` and
  per-repository `DatabasePath` (it is volatile and does not use them).
- `GremlinInMemory` in a build produced without the GremlinSharp dependency is
  rejected with a diagnostic naming `GremlinSharpSourceRoot` and this document.
- Unknown values, and any value naming SQLite/Hybrid/WASM/SQLitePCL, fail closed
  with an actionable diagnostic; there is no silent fallback to InMemory or any
  other backend.

## 3. Dependency handoff (GremlinSharp neutral contracts)

The adapter consumes the GremlinSharp neutral contracts from an authenticated
source tree:

| Input | Identity |
| --- | --- |
| GremlinSharp candidate | `commission/gremlinsharp-gs-mut-01-a1` @ `640e37d98b84af51c571613b81b1779de180ff30`, tree `1ebd5ba048da4058612b5ebb4147294e4ac62fe8` (only docs/sample changed from baseline `6eae26cb8bcb40e0da40a449b1e46f44cd7de9a1`) |
| Neutral source directories | `src/GremlinSharp.Core`, `src/GremlinSharp.IR`, `src/GremlinSharp.Providers.Abstractions`, `src/GremlinSharp.Providers.InMemory`, `src/Shared` |
| Local package status | **Not usable as-is.** The cached/published `GremlinSharp.Providers.Abstractions 1.0.0` available in local caches was built from an earlier commit and does **not** contain `IGraphConsistentProvider`, `IGraphUnitOfWork`, `IGraphSnapshot` or `IPropertyCardinalitySession`. No package version was invented or published. |

Projects consume the source via an MSBuild property; no temporary workstation
path is committed and no package is published:

```powershell
dotnet build src/Andirit.Gremlin/Andirit.Gremlin.csproj -c Release `
  -p:GremlinSharpSourceRoot=<authenticated-gremlin-source-root>
```

`GremlinSharpSourceRoot` defaults to the relative sibling checkout
`..\..\..\gremlin-sharp` (from `src/Andirit.Gremlin`), never to an absolute
temporary path. If the expected project is absent, the build fails with an
actionable error instead of resolving a stale package.

`Andirit.Mcp.Server` is a build-time opt-in: it references
`Andirit.Gremlin.InMemory` only when `-p:IncludeGremlinInMemoryStore=true` is
supplied together with an authenticated `GremlinSharpSourceRoot`; otherwise the
default build is unchanged, does not pull the sibling dependency, and
`Storage:Backend=GremlinInMemory` fails closed with the diagnostic described
above.

```powershell
dotnet build src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj -c Release `
  -p:IncludeGremlinInMemoryStore=true `
  -p:GremlinSharpSourceRoot=<authenticated-gremlin-source-root>
```

**Remaining package/host wiring:** a future commission that wants the route
available without a source tree must produce an admitted `GremlinSharp.*`
package at a compatible commit (containing the consistency contracts) and switch
`Andirit.Gremlin` from the source property to that package reference. M5 and all
persistent providers remain pending/held.

## 4. Owner demo

Security-independent composition target (no LatticeDb, SQLite, Hybrid, native
WASM dependency; managed Roslyn only):

```powershell
dotnet run --project samples/Andirit.Gremlin.Sample -c Release `
  -p:GremlinSharpSourceRoot=<authenticated-gremlin-source-root>
```

It prints the initial publication/unit/node/edge counts, exercises a real
`RefreshCoordinator` + `CSharpCodeGraphPlugin` edit via the InMemory adapter,
and prints the incremental delta and post-edit query counts.

## 5. Verification

```powershell
# Adapter + composition + refresh integration tests (conformance, identity,
# incremental delta, oracle equality, failure/cancellation, negative controls)
dotnet test tests/Andirit.Gremlin.Tests/Andirit.Gremlin.Tests.csproj -c Release `
  -p:GremlinSharpSourceRoot=<authenticated-gremlin-source-root>

# Existing Andirit core regression set (shared materializer refactor)
dotnet test tests/Andirit.Tests/Andirit.Tests.csproj -c Release
```

The MCP composition boundary tests live in
`tests/Andirit.Mcp.Integration.Tests/GremlinBackendConfigurationTests.cs` and
run unchanged with or without the GremlinSharp dependency:

```powershell
# with the opt-in route compiled in
dotnet test tests/Andirit.Mcp.Integration.Tests/Andirit.Mcp.Integration.Tests.csproj -c Release `
  -p:IncludeGremlinInMemoryStore=true `
  -p:GremlinSharpSourceRoot=<authenticated-gremlin-source-root>

# default build: no GremlinSharp dependency; the route must fail closed
dotnet test tests/Andirit.Mcp.Integration.Tests/Andirit.Mcp.Integration.Tests.csproj -c Release `
  --filter "FullyQualifiedName~GremlinBackendConfigurationTests"
```
