# SAR-D05 - Family A-G evaluation

**Baseline:** `1cc294898add89b2019442945b2280a7f6ed265d`  
**Recorded:** 2026-12-26  
**Full scores/rationales:** `feature-register.json`; **waves:** `roadmap-waves.json`

Scores: first four dimensions (usefulness, adoption, differentiation, leverage) 5=strongest; last three (complexity, cost, risk) 5=highest burden. No aggregate priority score is used.

## Family A - Operational maturity and adoption

Evidence at baseline is unambiguous: the MCP server and dogfooding work exist, yet both self-hosted repositories reported `Stale` with default `require_current` refusal, refresh did not explain convergence, several tool answer shapes are misleading, and package/README versions drift. Operational trust is therefore the first strategic constraint, not a footnote.

Wave 0 places OPS-01 (freshness/currentness path), OPS-02 (contract fidelity), OPS-03 (version/defaults consistency) and OPS-05 (observability/self-diagnosis) before feature expansion. OPS-04 moves to Wave 1 because a controlled adoption/cost baseline needs current answers. COMP-03 and COMP-06 remain research questions feeding measurement and MCP surface evaluation.

| ID | Baseline | Disposition | Wave/Track | Scores | Alias of |
| --- | --- | --- | --- | --- | --- |
| `OPS-01` | partial | near_term | W0 | Us=5 Ad=5 Di=3 Le=5 Co=3 Co=3 Ri=4 | - |
| `OPS-02` | partial | near_term | W0 | Us=5 Ad=5 Di=4 Le=4 Co=3 Co=3 Ri=3 | - |
| `OPS-03` | partial | near_term | W0 | Us=4 Ad=4 Di=2 Le=3 Co=2 Co=2 Ri=2 | - |
| `OPS-05` | partial | near_term | W0 | Us=4 Ad=4 Di=3 Le=4 Co=3 Co=2 Ri=3 | - |
| `LI-ALL-01` | proposed | near_term | W1 | Us=4 Ad=3 Di=3 Le=5 Co=4 Co=3 Ri=4 | - |
| `OPS-04` | partial | near_term | W1 | Us=5 Ad=5 Di=3 Le=5 Co=3 Co=4 Ri=3 | - |
| `LI-ALL-02` | proposed | near_term | W2 | Us=4 Ad=3 Di=3 Le=3 Co=3 Co=3 Ri=4 | - |
| `COMP-03` | partial | research_track | research | Us=5 Ad=5 Di=3 Le=5 Co=3 Co=3 Ri=4 | - |
| `COMP-06` | partial | research_track | research | Us=4 Ad=4 Di=3 Le=4 Co=3 Co=2 Ri=3 | - |

## Family B - Semantic graph foundations

The graph foundation is unusually strong in publication/freshness semantics and C# Roslyn extraction, but the highest-value agent features are only partial: CI-1A Stage 2/S6.3 is accepted with qualifications, public Find Usages is absent, NuGet facts are declared/currency-only, test impact is narrow, and graph delta/workspace composition are unimplemented.

SG-01 closes the Stage 6 evidence path as a separately authorized gate. CI-1 and DI-1 are the two clearest Wave 1 agent-value slices. SG-04 (bounded structural change set) is a Wave 2 primitive that unlocks RF-1 and workspace composition; SG-02 (workspace overlay) stays experimental and SG-03 (immutable composition) follows only after delta and consumer evidence. DF-1 is deferred for lack of consumer evidence and high semantic risk; its identifier is explicitly disambiguated from CI-1A residual-risk labels.

| ID | Baseline | Disposition | Wave/Track | Scores | Alias of |
| --- | --- | --- | --- | --- | --- |
| `SG-01` | partial | near_term | W0 | Us=4 Ad=4 Di=4 Le=5 Co=5 Co=5 Ri=5 | - |
| `CI-1` | partial | near_term | W1 | Us=5 Ad=5 Di=4 Le=5 Co=4 Co=4 Ri=4 | - |
| `DI-1` | partial | near_term | W1 | Us=5 Ad=5 Di=4 Le=4 Co=4 Co=3 Ri=4 | - |
| `LI-CS-01` | partial | near_term | W1 | Us=5 Ad=5 Di=4 Le=5 Co=4 Co=4 Ri=4 | CI-1 |
| `LI-CS-02` | partial | near_term | W1 | Us=5 Ad=5 Di=4 Le=4 Co=4 Co=3 Ri=4 | DI-1 |
| `DI-2` | proposed | near_term | W2 | Us=4 Ad=4 Di=4 Le=4 Co=5 Co=4 Ri=5 | - |
| `LI-CS-03` | proposed | near_term | W2 | Us=4 Ad=4 Di=4 Le=4 Co=5 Co=4 Ri=5 | DI-2 |
| `LI-CS-06` | partial | near_term | W2 | Us=5 Ad=5 Di=3 Le=4 Co=3 Co=3 Ri=4 | TI-1 |
| `SG-04` | proposed | near_term | W2 | Us=5 Ad=4 Di=4 Le=5 Co=4 Co=4 Ri=4 | - |
| `TI-1` | partial | near_term | W2 | Us=5 Ad=5 Di=3 Le=4 Co=3 Co=3 Ri=4 | - |
| `DI-4` | proposed | near_term | W3 | Us=4 Ad=3 Di=4 Le=3 Co=4 Co=4 Ri=5 | - |
| `RF-1` | proposed | near_term | W3 | Us=5 Ad=4 Di=4 Le=4 Co=4 Co=4 Ri=4 | - |
| `SG-02` | proposed | conditional | W3 | Us=4 Ad=3 Di=4 Le=5 Co=5 Co=5 Ri=5 | - |
| `SG-03` | proposed | conditional | W4 | Us=4 Ad=3 Di=4 Le=4 Co=4 Co=4 Ri=4 | - |
| `DF-1` | proposed | deferred | deferred | Us=4 Ad=3 Di=3 Le=3 Co=5 Co=5 Ri=5 | - |

## Family C - Managed .NET including VB.NET and F#

C# is the only semantic provider. F# and VB.NET are `unsupported` at baseline (no plugins), while cross-language resolution is absent. The documented host-runtime `TRUSTED_PLATFORM_ASSEMBLIES` limitation makes MGD-04 a correctness issue for existing C# today, independent of any new-language decision.

MGD-04 is therefore scheduled in Wave 2 without waiting for F#/VB research. MGD-01/MGD-02 enter Wave 3 only after R-INT-01 feasibility evidence and LI-ALL-01 catalog binding; MGD-03 follows in Wave 4 after both providers and LI-CS-05 signature-role semantics. Metadata-only fallbacks are recorded as alternatives so provider uncertainty does not block C# priorities.

| ID | Baseline | Disposition | Wave/Track | Scores | Alias of |
| --- | --- | --- | --- | --- | --- |
| `LI-CS-04` | proposed | near_term | W1 | Us=3 Ad=4 Di=1 Le=1 Co=1 Co=1 Ri=1 | - |
| `LI-CS-05` | proposed | near_term | W2 | Us=4 Ad=4 Di=2 Le=4 Co=3 Co=2 Ri=3 | - |
| `MGD-04` | partial | near_term | W2 | Us=5 Ad=4 Di=3 Le=5 Co=4 Co=3 Ri=4 | - |
| `MGD-01` | unsupported | conditional | W3 | Us=4 Ad=4 Di=3 Le=4 Co=5 Co=5 Ri=5 | - |
| `MGD-02` | unsupported | conditional | W3 | Us=3 Ad=3 Di=2 Le=3 Co=4 Co=4 Ri=4 | - |
| `MGD-03` | unsupported | conditional | W4 | Us=4 Ad=4 Di=4 Le=5 Co=5 Co=5 Ri=5 | - |

## Family D - Managed/native interop

Interop is the clearest place to separate declared managed-side facts from speculative cross-language resolution. INT-01 can extract DllImport/LibraryImport, entry point, calling convention, library spelling and marshalling attributes from C# sources using the existing Roslyn plugin, with no new provider and no guessed native targets. DEC-05 explicitly admits INT-01 to Wave 1 before full cross-language .NET support.

INT-02 (conservative ABI/marshalling modeling) follows in Wave 2 after research scoping; INT-03 target binding waits for INT-02 and NTV-01 compile-database facts in Wave 5; INT-04 end-to-end queries wait until Wave 6. Every later stage preserves unmatched/unresolved frontiers and never binds a native target by name alone.

| ID | Baseline | Disposition | Wave/Track | Scores | Alias of |
| --- | --- | --- | --- | --- | --- |
| `INT-01` | unsupported | near_term | W1 | Us=4 Ad=4 Di=4 Le=5 Co=2 Co=2 Ri=2 | - |
| `INT-02` | unsupported | conditional | W2 | Us=4 Ad=3 Di=4 Le=4 Co=5 Co=5 Ri=5 | - |
| `INT-03` | unsupported | conditional | W5 | Us=4 Ad=4 Di=4 Le=4 Co=5 Co=5 Ri=5 | - |
| `INT-04` | unsupported | conditional | W6 | Us=4 Ad=4 Di=4 Le=3 Co=4 Co=4 Ri=4 | - |

## Family E - Native languages C/C++/Zig/Rust and language maintenance

Existing breadth is four languages (C# semantic; TS/JS/Elixir structural; Verse experimental), with approved expansion order Python, Java, Go, Rust, Kotlin and a deferred list including C++. No native provider exists. The commission specifically evaluates C/C++/Zig/Rust and the existing language backlog.

CI-2 (TS/JS resolved calls/references) is the highest-value structural-to-semantic gap but waits on LI-ECM-04 identity ratification and provider feasibility; DI-3 follows CI-2. Low-complexity ECMAScript member items and Elixir Tier 1 items proceed in Waves 3-4 as parallel structural maintenance. NTV-01/03/04 (C/C++, Rust, Zig structural) are research-gated Wave 4 candidates requiring recorded consumer use cases; NTV-02/05 follow in Wave 5. Zig has the weakest demand evidence and the highest toolchain-churn risk. Deferred Verse items and LI-ELX-08 are not scheduled; DF-1 is deferred. Approved languages Python/Java/Go/Kotlin remain recorded commitments but lack stable candidate IDs and consumer evidence; they are not promoted by this roadmap without a recorded reprioritization decision.

| ID | Baseline | Disposition | Wave/Track | Scores | Alias of |
| --- | --- | --- | --- | --- | --- |
| `LI-ECM-04` | proposed | near_term | W2 | Us=4 Ad=4 Di=2 Le=5 Co=4 Co=3 Ri=4 | - |
| `LI-ECM-01` | proposed | near_term | W3 | Us=3 Ad=4 Di=1 Le=1 Co=1 Co=1 Ri=1 | - |
| `LI-ECM-02` | proposed | near_term | W3 | Us=4 Ad=4 Di=1 Le=2 Co=2 Co=2 Ri=2 | - |
| `LI-ECM-05` | proposed | near_term | W3 | Us=3 Ad=3 Di=1 Le=1 Co=2 Co=2 Ri=2 | - |
| `LI-ECM-09` | proposed | near_term | W3 | Us=3 Ad=3 Di=1 Le=1 Co=2 Co=2 Ri=2 | - |
| `CI-2` | proposed | conditional | W4 | Us=5 Ad=5 Di=4 Le=5 Co=5 Co=5 Ri=5 | - |
| `LI-ECM-03` | proposed | near_term | W4 | Us=3 Ad=3 Di=1 Le=2 Co=2 Co=2 Ri=2 | - |
| `LI-ECM-06` | partial | conditional | W4 | Us=4 Ad=4 Di=4 Le=3 Co=4 Co=4 Ri=4 | - |
| `LI-ECM-07` | proposed | conditional | W4 | Us=5 Ad=5 Di=4 Le=5 Co=5 Co=5 Ri=5 | CI-2 |
| `LI-ECM-10` | partial | conditional | W4 | Us=3 Ad=3 Di=2 Le=2 Co=3 Co=3 Ri=3 | - |
| `LI-ELX-01` | proposed | near_term | W4 | Us=4 Ad=3 Di=2 Le=2 Co=1 Co=1 Ri=1 | - |
| `LI-ELX-02` | proposed | near_term | W4 | Us=3 Ad=2 Di=2 Le=2 Co=3 Co=2 Ri=2 | - |
| `LI-ELX-03` | partial | near_term | W4 | Us=4 Ad=3 Di=2 Le=2 Co=2 Co=2 Ri=2 | - |
| `LI-ELX-04` | proposed | near_term | W4 | Us=4 Ad=3 Di=2 Le=2 Co=1 Co=1 Ri=1 | - |
| `LI-ELX-05` | partial | near_term | W4 | Us=3 Ad=3 Di=2 Le=2 Co=3 Co=2 Ri=2 | - |
| `LI-ELX-06` | proposed | near_term | W4 | Us=4 Ad=3 Di=2 Le=3 Co=3 Co=2 Ri=2 | - |
| `LI-ELX-07` | proposed | near_term | W4 | Us=4 Ad=3 Di=2 Le=2 Co=3 Co=2 Ri=2 | - |
| `NTV-01` | unsupported | conditional | W4 | Us=3 Ad=4 Di=2 Le=4 Co=4 Co=4 Ri=4 | - |
| `NTV-03` | unsupported | conditional | W4 | Us=3 Ad=3 Di=2 Le=3 Co=4 Co=4 Ri=4 | - |
| `NTV-04` | unsupported | conditional | W4 | Us=2 Ad=2 Di=2 Le=2 Co=3 Co=3 Ri=3 | - |
| `DI-3` | proposed | conditional | W5 | Us=4 Ad=4 Di=3 Le=3 Co=5 Co=4 Ri=4 | - |
| `LI-ECM-08` | proposed | conditional | W5 | Us=4 Ad=4 Di=3 Le=3 Co=5 Co=4 Ri=4 | DI-3 |
| `NTV-02` | unsupported | conditional | W5 | Us=4 Ad=4 Di=3 Le=4 Co=5 Co=5 Ri=5 | - |
| `NTV-05` | unsupported | conditional | W5 | Us=3 Ad=3 Di=3 Le=3 Co=4 Co=4 Ri=4 | - |
| `LI-ELX-08` | proposed | deferred | deferred | Us=3 Ad=2 Di=2 Le=2 Co=5 Co=4 Ri=4 | - |
| `LI-VRS-01` | proposed | deferred | deferred | Us=2 Ad=1 Di=2 Le=1 Co=3 Co=3 Ri=2 | - |
| `LI-VRS-02` | proposed | deferred | deferred | Us=2 Ad=1 Di=2 Le=1 Co=1 Co=1 Ri=1 | - |
| `LI-VRS-03` | proposed | deferred | deferred | Us=2 Ad=1 Di=2 Le=1 Co=2 Co=2 Ri=2 | - |

## Family F - Compiler intelligence and AI corrective workflows (conditional track + research)

Compiler intelligence is treated as a conditional option, not a determine of core viability. Roslyn diagnostics are already used internally for coverage/currency accounting but are not published as query facts. AIC-01..AIC-04 require R-COMP-01 positive findings and separate authorization; the track is ordered C0 (AIC-04 harness + AIC-01 diagnostics), C1 (AIC-02 bounded corrective context), C2 (AIC-03 post-edit verification with RF-1).

AIC-05 (autonomous fix application) is rejected: Andirit supplies evidence and never mutates source. COMP-01..COMP-06 research questions are independent research activities, not wave deliverables. The dependency graph has no edge from any core feature to any AIC feature (H-06), so a negative R-COMP-01 result cannot invalidate managed .NET, interop or native work.

| ID | Baseline | Disposition | Wave/Track | Scores | Alias of |
| --- | --- | --- | --- | --- | --- |
| `AIC-01` | partial | conditional | conditional-compiler-intelligence | Us=4 Ad=4 Di=3 Le=5 Co=4 Co=4 Ri=4 | - |
| `AIC-02` | proposed | conditional | conditional-compiler-intelligence | Us=5 Ad=5 Di=4 Le=4 Co=4 Co=4 Ri=4 | - |
| `AIC-03` | proposed | conditional | conditional-compiler-intelligence | Us=4 Ad=4 Di=3 Le=4 Co=4 Co=4 Ri=5 | - |
| `AIC-04` | proposed | conditional | conditional-compiler-intelligence | Us=4 Ad=4 Di=3 Le=5 Co=3 Co=3 Ri=3 | - |
| `AIC-05` | unsupported | abandoned | abandoned | Us=2 Ad=2 Di=1 Le=1 Co=3 Co=3 Ri=5 | - |
| `COMP-01` | proposed | research_track | research | Us=5 Ad=4 Di=4 Le=5 Co=3 Co=3 Ri=4 | - |
| `COMP-02` | proposed | research_track | research | Us=4 Ad=3 Di=4 Le=3 Co=2 Co=2 Ri=2 | - |
| `COMP-04` | proposed | research_track | research | Us=4 Ad=3 Di=3 Le=3 Co=3 Co=2 Ri=3 | - |
| `COMP-05` | proposed | research_track | research | Us=2 Ad=1 Di=2 Le=1 Co=2 Co=2 Ri=2 | - |

## Family G - Longer-term interoperability

Longer-term interoperability surfaces (SCIP/LSIF-class interchange, read-only LSP adapter, CI snapshot distribution, evidenced cross-repository federation) are real but speculative and therefore Wave 6 with a concrete-consumer-request gate. LTI-03 builds on the already-verified snapshot export/import foundation; the others require format/capability work.

Two explicit non-goals are recorded as rejected candidates rather than silently omitted: LTI-05 embeddings/vector search and LTI-06 textual query DSL. They conflict with deterministic evidence, bounds, or the typed consumer API boundary. Multi-repository composition stays in family B (SG-03); federation requires composition, delta and package identity evidence before it can proceed.

| ID | Baseline | Disposition | Wave/Track | Scores | Alias of |
| --- | --- | --- | --- | --- | --- |
| `LTI-01` | unsupported | conditional | W6 | Us=3 Ad=3 Di=3 Le=3 Co=4 Co=4 Ri=3 | - |
| `LTI-02` | unsupported | conditional | W6 | Us=4 Ad=3 Di=2 Le=3 Co=4 Co=4 Ri=3 | - |
| `LTI-03` | partial | conditional | W6 | Us=3 Ad=3 Di=3 Le=3 Co=2 Co=2 Ri=2 | - |
| `LTI-04` | unsupported | conditional | W6 | Us=4 Ad=3 Di=4 Le=3 Co=5 Co=5 Ri=5 | - |
| `LTI-05` | unsupported | abandoned | abandoned | Us=2 Ad=2 Di=1 Le=1 Co=4 Co=4 Ri=5 | - |
| `LTI-06` | unsupported | abandoned | abandoned | Us=2 Ad=3 Di=1 Le=2 Co=3 Co=3 Ri=3 | - |
