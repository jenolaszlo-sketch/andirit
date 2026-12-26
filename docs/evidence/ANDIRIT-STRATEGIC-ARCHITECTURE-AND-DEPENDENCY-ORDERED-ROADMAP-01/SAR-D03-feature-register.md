# SAR-D03 - Feature register overview

**Commission:** ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01  
**Baseline:** `1cc294898add89b2019442945b2280a7f6ed265d`  
**Machine-readable source of truth:** `feature-register.json`  
**Recorded:** 2026-12-26

This document summarizes the complete stable-ID register. Every entry has 1-5 scores with a rationale in each of the seven dimensions; the full rationale text lives in `feature-register.json` and is not duplicated here. No aggregate priority score is produced. Roadmap/backlog identifiers are not implementation authorization or implementation evidence.

## Register counts

| Measure | Count |
| --- | --- |
| Total register entries | 77 |
| Canonical scored features (excluding aliases) | 71 |
| Alias entries (no independent delivery) | 6 |
| Core-track canonical features across Waves 0-6 | 53 |
| Conditional compiler-intelligence track | 4 |
| Research-track questions (COMP-*) | 6 |
| Deferred candidates | 5 |
| Abandoned/rejected candidates | 3 |

All 44 existing stable-ID candidates found across `docs/agent-code-intelligence-roadmap.md`, `docs/languages/improvement-backlog.md` and `docs/languages/competitive-differentiation.md` are represented, plus 33 new family A-G candidates. Six backlog IDs are aliases of existing agent-roadmap IDs (DEC-09) and are preserved without double delivery.

## Alias mapping

| Alias ID | Canonical ID | Disposition |
| --- | --- | --- |
| LI-CS-01 | CI-1 | Alias; delivery tracked only under CI-1 |
| LI-CS-02 | DI-1 | Alias; delivery tracked only under DI-1 |
| LI-CS-03 | DI-2 | Alias; delivery tracked only under DI-2 |
| LI-CS-06 | TI-1 | Alias; delivery tracked only under TI-1 |
| LI-ECM-07 | CI-2 | Alias; delivery tracked only under CI-2 |
| LI-ECM-08 | DI-3 | Alias; delivery tracked only under DI-3 |

## Complete stable-ID index

### Family A

| ID | Candidate | Baseline | Wave/Track | Disposition | Scores (compact) | Hard deps | Alias of |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `OPS-01` | MCP freshness/currentness operational path repair | partial | W0 | near_term | Us=5 Ad=5 Di=3 Le=5 Co=3 Co=3 Ri=4 | - |  |
| `OPS-02` | MCP answer-contract fidelity and query ergonomics | partial | W0 | near_term | Us=5 Ad=5 Di=4 Le=4 Co=3 Co=3 Ri=3 | - |  |
| `OPS-03` | Release, package-version and shipped-defaults consistency | partial | W0 | near_term | Us=4 Ad=4 Di=2 Le=3 Co=2 Co=2 Ri=2 | - |  |
| `OPS-05` | MCP observability and self-diagnosis | partial | W0 | near_term | Us=4 Ad=4 Di=3 Le=4 Co=3 Co=2 Ri=3 | - |  |
| `LI-ALL-01` | Versioned machine-readable capability catalog | proposed | W1 | near_term | Us=4 Ad=3 Di=3 Le=5 Co=4 Co=3 Ri=4 | - |  |
| `OPS-04` | Controlled agent adoption and cost baseline | partial | W1 | near_term | Us=5 Ad=5 Di=3 Le=5 Co=3 Co=4 Ri=3 | OPS-01<br>OPS-02 |  |
| `LI-ALL-02` | Publication-bound coverage binding to catalog version | proposed | W2 | near_term | Us=4 Ad=3 Di=3 Le=3 Co=3 Co=3 Ri=4 | LI-ALL-01 |  |
| `COMP-03` | Measured indexing/query and agent workflow cost baseline | partial | research | research_track | Us=5 Ad=5 Di=3 Le=5 Co=3 Co=3 Ri=4 | - |  |
| `COMP-06` | Minimal MCP surface and embeddable-library boundary evaluation | partial | research | research_track | Us=4 Ad=4 Di=3 Le=4 Co=3 Co=2 Ri=3 | - |  |

### Family B

| ID | Candidate | Baseline | Wave/Track | Disposition | Scores (compact) | Hard deps | Alias of |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `SG-01` | CI-1A Stage 6 closure path and real-fixture D3 corpus | partial | W0 | near_term | Us=4 Ad=4 Di=4 Le=5 Co=5 Co=5 Ri=5 | - |  |
| `CI-1` | Public Find Usages and change impact for C# | partial | W1 | near_term | Us=5 Ad=5 Di=4 Le=5 Co=4 Co=4 Ri=4 | SG-01 |  |
| `DI-1` | NuGet declared-versus-evaluated dependency intelligence | partial | W1 | near_term | Us=5 Ad=5 Di=4 Le=4 Co=4 Co=3 Ri=4 | - |  |
| `LI-CS-01` | Public C# Find Usages (backlog alias) | partial | W1 | near_term | Us=5 Ad=5 Di=4 Le=5 Co=4 Co=4 Ri=4 | - | CI-1 |
| `LI-CS-02` | C# evaluated NuGet dependency graph (backlog alias) | partial | W1 | near_term | Us=5 Ad=5 Di=4 Le=4 Co=4 Co=3 Ri=4 | - | DI-1 |
| `DI-2` | External .NET API metadata joined to source usages | proposed | W2 | near_term | Us=4 Ad=4 Di=4 Le=4 Co=5 Co=4 Ri=5 | DI-1 |  |
| `LI-CS-03` | C# external API metadata (backlog alias) | proposed | W2 | near_term | Us=4 Ad=4 Di=4 Le=4 Co=5 Co=4 Ri=5 | - | DI-2 |
| `LI-CS-06` | C# test-impact candidate discovery (backlog alias) | partial | W2 | near_term | Us=5 Ad=5 Di=3 Le=4 Co=3 Co=3 Ri=4 | - | TI-1 |
| `SG-04` | Bounded structural graph change set between immutable publications | proposed | W2 | near_term | Us=5 Ad=4 Di=4 Le=5 Co=4 Co=4 Ri=4 | - |  |
| `TI-1` | Candidate test impact beyond the narrow exercised-by relation | partial | W2 | near_term | Us=5 Ad=5 Di=3 Le=4 Co=3 Co=3 Ri=4 | CI-1 |  |
| `DI-4` | Dependency upgrade impact analysis | proposed | W3 | near_term | Us=4 Ad=3 Di=4 Le=3 Co=4 Co=4 Ri=5 | DI-1<br>DI-2 |  |
| `RF-1` | Read-only refactoring preflight and graph verification | proposed | W3 | near_term | Us=5 Ad=4 Di=4 Le=4 Co=4 Co=4 Ri=4 | CI-1<br>SG-04 |  |
| `SG-02` | Transactional workspace overlay experiment | proposed | W3 | conditional | Us=4 Ad=3 Di=4 Le=5 Co=5 Co=5 Ri=5 | - |  |
| `SG-03` | Immutable multi-repository workspace composition (Gate B) | proposed | W4 | conditional | Us=4 Ad=3 Di=4 Le=4 Co=4 Co=4 Ri=4 | SG-04 |  |
| `DF-1` | Bounded data-flow and value-origin queries | proposed | deferred | deferred | Us=4 Ad=3 Di=3 Le=3 Co=5 Co=5 Ri=5 | - |  |

### Family C

| ID | Candidate | Baseline | Wave/Track | Disposition | Scores (compact) | Hard deps | Alias of |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `LI-CS-04` | C# enum member declarations | proposed | W1 | near_term | Us=3 Ad=4 Di=1 Le=1 Co=1 Co=1 Ri=1 | - |  |
| `LI-CS-05` | Cross-language signature roles and generic parameters | proposed | W2 | near_term | Us=4 Ad=4 Di=2 Le=4 Co=3 Co=2 Ri=3 | - |  |
| `MGD-04` | Multi-TFM/RID/BCL reference-context correctness | partial | W2 | near_term | Us=5 Ad=4 Di=3 Le=5 Co=4 Co=3 Ri=4 | - |  |
| `MGD-01` | F# language provider | unsupported | W3 | conditional | Us=4 Ad=4 Di=3 Le=4 Co=5 Co=5 Ri=5 | LI-ALL-01 |  |
| `MGD-02` | VB.NET language provider | unsupported | W3 | conditional | Us=3 Ad=3 Di=2 Le=3 Co=4 Co=4 Ri=4 | LI-ALL-01 |  |
| `MGD-03` | Cross-language .NET semantic interoperability | unsupported | W4 | conditional | Us=4 Ad=4 Di=4 Le=5 Co=5 Co=5 Ri=5 | MGD-01<br>MGD-02<br>LI-CS-05 |  |

### Family D

| ID | Candidate | Baseline | Wave/Track | Disposition | Scores (compact) | Hard deps | Alias of |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `INT-01` | Managed-side P/Invoke and native-boundary extraction | unsupported | W1 | near_term | Us=4 Ad=4 Di=4 Le=5 Co=2 Co=2 Ri=2 | - |  |
| `INT-02` | Native ABI and marshalling compatibility model | unsupported | W2 | conditional | Us=4 Ad=3 Di=4 Le=4 Co=5 Co=5 Ri=5 | INT-01 |  |
| `INT-03` | Managed-to-native target binding over build metadata | unsupported | W5 | conditional | Us=4 Ad=4 Di=4 Le=4 Co=5 Co=5 Ri=5 | INT-01<br>INT-02<br>NTV-01 |  |
| `INT-04` | End-to-end managed/native interop query surface | unsupported | W6 | conditional | Us=4 Ad=4 Di=4 Le=3 Co=4 Co=4 Ri=4 | INT-03 |  |

### Family E

| ID | Candidate | Baseline | Wave/Track | Disposition | Scores (compact) | Hard deps | Alias of |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `LI-ECM-04` | ECMAScript module-scoped declaration identity and merging policy | proposed | W2 | near_term | Us=4 Ad=4 Di=2 Le=5 Co=4 Co=3 Ri=4 | - |  |
| `LI-ECM-01` | ECMAScript enum member declarations | proposed | W3 | near_term | Us=3 Ad=4 Di=1 Le=1 Co=1 Co=1 Ri=1 | - |  |
| `LI-ECM-02` | ECMAScript parameter declarations | proposed | W3 | near_term | Us=4 Ad=4 Di=1 Le=2 Co=2 Co=2 Ri=2 | - |  |
| `LI-ECM-05` | ECMAScript decorator observations | proposed | W3 | near_term | Us=3 Ad=3 Di=1 Le=1 Co=2 Co=2 Ri=2 | - |  |
| `LI-ECM-09` | ECMAScript CommonJS export observations | proposed | W3 | near_term | Us=3 Ad=3 Di=1 Le=1 Co=2 Co=2 Ri=2 | - |  |
| `CI-2` | Resolved TypeScript/JavaScript calls and references | proposed | W4 | conditional | Us=5 Ad=5 Di=4 Le=5 Co=5 Co=5 Ri=5 | LI-ECM-04 |  |
| `LI-ECM-03` | ECMAScript generic parameter declarations | proposed | W4 | near_term | Us=3 Ad=3 Di=1 Le=2 Co=2 Co=2 Ri=2 | LI-ECM-02 |  |
| `LI-ECM-06` | Widened bounded TypeScript interface-binding join | partial | W4 | conditional | Us=4 Ad=4 Di=4 Le=3 Co=4 Co=4 Ri=4 | LI-ECM-04 |  |
| `LI-ECM-07` | Resolved TypeScript/JavaScript calls and references (LI alias) | proposed | W4 | conditional | Us=5 Ad=5 Di=4 Le=5 Co=5 Co=5 Ri=5 | - | CI-2 |
| `LI-ECM-10` | ECMAScript anonymous declaration identity | partial | W4 | conditional | Us=3 Ad=3 Di=2 Le=2 Co=3 Co=3 Ri=3 | LI-ECM-04 |  |
| `LI-ELX-01` | Elixir struct declarations and fields | proposed | W4 | near_term | Us=4 Ad=3 Di=2 Le=2 Co=1 Co=1 Ri=1 | - |  |
| `LI-ELX-02` | Elixir typespecs and type-alias declarations | proposed | W4 | near_term | Us=3 Ad=2 Di=2 Le=2 Co=3 Co=2 Ri=2 | - |  |
| `LI-ELX-03` | Elixir protocol implementations | partial | W4 | near_term | Us=4 Ad=3 Di=2 Le=2 Co=2 Co=2 Ri=2 | - |  |
| `LI-ELX-04` | Elixir behaviour declarations | proposed | W4 | near_term | Us=4 Ad=3 Di=2 Le=2 Co=1 Co=1 Ri=1 | - |  |
| `LI-ELX-05` | Elixir within-file alias expansion | partial | W4 | near_term | Us=3 Ad=3 Di=2 Le=2 Co=3 Co=2 Ri=2 | - |  |
| `LI-ELX-06` | Elixir mix.exs project metadata | proposed | W4 | near_term | Us=4 Ad=3 Di=2 Le=3 Co=3 Co=2 Ri=2 | - |  |
| `LI-ELX-07` | Elixir pipeline invocation observations | proposed | W4 | near_term | Us=4 Ad=3 Di=2 Le=2 Co=3 Co=2 Ri=2 | - |  |
| `NTV-01` | C/C++ structural provider with compile database | unsupported | W4 | conditional | Us=3 Ad=4 Di=2 Le=4 Co=4 Co=4 Ri=4 | LI-ALL-01 |  |
| `NTV-03` | Rust structural provider and Cargo metadata | unsupported | W4 | conditional | Us=3 Ad=3 Di=2 Le=3 Co=4 Co=4 Ri=4 | LI-ALL-01 |  |
| `NTV-04` | Zig structural provider and build.zig facts | unsupported | W4 | conditional | Us=2 Ad=2 Di=2 Le=2 Co=3 Co=3 Ri=3 | LI-ALL-01 |  |
| `DI-3` | npm and workspace dependency intelligence | proposed | W5 | conditional | Us=4 Ad=4 Di=3 Le=3 Co=5 Co=4 Ri=4 | CI-2<br>LI-ECM-04 |  |
| `LI-ECM-08` | npm and workspace dependency intelligence (LI alias) | proposed | W5 | conditional | Us=4 Ad=4 Di=3 Le=3 Co=5 Co=4 Ri=4 | - | DI-3 |
| `NTV-02` | C/C++ semantic provider (clang-based feasibility) | unsupported | W5 | conditional | Us=4 Ad=4 Di=3 Le=4 Co=5 Co=5 Ri=5 | NTV-01 |  |
| `NTV-05` | Native build and package dependency intelligence | unsupported | W5 | conditional | Us=3 Ad=3 Di=3 Le=3 Co=4 Co=4 Ri=4 | NTV-01 |  |
| `LI-ELX-08` | Bounded OTP supervision and framework architecture facts | proposed | deferred | deferred | Us=3 Ad=2 Di=2 Le=2 Co=5 Co=4 Ri=4 | - |  |
| `LI-VRS-01` | Verse written external-declaration observations | proposed | deferred | deferred | Us=2 Ad=1 Di=2 Le=1 Co=3 Co=3 Ri=2 | - |  |
| `LI-VRS-02` | Verse enumerator declarations | proposed | deferred | deferred | Us=2 Ad=1 Di=2 Le=1 Co=1 Co=1 Ri=1 | - |  |
| `LI-VRS-03` | Verse extension method observations | proposed | deferred | deferred | Us=2 Ad=1 Di=2 Le=1 Co=2 Co=2 Ri=2 | - |  |

### Family F

| ID | Candidate | Baseline | Wave/Track | Disposition | Scores (compact) | Hard deps | Alias of |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `AIC-01` | Publication-bound compiler and analyzer diagnostics facts | partial | conditional-compiler-intelligence | conditional | Us=4 Ad=4 Di=3 Le=5 Co=4 Co=4 Ri=4 | - |  |
| `AIC-02` | Graph-grounded corrective context pack | proposed | conditional-compiler-intelligence | conditional | Us=5 Ad=5 Di=4 Le=4 Co=4 Co=4 Ri=4 | AIC-01<br>AIC-04 |  |
| `AIC-03` | Post-edit diagnostic and graph verification loop | proposed | conditional-compiler-intelligence | conditional | Us=4 Ad=4 Di=3 Le=4 Co=4 Co=4 Ri=5 | AIC-02<br>RF-1 |  |
| `AIC-04` | Compiler-intelligence paired evaluation harness | proposed | conditional-compiler-intelligence | conditional | Us=4 Ad=4 Di=3 Le=5 Co=3 Co=3 Ri=3 | - |  |
| `AIC-05` | Autonomous automated fix application | unsupported | abandoned | abandoned | Us=2 Ad=2 Di=1 Le=1 Co=3 Co=3 Ri=5 | - |  |
| `COMP-01` | C# resolved-answer precision/recall oracle comparison | proposed | research | research_track | Us=5 Ad=4 Di=4 Le=5 Co=3 Co=3 Ri=4 | - |  |
| `COMP-02` | EC-6D interface-impact answer-shape comparison | proposed | research | research_track | Us=4 Ad=3 Di=4 Le=3 Co=2 Co=2 Ri=2 | - |  |
| `COMP-04` | Evidence-quality terminology mapping study | proposed | research | research_track | Us=4 Ad=3 Di=3 Le=3 Co=3 Co=2 Ri=3 | - |  |
| `COMP-05` | Verse structural coverage comparison | proposed | research | research_track | Us=2 Ad=1 Di=2 Le=1 Co=2 Co=2 Ri=2 | - |  |

### Family G

| ID | Candidate | Baseline | Wave/Track | Disposition | Scores (compact) | Hard deps | Alias of |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `LTI-01` | Standard symbol-index interchange (SCIP/LSIF-class export/import) | unsupported | W6 | conditional | Us=3 Ad=3 Di=3 Le=3 Co=4 Co=4 Ri=3 | LI-ALL-01 |  |
| `LTI-02` | Read-only LSP adapter over bounded graph queries | unsupported | W6 | conditional | Us=4 Ad=3 Di=2 Le=3 Co=4 Co=4 Ri=3 | CI-1<br>DI-1<br>LI-ALL-01 |  |
| `LTI-03` | CI index-in-CI / query-locally published snapshot workflow | partial | W6 | conditional | Us=3 Ad=3 Di=3 Le=3 Co=2 Co=2 Ri=2 | OPS-03 |  |
| `LTI-04` | Evidenced cross-repository federation | unsupported | W6 | conditional | Us=4 Ad=3 Di=4 Le=3 Co=5 Co=5 Ri=5 | SG-03<br>SG-04<br>DI-2 |  |
| `LTI-05` | Embeddings and vector search over code facts | unsupported | abandoned | abandoned | Us=2 Ad=2 Di=1 Le=1 Co=4 Co=4 Ri=5 | - |  |
| `LTI-06` | Textual query language for Andirit graphs | unsupported | abandoned | abandoned | Us=2 Ad=3 Di=1 Le=2 Co=3 Co=3 Ri=3 | - |  |

## Reading the scores

- First four dimensions (usefulness, adoption, differentiation, leverage): **5 is strongest**.
- Last three dimensions (complexity, cost, risk): **5 is highest burden/risk**.
- Compact columns abbreviate `Us`=usefulness, `Ad`=adoption, `Di`=differentiation, `Le`=leverage, `Co`=complexity, `Cs`=cost, `Ri`=risk; exact keys and rationales are in `feature-register.json`.
- A high score is not a scheduling decision; wave placement also requires dependencies, evidence gates and research prerequisites.
