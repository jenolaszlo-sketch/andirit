# Evidence index - ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01

**Commission:** `ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01`  
**Baseline:** `1cc294898add89b2019442945b2280a7f6ed265d` (`main`)  
**Recorded:** 2026-12-26  
**Nature:** documentation/strategy evidence. No production code, tests, packages or installed configurations were
changed by this commission.

## Authoritative roadmap

- `../../strategic-architecture-roadmap.md` — the authoritative strategic architecture and
  dependency-ordered roadmap (supplements, and does not replace, `../../../ROADMAP.md` and the domain roadmaps).
- `../../../ROADMAP.md` — historical roadmap; a reconciliation/link section was appended (existing content
  preserved).

## Deliverables (SAR-D00..SAR-D15)

| ID | File | Content |
| --- | --- | --- |
| SAR-D00 | `SAR-D00-scope-and-assumptions.md` | Scope, method, deliverable map, recorded assumptions (missing brief) |
| SAR-D01 | `SAR-D01-baseline-evidence.md` | Baseline identity, evidence classification, version inventory, MCP baseline |
| SAR-D02 | `SAR-D02-scoring-model.md` | Seven 1-5 scales, anchors, non-aggregation rules, decision-use patterns |
| SAR-D03 | `SAR-D03-feature-register.md` | Complete stable-ID register overview (generated from JSON) |
| SAR-D04 | `SAR-D04-dependency-dag.md` | Hard DAG, soft edges, research prerequisites, critical paths (generated) |
| SAR-D05 | `SAR-D05-family-evaluation.md` | Family A-G evaluation with candidate tables (generated) |
| SAR-D06 | `SAR-D06-waves-and-tracks.md` | Evaluated/reordered Waves 0-6 + conditional compiler track (generated) |
| SAR-D07 | `SAR-D07-slices-critical-paths-defer-abandon.md` | Vertical slices, critical paths, parallelism, defer/abandon |
| SAR-D08 | `SAR-D08-research-brief-competitive-compiler-intelligence.md` | R-COMP-01 research brief |
| SAR-D09 | `SAR-D09-research-brief-fsharp-vbnet-managed-native-interop.md` | R-INT-01 research brief |
| SAR-D10 | `SAR-D10-managed-interop-precedence.md` | DEC-05: managed-side interop may precede cross-language .NET |
| SAR-D11 | `SAR-D11-roadmap-reconciliation.md` | Preserved commitments, alias/DF-1 reconciliation, stale-claim register |
| SAR-D12 | `SAR-D12-mcp-dogfood-report.md` | MCP dogfooding: versions, tools, findings, ratings, suggestions |
| SAR-D13 | `SAR-D13-research-hypotheses.md` | H-01..H-14 index, independence and isolation rules |
| SAR-D14 | `SAR-D14-decisions-and-gates.md` | DEC-01..DEC-13 and G00-G12 summaries |
| SAR-D15 | `SAR-D15-terminal-report.md` | Terminal disposition A, limitations, handoff, recommended immediate action |

## Machine-readable records

| File | Content |
| --- | --- |
| `feature-register.json` | 77 entries (71 canonical scored + 6 aliases); foundations; scores with rationales |
| `feature-dependencies.json` | Hard/soft edges, topological order, critical paths, aliases, sequencing |
| `roadmap-waves.json` | Waves 0-6, conditional compiler track, research track, deferred/abandoned lists |
| `research-hypotheses.json` | R-COMP-01/R-INT-01 commissions, independence, H-01..H-14 |
| `decision-register.json` | DEC-01..DEC-13 |
| `gate-results.json` | G00-G12 results and limitations |
| `terminal-disposition.json` | Disposition A, qualifications, ACT-01, handoff |

## Validation

- `validate_sar_records.py` — automated consistency validator (schemas, IDs, scores, DAG, waves, cross-file).
- `validation-report.json` / `validation-report.txt` — latest validation output.
- Toolkit run/seal receipts: under the workstation toolkit state directory —
  `receipts/ANDIRIT-SAR01` (initial validation run), `receipts/ANDIRIT-SAR01-R1` (run on sanitized content) and
  `receipts/ANDIRIT-SAR01-R2` (final run; its seal contains the run result, stdout/stderr and both validation
  reports). Workspace paths are recorded in the toolkit state records, not repeated here (repository content
  sanitizer).

## Reading order

1. `SAR-D00` (scope/assumptions) → `SAR-D01` (baseline) → `../../strategic-architecture-roadmap.md` (the roadmap).
2. `SAR-D02`/`SAR-D03` (how candidates are scored and registered) → `SAR-D04`/`SAR-D06`/`SAR-D07` (order of work).
3. `SAR-D08`/`SAR-D09`/`SAR-D13` (research program) → `SAR-D10` (precedence decision).
4. `SAR-D11` (reconciliation) → `SAR-D12` (MCP dogfood) → `SAR-D14`/`SAR-D15` (gates, disposition, action).

## Governance

- This evidence directory is append/revise by recorded decision only; stable IDs are never reused for different
  outcomes (backlog governance rule).
- Scores, waves and dispositions are strategy records, not implementation authorizations.
- Stale claims in non-authorized documents are tracked in `SAR-D11` §3 for a later correction commission.
