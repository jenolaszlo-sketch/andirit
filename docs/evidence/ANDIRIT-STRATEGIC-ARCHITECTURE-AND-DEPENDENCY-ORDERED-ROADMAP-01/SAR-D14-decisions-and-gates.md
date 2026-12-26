# SAR-D14 - Decision register and gate results

**Machine-readable sources of truth:** `decision-register.json`, `gate-results.json`  
**Recorded:** 2026-12-26  
**Baseline:** `1cc294898add89b2019442945b2280a7f6ed265d`

## 1. Decision register (summary)

| ID | Title | Decision (abridged) |
| --- | --- | --- |
| DEC-01 | Scope and assumptions | No original commission brief found; scope derives from the directive; assumptions recorded in SAR-D00 rather than inventing brief text |
| DEC-02 | Evidence classification | verified/partial/proposed/deferred/unsupported; roadmap/backlog/ADR prose is not implementation evidence; read-only inspection only, no builds/tests |
| DEC-03 | Scoring model | Seven 1-5 dimensions with rationales; no aggregate priority score; gates/dependencies dominate wave admission |
| DEC-04 | Two successor research commissions | R-COMP-01 and R-INT-01 briefs prepared; independent; may run in parallel |
| DEC-05 | Managed-side interop precedence | **Yes** — INT-01 (declared managed-side P/Invoke/native-boundary facts) is admitted to Wave 1 without MGD/NTV/R dependencies; declared facts only, no guessed native targets |
| DEC-06 | Compiler-intelligence isolation | AIC-01..04 live only in the conditional track gated by R-COMP-01; no core feature depends on them; negative findings cannot invalidate other roadmaps |
| DEC-07 | Reordered Waves 0-6 | W0 operational truth/evidence closure; W1 managed C# depth + managed-side interop + catalog; W2 managed depth/delta/ABI/identity; W3 verification/workspace/F#-VB entries/TS structural; W4 TS binding/cross-language .NET/native structural/Elixir/composition; W5 native semantic/dependency + interop binding + npm; W6 longer-term interoperability |
| DEC-08 | Deferred and rejected candidates | Defer DF-1, LI-ELX-08, LI-VRS-01..03; reject AIC-05, LTI-05, LTI-06 |
| DEC-09 | Aliases and DF-label collision | LI-CS-01=CI-1, LI-CS-02=DI-1, LI-CS-03=DI-2, LI-CS-06=TI-1, LI-ECM-07=CI-2, LI-ECM-08=DI-3; CI-1A residual risks cited as CI1A-DF-* |
| DEC-10 | Stale docs reconciled by record | Stale claims recorded in SAR-D11; non-authorized docs not edited |
| DEC-11 | Terminal disposition A | Roadmap established and evidence reconciled; qualifies the artifact only, not feature feasibility/originality |
| DEC-12 | Integrity and lifecycle | Primary checkout on main; explicit-path staging; admission/reconciliation; ANDIRIT-SAR01 evidence; no worktrees/owner-file/contact; no push without authorization |
| DEC-13 | Successors prepared only | Research briefs are ready-to-commission artifacts; nothing is automatically commenced |

Full decision text, rationale, evidence references and impact lists: `decision-register.json`.

## 2. Gate results (G00-G12)

| Gate | Name | Result | Key evidence |
| --- | --- | --- | --- |
| G00 | Scope and assumptions recorded | pass (with limitation) | SAR-D00; DEC-01. Limitation: original brief text unavailable |
| G01 | Baseline evidence verified and classified | pass | SAR-D01; `feature-register.json`. Limitation: read-only inspection; no build/test run |
| G02 | Stable-ID register complete and scored with rationales | pass | 77 entries (71 canonical + 6 aliases); all 44 existing stable IDs + 33 new candidates; seven scores with rationale each; no aggregate score |
| G03 | Hard-dependency DAG acyclic; soft/research/parallel tracked | pass | `feature-dependencies.json`; SAR-D04; automated validation |
| G04 | Waves 0-6 + conditional track evaluated/reordered | pass | `roadmap-waves.json`; SAR-D06; SAR-D07 |
| G05 | Successor research briefs prepared and independent | pass | SAR-D08; SAR-D09; `research-hypotheses.json`. Limitation: prepared only |
| G06 | Managed-side interop precedence decision | pass | SAR-D10; DEC-05 |
| G07 | Compiler-intelligence negative isolation | pass | SAR-D08 §6; DEC-06; H-06 |
| G08 | Existing roadmap commitments reconciled | pass (with limitation) | SAR-D11; appended `ROADMAP.md` section. Limitation: stale non-authorized docs recorded, not edited |
| G09 | MCP dogfooding honestly reported | pass (with limitation) | SAR-D12. Limitation: baseline `Stale`; inherited L-01..L-07; no corrective implementation |
| G10 | Machine-readable records validated and consistent | pass | `validate_sar_records.py`; `validation-report.json`/`.txt` |
| G11 | Toolkit lifecycle, ownership and repository integrity | pass | `ANDIRIT-SAR01` register/preflight/prepare/run/seal/reconcile; ownership claim/release; explicit-path admission/reconciliation |
| G12 | Terminal disposition and single recommended action | pass | SAR-D15; `terminal-disposition.json`; DEC-11 |

**All gates satisfied.** Gates G00, G08 and G09 carry explicit limitations recorded in `gate-results.json`; none
of the limitations blocks disposition A because disposition A qualifies the roadmap artifact, not the
feasibility/originality of features or the cleanliness of the wider documentation estate.

## 3. Validation

`validate_sar_records.py` (run through toolkit `Run` under `ANDIRIT-SAR01`) checks:

- schema presence and required fields for all seven JSON records;
- stable-ID coverage (all 44 existing IDs present; 77 unique entries; alias consistency);
- every score integer 1-5 with non-empty rationale; absence of any aggregate/priority/composite score field;
- hard-dependency references resolve, no self-dependency, DAG acyclic, core hard dependencies wave-ordered;
- wave lists cover exactly the core canonical features once; conditional/research/deferred/abandoned lists match
  register tracks/dispositions;
- research hypotheses link valid features; both commissions present with independence statements;
- decision register contains DEC-05 (precedence), DEC-04 (independence), DEC-06 (isolation), DEC-11 (disposition);
- gates G00-G12 present and satisfied;
- baseline/commission identity consistent across records;
- all SAR-D00..D15 documents, README, authoritative roadmap and ROADMAP reconciliation section exist.

Outputs: `validation-report.json` and `validation-report.txt` beside this document, plus toolkit run/seal
receipts under `D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-SAR01` (initial run),
`...\ANDIRIT-SAR01-R1` (sanitized-content run) and `...\ANDIRIT-SAR01-R2` (final run; seal contains the run
result, stdout/stderr and both validation reports).

## 4. Authority boundaries

- This commission authorizes nothing for implementation. Wave placement, dispositions and decisions are strategy
  records; every feature still requires separate scoping and owner authorization.
- Research briefs are ready-to-commission artifacts (DEC-13).
- The recommended immediate action (ACT-01, SAR-D15) is a recommendation, not a start order.
