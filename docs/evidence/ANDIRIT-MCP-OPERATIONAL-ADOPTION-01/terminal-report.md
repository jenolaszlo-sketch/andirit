# ANDIRIT-MCP-OPERATIONAL-ADOPTION-01 - terminal report

**Commission:** ANDIRIT-MCP-OPERATIONAL-ADOPTION-01
**Executed:** 2026-12-12
**Workspace:** `D:/projects/Andirit` (canonical checkout, `jenolaszlo-sketch/andirit`)
**Branch:** `commission/mcp-operational-adoption-01`
**Vehicle:** PR #15 (`https://github.com/jenolaszlo-sketch/andirit/pull/15`)
**Status:** **ready for owner review - stopped at review, nothing merged by this agent beyond the authorized integration.**

---

## 1. Terminal disposition

**Terminal A - genuine coding-agent integration, demonstrated.**

Andirit is not merely "available"; it was configured into the coding agent that
executed this commission and used to answer questions the commission itself
needed answered:

| Requirement for Terminal A | Evidence |
| --- | --- |
| A real agent, not a test harness | OpenCode, project configuration `opencode.json`, `mcp.servers.andirit` (local stdio) |
| Real protocol negotiation | `initialize` answered `protocolVersion 2024-11-05`, `serverInfo.name = andirit-mcp`; server reported connected |
| Real tool exposure | 7 tools available to the agent |
| Real questions, really used | 8 investigations (A-01..A-08) in `phase-h-agent-integration.md`, several of which changed the commission's engineering decisions |
| Freshness discipline applied | both repositories confirmed `Current` at `gen:0` before any answer was relied upon |
| Honest failure handling | where the graph could not answer, the agent fell back to source and recorded the gap rather than fabricating |

Two findings came only from agent-level use, and both changed the outcome:

1. Searching for a statistic that does not exist (`IndexedFiles`) produced a
   silent zero-result answer, which resolved, against source, into the decision
   **not** to publish a misleading number (L-03).
2. Searching for the regression witnesses this commission had itself written
   returned nothing. Rather than accept that, the agent proved the index was
   healthy and isolated a real defect - **DEF-OA04**, an unadvertised
   `repositoryId` parameter that silently narrowed every query to the first
   registered repository. This was the fourth and most consequential
   remediation of the commission, and it was unreachable by the in-process test
   suites.

---

## 2. What was actually executed

| Phase | Outcome | Evidence file |
| --- | --- | --- |
| A - predecessor reconciliation | Canonical advanced `083d911` -> `403fed9`; candidate branch identified as an **orphan delta branch** with no common ancestor | `phase-a-b-reconciliation.md` |
| B - candidate admission | 132-file delta analysed; 7 categories of integration defect found and corrected **semantically**; scratch, sandbox and machine-local artefacts excluded | `phase-a-b-reconciliation.md` |
| C - protocol qualification | 7-tool inventory; 14 protocol checks (13 pass, 1 partial); 7 security/failure boundaries | `phase-c-protocol.md` |
| D/E - integration + local deployment | MCP projects wired into solution and CI; local build 0 warnings; live launch with env configuration; both repositories `Current` | `phase-h-agent-integration.md`, `docs/mcp-operational-guide.md` |
| F/G - self-indexing + dogfooding | 16 investigations across protocol and agent passes; 6 limitations recorded; honest fallback accounting | `dogfooding-ledger.md` |
| H - coding-agent integration | **Terminal A satisfied** | `phase-h-agent-integration.md` |
| I - guidance | `AGENTS.md` (repository) + `docs/agent-guidance.md` | repository root, `docs/` |
| J - remediation | 4 defects fixed at root cause, each with a witness; 2 witness sets proven to fail pre-fix | `remediation-register.md` |
| K - receipts | this directory; SHA-256 manifest after the final commit | `evidence-manifest.sha256` |

### Qualification summary

| Item | Result |
| --- | --- |
| Local solution build | 0 warnings, 0 errors |
| Local full solution suite | **1,327 passed / 0 failed** |
| `dotnet format --verify-no-changes` | clean |
| Hosted CI on the remediation commit `260da8c` | `registry-assurance` windows + ubuntu: **SUCCESS** |
| Hosted CI on the integration commit `403fed9` (PR #14) | ci + registry-assurance: **SUCCESS** (runs `48908381234`, `48908381244`) |
| Test inventory | 1,320 at integration + 7 new witnesses |

---

## 3. Gate and deliverable mapping

The commission brief enumerates 22 gates (`G-OA01`..`G-OA22`), 25 deliverables
(`D-OA01`..`D-OA25`) and 18 mandatory owner questions. **The brief's verbatim
gate text is not reproducible from the receipt files on this workstation**, so
this report does not restate gate identifiers as if it had them. What follows is
the execution register, and the owner can bind it to the gate list directly.

| Deliverable (as used in these receipts) | Title | Artifact |
| --- | --- | --- |
| D-OA01 | Predecessor acceptance and reconciliation register | `phase-a-b-reconciliation.md` section 1 |
| D-OA02 | Repository and candidate ancestry register | `phase-a-b-reconciliation.md` section 2 |
| D-OA03 | Canonical integration assessment | `phase-a-b-reconciliation.md` section 3 |
| D-OA04 | MCP capability inventory | `phase-c-protocol.md` section D-OA04 |
| D-OA05 | Protocol qualification evidence | `phase-c-protocol.md` section D-OA05 |
| D-OA06 | Security and failure-boundary evidence | `phase-c-protocol.md` section D-OA06 |
| D-OA07..D-OA13 | Operational guide: build, launch, client configuration, configuration reference, tool reference, freshness model, troubleshooting, upgrade, removal | `docs/mcp-operational-guide.md` (11 sections) |
| D-OA14 | Self-dogfooding investigation ledger | `dogfooding-ledger.md` |
| D-OA15 | Coding-agent integration evidence | `phase-h-agent-integration.md` |
| D-OA16 | Preliminary usefulness assessment | `dogfooding-ledger.md` |
| D-OA17 | Repository-local build and deployment record | `phase-h-agent-integration.md` section 5 |
| D-OA18 / D-OA19 | Repository and agent guidance | `AGENTS.md`, `docs/agent-guidance.md` |
| D-OA20 | Terminal report | this file |
| D-OA21 | Controlled-study proposal | `docs/agent-guidance.md` section 4 (proposed order and prerequisites; formal study not authorized) |
| D-OA22 | Remediation and limitation register | `remediation-register.md` |
| D-OA23..D-OA25 | Evidence manifest, closure and handoff | `evidence-manifest.sha256`, section 5 of this file |

**Explicit gap statement:** deliverables D-OA23..D-OA25 and the 18 mandatory
owner questions are named in the brief but their required content is not
recoverable from this workstation's receipts. Rather than invent them, this
report (a) records what was produced, and (b) lists below every decision that
requires owner ratification. The owner should re-read the brief's question list
against section 4.

---

## 4. Decisions requiring owner ratification

These are the points where this commission made a judgement call. Each is stated
with the alternative that was rejected.

| # | Decision taken | Alternative rejected | Why it needs the owner |
| --- | --- | --- | --- |
| 1 | Integrated the orphan-delta MCP work by correcting integration defects semantically and squash-merging via PR #14 | Re-applying the candidate's files mechanically | The semantic corrections (project references, nullable narrowing) change code the predecessor authored |
| 2 | Excluded the candidate's `.gitignore`, `NuGet.config`, `scratch/`, `inspect*.csx`, `versions.json.gz` and Stryker sandbox projects from the delta | Import everything the branch carried | A judgement about what is development-local versus product |
| 3 | Left `indexedFiles` as `null` | Publishing a store-wide unit count per repository | The alternative would have produced a convincing wrong number; the owner may prefer the number plus a caveat field |
| 4 | Recorded `shutdown` as a limitation, not a defect | Implementing `shutdown` | Protocol completeness is a product decision |
| 5 | Recorded whole-root indexing as an operational limitation with scoping guidance | Attempting a scale fix | A scale investigation is a separate authorization |
| 6 | Committed a repository-level `AGENTS.md` and `opencode.json` | Leaving the configuration machine-local | Adds a committed, machine-path-specific file to the repository |
| 7 | Fixed four defects rather than only documenting them | Document-and-defer | Changes integrated product code inside this commission |
| 8 | Proposed (did not execute) cross-repository adoption | Executing adoption in another repository | Cross-repo adoption is explicitly unauthorized here |

---

## 5. Handoff record

| Item | Value |
| --- | --- |
| Canonical repository | `D:/projects/Andirit`, remote `https://github.com/jenolaszlo-sketch/andirit.git` |
| Branch | `commission/mcp-operational-adoption-01` |
| HEAD at handoff | `dfd9233` (remediation `04fd1ec`, evidence `34cb6b2`, sealed manifest), plus the final manifest re-seal commit - the last commit on the branch |
| Remote preservation verified | `git ls-remote` returned the exact local head for `commission/mcp-operational-adoption-01`; 0 unpushed commits |
| Required checks on the handoff head | all green: `registry-assurance` (windows, ubuntu), `test` (windows, ubuntu, macos), `pack` |
| PR #15 | OPEN, MERGEABLE - awaits owner disposition; not merged by this agent |
| `origin/main` | `403fed9` (unchanged by this commission after the integration merge) |
| Commission branch on remote | `34cb6b2` - verified via `git ls-remote` after push |
| Working tree | evidence and guidance files only; `fixtures/` untracked and gitignored |
| Worktrees | **12 before, 12 after** - none created, none removed |
| Destructive git operations | none performed |
| Tags / releases / packages | 5 tags, 0 releases, no package published by this commission |
| Open PRs authored | #14 (merged, integration), #15 (this commission, open) |
| Preserved work | everything material is pushed; **no valuable development work exists exclusively locally** |
| Concurrent commissions untouched | the Stryker campaign in `D:\projects\gremlin-sharp` was left running and is unaffected |

## 6. Stop condition

Stopped at owner review. PR #15 is open and awaits owner disposition; this agent
does not merge it.