# D-OA20 (partial) / D-OA22 (partial) - Remediation and limitation register

**Commission:** ANDIRIT-MCP-OPERATIONAL-ADOPTION-01
**Recorded:** 2026-12-12
**Deliverables:** D-OA20 (terminal report), D-OA22 (remediation register)

Every row below states what was observed, what was changed, and how the change
is guarded. No row claims more than was executed.

## 1. Defects remediated (root cause, permanent witness)

| ID | Defect | Root cause | Fix | Witness | Witness proven to fail pre-fix |
| --- | --- | --- | --- | --- | --- |
| DEF-OA01 | The server indexed zero files and every tool answered emptily - indistinguishable from "no matches" | The host was built from a bare `AndiritHostBuilder`, which registers no language plugins | New `src/Andirit.Mcp.Server/AndiritHostFactory.cs` registers C#, TypeScript, JavaScript, Elixir and Verse; the server builds from it | `HostConfigurationWitnesses.DEF_OA01_ProductionHostIndexesEverySupportedLanguage`, `DEF_OA02_ProductionHostPublishesAFixtureRepository` | **Yes** - both witnesses were re-run against the pre-fix factory (plugin registration removed) and both failed (2/2), then restored |
| DEF-OA02 | Launching the server without configuration crashed with a `NullReferenceException` | `appsettings.json` was never copied to the build output, so configuration binding produced `null` and `RegisterRepositoriesAsync` enumerated it | `<Content Include="appsettings.json" CopyToOutputDirectory="PreserveNewest" />` in the server project | `ConfigurationWitnesses.DEF_OA03_ShippedConfigurationNamesNoAbsolutePath` asserts the file reaches `AppContext.BaseDirectory` | Partially - the crash path was reproduced with the probe before the fix (documented in the protocol receipt); the file-presence assertion would fail on the pre-fix build |
| DEF-OA03 | The shipped `appsettings.json` named an absolute developer path, and MSBuild propagates `Content` into every referencing project's output | Machine-specific default in shipped configuration; test hosts and packaged builds silently indexed that path, and the transport and mutation-harness controls then timed out waiting for a whole-repository index | Shipped default is an empty repository list; `RegisterRepositoriesAsync` logs a warning instead of enumerating `null` | `ConfigurationWitnesses` (both tests) | Indirectly - the pre-fix behaviour produced 10/10 transport-test failures and mutation-harness failures under suite load; after the fix the same suites pass 10/10 and 12/12 |
| DEF-OA04 | **The advertised tool schemas omitted `repositoryId`, so every query was silently narrowed to the first registered repository** | `explore`, `impact`, `navigate`, `search` and `inspect` accept and honour `repositoryId` in their request contracts, but their `inputSchema` did not publish it, while `status` and `refresh` did. A client cannot discover an unpublished parameter, and the server's documented default ("the first registered repository") then silently truncated results | `repositoryId` added to the advertised schema of all five query tools, with a description that states the scoping consequence | `SchemaScopeWitnesses.DEF_OA04_EveryRepositoryScopedToolAdvertisesItsScopeParameter`, `..._RepositoryScopeParameterSurvivesARoundTrip`, `..._ToolInventoryRemainsExactlySeven` | **Yes** - the schema-advertisement witness was re-run against the pre-fix `ToolDefinitions.cs` (parameter removed from the five schemas) and failed exactly 1 test, then passed 13/13 with the fix |

### Correctness evidence

| Check | Result |
| --- | --- |
| Solution build | 0 warnings, 0 errors |
| Full solution suite after remediation | **1,327 passed, 0 failed** (1,320 at integration + 7 new witnesses) |
| `dotnet format Andirit.slnx --verify-no-changes` | clean (exit 0) |
| Targeted re-runs | transport 10/10, integration 17/17, mutation-harness controls 12/12 standalone |
| Hosted CI on the remediation commit | `registry-assurance` (windows-latest, ubuntu-latest) both SUCCESS |

## 2. Defects and limitations deliberately NOT fixed

| ID | Finding | Disposition | Reasoning |
| --- | --- | --- | --- |
| L-01 | `inspect` returns `no_public_surface` for namespace targets | Recorded | The public-surface query is project-scoped; raising a namespace target to a project path is a contract change, not a defect fix |
| L-02 | `navigate` seeded from a type returns the node with no edges | Recorded | Correct behaviour for the current graph shape (edges join callables/members); the documentation gap is recorded in the agent guidance |
| L-03 | `status` reports `indexedFiles: null` | Recorded, deliberately not fabricated | `CodeGraphPublication` carries no unit count; the only available source (`AndiritHealth.IndexUnitCount`) is store-wide and would produce a per-repository number that is wrong |
| L-04 | `navigate` cannot seed from a qualified member name (`symbol_not_found`) | Recorded | Needs a contract decision on seed identity; not safe to guess |
| L-05 | `search` silently omits configuration files and inconsistently indexes positional record parameters | Recorded | Highest-severity fidelity gap found (a zero-result answer looks identical to "does not exist"); fix requires an indexing decision, not a patch |
| L-06 | `impact` reports empty `testImpact` when the coupling is a file read | Recorded | Graph cannot see file-read coupling; documented so consumers do not over-trust `testImpact` |
| L-07 | Per-repository freshness differs and is hidden by an unscoped query | Recorded (DEF-OA04 now fixed) | With two repositories registered, an unscoped `search` answered from the first while an explicitly scoped `explore` of the same tree reported `Stale`. The scope parameter is now advertised (DEF-OA04); an unscoped query still reports the freshness of the repository it actually used, so a consumer must read the freshness block per answer |
| LIM-01 | Whole-repository-root indexing does not reach `Current` in a tested window (`src` and `tests` reconcile in ~46 s combined) | Recorded with operational guidance | Scale behaviour, out of remediation scope; the operational guide scopes repositories accordingly |
| LIM-02 | The MCP `shutdown` request returns `-32601`; the server exits on stdin EOF | Recorded, not treated as a defect | stdin EOF is the normal stdio shutdown path; a `shutdown` implementation is a protocol-completeness decision for the owner |
| LIM-03 | The shipped stdio server uses the in-memory store; a restart re-indexes | Recorded with the durable-store recipe | Persistence requires hosting `AndiritHost` with `Andirit.LatticeDb`; documented in the operational guide |
| LIM-04 | Probe stream race in the qualification harness | Not fixed | Test-harness hygiene, not production behaviour; recorded for the harness owner |
| LIM-05 | A running MCP server blocks rebuilding its own artifacts | Recorded with a prescribed procedure | Discovered during this commission's own final verification: the agent-integrated server (PID 26080, `dotnet .../Andirit.Mcp.Server.dll`) held the server's own build outputs under `src/Andirit.Mcp.Server/bin/Release/net10.0/`, so `dotnet build` and `dotnet test` failed with `MSB3027` (file locked by `.NET Host (26080)`). Not a product defect; an operational procedure is documented in the guide |

## 3. Residual risk if the owner defers these

| Finding | Consequence of deferral |
| --- | --- |
| L-05 | An agent can conclude a symbol does not exist when it is merely unindexed. The guidance file therefore requires source verification before acting on any material finding. |
| L-02 / L-04 | An agent can wrongly conclude "nothing calls this". |
| L-03 | An agent cannot distinguish a large index from an empty one via `status` alone. |
| LIM-01 | A naive registration of the repository root yields a perpetually non-`Current` repository. |
| DEF-OA03 class | Any future machine-specific value in shipped configuration will silently propagate to every consuming build through MSBuild `Content` propagation. |
| DEF-OA04 class | A request-contract parameter that a handler honours but a schema does not publish is invisible to every client. The three witnesses now cover the five scoped tools and fail if the parameter is dropped again. |
| LIM-05 | An engineer rebuilding while an agent holds the server connected sees a file-lock build failure that looks like a corruption problem. Disconnecting the server resolves it immediately (verified). |

## 4. Not performed (explicitly out of scope)

- No package publication, release tag or public release.
- No mandatory cross-repository adoption (a proposed order only, with verified
  identities, in `docs/agent-guidance.md`).
- No formal controlled A/B productivity study (proposal only, D-OA21).
- No mutation campaign (the Stryker campaign running in
  `D:\projects\gremlin-sharp` is a separate, unrelated commission).
- No Elixir enhancement and no additional language parity work.