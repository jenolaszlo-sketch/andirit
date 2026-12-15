# D-RIC04: HISTORICAL EXPOSURE POPULATION RECONCILIATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase A)

## 1. Method

Deterministic, local-only. Every revision reachable from `origin/main` was
walked, and the union of all paths ever present under the owner directories was
computed. Content scanning used `git grep` across all revisions, which is
C-native rather than a per-file walk.

**No sensitive file content was sent to any external service or model provider.**

## 2. The incident population, reconciled

| Measure | Value |
|---|---|
| Distinct owner paths ever present in any public revision | **2,315** |
| Public revisions that ever contained `fixtures/*` | 2 (`3697eb2` added, `5d0c767` removed) |
| Public revisions that ever contained `scratch-cc/*` | 2 (same) |
| Public revisions that ever contained `scratch-pub/*` | **0 â€” never exposed** |
| Paths present in more than one revision (duplication) | **0** |
| Paths still present in the current tree | **0** |
| Commits touching owner paths outside the incident | none |

**Conclusion:** the incident population is exactly 2,315 files, each exposed in
exactly one revision. There is no duplication across revisions to compound the
problem, and the concurrent commission's 385 files were never exposed.

## 3. Exposure outside the originally reported population

A full-history scan for private topology and credential-shaped material found
materially more than the predecessor reported:

| Pattern (private topology) | Matching lines, all revisions | Revisions | Distinct paths | **Tracked now** |
|---|---|---|---|---|
| Windows user-profile path (`%USERPROFILE%`) | 2,088,102 | 383 | 1,067 | **1,049** |
| standard Windows program-files path | 6,545,169 | 246 | 147 | **146** |
| secondary checkout (a sibling workspace path) | 1,563,487 | 365 | 985 | **983** |
| disposable worktree path (a `D:` scratch root) | 649 | 56 | 11 | **9** |
| external git-identity hooks | 20 | 8 | 4 | **2** |
| WSL drive-mount path (a Linux mount of the Windows volume) | 24 | 20 | 4 | **1** |

Distribution of the live hits: 907 files under `docs/reviews`, 56 under
`docs/integration`, 24 `docs/planning`, 20 `docs/rename`, 16 `docs/decisions`,
14 `docs/evidence`, 8 `docs/remediation`, plus `docs/agent-guidance.md` and
`.githooks/integrity-hooks.conf`.

**This is exposure in the repository's own tracked evidence, committed by the
owner's earlier commissions, and it is roughly 450Ã— the incident population.**
The incident is not the largest disclosure in this repository's history; it is
merely the one that was noticed.

## 3a. Additional topology classes, added after independent review

The first version of the table above omitted two classes. The independent
reviewer raised them; they were measured for this revision.

| Additional class | Distinct paths | Tracked now |
|---|---|---|
| Workstation hostname | **142** | **142** |
| Repository absolute path (a project root on the scratch drive) | **507** | **507** |

These enlarge the already-large tracked-evidence exposure further, and reinforce
the remediation conclusion in D-RIC07: the incident is not where the exposure is.

## 4. Credential-shaped material

| Pattern | Matching lines | Revisions |
|---|---|---|
| private-key block | **0** | â€” |
| AWS access key id | **0** | â€” |
| `sk-â€¦` provider key | **0** | â€” |
| `gh[pousr]_â€¦` token | **0** | â€” |
| `github_pat_â€¦` | **0** | â€” |
| Slack token | **0** | â€” |
| Google API key | **0** | â€” |
| JWT | **0** | â€” |
| bearer credential | **0** | â€” |
| password/secret assignment literal | 252 (2 paths) | 127 |
| connection-string assignment | 478 (3 paths) | 160 |

The two password-assignment paths and three connection-string paths were
classified individually without reproducing any value:

| File | Classification |
|---|---|
| `docs/reviews/CI1A-S2.5-WP-S25-4-QUAL-03-evidence/verify-results.py` | **false positive** â€” the match is a variable assignment inside a verification script whose "value" is C# source text being compared, not a credential |
| `docs/reviews/CI1A-S2.5-WP-S25-4-R3-evidence/verify-b3.py` | **false positive** â€” identical shape |
| `docs/reviews/CI1A-S2.4-S24-SURFACE-Q1-evidence/Q1-P01-mapping.json` | **false positive** â€” a 36-character descriptive token in a test-fixture mapping; not a hostname, URL, key or identifier |
| `docs/reviews/CI1A-S2.4-S24-SURFACE-Q1-tests/Program.cs` | **false positive** â€” identical 36-character token |
| `tests/Andirit.LatticeDb.Tests/S24SurfaceRefusalMappingTests.cs` | **false positive** â€” identical token, in a test asserting refusal |

**Confirmed: no credential-shaped material anywhere in the public history.**

## 5. Sensitivity classification summary

Full detail is in D-RIC05 and in the restricted local receipt. Aggregate counts:
1,534 proprietary source files, 54 local-environment scripts, 12 internal
configuration files, 40 documentation/evidence files, 345 other development
artefacts, 330 generated/disposable artefacts.
