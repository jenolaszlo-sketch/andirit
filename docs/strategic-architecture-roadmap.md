# Andirit strategic architecture and dependency-ordered roadmap

**Status:** authoritative strategic roadmap; documentation/strategy artifact.  
**Commission:** `ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01` (terminal disposition A).  
**Baseline:** commit `1cc294898add89b2019442945b2280a7f6ed265d` (`main`).  
**Recorded:** 2026-12-26.  
**Relationship to other roadmaps:** this document **supplements** `ROADMAP.md` and the domain roadmaps
(`docs/agent-code-intelligence-roadmap.md`, `docs/language-support-roadmap.md`,
`docs/languages/improvement-backlog.md`, `docs/languages/competitive-differentiation.md`). It does not replace
them; historical decisions and commitments are preserved and reconciled in
`docs/evidence/ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01/SAR-D11-roadmap-reconciliation.md`.

> **Authorization boundary:** nothing in this roadmap authorizes implementation, release, publication or research
> execution. Wave placement, dispositions and scores are strategy records. Every feature requires separate scoping
> and owner authorization; the two successor research commissions are prepared briefs only.

## 1. Executive summary

Andirit is a local-first, language-neutral, evidence-honest code knowledge graph for deterministic repository
comprehension by coding agents and .NET hosts. At baseline `1cc2948`:

- the **foundation is verified**: publication/freshness contracts, snapshot export/import, in-memory and LatticeDb
  stores, C# Roslyn semantic extraction, TS/JS/Elixir structural providers, an experimental Verse frontend, and a
  working MCP stdio server (7 tools) published as `Andirit.Mcp.Server 0.2.0-preview.12`;
- the **highest-value agent features are partial or absent**: public Find Usages (CI-1A occurrence foundation
  accepted with qualifications; Stage 6 open), evaluated NuGet dependency intelligence (DI-1), external API
  metadata (DI-2), resolved TS/JS binding (CI-2), refactoring preflight (RF-1), test impact beyond the narrow
  `exercised-by` (TI-1);
- **operational trust is the nearest blocker**: both self-hosted MCP repositories reported `Stale` with default
  queries refusing, refresh did not explain convergence, and several tool answer shapes are misleading
  (SAR-D12);
- **new language/interop families are unsupported**: no F#, VB.NET, C/C++, Rust or Zig providers; no managed-side
  or native interop extraction; no cross-language .NET resolution;
- **compiler intelligence is a conditional option**, gated by successor research (R-COMP-01), and isolated so that
  negative findings cannot invalidate the rest of the roadmap.

The strategy is therefore: **repair operational truth and close evidence gaps first (Wave 0), deliver the
highest-value managed C# agent answers and a managed-only interop probe (Wave 1), extend verification and
correctness primitives (Wave 2), then expand language breadth behind research/consumer gates (Waves 3-5), and keep
longer-term interoperability surfaces late (Wave 6)**. Two independent research commissions (R-COMP-01, R-INT-01)
feed ordering and feasibility without blocking core waves.

**Recommended immediate action (single):** authorize a bounded Wave 0 MCP operational-trust remediation
(OPS-01 primary; OPS-02/OPS-05 witness coverage) — see §12 and SAR-D15.

## 2. Product direction and architectural laws

The product direction is unchanged from `ROADMAP.md`: a local-first, ReSharper-like **read-only semantic index
optimized for coding agents**, where one evidence-backed query replaces repeated `rg`/file-open/manifest searches
wherever the graph has the facts. Agents perform edits; Andirit supplies bounded, verifiable usages, dependency
paths, impact candidates and follow-up context.

The architectural laws remain authoritative (quoted from `ROADMAP.md`):

- Extraction is repository-aware and session-oriented; plugins choose their atomic index units.
- Semantic symbols and physical declarations remain separate.
- Repository, snapshot, index-run, plugin, plugin-version and index-unit identities remain distinct.
- Every fact has an owner; non-trivial relationships carry honest evidence.
- Successful graph publication is atomic, idempotent and consistent with the published source state.
- Persistence and language extraction remain replaceable behind provider-neutral contracts.
- Queries are bounded, deterministic, provenance-aware, and explicit about ambiguity and truncation.
- Andirit returns attributable facts and candidates; hosts own interpretation, ranking and context composition.

Strategic pillars added by this roadmap (derivations of, not replacements for, the laws):

1. **Operational truth before feature claims.** A product whose default answers refuse or mislead cannot be
   adopted or measured; Wave 0 exists because of observed baseline behavior (SAR-D12).
2. **Evidence honesty is the differentiator hypothesis.** Structural/Resolved/Derived/Inferred classifications,
   coverage states, freshness refusal and honest unknowns are treated as potential differentiators pending
   comparative research (COMP-01/02/04, H-01), never as verified superiority.
3. **Declared facts precede resolved claims.** Managed-side interop (INT-01), native structural providers (NTV-*)
   and TS/JS binding (CI-2) all follow the pattern: publish what is provable, label evidence, keep unmatched
   states explicit.
4. **Research gates expensive breadth.** F#/VB providers, native semantic providers, compiler intelligence and
   cross-language interop are admitted only after their research/consumer gates return positive evidence.
5. **Composition before federation.** Multi-repository value accrues through immutable composition (Gate B) and
   bounded delta (Gate C) before any cross-repository resolution claim (Gate D / LTI-04).

## 3. Baseline snapshot (evidence-classified)

Full detail: SAR-D01. Summary at baseline `1cc2948`:

| Area | Position |
| --- | --- |
| Publication, freshness, snapshot export/import, stores | **Verified** (source + accepted records) |
| C# Roslyn semantic extraction (calls/references/heritage/imports/coverage; assets currency; diagnostics internals) | **Verified** (bounded by documented analysis-context limits) |
| CI-1A occurrence foundation (Stage 2; S6.3) | **Partial** — accepted with qualifications; Stage 6 real-fixture D3 corpus (S6.4/CI1A-DF-1) and public Find Usages open/unauthorized |
| DI-1 NuGet facts | **Partial** — declared `PackageReference` nodes + assets currency diagnostics; no evaluated dependency query |
| TI-1 test impact | **Partial** — narrow allowlisted `exercised-by` only |
| EC-6D TS/JS interface binding | **Verified (bounded)** — accepted/closed with qualifications; no resolved TS/JS calls/references |
| TS/JS/Elixir structural; Verse experimental | **Verified** (structural; Verse bounded/experimental) |
| MCP server | **Partial** — exists, published, dogfooded; observed `Stale` self-hosted state, contract anomalies, version drift (SAR-D12) |
| F#/VB.NET/cross-language .NET; managed/native interop; C/C++/Rust/Zig; compiler-intelligence query facts; interchange/LSP/federation | **Unsupported** (no provider/surface at baseline) |
| Capability catalog + publication-bound coverage | **Partial** (runtime coverage exists; catalog/binding do not) |

Version inventory observed (SAR-D01 §6): server/tools/Directory.Build.props `0.2.0-preview.12`; Abstractions
`0.2.0-preview.11`; README advertises `0.2.0-preview.10`; global tool `0.2.0-preview.12-wpnr01`; local Release DLL
`0.2.0-preview.12+bac2ab8...`. Tracked as OPS-03.

## 4. Candidate families and register

All stable-ID candidates are registered, scored and dependency-mapped in
`docs/evidence/ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01/feature-register.json` (77
entries: 71 canonical scored features + 6 aliases; all 44 existing stable IDs plus 33 new candidates). Scoring uses
seven 1-5 dimensions with rationales and **no aggregate priority score** (SAR-D02).

| Family | Theme | Representative candidates | Baseline posture |
| --- | --- | --- | --- |
| A | Operational maturity / adoption | OPS-01..05, COMP-03/06, LI-ALL-01/02 | MCP exists but observed stale/contract-drifted; catalog partial |
| B | Semantic graph foundations | CI-1, DI-1..DI-4, TI-1, RF-1, SG-01..04, DF-1 | Strong foundations; high-value surfaces partial/absent |
| C | Managed .NET (incl. VB.NET/F#) | MGD-01..04, LI-CS-04/05 | C# verified; F#/VB unsupported; BCL-context limitation partial |
| D | Managed/native interop | INT-01..04 | Unsupported at baseline; managed-side slice admissible early (DEC-05) |
| E | Native languages + language intelligence | NTV-01..05, CI-2, DI-3, LI-ECM-*, LI-ELX-*, LI-VRS-* | No native providers; TS/JS semantic gap; Elixir/Verse backlog |
| F | Compiler intelligence / AI corrective workflows | AIC-01..05, COMP-01..06 | Conditional track gated by R-COMP-01; AIC-05 rejected |
| G | Longer-term interoperability | LTI-01..06 | Unsupported/non-goals; Wave 6 with consumer-request gate |

## 5. Dependency-ordered waves (evaluated and reordered)

Full detail: SAR-D06 and `roadmap-waves.json`. Hard dependencies are acyclic and wave-ordered (SAR-D04); soft
dependencies, research prerequisites, alternatives and parallelism are tracked separately.

| Wave | Theme | Core features (canonical) | Key gates |
| --- | --- | --- | --- |
| **W0** | Evidence truth, operational adoption, contract hygiene | SG-01, OPS-01, OPS-02, OPS-03, OPS-05 | Separate authorization for SG-01/Stage 6; OPS items independent; no weakening of freshness refusal |
| **W1** | Managed C# depth, capability contract, managed-side interop probe | CI-1, DI-1, LI-CS-04, LI-ALL-01, INT-01, OPS-04 | CI-1 behind SG-01 closure + authorization; INT-01 declared-facts-only boundary |
| **W2** | Managed depth, verification primitives, context correctness | DI-2, TI-1, LI-CS-05, LI-ALL-02, SG-04, INT-02, LI-ECM-04, MGD-04 | DI-2 after DI-1; SG-04 delta schema; LI-ECM-04 identity ratification; MGD-04 C#-first |
| **W3** | Refactoring verification, TS structural completion, managed-language feasibility entries | RF-1, DI-4, SG-02, MGD-01, MGD-02, LI-ECM-01/02/05/09 | RF-1 after CI-1+SG-04; MGD entries after R-INT-01 + catalog; SG-02 experimental exit criteria |
| **W4** | TS/JS binding, cross-language .NET, native structural, Elixir, composition | CI-2, LI-ECM-06/03/10, LI-ELX-01..07, NTV-01/03/04, SG-03, MGD-03 | CI-2 after identity + provider feasibility; MGD-03 after MGD-01/02 + LI-CS-05; NTV after consumer use cases; SG-03 after SG-04 |
| **W5** | Native semantic depth, native target binding, npm intelligence | NTV-02, NTV-05, DI-3, INT-03 | NTV-02 semantic feasibility; DI-3 after CI-2; INT-03 after INT-02 + NTV-01 |
| **W6** | Longer-term interoperability | INT-04, LTI-01, LTI-02, LTI-03, LTI-04 | Concrete consumer request per item; evidence fidelity |

**Conditional compiler-intelligence track (gated by R-COMP-01):** C0 = AIC-04 (paired evaluation harness) + AIC-01
(publication-bound diagnostics); C1 = AIC-02 (bounded corrective context); C2 = AIC-03 (post-edit verification,
consuming core RF-1). Stop rule: negative/inconclusive R-COMP-01 → track unfunded/deferred; core waves unaffected.
AIC-05 (autonomous fix application) is rejected (DEC-08).

**Critical paths (longest hard chains, 3 edges):** `INT-01 → INT-02 → INT-03 → INT-04`;
`SG-01 → CI-1 → RF-1 → AIC-03` (crosses into the conditional track); alternates via `LI-ALL-01 → NTV-01 → INT-03`
and `DI-1 → DI-2 → DI-4/LTI-04`, `LI-ECM-04 → CI-2 → DI-3`, `OPS-01/02 → OPS-04` (SAR-D07 §2).

**Parallelism:** Wave 0 operational work runs beside SG-01 and both research commissions; Waves 1-2 split into
occurrence/impact, package/metadata, interop and context streams; Waves 4-5 tracks (TS/JS, Elixir, native,
cross-language .NET) are independent after their own gates; the conditional compiler track never gates core waves.

## 6. Vertical slices

Detail and exit evidence: SAR-D07 §1.

1. **VS-01 Currentness-first agent trust loop** (OPS-01/02/05): truthful `Current` or explained refusal; corrected
   or documented contract anomalies; witnesses.
2. **VS-02 C# usage-to-impact slice** (SG-01 gate, CI-1, TI-1, SG-04, RF-1): who uses / what breaks / which tests /
   what changed, read-only.
3. **VS-03 NuGet provenance slice** (DI-1, DI-2, DI-4): declared vs evaluated; per-TFM/RID; external API usage;
   upgrade impact with static-compatibility limits.
4. **VS-04 Managed-side interop declaration slice** (INT-01, INT-02): declared native boundaries and conservative
   ABI facts with no native provider and no cross-language .NET support.
5. **VS-05 TS/JS semantic identity slice** (LI-ECM-04 gate, EC-6D foundation, CI-2, LI-ECM-06): fail-closed resolved
   binding on named import/export forms.
6. **VS-06 Native boundary chain** (NTV-01, INT-03, INT-04): structural C/C++ facts + evidence-bound target binding.
7. **VS-07 Conditional compiler-intelligence correction slice** (AIC-04/01/02/03): gated by R-COMP-01; read-only;
   never certifies behavioral safety.

## 7. Managed-side interop precedence (DEC-05)

**Question:** can managed-side interop extraction precede full cross-language .NET support?  
**Answer: yes.** `INT-01` (declared C# P/Invoke and native-boundary facts: DllImport/LibraryImport, entry point,
calling convention, native library spelling, marshalling attributes) is admitted to **Wave 1** with no hard
dependency on MGD-01/02/03, NTV-01..05, R-INT-01 or R-COMP-01. Rationale, boundaries (declared facts only; no
guessed native targets; no build/native execution; no vendor source), risks and revisit conditions: SAR-D10.
`INT-02` (conservative ABI/marshalling) follows in Wave 2; `INT-03` (target binding over compile-database facts)
in Wave 5 after NTV-01; `INT-04` (end-to-end queries) in Wave 6. Conversely, MGD-03 does not depend on the INT
chain; the families converge only at query composition.

## 8. Research program (two independent commissions)

Detail: SAR-D08, SAR-D09, SAR-D13 and `research-hypotheses.json`.

| Commission | Focus | Key hypotheses | Gate effect |
| --- | --- | --- | --- |
| **R-COMP-01** `ANDIRIT-COMPETITIVE-LANDSCAPE-AND-GRAPH-DRIVEN-COMPILER-INTELLIGENCE-FEASIBILITY-01` | Comparative landscape (COMP-01..06) + graph-driven compiler-intelligence feasibility | H-01..H-06 | Go/no-go for conditional compiler track; recorded reordering proposals |
| **R-INT-01** `ANDIRIT-FSHARP-VBNET-AND-MANAGED-NATIVE-SEMANTIC-INTEROPERABILITY-FEASIBILITY-01` | F#/VB providers, cross-language .NET interop, managed/native interop, BCL context | H-07..H-14 | Admission of MGD-01/02/03, INT-02/03 depth, MGD-04 contract, H-14 prioritization |

**Independence:** neither depends on the other; both may run in parallel from this roadmap.  
**Isolation:** negative R-COMP-01 findings never invalidate managed-language/interop/native/adoption work (no core
feature depends on any AIC feature; H-06). Negative R-INT-01 findings on F# or VB.NET never block managed-side
interop (INT-01), MGD-04, C# waves or operational work; a negative cross-language verdict limits MGD-03 to
metadata-only facts.

Method constraints (both): independent oracles; pinned environments/corpora; no fabricated speed/precision targets;
local-only inputs (no restore/download/build/native execution side effects); honest unknowns; no competitor-lacks
claims; read-only boundary.

## 9. Deferred, rejected and explicit non-goals

- **Deferred (revisit triggers in SAR-D07 §4):** `DF-1` (bounded data flow), `LI-ELX-08` (OTP framework facts),
  `LI-VRS-01..03` (Verse backlog).
- **Rejected/abandoned (DEC-08):** `AIC-05` (autonomous fix application — violates read-only separation),
  `LTI-05` (embeddings/vector search — non-deterministic, explicit non-goal), `LTI-06` (textual query DSL —
  explicit non-goal; typed APIs preferred).
- **Explicit non-goals preserved:** universal compiler/giant AST; exhaustive data-flow analysis; embeddings/vector
  search; runtime AI parsing/architectural labeling/plugin generation; automatic plugin/NuGet downloading;
  distributed graph persistence; provider query languages in ordinary consumer APIs; automatic source mutation.
- **Approved language expansion order preserved:** Python, Java (Phase 1); Go, Rust (Phase 2); Kotlin (Phase 3);
  deferred candidates (PHP, C++, C, Swift, Ruby, Dart, Scala; SQL/shell separate; Erlang parked) unchanged. This
  roadmap evaluates C/C++/Rust/Zig as family E candidates (NTV-01..05) with consumer-use-case gates; Python/Java/Go/
  Kotlin lack stable candidate IDs and consumer evidence and are **not** promoted here without a recorded
  reprioritization decision (H-14).

## 10. MCP operational adoption (baseline state and direction)

Detail: SAR-D12. At baseline the MCP server exists and was dogfooded, but both self-hosted repositories reported
`Stale` ("published analysis is incomplete; the graph must not be certified as current"), default `require_current`
queries refused with `freshness_not_met`, an incremental refresh reported `no-changes` without converging, and
several answer shapes were misleading (kind vocabulary mismatch, qualified-member seed failure, inconsistent
truncation metadata, empty `inspect` surface, config files not indexed). Predecessor limitations L-01..L-07 remain
relevant; DEF-OA04 (`repositoryId` discoverability) was remediated earlier.

Direction: Wave 0 treats operational truth as a first-class roadmap item (OPS-01 freshness/currentness path,
OPS-02 contract fidelity, OPS-03 version/defaults consistency, OPS-05 observability/self-diagnosis), then OPS-04
runs a controlled adoption/cost baseline (with COMP-03) before adoption claims are made. MCP remains stdio-only,
embeddable-library-first; COMP-06 reframes the minimal-surface evaluation against the real server.

## 11. Reconciliation with existing commitments

Detail: SAR-D11. Summary:

- All historical decisions/acceptances (CI-1A stages, EC-6B/6C/6D, evidence-quality ADR, Stage 2.6, Marang/
  Hongxian boundaries, V2 deferral) remain authoritative and are mapped into waves rather than replaced.
- Existing candidate IDs are imported; six backlog IDs are aliases (LI-CS-01=CI-1, LI-CS-02=DI-1, LI-CS-03=DI-2,
  LI-CS-06=TI-1, LI-ECM-07=CI-2, LI-ECM-08=DI-3) with single delivery each (DEC-09).
- The `DF-1` label collision is resolved: CI-1A residual risks are cited as `CI1A-DF-*`; `DF-1` remains the
  agent-roadmap data-flow candidate.
- Stale claims outside the authorized scope (competitive-differentiation "no MCP surface exists today"/preview.9;
  README preview.10; Abstractions version skew; ROADMAP's stale EC-6D "unimplemented" passage vs the newer
  agent-roadmap acceptance record) are recorded in SAR-D11 §3 for a later correction commission, not edited here.
- `ROADMAP.md` received an appended reconciliation/link section; its existing content is preserved.

## 12. Recommended immediate action (single, justified)

**ACT-01: authorize and run a bounded Wave 0 MCP operational-trust remediation** — OPS-01 primary (freshness/
currentness path and truthful refresh/status diagnostics), with OPS-02/OPS-05 witness coverage for the observed
contract anomalies and OPS-03 version/defaults support. Acceptance witnesses: a regression witness demonstrating
the incomplete-publication Stale state and refresh behavior fails before the fix; diagnostics distinguish
incomplete vs stale vs refresh-no-change without certifying an incomplete graph as current; default
`require_current` refusal remains fail-closed; corrected or documented tool-contract behavior with witnesses.

Justification: this is the head of the observed adoption blocker (both repos `Stale`; default queries refuse;
refresh unexplained), it unblocks adoption measurement (OPS-04/COMP-03) and every future current-answer claim, it
is small and testable, and it does not pre-empt the research briefs (which the owner may authorize in parallel).
Alternatives (CI-1/Stage 6, F#/VB, native, compiler intelligence) each need separate authorization and/or
research evidence and do not address the clearest observed operational defect. **This commission does not commence
ACT-01 or any successor work** (DEC-13).

## 13. Gates and terminal disposition

Gates G00-G12 are satisfied with recorded limitations (G00 missing-brief assumption; G08 stale docs recorded not
edited; G09 stale MCP baseline and inherited limitations): `gate-results.json`, SAR-D14.

**Terminal disposition: A — roadmap established and evidence reconciled.** This qualifies the roadmap artifact
only; it does not assert feasibility, originality, competitive superiority or delivery of any feature. Full
limitations: SAR-D15 §4 and `terminal-disposition.json`.

## 14. Governance and update rules

- **Stable IDs are never reused** for different outcomes; retire by recording a replacement (backlog governance).
- **Re-scoring triggers:** successor research landing, hard-dependency state changes, new consumer evidence, or a
  recorded owner decision. Update `feature-register.json` with rationale; never an opaque aggregate.
- **Reordering triggers:** research verdicts (H-02/H-04/H-07..H-14), consumer demand, or baseline changes. Output
  is a recorded decision (DEC pattern), never silent replacement of `ROADMAP.md` or domain roadmaps.
- **Authorization:** implementation of any feature, execution of either research commission, publication, and
  push to remote all require separate owner authorization and the repository integrity controls.
- **Evidence updates:** this roadmap and its evidence directory are revised by recorded decision; validation
  (`validate_sar_records.py`) must pass after any record change.

## 15. Evidence index

All deliverables, machine-readable records, validation outputs and lifecycle receipts are indexed in
`docs/evidence/ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01/README.md`.
