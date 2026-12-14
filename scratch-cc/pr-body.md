## Commission ANDIRIT-MCP-CANONICAL-CLOSURE-01 — candidate for owner review

Closes the core freshness correction **DEF-H03-E**: *a graph must never be certified current
when its source analysis is incomplete or unavailable.* This branch carries the correction, its
witnesses, the registry truth correction, and the dotnet-tool packaging — integrated with the
PR #15 content (still unmerged; see `12900a5`) for a single owner-review surface.

### Commits

| Commit | Content |
|---|---|
| `12900a5` | integration: reconcile ANDIRIT-MCP-OPERATIONAL-ADOPTION-01 delta (PR #15 content) |
| `d4066eb` | **fix(core): DEF-H03-E** — incomplete provider analysis must not be certified current |
| `28737da` | docs(registry): the registry's "Andirit ships no MCP surface" claim corrected to the measured state |
| `4cabcb7` | fix(refresh): incomplete analysis is a terminal outcome, not a retryable failure (+ fixture corrections, LatticeDb durability witness) |
| `ee457cf` | pack(server): ship `Andirit.Mcp.Server` as a dotnet tool (`andirit-mcp`) |

### Core correction (DEF-H03-E)

- `CodeRepositoryIndexState` now carries `AnalysisComplete` / `AnalysisWarningCodes`.
- Provider warning codes gate completeness via the documented token convention in
  `CodeAnalysisCompleteness` (limiting tokens: `incomplete`, `unsupported`, `undecodable`,
  `parse-error`, `unavailable`, `fallback`); benign codes (e.g. unresolved-relationship
  reports) do not block currency.
- `CheckFreshnessAsync` reports a distinct `IncompleteAnalysis` status instead of `Fresh`.
- The coordinator refuses `Current` while retaining the last usable graph; the condition is
  terminal (no retry, no operational degradation), reported as Stale with an explicit detail.

### Qualification summary

- **Witnesses CC-W01..CC-W10** (`FreshnessAnalysisCompletenessWitnesses`): 10/10 PASS, covering
  complete→partial, partial→complete, unsupported syntax both directions, provider
  unavailability + recovery, repeated reconciliation, persisted restoration (in-memory and
  LatticeDb reopen), cross-consumer consistency, an anti-vacuous control, and
  stale-vs-incomplete distinguishability.
- **Controlled defect reintroduction**: dropping the limiting-code propagation fails
  CC-W01/W02/W03/W06/W07 with the semantic reason; restored → 10/10 PASS.
- **Full sweep** (Release): Refresh 60, Tests 345, Native 9, TreeSitter 163, LatticeDb 132,
  Mcp.Integration 17 (PR #15 witnesses green), SemanticAssurance 33, CSharp 372, Verse 27 —
  all green.
- **Registry assurance**: validate 0 errors, `generate --check` 0 drift, controls 29/29.
- **Tool distribution**: package `Andirit.Mcp.Server.0.2.0-preview.9`
  (SHA256 `1EDB5C9459F63736347339328506EA41E62490DE09147F534639D5FDB1067BCB`), `DotnetTool`
  type, command `andirit-mcp`; Windows clean-room probe ALL PASS against the installed
  payload; Linux (WSL2 Ubuntu 26.04) 13/13 PASS. **Not published to any public feed.**

### Two pre-existing fixtures corrected (behavior-pinning)

`SemanticInvalidationTests.MixedLanguageRepository` and
`HostConfigurationWitnesses.DEF_OA01` used Verse content outside the provider's supported
grammar and asserted `IsCurrent` — exactly the false certification this commission removes.
Both fixtures now use supported module syntax so they keep qualifying their original intent
(mixed-language currency; production host language coverage).

### Owner decisions requested

1. Confirm the DEF-H03-E correction and the analysis-limiting token convention wording.
2. Confirm the DEV-01 description amendment (behavior retained) folded into `28737da`.
3. Approve the `andirit-mcp` command identity and decide on (still-unpublished) public
   distribution.
4. Merge this PR (canonical promotion) — not self-merged per governance.
