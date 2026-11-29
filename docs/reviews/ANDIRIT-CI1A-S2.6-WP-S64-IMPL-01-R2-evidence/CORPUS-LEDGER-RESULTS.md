# CORPUS-LEDGER-RESULTS — WP-02 (C1/C3 and variant identity-ledger lanes)

## 1. Method

For each corpus/variant the campaign (a) verified fixture identity against
`corpus-manifest.json` bindings (paths, byte lengths, SHA-256) for the frozen
inputs, (b) executed the production pipeline (`CSharpCodeGraphPlugin.
PrepareAnalysisAsync` → durable publication through `CodeGraphIngestionSink` →
`CompleteIndexRunAsync`) with repository scope `review:s64:d3-c4` and the
qualified loose-source TFM setting, (c) dumped the exact logical census from the
materialized projection (nodes and edges with IDs), (d) compared against the
**frozen independent-oracle ledgers** (`expected/*-graph.json`) by exact identity
with per-record evidence comparison, and (e) re-censused after a fresh-process
reopen. Expected ledgers were never regenerated from production output.

Comparator fields: **blocking** = ID set equality, counts, by-kind, edge evidence
tuple (kind, source, target, path, lines) and node identity fields (kind,
canonical, qualified name, coarse category); **advisory** = node display name and
edge quality (WP-01: outside the D3-02 evidence tuple).

## 2. Results (exact-candidate win-x64; machine-readable: `machine-readable/ledger-comparisons.json`)

| Lane | Ledger | Ledger records all present | Blocking field conflicts | Counts (census) | Advisory deltas | Reopen identical |
|---|---|---|---|---|---|---|
| C1 baseline | `c1-graph.json` 118/350 | ✅ 118/118, 350/350 | 0 | 124/363 | name 11, quality 4 | ✅ |
| C1 source-changed (frozen variant file) | `c1-source-changed-graph.json` 118/350 | ✅ | 0 | 124/363 | name 11, quality 4 | ✅ |
| C1 no-solo (documented removal: Solo project) | `c1-no-solo-graph.json` 107/330 | ✅ | 0 | 113/343 | name 10, quality 4 | ✅ |
| C1 reference-missing (documented removal: App→Core reference) | `c1-reference-missing-graph.json` 118/271 | ✅ | 0 | 124/284 | name 11, quality 3 | ✅ |
| C3 baseline | `c3-graph.json` 14/22 | ✅ | 0 | 20/30 | name 6, quality 1 | ✅ |
| C3 no-ALib (documented removal: ALib project) | `c3-no-alib-graph.json` 10/16 | ✅ | 0 | 13/20 | name 3, quality 1 | ✅ |

**Every frozen ledger record is present in production output with zero blocking
field conflicts in all six lanes**, and every fresh-process reopen reproduces the
census identically. Exact ID-set equality is *not* achieved in C1/C3; the deltas
are precisely attributable extras (§3), not missing or conflicting records.

## 3. Attributed extras (two documented convention differences; no ledger record affected)

### 3.1 C1 lanes: the `External/ExternalLib.cs` image (6 nodes / 13 edges)

`corpus.md`: "The C1 `External/ExternalLib.cs` image is compiled in memory as
`Corpus.External`; it is **not a project unit** and therefore remains an external
target for D3 negative controls." The independent oracle compiles it as a
metadata reference (no nodes). Production's public analysis contract has no
user-assembly reference injection, so the file — present in the frozen input set
— is discovered as a **loose source unit** (`@loose/csharp`), producing exactly
the 6 extra nodes (loose project, file, namespace, type, 2 callables) and 13
extra edges. The campaign uses the qualified loose-source TFM setting so the
universe completes (without it, production refuses with `MissingTargetFramework`
— documented, expected behavior, recorded). This is an input-representation gap
between the oracle's compile-as-reference convention and production's public
contract, **not** an identity or semantic defect: all 118/350 ledger records
match exactly. Registered as finding **F-S64I-02**.

### 3.2 C3 lanes: default compile items (`Anchor.cs`) (6 nodes / 8 edges; 3/4 for no-ALib)

`ALib.csproj`/`BLib.csproj` declare only `<Compile Include="../../Shared/Linked.cs" />`.
Production's documented discovery semantics (`CSharpProjectDiscovery.Parse`):
default compile items (every `.cs` under the project directory) are applied
**unless** `EnableDefaultCompileItems=false`, **in addition to** explicit
includes — the real .NET SDK behavior. The D3 oracle applies the opposite
convention (explicit items *replace* default globs when any exist —
`d3-oracle/Program.cs:138-147`), so its ledger excludes `src/ALib/Anchor.cs` and
`src/BLib/Anchor.cs`. The extras are exactly those two files with their
type/namespace nodes and their `contains`/`declares` edges. Registered as finding
**F-S64I-02** (same finding: oracle compile-scope convention).

### 3.3 Advisory: project-node display name (11 in C1, 3–6 in C3)

The ledger records project `Name` as the **assembly name** (`Corpus.App`,
`Corpus.Leaf`, …); production records the **project name** (`App`, `Leaf`) with
the assembly name in the `assembly-name` property. Canonical and qualified names
agree; the D3 evidence tuple does not include display name. Registered as
finding **F-S64I-03**.

## 4. Variant constructions (documented transformations of frozen inputs)

| Variant | Construction | Frozen ledger check |
|---|---|---|
| C1 source-changed | `App/Sites.cs` replaced by the frozen `variants/source-changed/App/Sites.cs` (the sole manifest-bound variant file) | 118/350, six `declares` edges replaced, all node IDs stable ✅ |
| C1 no-solo | `Solo/` directory removed | −11 nodes / −20 edges exactly as documented ✅ |
| C1 reference-missing | `<ProjectReference Include="../Core/Core.csproj" />` removed from `App.csproj` | `depends-on` 4→3; calls 30→3; references 94→45 ✅ |
| C3 no-ALib | `src/ALib/` removed | −4 nodes / −6 edges exactly as documented ✅ |

**Not independently executable here:** `symbols-core` / `symbols-leaf` — their
expected ledgers exist but their variant constructions (which `DefineConstants`
state applies) are **not frozen** in the corpus manifest (no variant csproj or
source files are bound). Recorded for the qualification commission
(F-S64I-04): frozen variant fixtures are a prerequisite; no ledger was
manufactured and no identifier was used to infer content.

## 5. Occurrence lanes

- C4 occurrence lane: executed and exactly equal to the frozen successor ledger
  (51/51 fact IDs, 50/1 contributor distribution — `machine-readable/c4-occurrences.json`).
- C1/C3 occurrence lanes: executed (publication and query paths verified) but
  **no frozen successor-domain occurrence ledger exists** for them — the frozen
  `c1-occurrence-oracle.json` is the legacy `compctx1`/`usage4` domain
  (S2.0-era, 114 checks). Comparison requires an independently derived
  successor-domain ledger: qualification prerequisite (F-S64I-04).
- Cross-platform note: occurrence identities embed the reference-set content
  hash, so a different installed reference pack legitimately changes them
  (WSL 10.0.14 vs Windows 10.0.12 → different `compctx3`/target —
  `HOSTED-EXECUTION-RECORD.md` §3). Graph identities are content-derived and
  platform-independent (verified identical on Windows and Linux).