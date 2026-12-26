# SAR-D06 - Evaluated Waves 0-6 and conditional compiler-intelligence track

**Machine-readable source of truth:** `roadmap-waves.json`  
**Status:** evaluated, reordered, provisional; no implementation authorized by wave placement.

## Evaluation of the provisional model

The provisional Waves 0-6 plus conditional compiler-intelligence track were accepted in structure but reordered and gated per DEC-07/DEC-08. Key changes: operational truth and evidence closure are explicitly Wave 0; C# managed depth and a managed-side interop probe are Wave 1; research-gated language/provider candidates are placed only after their own identity/feasibility gates; native structural precedes native semantic; longer-term interchange/federation moves to Wave 6. The conditional compiler track runs only after R-COMP-01 and has no core dependents.

## Wave 0 - Evidence truth, operational adoption, and contract hygiene (`W0`)

**Provisional role:** Reconciled first wave; no new semantic feature claims.

**Goal:** Make the current product trustworthy to use and measure: close the CI-1A Stage 6 evidence path if authorized, repair MCP freshness/currentness and answer-contract anomalies, align release/version/defaults, and add self-diagnosis.

**Features:** `SG-01`, `OPS-01`, `OPS-02`, `OPS-03`, `OPS-05`

**Why this order:** Two self-hosted repositories reported Stale with default queries refusing; adoption claims and controlled measurement cannot rest on unusable or ambiguous answers.

**Entry criteria:**
- Baseline evidence classification recorded (SAR-D01).
- Separate authorization exists for SG-01/Stage 6 work; OPS items may proceed independently.

**Exit criteria:**
- OPS-01: self-hosted repositories can reach a truthful Current state or refusal diagnostics explain why not without weakening freshness refusal.
- OPS-02: observed kind/seed/truncation/inspect anomalies are either corrected with regression witnesses or documented in tool descriptions and guidance.
- OPS-03: package versions, README advertised version and shipped defaults are reconciled or explicitly documented.
- OPS-05: status/refresh diagnostics distinguish incompleteness, staleness, scope and coverage with truthful null fields.
- SG-01: separately authorized Stage 6 evidence path status recorded; no public Find Usages claim before closure.

| ID | Candidate | Baseline | Disposition | Hard deps | Scores |
| --- | --- | --- | --- | --- | --- |
| `SG-01` | CI-1A Stage 6 closure path and real-fixture D3 corpus | partial | near_term | - | Us=4 Ad=4 Di=4 Le=5 Co=5 Co=5 Ri=5 |
| `OPS-01` | MCP freshness/currentness operational path repair | partial | near_term | - | Us=5 Ad=5 Di=3 Le=5 Co=3 Co=3 Ri=4 |
| `OPS-02` | MCP answer-contract fidelity and query ergonomics | partial | near_term | - | Us=5 Ad=5 Di=4 Le=4 Co=3 Co=3 Ri=3 |
| `OPS-03` | Release, package-version and shipped-defaults consistency | partial | near_term | - | Us=4 Ad=4 Di=2 Le=3 Co=2 Co=2 Ri=2 |
| `OPS-05` | MCP observability and self-diagnosis | partial | near_term | - | Us=4 Ad=4 Di=3 Le=4 Co=3 Co=2 Ri=3 |

## Wave 1 - Managed C# depth, capability contract, and managed-side interop probe (`W1`)

**Provisional role:** Core value wave; C# semantic depth and a deliberately managed-only interop slice.

**Goal:** Deliver high-value C# agent answers (public Find Usages, evaluated NuGet provenance) on accepted evidence, establish the capability catalog, add enum members, and prove declared managed-side interop extraction before cross-language .NET work.

**Features:** `CI-1`, `DI-1`, `LI-CS-04`, `LI-ALL-01`, `INT-01`, `OPS-04`

**Why this order:** C# is the only semantic provider and carries immediate agent value; managed-side interop is low-complexity and does not require F#/VB or native providers.

**Entry criteria:**
- W0 operational/evidence gates satisfied where relevant.
- CI-1 public surface remains behind SG-01 closure and separate authorization.

**Exit criteria:**
- CI-1 public occurrence query or qualified interim closure with separate authorization; no false unused claims.
- DI-1 distinguishes declared and evaluated restore evidence with per-context bounds.
- INT-01 publishes declared P/Invoke/native-boundary facts without guessed native targets.
- LI-ALL-01 catalog format and versioning decision accepted; OPS-04 baseline measured against current answers.

| ID | Candidate | Baseline | Disposition | Hard deps | Scores |
| --- | --- | --- | --- | --- | --- |
| `CI-1` | Public Find Usages and change impact for C# | partial | near_term | SG-01 | Us=5 Ad=5 Di=4 Le=5 Co=4 Co=4 Ri=4 |
| `DI-1` | NuGet declared-versus-evaluated dependency intelligence | partial | near_term | - | Us=5 Ad=5 Di=4 Le=4 Co=4 Co=3 Ri=4 |
| `LI-CS-04` | C# enum member declarations | proposed | near_term | - | Us=3 Ad=4 Di=1 Le=1 Co=1 Co=1 Ri=1 |
| `LI-ALL-01` | Versioned machine-readable capability catalog | proposed | near_term | - | Us=4 Ad=3 Di=3 Le=5 Co=4 Co=3 Ri=4 |
| `INT-01` | Managed-side P/Invoke and native-boundary extraction | unsupported | near_term | - | Us=4 Ad=4 Di=4 Le=5 Co=2 Co=2 Ri=2 |
| `OPS-04` | Controlled agent adoption and cost baseline | partial | near_term | OPS-01, OPS-02 | Us=5 Ad=5 Di=3 Le=5 Co=3 Co=4 Ri=3 |

## Wave 2 - Managed depth, verification primitives, and managed-language context correctness (`W2`)

**Provisional role:** Extends Wave 1 with dependencies, tests, delta, ABI, and identity contracts.

**Goal:** Add external .NET API metadata, candidate test impact, cross-language signature-role semantics, multi-TFM/BCL context correctness, bounded structural graph delta, managed-side ABI compatibility modeling, publication-bound coverage, and the ECMAScript identity decision.

**Features:** `DI-2`, `TI-1`, `LI-CS-05`, `LI-ALL-02`, `SG-04`, `INT-02`, `LI-ECM-04`, `MGD-04`

**Why this order:** These features either depend on Wave 1 outputs or unblock later interop/refactoring/Typescript work without requiring new language providers.

**Entry criteria:**
- DI-1 and CI-1 outputs available as stated by hard dependencies.
- LI-ALL-01 catalog format available for LI-ALL-02.

**Exit criteria:**
- DI-2 and TI-1 preserve explicit ambiguity and proven-vs-candidate separation.
- SG-04 GraphChangeSet is bounded, evidence-preserving and distinguishes unavailable/incompatible history.
- MGD-04 records analysis context per TFM/RID with honest unresolved counts.
- LI-CS-05 role semantics decided and published; LI-ECM-04 identity policy ratified; LI-ALL-02 refuses retroactive claims.

| ID | Candidate | Baseline | Disposition | Hard deps | Scores |
| --- | --- | --- | --- | --- | --- |
| `DI-2` | External .NET API metadata joined to source usages | proposed | near_term | DI-1 | Us=4 Ad=4 Di=4 Le=4 Co=5 Co=4 Ri=5 |
| `TI-1` | Candidate test impact beyond the narrow exercised-by relation | partial | near_term | CI-1 | Us=5 Ad=5 Di=3 Le=4 Co=3 Co=3 Ri=4 |
| `LI-CS-05` | Cross-language signature roles and generic parameters | proposed | near_term | - | Us=4 Ad=4 Di=2 Le=4 Co=3 Co=2 Ri=3 |
| `LI-ALL-02` | Publication-bound coverage binding to catalog version | proposed | near_term | LI-ALL-01 | Us=4 Ad=3 Di=3 Le=3 Co=3 Co=3 Ri=4 |
| `SG-04` | Bounded structural graph change set between immutable publications | proposed | near_term | - | Us=5 Ad=4 Di=4 Le=5 Co=4 Co=4 Ri=4 |
| `INT-02` | Native ABI and marshalling compatibility model | unsupported | conditional | INT-01 | Us=4 Ad=3 Di=4 Le=4 Co=5 Co=5 Ri=5 |
| `LI-ECM-04` | ECMAScript module-scoped declaration identity and merging policy | proposed | near_term | - | Us=4 Ad=4 Di=2 Le=5 Co=4 Co=3 Ri=4 |
| `MGD-04` | Multi-TFM/RID/BCL reference-context correctness | partial | near_term | - | Us=5 Ad=4 Di=3 Le=5 Co=4 Co=3 Ri=4 |

## Wave 3 - Refactoring verification, TypeScript structural completion, and managed-language feasibility (`W3`)

**Provisional role:** Read-only verification plus research-gated provider entries and low-risk structural wins.

**Goal:** Deliver read-only refactoring preflight, dependency upgrade impact, bounded workspace experiment, research-gated F#/VB provider entries, and low-complexity TS/JS structural items.

**Features:** `RF-1`, `DI-4`, `SG-02`, `MGD-01`, `MGD-02`, `LI-ECM-01`, `LI-ECM-02`, `LI-ECM-05`, `LI-ECM-09`

**Why this order:** Wave 3 consumes Wave 2 primitives; provider implementation is isolated behind research evidence while low-risk language completion proceeds in parallel.

**Entry criteria:**
- CI-1 and SG-04 available for RF-1; DI-1 and DI-2 available for DI-4.
- R-INT-01 feasibility findings available before scheduling MGD-01/MGD-02 implementation.

**Exit criteria:**
- RF-1 never mutates source and never claims safety from an empty result.
- DI-4 states static-compatibility limits explicitly.
- MGD-01/MGD-02 are scheduled only after positive R-INT-01 evidence and capability-catalog binding.
- SG-02 experiment measures exit criteria or is stopped; TS/JS member items carry positive/negative fixtures.

| ID | Candidate | Baseline | Disposition | Hard deps | Scores |
| --- | --- | --- | --- | --- | --- |
| `RF-1` | Read-only refactoring preflight and graph verification | proposed | near_term | CI-1, SG-04 | Us=5 Ad=4 Di=4 Le=4 Co=4 Co=4 Ri=4 |
| `DI-4` | Dependency upgrade impact analysis | proposed | near_term | DI-1, DI-2 | Us=4 Ad=3 Di=4 Le=3 Co=4 Co=4 Ri=5 |
| `SG-02` | Transactional workspace overlay experiment | proposed | conditional | - | Us=4 Ad=3 Di=4 Le=5 Co=5 Co=5 Ri=5 |
| `MGD-01` | F# language provider | unsupported | conditional | LI-ALL-01 | Us=4 Ad=4 Di=3 Le=4 Co=5 Co=5 Ri=5 |
| `MGD-02` | VB.NET language provider | unsupported | conditional | LI-ALL-01 | Us=3 Ad=3 Di=2 Le=3 Co=4 Co=4 Ri=4 |
| `LI-ECM-01` | ECMAScript enum member declarations | proposed | near_term | - | Us=3 Ad=4 Di=1 Le=1 Co=1 Co=1 Ri=1 |
| `LI-ECM-02` | ECMAScript parameter declarations | proposed | near_term | - | Us=4 Ad=4 Di=1 Le=2 Co=2 Co=2 Ri=2 |
| `LI-ECM-05` | ECMAScript decorator observations | proposed | near_term | - | Us=3 Ad=3 Di=1 Le=1 Co=2 Co=2 Ri=2 |
| `LI-ECM-09` | ECMAScript CommonJS export observations | proposed | near_term | - | Us=3 Ad=3 Di=1 Le=1 Co=2 Co=2 Ri=2 |

## Wave 4 - TypeScript/JavaScript semantic binding, cross-language .NET interop, native structural providers, and Elixir modernization (`W4`)

**Provisional role:** Breadth wave; several research-gated tracks run in parallel after their own prerequisites.

**Goal:** Add resolved TS/JS call/reference binding only after provider feasibility, cross-language C#/VB/F# semantic interop after provider entries, C/C++/Rust/Zig structural providers with consumer evidence, immutable multi-repository composition, and Elixir Tier 1 improvements.

**Features:** `CI-2`, `LI-ECM-06`, `LI-ECM-03`, `LI-ECM-10`, `LI-ELX-01`, `LI-ELX-02`, `LI-ELX-03`, `LI-ELX-04`, `LI-ELX-05`, `LI-ELX-06`, `LI-ELX-07`, `NTV-01`, `NTV-03`, `NTV-04`, `SG-03`, `MGD-03`

**Why this order:** Multiple independent tracks converge here only after identity/provider/consumer evidence; keeping them in one wave emphasizes parallelism rather than a single serial queue.

**Entry criteria:**
- LI-ECM-04 identity policy and provider-feasibility evidence for CI-2/LI-ECM-06.
- MGD-01/MGD-02 and LI-CS-05 complete for MGD-03.
- NTV providers require a recorded consumer use case and LI-ALL-01 catalog binding.

**Exit criteria:**
- CI-2/LI-ECM-06 fail closed on aliases, shadowing, dynamic calls and re-export ambiguity.
- MGD-03 preserves language provenance and context validity across C#/VB/F#.
- Native structural providers report preprocessor/macro/build-metadata limits honestly.
- SG-03 composition rejects mismatched source state and never falls through on retention failure.
- Elixir items have deterministic fixtures and stale-removal coverage.

| ID | Candidate | Baseline | Disposition | Hard deps | Scores |
| --- | --- | --- | --- | --- | --- |
| `CI-2` | Resolved TypeScript/JavaScript calls and references | proposed | conditional | LI-ECM-04 | Us=5 Ad=5 Di=4 Le=5 Co=5 Co=5 Ri=5 |
| `LI-ECM-06` | Widened bounded TypeScript interface-binding join | partial | conditional | LI-ECM-04 | Us=4 Ad=4 Di=4 Le=3 Co=4 Co=4 Ri=4 |
| `LI-ECM-03` | ECMAScript generic parameter declarations | proposed | near_term | LI-ECM-02 | Us=3 Ad=3 Di=1 Le=2 Co=2 Co=2 Ri=2 |
| `LI-ECM-10` | ECMAScript anonymous declaration identity | partial | conditional | LI-ECM-04 | Us=3 Ad=3 Di=2 Le=2 Co=3 Co=3 Ri=3 |
| `LI-ELX-01` | Elixir struct declarations and fields | proposed | near_term | - | Us=4 Ad=3 Di=2 Le=2 Co=1 Co=1 Ri=1 |
| `LI-ELX-02` | Elixir typespecs and type-alias declarations | proposed | near_term | - | Us=3 Ad=2 Di=2 Le=2 Co=3 Co=2 Ri=2 |
| `LI-ELX-03` | Elixir protocol implementations | partial | near_term | - | Us=4 Ad=3 Di=2 Le=2 Co=2 Co=2 Ri=2 |
| `LI-ELX-04` | Elixir behaviour declarations | proposed | near_term | - | Us=4 Ad=3 Di=2 Le=2 Co=1 Co=1 Ri=1 |
| `LI-ELX-05` | Elixir within-file alias expansion | partial | near_term | - | Us=3 Ad=3 Di=2 Le=2 Co=3 Co=2 Ri=2 |
| `LI-ELX-06` | Elixir mix.exs project metadata | proposed | near_term | - | Us=4 Ad=3 Di=2 Le=3 Co=3 Co=2 Ri=2 |
| `LI-ELX-07` | Elixir pipeline invocation observations | proposed | near_term | - | Us=4 Ad=3 Di=2 Le=2 Co=3 Co=2 Ri=2 |
| `NTV-01` | C/C++ structural provider with compile database | unsupported | conditional | LI-ALL-01 | Us=3 Ad=4 Di=2 Le=4 Co=4 Co=4 Ri=4 |
| `NTV-03` | Rust structural provider and Cargo metadata | unsupported | conditional | LI-ALL-01 | Us=3 Ad=3 Di=2 Le=3 Co=4 Co=4 Ri=4 |
| `NTV-04` | Zig structural provider and build.zig facts | unsupported | conditional | LI-ALL-01 | Us=2 Ad=2 Di=2 Le=2 Co=3 Co=3 Ri=3 |
| `SG-03` | Immutable multi-repository workspace composition (Gate B) | proposed | conditional | SG-04 | Us=4 Ad=3 Di=4 Le=4 Co=4 Co=4 Ri=4 |
| `MGD-03` | Cross-language .NET semantic interoperability | unsupported | conditional | MGD-01, MGD-02, LI-CS-05 | Us=4 Ad=4 Di=4 Le=5 Co=5 Co=5 Ri=5 |

## Wave 5 - Native semantic depth, native target binding, and npm dependency intelligence (`W5`)

**Provisional role:** Deep follow-ons that require Wave 4 native/TS foundations.

**Goal:** Extend C/C++ structural support to a conditional semantic provider, add native dependency intelligence, bind managed P/Invoke declarations to native targets using compile-database facts, and add npm/workspace dependency intelligence after TS/JS binding.

**Features:** `NTV-02`, `NTV-05`, `DI-3`, `INT-03`

**Why this order:** These are high-cost integrations over Wave 4 primitives; each has its own research or feasibility gate.

**Entry criteria:**
- NTV-01 available for NTV-02/NTV-05/INT-03; CI-2 and LI-ECM-04 available for DI-3.
- Separate feasibility evidence for NTV-02 and per-package-manager policy for DI-3.

**Exit criteria:**
- NTV-02 either provides bounded deterministic semantics with honest unknowns or is deferred/stopped.
- NTV-05 separates manifests from resolved build metadata without network access.
- INT-03 binds only with explicit platform/library evidence and reports unmatched states.
- DI-3 preserves per-manager policy and stale-lockfile honesty.

| ID | Candidate | Baseline | Disposition | Hard deps | Scores |
| --- | --- | --- | --- | --- | --- |
| `NTV-02` | C/C++ semantic provider (clang-based feasibility) | unsupported | conditional | NTV-01 | Us=4 Ad=4 Di=3 Le=4 Co=5 Co=5 Ri=5 |
| `NTV-05` | Native build and package dependency intelligence | unsupported | conditional | NTV-01 | Us=3 Ad=3 Di=3 Le=3 Co=4 Co=4 Ri=4 |
| `DI-3` | npm and workspace dependency intelligence | proposed | conditional | CI-2, LI-ECM-04 | Us=4 Ad=4 Di=3 Le=3 Co=5 Co=4 Ri=4 |
| `INT-03` | Managed-to-native target binding over build metadata | unsupported | conditional | INT-01, INT-02, NTV-01 | Us=4 Ad=4 Di=4 Le=4 Co=5 Co=5 Ri=5 |

## Wave 6 - Longer-term interoperability and ecosystem surfaces (`W6`)

**Provisional role:** Speculative/longer-term candidates requiring a concrete consumer request.

**Goal:** Evaluate standard symbol-index interchange, a read-only LSP adapter, productized CI snapshot distribution, evidenced cross-repository federation, and an end-to-end managed/native interop query surface.

**Features:** `INT-04`, `LTI-01`, `LTI-02`, `LTI-03`, `LTI-04`

**Why this order:** Longer-term reach should not consume capacity before managed depth, operational trust, and evidence foundations are proven.

**Entry criteria:**
- Core semantic and capability foundations stable; a recorded external consumer request for each item.

**Exit criteria:**
- Each item either demonstrates a consumer and fidelity/evidence preservation or remains deferred.
- Federation never binds without mapping/version evidence; interop queries retain unresolved frontiers.

| ID | Candidate | Baseline | Disposition | Hard deps | Scores |
| --- | --- | --- | --- | --- | --- |
| `INT-04` | End-to-end managed/native interop query surface | unsupported | conditional | INT-03 | Us=4 Ad=4 Di=4 Le=3 Co=4 Co=4 Ri=4 |
| `LTI-01` | Standard symbol-index interchange (SCIP/LSIF-class export/import) | unsupported | conditional | LI-ALL-01 | Us=3 Ad=3 Di=3 Le=3 Co=4 Co=4 Ri=3 |
| `LTI-02` | Read-only LSP adapter over bounded graph queries | unsupported | conditional | CI-1, DI-1, LI-ALL-01 | Us=4 Ad=3 Di=2 Le=3 Co=4 Co=4 Ri=3 |
| `LTI-03` | CI index-in-CI / query-locally published snapshot workflow | partial | conditional | OPS-03 | Us=3 Ad=3 Di=3 Le=3 Co=2 Co=2 Ri=2 |
| `LTI-04` | Evidenced cross-repository federation | unsupported | conditional | SG-03, SG-04, DI-2 | Us=4 Ad=3 Di=4 Le=3 Co=5 Co=5 Ri=5 |

## Conditional compiler-intelligence track

Only pursue if the successor research commission returns positive feasibility and competitive-value evidence for graph-grounded compiler corrective workflows.

- Gate commission: `R-COMP-01` (`ANDIRIT-COMPETITIVE-LANDSCAPE-AND-GRAPH-DRIVEN-COMPILER-INTELLIGENCE-FEASIBILITY-01`)
- Brief: `SAR-D08-research-brief-competitive-compiler-intelligence.md`
- Does not depend on: ANDIRIT-FSHARP-VBNET-AND-MANAGED-NATIVE-SEMANTIC-INTEROPERABILITY-FEASIBILITY-01
- Negative branch: If R-COMP-01 is negative or inconclusive, AIC-01..AIC-04 remain unfunded/deferred and must not enter Waves 0-6. Negative findings never invalidate managed .NET, interop, native structural, or operational adoption priorities.

### Phase C0 - `AIC-04`, `AIC-01`

- Entry gate: R-COMP-01 positive finding and separate owner authorization
- Goal: Build paired evaluation harness and publication-bound compiler/analyzer diagnostic facts.
- Features: `AIC-04`, `AIC-01`
- Exit criteria: Harness reviewed against oracle-independent rules; diagnostics carry analysis-context validity and provenance.

### Phase C1 - `AIC-02`

- Entry gate: C0 exit plus positive H-02 evidence on diagnostic-localized context value
- Goal: Assemble read-only graph-grounded corrective context slices.
- Features: `AIC-02`
- Exit criteria: Bounded context pack improves paired repair outcomes without hiding unknowns.

### Phase C2 - `AIC-03`

- Entry gate: C1 exit and core RF-1 available
- Goal: Verify before/after diagnostics and structural change for agent-performed edits.
- Features: `AIC-03`
- Exit criteria: Verification never equates unchanged diagnostics with behavioral safety; read-only boundary preserved.

Rejected within family F: `AIC-05` (autonomous fix application).

## Research track and deferred/abandoned lists

Research questions (no wave): `COMP-01`, `COMP-02`, `COMP-03`, `COMP-04`, `COMP-05`, `COMP-06`. Mapping: R-COMP-01 evaluates COMP-01..COMP-06 on a scoped basis; R-INT-01 carries managed-language/interop hypotheses and may consume relevant COMP evidence without hard dependency.

Deferred: `DF-1`, `LI-ELX-08`, `LI-VRS-01`, `LI-VRS-02`, `LI-VRS-03`.

Abandoned/rejected: `AIC-05`, `LTI-05`, `LTI-06`.

## Aliases

| Alias | Canonical | Notes |
| --- | --- | --- |
| LI-CS-01 | CI-1 | Same wave as canonical; no independent delivery |
| LI-CS-02 | DI-1 | Same wave as canonical; no independent delivery |
| LI-CS-03 | DI-2 | Same wave as canonical; no independent delivery |
| LI-CS-06 | TI-1 | Same wave as canonical; no independent delivery |
| LI-ECM-07 | CI-2 | Same wave as canonical; no independent delivery |
| LI-ECM-08 | DI-3 | Same wave as canonical; no independent delivery |
