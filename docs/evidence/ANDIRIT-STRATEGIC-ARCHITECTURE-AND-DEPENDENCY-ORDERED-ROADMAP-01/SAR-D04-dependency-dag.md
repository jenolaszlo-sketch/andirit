# SAR-D04 - Hard-dependency DAG, soft dependencies and parallelism

**Machine-readable source of truth:** `feature-dependencies.json`  
**Validation:** automated acyclicity/topological validation in `validate_sar_records.py`

## Result

- Hard-dependency graph is **acyclic**; all hard dependencies resolve to registered feature IDs.
- For every core-track canonical feature, each hard dependency is a canonical feature in an **earlier wave** (or the same feature is an alias entry with no independent dependency).
- Topological order length: 77 entries.
- Longest hard-dependency chain has 3 edges:

- `INT-01 -> INT-02 -> INT-03 -> INT-04`
- `SG-01 -> CI-1 -> RF-1 -> AIC-03`

## Hard-dependency edges

| Feature | Relation | Prerequisite |
| --- | --- | --- |
| AIC-02 | requires | AIC-01 |
| AIC-02 | requires | AIC-04 |
| AIC-03 | requires | AIC-02 |
| AIC-03 | requires | RF-1 |
| CI-1 | requires | SG-01 |
| CI-2 | requires | LI-ECM-04 |
| DI-2 | requires | DI-1 |
| DI-3 | requires | CI-2 |
| DI-3 | requires | LI-ECM-04 |
| DI-4 | requires | DI-1 |
| DI-4 | requires | DI-2 |
| INT-02 | requires | INT-01 |
| INT-03 | requires | INT-01 |
| INT-03 | requires | INT-02 |
| INT-03 | requires | NTV-01 |
| INT-04 | requires | INT-03 |
| LI-ALL-02 | requires | LI-ALL-01 |
| LI-ECM-03 | requires | LI-ECM-02 |
| LI-ECM-06 | requires | LI-ECM-04 |
| LI-ECM-10 | requires | LI-ECM-04 |
| LTI-01 | requires | LI-ALL-01 |
| LTI-02 | requires | CI-1 |
| LTI-02 | requires | DI-1 |
| LTI-02 | requires | LI-ALL-01 |
| LTI-03 | requires | OPS-03 |
| LTI-04 | requires | DI-2 |
| LTI-04 | requires | SG-03 |
| LTI-04 | requires | SG-04 |
| MGD-01 | requires | LI-ALL-01 |
| MGD-02 | requires | LI-ALL-01 |
| MGD-03 | requires | LI-CS-05 |
| MGD-03 | requires | MGD-01 |
| MGD-03 | requires | MGD-02 |
| NTV-01 | requires | LI-ALL-01 |
| NTV-02 | requires | NTV-01 |
| NTV-03 | requires | LI-ALL-01 |
| NTV-04 | requires | LI-ALL-01 |
| NTV-05 | requires | NTV-01 |
| OPS-04 | requires | OPS-01 |
| OPS-04 | requires | OPS-02 |
| RF-1 | requires | CI-1 |
| RF-1 | requires | SG-04 |
| SG-03 | requires | SG-04 |
| TI-1 | requires | CI-1 |

## Soft dependencies (sequencing benefits, not gates)

| Feature | Relation | Related feature |
| --- | --- | --- |
| AIC-01 | benefits from | AIC-04 |
| AIC-01 | benefits from | COMP-01 |
| AIC-04 | benefits from | COMP-03 |
| AIC-04 | benefits from | OPS-04 |
| CI-1 | benefits from | OPS-01 |
| CI-2 | benefits from | LI-ECM-06 |
| COMP-01 | benefits from | CI-1 |
| COMP-01 | benefits from | DI-1 |
| COMP-01 | benefits from | DI-2 |
| COMP-02 | benefits from | CI-2 |
| COMP-02 | benefits from | LI-ECM-06 |
| COMP-03 | benefits from | OPS-01 |
| COMP-03 | benefits from | OPS-04 |
| COMP-04 | benefits from | OPS-02 |
| COMP-05 | benefits from | LI-VRS-01 |
| COMP-05 | benefits from | LI-VRS-02 |
| COMP-05 | benefits from | LI-VRS-03 |
| COMP-06 | benefits from | OPS-01 |
| COMP-06 | benefits from | OPS-02 |
| COMP-06 | benefits from | OPS-05 |
| DF-1 | benefits from | CI-1 |
| DF-1 | benefits from | LI-CS-05 |
| DI-1 | benefits from | OPS-01 |
| DI-2 | benefits from | SG-04 |
| DI-4 | benefits from | RF-1 |
| INT-01 | benefits from | LI-ALL-01 |
| INT-01 | benefits from | LI-CS-05 |
| INT-02 | benefits from | LI-CS-05 |
| INT-02 | benefits from | MGD-04 |
| INT-04 | benefits from | NTV-02 |
| LI-ECM-06 | benefits from | CI-2 |
| LI-ELX-08 | benefits from | LI-ELX-04 |
| MGD-04 | benefits from | DI-1 |
| MGD-04 | benefits from | MGD-01 |
| MGD-04 | benefits from | MGD-02 |
| NTV-05 | benefits from | NTV-03 |
| NTV-05 | benefits from | NTV-04 |
| OPS-01 | benefits from | COMP-03 |
| OPS-02 | benefits from | COMP-06 |
| OPS-02 | benefits from | OPS-01 |
| OPS-03 | benefits from | OPS-05 |
| OPS-05 | benefits from | OPS-01 |
| OPS-05 | benefits from | OPS-02 |
| RF-1 | benefits from | DI-1 |
| RF-1 | benefits from | SG-02 |
| SG-01 | benefits from | COMP-01 |
| SG-02 | benefits from | CI-1 |
| SG-02 | benefits from | SG-04 |
| SG-04 | benefits from | SG-02 |
| TI-1 | benefits from | DI-1 |

## Research prerequisites and alternatives (separate from hard DAG)

| ID | Research prerequisites | Alternatives / fallback | Parallelism / sequencing note |
| --- | --- | --- | --- |
| CI-1 | Separate owner authorization for Stage 6 and public Find Usages (WP-S24-3 remains unauthorized). | Backlog aliases LI-CS-01; do not duplicate delivery. | Parallel with DI-1 on the same C# semantic foundation, but share Roslyn/context changes through one reviewer. |
| DI-1 | Consumer scenario and local restore-artifact policy remain to be scoped. | Backlog alias LI-CS-02; cannot be satisfied by syntax-only PackageReference nodes. | Parallel with CI-1 because both extend the existing C# project model. |
| DI-2 | Local metadata loading boundary and package-to-assembly mapping policy. | Backlog alias LI-CS-03. | Can proceed independently of CI-1 once DI-1 identity exists. |
| CI-2 | R-COMP-01 competitive/technical landscape input; provider feasibility study (no provider selected). | Backlog alias LI-ECM-07; keep invokes-name structural facts as honest fallback. | Parallel with native structural work; do not block C#/interop waves on it. |
| RF-1 | Consumer scenario and declared change-kind contract. | Keep CompareCodeGraph as a separate primitive if full preflight is too broad. | Can share SG-04 with workspace experiment. |
| TI-1 | - | Backlog alias LI-CS-06. | Parallel with DI-2 after CI-1. |
| DI-3 | Per-package-manager policy selection and workspace-resolution semantics. | Backlog alias LI-ECM-08. | Can proceed independently after CI-2; does not gate managed .NET work. |
| DI-4 | Explicit old/new analysis-context contract. | Start with a read-only query over two pinned metadata contexts. | Parallel with RF-1; shares graph-delta concepts. |
| DF-1 | Consumer evidence and bounded value-origin contract study. | Keep returning dependency paths and signatures without data-flow claims. | Not scheduled in Waves 0-6. |
| LI-ELX-01 | - | - | Parallel with other Elixir Tier 1 items. |
| LI-ELX-02 | - | - | Parallel with LI-ELX-03/04/05. |
| LI-ELX-03 | - | - | Parallel with LI-ELX-01/02/04. |
| LI-ELX-04 | - | - | Parallel with other low Elixir items. |
| LI-ELX-05 | - | - | Parallel with LI-ELX-01/02/03. |
| LI-ELX-06 | Project-model design for Elixir. | - | Parallel with other Elixir items. |
| LI-ELX-07 | Grammar-shape survey for capture forms (backlog marks feasibility investigation required). | - | Parallel with LI-ELX-01/02/03/04/05/06. |
| LI-ELX-08 | Scope and provider selection study; depends on behaviour facts. | Keep declared behaviour links only. | Not scheduled. |
| LI-ECM-01 | - | - | Independent of C# waves. |
| LI-ECM-02 | - | - | Parallel with LI-ECM-01/05/09. |
| LI-ECM-03 | - | - | Parallel with other ECMAScript structural items. |
| LI-ECM-04 | Identity semantics ratification through the existing identity document. | Keep current name-based forms with explicit no-identity contract as fallback. | Runs in parallel with managed .NET Wave 2 work. |
| LI-ECM-05 | - | - | Parallel with LI-ECM-01/02/09. |
| LI-ECM-06 | Closure semantics study; new fact vocabulary version decision. | Keep EC-6D one-hop bounded join as accepted baseline. | Parallel with CI-2 only if vocabulary changes are coordinated. |
| LI-ECM-07 | - | - | Tracked with CI-2. |
| LI-ECM-08 | - | - | Tracked with DI-3. |
| LI-ECM-09 | - | - | Parallel with LI-ECM-01/02/05. |
| LI-ECM-10 | Identity-policy revision shared with LI-ECM-04. | Declare no independent identity for anonymous forms. | Parallel with LI-ECM-03/06 after identity decision. |
| LI-CS-04 | - | - | Parallel with CI-1 and DI-1. |
| LI-CS-05 | Cross-language signature-role semantics agreement (catalogue open question). | Keep returns/accepts NotProduced until semantics are decided. | Parallel with DI-2/TI-1; feeds MGD-03 and INT-02. |
| LI-CS-01 | - | - | Tracked with CI-1. |
| LI-CS-02 | - | - | Tracked with DI-1. |
| LI-CS-03 | - | - | Tracked with DI-2. |
| LI-CS-06 | - | - | Tracked with TI-1. |
| LI-VRS-01 | Semantic-enrichment gate and profile revision decision. | Keep external declarations deferred with explicit diagnostics. | Not scheduled. |
| LI-VRS-02 | - | - | Not scheduled. |
| LI-VRS-03 | Scope decision from LI-VRS-01. | - | Not scheduled. |
| LI-ALL-01 | Catalogue semantics, versioning and compatibility policy decision. | Keep hand-maintained matrices until catalog format is proven. | Can run in parallel with CI-1/DI-1 because it is documentation/runtime metadata. |
| LI-ALL-02 | Catalog format decision from LI-ALL-01. | Record catalog version in host configuration rather than publication. | Parallel with managed depth Wave 2. |
| COMP-01 | Corpus selection and oracle construction. | Reuse CI-1A R2 semantic corpus where independent review exists. | Can run alongside implementation once base features exist. |
| COMP-02 | Pinned website corpus and recorded answer classes. | - | Independent of managed-language work. |
| COMP-03 | Pinned environments and paired-task protocol. | Start with benchmark harness baselines; add agent study later. | Can run independently; feeds OPS-04. |
| COMP-04 | Survey instrument design. | - | Parallel with COMP-01/02. |
| COMP-05 | Verse profile stability. | Defer alongside Verse items. | Independent. |
| COMP-06 | Review of MCP dogfood limitations L-01..L-07 and current observations. | Treat COMP-06 as absorbed into OPS-01/OPS-02/OPS-05 stabilization. | Parallel with OPS work. |
| OPS-01 | Operational root-cause inspection of publication completeness state and refresh outcome semantics. | Keep stale refusal and require explicit re-index; document the limitation if root cause is deferred. | Independent of semantic feature waves; can run immediately. |
| OPS-02 | Confirm which anomalies are defects vs documented limits (inspect public surface, indexedFiles null). | Document every limitation in tool descriptions and guidance if behavior must remain. | Parallel with OPS-01/03/05 without shared code dependency. |
| OPS-03 | Release/version policy for independently versioned abstractions package. | Document version skew explicitly as preview policy if alignment is intentionally deferred. | Parallel with OPS-01/02. |
| OPS-04 | Paired-task protocol and consumer workload selection; coordinated with COMP-03. | Start with a single representative C# workflow before broad study. | Parallel with Wave 1 semantic work; uses stable baseline interfaces. |
| OPS-05 | - | Keep existing status fields and add human-readable remediation guidance only. | Parallel with OPS-01/02/03. |
| SG-01 | Separate owner authorization for S6.4 and Stage 6 scope; real-fixture D3 corpus. | Keep CI-1 partial and expose only qualified Stage 2.6 surfaces until evidence closes. | Separate qualification stream; can run alongside OPS Wave 0. |
| SG-02 | Solo/real consumer experiment and exit-criteria validation (workspace design). | Publish and query only immutable on-disk snapshots if overlay refresh proves too costly. | Parallel with RF-1/SG-04 design; shares publication delta semantics. |
| SG-03 | Consumer use case and retention failure contract; Gate B review. | Route queries per repository without a workspace manifest until a consumer needs composition. | Parallel with native structural wave; independent of language providers. |
| SG-04 | Delta schema and consumer bounds review (Gate C). | Expose per-publication diff queries without a durable ChangeSet contract. | Parallel with Wave 2 managed depth. |
| MGD-01 | R-INT-01 F# feasibility findings and provider/tooling choice. | Metadata-only F# public surface from compiled assemblies paired with C# semantic graph. | Feasibility runs in parallel with R-COMP-01; implementation independent of compiler-intelligence track. |
| MGD-02 | R-INT-01 VB.NET Roslyn reuse assessment and identity mapping. | Metadata-only VB public surface until full provider is justified. | Parallel with MGD-01 after shared capability model; coordinate identity changes. |
| MGD-03 | R-INT-01 cross-language identity and compilation-context findings. | Keep cross-language references metadata-only and avoid source-level binding claims. | Depends on both providers; do not block INT-01 or MGD-04. |
| MGD-04 | Scoped analysis-context contract and host-runtime fallback policy. | Keep documented host-runtime limitation with explicit per-publication warnings until fixed. | Parallel with DI-2/TI-1; uses C# fixtures independent of R-INT-01. |
| INT-01 | Declared-only fact vocabulary and evidence labels (no target binding claims). | Wait for native providers and extract both sides together, delaying managed value. | Independent of F#/VB and native feasibility; parallel with CI-1/DI-1 in C# plugin. |
| INT-02 | R-INT-01 ABI/marshalling modeling study and scope boundary. | Report declared marshalling attributes without compatibility judgments. | Parallel with managed depth; no native provider required for managed-side checks. |
| INT-03 | R-INT-01 target-binding feasibility and native build-metadata contract. | Keep managed and native boundary facts separate and let hosts correlate. | Depends on NTV-01; independent of F#/VB track. |
| INT-04 | Consumer scenario and bounded interop query contract. | Provide low-level traversal primitives and let hosts compose answers. | Longer-term; not a prerequisite for earlier interop slices. |
| NTV-01 | Recorded consumer use case (language roadmap prioritization principles); compile database fixture policy. | Start with C only if C++ template parsing scope is too broad. | Parallel with TS/JS semantic wave; independent of F#/VB research. |
| NTV-02 | Semantic provider feasibility study and consumer value evidence. | Stay structural with compile database facts; rely on external clang tooling for semantics. | Parallel with NTV-05/INT-03 once NTV-01 exists. |
| NTV-03 | Consumer use case evidence and macro-boundary scope decision. | Metadata-only Cargo graph without a Rust syntax provider. | Parallel with NTV-01/04; independent providers. |
| NTV-04 | Recorded consumer use case and Zig grammar/build.zig stability check. | Defer until a concrete Zig consumer exists. | Independent of other native providers. |
| NTV-05 | Ecosystem policy selection and no-network local-input contract. | Rely on NTV-01 compile database/CMake facts and Cargo metadata without unified package query. | Parallel with NTV-02/INT-03. |
| AIC-01 | R-COMP-01 positive feasibility and competitive value finding for compiler intelligence. | Keep compilation diagnostics internal to extraction coverage; let agents run compilers themselves. | If gated on, can run parallel with core managed depth; never blocks core waves. |
| AIC-02 | R-COMP-01 hypothesis H-02 positive finding on graph-grounded repair value. | Provide raw diagnostics and query primitives without a composed context pack. | Can run alongside RF-1 in core track; consumes but does not gate it. |
| AIC-03 | R-COMP-01 positive evaluation of corrective loop hypotheses H-02/H-05. | Leave before/after comparison to the agent using CompareCodeGraph/compiler output. | Parallel with core Wave 3/4 once RF-1 exists; never gates core. |
| AIC-04 | R-COMP-01 research design and paired-task protocol. | Use R-COMP-01's feasibility study alone and defer implementation harness. | May reuse OPS-04/COMP-03 measurement methodology. |
| AIC-05 | - | Agent/host applies edits; Andirit supplies evidence and verification. | None. |
| LTI-01 | Consumer interchange requirement and format mapping study. | Publish read-only custom JSON snapshot export (already landed) as the interchange format. | Independent of language/provider waves. |
| LTI-02 | Host/consumer demand and LSP capability mapping. | Keep MCP stdio and library embedding as the only consumption surfaces. | Independent of compiler track. |
| LTI-03 | Consumer workflow request and compatibility policy verification. | Keep snapshot export/import as a library primitive only. | Independent of language/provider waves. |
| LTI-04 | Concrete cross-repository query use case and mapping contract. | Manual host-side correlation across separate repository queries. | Long-term; not near-term. |
| LTI-05 | - | Deterministic name-pattern candidate search and bounded graph queries. | None. |
| LTI-06 | - | Add narrow typed query operations (agent query surface). | None. |

## Aliases and non-hard relations

- Aliases (`LI-CS-01` -> `CI-1`, `LI-CS-02` -> `DI-1`, `LI-CS-03` -> `DI-2`, `LI-CS-06` -> `TI-1`, `LI-ECM-07` -> `CI-2`, `LI-ECM-08` -> `DI-3`) do not create duplicate delivery edges.
- Conditional compiler-intelligence features depend only within their track and on core RF-1 (AIC-03); no core feature depends on any AIC feature.
- Research questions `COMP-01..06` have no hard feature dependencies; they inform decisions through R-COMP-01/R-INT-01.
