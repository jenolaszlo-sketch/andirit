# SAR-D11 - Roadmap reconciliation and stale-claim register

**Commission:** `ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01`  
**Baseline:** `1cc294898add89b2019442945b2280a7f6ed265d`  
**Recorded:** 2026-12-26  
**Principle (DEC-10):** historical architecture decisions and roadmap commitments are preserved and reconciled,
not silently replaced. Stale statements outside this commission's authorized edit scope are recorded here for a
later documentation correction; they are not edited by this commission.

## 1. What remains authoritative (preserved)

The following are preserved as historical/authoritative context and are **not** superseded by this roadmap:

| Source | Preserved content |
| --- | --- |
| `ROADMAP.md` | Architectural laws; recorded decisions (net10.0 single TFM, lightweight csproj parsing, `@loose/csharp`, host-runtime BCL limitation); Milestones 1-7 baseline summary; Stage 2.6 S6.3 acceptance; Marang Gate 0.5 / Batch 4 boundary; Hongxian optional-boundary design gate; post-boundary proving sequence Gates A-D; Milestone 7.5/8/8A/8B statuses; explicit non-goals; first-release acceptance criteria; durable-store schema evolution; V2 deferral |
| `docs/decisions/*` and `docs/reviews/*` | CI-1A owner decisions, S2.x/S2.5/S2.6 acceptances, EC-6B/EC-6C/EC-6D owner acceptances, evidence-quality ADR, S6.3/P-03 decisions |
| `docs/agent-code-intelligence-roadmap.md` | CI/DI/RF/TI/DF candidate definitions, evidence categories, query-envelope requirements, performance-hypothesis discipline, authorization constraints |
| `docs/language-support-roadmap.md` | Phase 0-3 expansion order (Python, Java, Go, Rust, Kotlin), deferred candidate list, structural/semantic support contract, publication-bound feature-reporting design requirement |
| `docs/languages/improvement-backlog.md` | All `LI-*` stable IDs, prerequisites, verification expectations and governance rules |
| `docs/languages/competitive-differentiation.md` | `COMP-01..06` definitions and the prohibition on competitor-lacks claims |
| `docs/evidence/ANDIRIT-MCP-OPERATIONAL-ADOPTION-01/*` | Dogfooding ledger L-01..L-07, DEF-OA04 remediation, agent-integration record |

## 2. Candidate-ID reconciliation (imported, not renamed)

Every existing stable ID is imported into `feature-register.json` with its original semantics. Six backlog IDs are
aliases of agent-roadmap IDs (DEC-09); delivery is tracked once under the canonical ID:

| Alias (backlog) | Canonical (agent roadmap) | Outcome |
| --- | --- | --- |
| `LI-CS-01` | `CI-1` | Public C# Find Usages / occurrence surface |
| `LI-CS-02` | `DI-1` | Evaluated NuGet dependency intelligence |
| `LI-CS-03` | `DI-2` | External .NET API metadata |
| `LI-CS-06` | `TI-1` | Test-impact candidate discovery |
| `LI-ECM-07` | `CI-2` | Resolved TS/JS calls and references |
| `LI-ECM-08` | `DI-3` | npm/workspace dependency intelligence |

Related-but-distinct IDs are kept distinct: `LI-ECM-06` (EC-6D join widening) is not an alias of `CI-2`;
`LI-CS-04`/`LI-CS-05` are C# selector/semantics items without agent-roadmap twins.

### Identifier collision: `DF-1`

Two unrelated registers use `DF-*` labels:

1. **Agent roadmap candidate `DF-1`** — bounded data-flow / value-origin queries (family B in this register).
2. **CI-1A residual-risk register `DF-1`..`DF-8`** — e.g., S6.4 real-fixture D3 corpus entry (CI1A-DF-1) and
   broader platform certification (CI1A-DF-6, referenced in `ROADMAP.md`).

**Resolution:** this roadmap cites the CI-1A residual risks as `CI1A-DF-*` and keeps `DF-1` exclusively for the
agent-roadmap data-flow candidate. Future documents should follow the same convention to avoid conflating a
deferred product candidate with an accepted-scope residual risk.

## 3. Stale / inconsistent statements register

Recorded for later correction; **not edited by this commission** (authorized scope is this evidence directory,
`docs/strategic-architecture-roadmap.md`, and an appended section in `ROADMAP.md`).

| # | Location | Statement | Observed baseline fact | Disposition |
| --- | --- | --- | --- | --- |
| S-01 | `docs/languages/competitive-differentiation.md` line 62 | "ROADMAP records MCP exposure behind a future gate; no MCP surface exists today." | An MCP server exists (`src/Andirit.Mcp.Server`, 7 tools), is published as `Andirit.Mcp.Server 0.2.0-preview.12`, and was dogfooded (SAR-D12). | Stale. Correct in a future doc pass; COMP-06 reframed accordingly in this register. |
| S-02 | `docs/languages/competitive-differentiation.md` line 5 | Baseline "commit `9f64fe7`, released package set `0.2.0-preview.9`." | Baseline HEAD is `1cc2948...`; project versions are `0.2.0-preview.12` (Abstractions `preview.11`). | Stale baseline pin; historical document, keep with correction note when edited. |
| S-03 | `README.md` (multiple lines) | Advertises NuGet release `0.2.0-preview.10` and preview.10 install instructions. | `Directory.Build.props`, server and tools are `0.2.0-preview.12`; Abstractions is `0.2.0-preview.11`; guide documents preview.12. | Stale relative to project versions; OPS-03 tracks reconciliation. |
| S-04 | `src/Andirit.Mcp.Abstractions.csproj` | `<Version>0.2.0-preview.11</Version>` while server/tools/Directory.Build.props are `0.2.0-preview.12`. | Version skew observed. | OPS-03 (release/version consistency). |
| S-05 | `ROADMAP.md` lines ~716-719 | "EC-6D's bounded TypeScript interface query remains unimplemented with R16 consumer validation outstanding" and "Sequence: complete EC6D-R16, then separately authorized EC-6D implementation...". | `docs/agent-code-intelligence-roadmap.md` (updated 2026-11-15) records EC-6D as accepted and closed with qualifications under EC6D-OWNER-02. | Internal inconsistency inside `ROADMAP.md`. The newer agent-roadmap acceptance record is authoritative for EC-6D status; this ROADMAP passage is stale. Appended reconciliation section in `ROADMAP.md` points to SAR-D11 rather than rewriting history. |
| S-06 | `ROADMAP.md` Milestone 7.5 / Marang sections | Describe `0.2.0-preview.5` baselines and "landed on `feature/latticedb-provider`". | Those are historical baseline statements; snapshot/freshness/affected-test work is now on `main` (e.g., `CodePublicationSnapshot.cs` at `75eeee8`). | Historical context, not wrong; strategic roadmap clarifies current-state mapping without altering history. |
| S-07 | `docs/mcp-operational-guide.md` | Documents preview.12 and baseline `c730c83...`. | Accurate for preview.12; predates HEAD `1cc2948` (test-only reconciliation after it). | Not stale in substance; note baseline pin when next edited. |
| S-08 | `docs/agent-code-intelligence-roadmap.md` CI-1 status paragraphs | Multiple dated status paragraphs (2026-11-01..2026-11-26). | Consistent with acceptance records; S6.3 accepted/closed is reflected. | Current; no correction needed. |

## 4. Roadmap-commitment mapping (Waves 0-6 vs existing commitments)

The strategic roadmap adds ordering; it does not cancel existing commitments. Mapping:

| Existing commitment | Where it lands in the strategic roadmap |
| --- | --- |
| CI-1A Stage 6 / S6.4 real-fixture D3 corpus (CI1A-DF-1), separately authorized | `SG-01`, Wave 0 evidence gate; CI-1 (Wave 1) follows only after closure |
| Public Find Usages / WP-S24-3 (unauthorized) | `CI-1` (Wave 1), gated by SG-01 and separate authorization |
| DI-1 evaluated NuGet dependency intelligence | `DI-1` (Wave 1); `DI-2`/`DI-4` follow (Waves 2-3) |
| TI-1 test impact | `TI-1` (Wave 2), after CI-1 |
| RF-1 refactoring preflight | `RF-1` (Wave 3), after CI-1 + SG-04 |
| EC-6D accepted foundation; CI-2 resolved TS/JS binding (research-gated) | `LI-ECM-04` identity gate (Wave 2) → `CI-2` (Wave 4, conditional) → `DI-3` (Wave 5) |
| Gate A (reproducible publications) / snapshot export-import | Verified foundation (FND-SNAPSHOT); `LTI-03` productization (Wave 6) |
| Gate B (immutable multi-repository composition) | `SG-03` (Wave 4, conditional) |
| Gate C (bounded structural change) | `SG-04` (Wave 2) |
| Gate D (Marang/Codex evaluation) | Not a wave item; remains a host-integration gate; OPS-04/COMP-03 measurement discipline applies |
| Transactional workspace experiment | `SG-02` (Wave 3, conditional, experimental) |
| Milestone 8B Phase 1-3 language order (Python, Java, Go, Rust, Kotlin) | Preserved as approved expansion order; no stable candidate IDs exist for Python/Java/Go/Kotlin; Rust appears as `NTV-03` (Wave 4, conditional). Reprioritization requires a recorded decision (H-14) |
| Deferred language candidates (PHP, C++, C, Swift, Ruby, Dart, Scala; SQL/shell separate; Erlang parked) | C/C++/Rust/Zig evaluated as family E candidates (NTV-01..05); others remain deferred/uncommitted; Erlang stays parked |
| MCP exposure behind future gate | Superseded in fact by the existing server; operational truth now tracked by OPS-01/02/03/05 and COMP-06 reframing |
| V2 evidence-driven workflow evolution (deferred) | Unchanged; not a wave item |
| Explicit non-goals (universal AST, exhaustive data flow, embeddings, runtime AI parsing, auto-download, distributed persistence, provider query languages) | Preserved; `LTI-05`/`LTI-06` recorded as rejected candidates consistent with them; `AIC-05` rejected consistent with read-only law |

## 5. Reconciliation actions taken by this commission

1. Appended a reconciliation/link section to `ROADMAP.md` (append-only; existing content preserved).
2. Recorded all stale claims above without editing non-authorized files.
3. Preserved every historical decision and acceptance record as authoritative context.
4. Imported all stable IDs with alias mapping and the `DF-1` disambiguation.
5. Produced `docs/strategic-architecture-roadmap.md` as the new strategic entry point that links to, and does not
   replace, `ROADMAP.md` and the domain roadmaps.

## 6. Recommended follow-up documentation corrections (future commission)

- Correct S-01..S-05 in a small documentation-update commission (competitive-differentiation MCP claim and
  baseline pin; README version; Abstractions version alignment or documented skew policy; ROADMAP EC-6D passage
  pointer).
- Adopt the `CI1A-DF-*` citation convention in CI-1A-related documents.
- Decide whether `LI-*` aliases should be formally retired in favor of canonical IDs in a future backlog revision
  (this roadmap preserves them as aliases rather than deleting stable IDs, per backlog governance).
