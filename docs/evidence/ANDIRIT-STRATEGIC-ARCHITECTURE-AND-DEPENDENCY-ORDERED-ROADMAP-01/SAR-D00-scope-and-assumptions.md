# SAR-D00 - Scope, method and recorded assumptions

**Commission:** `ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01`  
**Repository:** the canonical Andirit checkout (repository root)  
**Baseline revision:** `1cc294898add89b2019442945b2280a7f6ed265d` (`main`; `origin/main` matched at recording)  
**Recorded:** 2026-12-26  
**Nature:** documentation and strategy only; no production implementation, build, test execution or package publication.

## 1. Objective

Produce an authoritative, evidence-based strategic architecture roadmap for Andirit with a dependency-ordered
development strategy. The roadmap must:

- distinguish verified, partial, proposed, deferred and unsupported baseline positions;
- evaluate the seven requested candidate families A-G and score every stable-ID candidate on seven 1-5 scales
  with rationale and no opaque aggregate priority score;
- maintain an acyclic hard-dependency DAG while tracking soft dependencies, sequencing, research prerequisites,
  alternatives and parallelism separately;
- evaluate and, where evidence dictates, reorder or reject provisional Waves 0-6 plus a conditional
  compiler-intelligence track;
- prepare research briefs for two successor commissions that can run in parallel:
  - `ANDIRIT-COMPETITIVE-LANDSCAPE-AND-GRAPH-DRIVEN-COMPILER-INTELLIGENCE-FEASIBILITY-01` (R-COMP-01);
  - `ANDIRIT-FSHARP-VBNET-AND-MANAGED-NATIVE-SEMANTIC-INTEROPERABILITY-FEASIBILITY-01` (R-INT-01);
- decide explicitly whether managed-side interop extraction can precede full cross-language .NET support;
- reconcile existing roadmap commitments and stale documentation claims without silently replacing historical decisions;
- record honest MCP dogfooding (versions/status, tools, useful tasks, fallbacks, incorrect/incomplete/stale results,
  friction, genuine star ratings and improvement suggestions);
- end with gate results G00-G12, a terminal disposition (A/B/C), limitations and one justified recommended
  immediate action without commencing successor implementation.

## 2. Assumption about the missing commission brief

A repository-wide search for a commission brief, `SAR-D00`, `D-OA18` or `D-OA19` source text for this exact
commission found no original brief document. The scope, deliverable mapping and provisional wave model are therefore
derived directly from the commissioning directive recorded in the conversation and from existing repository strategy
documents. This assumption is recorded as **DEC-01**; no brief text is invented or attributed to the owner.

Consequences:

- Deliverables `SAR-D00` through `SAR-D15` are defined by this document and indexed in `README.md`.
- "Provisional Waves 0-6" is interpreted as seven wave slots (`W0`..`W6`) plus a separately gated
  compiler-intelligence track, to be evaluated and reordered rather than accepted uncritically.
- "Families A-G" are interpreted as:
  - A: operational maturity and adoption;
  - B: semantic graph foundations;
  - C: managed .NET including VB.NET and F#;
  - D: managed/native interop;
  - E: native languages (C/C++/Zig/Rust) and language intelligence maintenance;
  - F: compiler intelligence and AI corrective workflows;
  - G: longer-term interoperability.
- If an owner brief exists outside the repository, it must be compared with this scope before implementation; a
  conflict is an owner review point, not something this record can override.

## 3. Scope boundaries

### In scope

- Read-only baseline verification of repository state, source contracts, ADRs, acceptance records, roadmaps and
  MCP observations.
- Authoring roadmap and evidence documents under
  `docs/evidence/ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01/`.
- Authoring the authoritative strategic roadmap at `docs/strategic-architecture-roadmap.md`.
- Appending a reconciliation and link section to `ROADMAP.md` while preserving all existing content.
- Machine-readable records: `feature-register.json`, `feature-dependencies.json`, `roadmap-waves.json`,
  `research-hypotheses.json`, `decision-register.json`, `gate-results.json`, `terminal-disposition.json`, plus
  validation script and validation report.
- Dogfooding the configured Andirit MCP server where operationally available and reporting honest observations.

### Out of scope

- Production feature implementation, bug fixes, test changes, package publication, NuGet/config changes to
  installed tools, or edits to GremlinSharp/LatticeDBSharp/GossipSharp or any other repository.
- Editing existing documents outside the authorized roadmap scope, including `docs/languages/*.md`; stale claims
  are recorded in `SAR-D11` for later correction.
- Creating Git worktrees, clones, branches, destructive Git operations, or publishing to remote without owner
  authorization.
- Touching the four untracked owner files, existing worktrees, existing evidence, databases or concurrent toolkit
  records.
- Starting the two successor research commissions or implementing the recommended action.

## 4. Baseline and workspace assumptions

- Work occurred in the primary checkout (repository root) on `main` at
  `1cc294898add89b2019442945b2280a7f6ed265d`. The user explicitly authorized working on `main` without a new
  worktree.
- Working tree at baseline contained no tracked modifications; four untracked owner files were present
  (`FINAL-OWNER-HANDOFF-REPORT.md`, `STATE_RECOVERY_REPORT.md`, `TestNuGetResolver.cs`, `mutation-artifact.zip`) and
  were left untouched.
- Three pre-existing registered worktrees are protected; their paths are recorded in repository/workstation state
  and are deliberately not repeated here (repository content sanitizer). They were not accessed or altered.
- Toolkit workspace record `ANDIRIT-SAR01` (workspace registered under the workstation toolkit; receipt directory
  `D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-SAR01`) is used for validation
  run and durable receipt evidence. Existing `ANDIRIT-CLGCIF-01` / `ANDIRIT-CLGCIF-01-R1` records were not touched.
- Repository ownership claim and admission manifest govern the coordinated write window. Stage only explicit
  authorized paths; run commit admission and post-commit reconciliation; no push without authorization.

## 5. Method

1. **Read-only discovery:** Git status/branches/remotes/worktrees, source file inventory, package references,
   roadmap/backlog/ADR/review records, toolkit state.
2. **Evidence classification:** every material baseline fact is labeled `verified`, `partial`, `proposed`,
   `deferred` or `unsupported` in `SAR-D01`.
3. **Candidate register:** all 44 existing stable-ID candidates from `docs/agent-code-intelligence-roadmap.md`,
   `docs/languages/improvement-backlog.md` and `docs/languages/competitive-differentiation.md` are imported; 33 new
   candidates are added across families A-G. Six existing backlog IDs are aliases with no duplicate delivery.
4. **Scoring:** seven dimensions with rationales in `feature-register.json`; no single aggregate score.
5. **Dependency modeling:** hard edges, soft edges, research prerequisites, alternatives and parallelism recorded;
   generated DAG validated acyclic and wave-ordered.
6. **Wave evaluation:** provisional Waves 0-6 and conditional compiler-intelligence track evaluated, reordered and
   gated; vertical slices, critical paths, deferred and abandoned candidates recorded.
7. **Research briefs:** two independent, parallel-ready briefs with hypotheses, methods, deliverables, stop rules
   and explicit negative-result isolation.
8. **MCP dogfood:** call the configured MCP server, inspect its version/status, exercise tools against this
   repository, corroborate findings against source and the predecessor dogfooding ledger.
9. **Reconciliation:** record existing commitments, stale claims, version drift, alias duplication and identifier
   collision in `SAR-D11`; append reconciliation section to `ROADMAP.md`.
10. **Validation and lifecycle:** run validation script through toolkit `Run`, record gates, seal evidence,
    reconcile workspace, admit/reconcile commit, release ownership.

## 6. Deliverable map

| Deliverable | File | Purpose |
| --- | --- | --- |
| SAR-D00 | `SAR-D00-scope-and-assumptions.md` | Scope, assumptions, deliverable map (this file) |
| SAR-D01 | `SAR-D01-baseline-evidence.md` | Verified/partial/proposed/deferred/unsupported baseline |
| SAR-D02 | `SAR-D02-scoring-model.md` | 1-5 scales, rules, non-aggregation and use guidance |
| SAR-D03 | `SAR-D03-feature-register.md` | Complete stable-ID register overview (generated from JSON) |
| SAR-D04 | `SAR-D04-dependency-dag.md` | Hard DAG, soft dependencies, research/parallelism (generated) |
| SAR-D05 | `SAR-D05-family-evaluation.md` | Family A-G evaluation and candidate tables (generated) |
| SAR-D06 | `SAR-D06-waves-and-tracks.md` | Evaluated/reordered Waves 0-6 and conditional track (generated) |
| SAR-D07 | `SAR-D07-slices-critical-paths-defer-abandon.md` | Vertical slices, critical paths, defer/abandon |
| SAR-D08 | `SAR-D08-research-brief-competitive-compiler-intelligence.md` | R-COMP-01 research brief |
| SAR-D09 | `SAR-D09-research-brief-fsharp-vbnet-managed-native-interop.md` | R-INT-01 research brief |
| SAR-D10 | `SAR-D10-managed-interop-precedence.md` | Managed-side interop precedence decision |
| SAR-D11 | `SAR-D11-roadmap-reconciliation.md` | Reconciliation of existing commitments and stale claims |
| SAR-D12 | `SAR-D12-mcp-dogfood-report.md` | Honest MCP dogfooding with ratings and suggestions |
| SAR-D13 | `SAR-D13-research-hypotheses.md` | Hypotheses, independence and negative-branch handling |
| SAR-D14 | `SAR-D14-decisions-and-gates.md` | Decision register and G00-G12 gate results |
| SAR-D15 | `SAR-D15-terminal-report.md` | Terminal disposition, handoff and single recommended action |

Machine-readable records: `feature-register.json`, `feature-dependencies.json`, `roadmap-waves.json`,
`research-hypotheses.json`, `decision-register.json`, `gate-results.json`, `terminal-disposition.json`.
Validation: `validate_sar_records.py`, `validation-report.json`, `validation-report.txt`.

## 7. Known limitations of this commission

- No original brief text; scope derives from the directive (DEC-01).
- Documentation-only: no build or test run was performed; source claims are read-only inspection or existing
  accepted records, not fresh execution evidence.
- MCP self-hosted repositories reported `Stale` at baseline; dogfood findings are limited by that state and by
  inherited limitations L-01..L-07 from `ANDIRIT-MCP-OPERATIONAL-ADOPTION-01`.
- Competitive/differentiation scores are potential design points, not validated claims; no competitor-lacks
  statements are permitted.
- Stale documentation outside the authorized scope is recorded, not edited (DEC-10).
- Successor research is prepared but not commenced; feasibility of F#/VB/native/compiler-intelligence candidates
  remains unproven.
