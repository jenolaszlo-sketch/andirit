# D-CA24/D-CA25 — Terminal report and sealed evidence manifest

**Commission:** ANDIRIT-CONTINUOUS-ASSURANCE-01
**Terminal disposition: A — Complete continuous assurance established.**

## 1. Disposition and rationale

All four admitted residual findings were resolved with independent evidence:

- **CB-R01** — regression fingerprints are now independent of distribution
  version, with six permanent sensitivity controls proving the projection is not
  permissive, and distribution provenance asserted on production facts.
- **CB-R02** — the Verse suite runs in the mandatory hosted product matrix on all
  three platforms (1,064 → 1,091 per platform), and the S6.3 evidence contract
  derives its expected project set from the workflow instead of a hard-coded
  list, removing the drift defect that had to be repaired twice before.
- **CB-R03** — the intermittent watcher failure was root-caused to a **test
  synchronization defect** (baseline captured after the mutation it had to
  observe) and corrected; 20/20 targeted runs pass under the load that failed
  7/10 before. No assertion was weakened.
- **CB-R04** — the integration policy is reconciled and recorded; integration
  used protected squash-and-merge with no bypass, and the resulting history and
  source-tree equivalence are documented.

Canonical `main` is green on product CI and registry assurance, and both are
mandatory. No production source, public API or serialization contract changed;
no capability classification changed; publication, release and tag state are
unchanged.

## 2. Identities

| Identity | Value |
| --- | --- |
| Admitted canonical baseline | `e929965` |
| Qualified candidate | `7b0f139` |
| Hosted-qualified merge result | `cc4c9f08` |
| **Final canonical `origin/main`** | **`083d911`** |
| Integration vehicle | PR #13 (squash-and-merge) |

## 3–6. Fingerprint contract, invariance, sensitivity, determinism

- **Contract:** hash structural semantics, fact vocabulary, provider identity and
  the provider's *semantic contract* (grammar/ABI/resolver/extraction-profile
  revisions); exclude the *distribution* prefix; canonical ordering by
  content-addressed fact identity.
- **Changed implementation:** test file only
  (`TreeSitterEcmaExportShapeTests.cs`); production facts still carry full
  effective provider versions, asserted by the test.
- **Invariance:** identical pins at `0.2.0-preview.8`, `0.2.0-preview.9` and the
  synthetic `9.9.9-qualification.never.published` (never published or tagged).
- **Sensitivity:** six controls — added symbol, changed fact kind, changed
  relationship, changed provider contract, admission-order invariance,
  distribution-prefix invariance.
- **Determinism:** Windows and WSL2 Linux produce identical results; hosted
  Windows/Ubuntu/macOS green.

## 7–8. Verse exclusion root cause, resolution and complete inventory

- Root cause: `ci.yml` never gained a Verse step when the Refresh packages were
  added; the suite is portable (no native dependency beyond LatticeDb, which the
  job already provisions).
- Resolution: Verse runs in the existing matrix on all three platforms.
- Inventory (hosted, per platform): **1,097** = 345 core + 372 CSharp +
  163 TreeSitter + 131 LatticeDb + 50 Refresh + 9 Refresh.Native + **27 Verse**.
  Before this commission: 1,064 (Verse absent). Local solution total: 1,097
  (from 1,091: +6 fingerprint controls).

## 9. Watcher root cause, correction, residual limitation

**Root cause: test synchronization defect, corrected.** The test captured its
publication baseline *after* the mutation it had to observe; the coordinator's
1 s reconciliation could publish first, so the wait then required a publication
that had already occurred (failure signature: `state=Current publications=N`
with a 45 s timeout, while the coordinator was `Current` and the watcher
`Healthy`). Correction: converge before capturing, capture before mutating, and
report publication counts in the timeout diagnostic. Evidence: 3/10 pass before
→ 20/20 after, full native suite 9/9, full solution suite 1,097/1,097.
**No residual watcher limitation remains**; no assertion was weakened and no
timeout or retry was added.

## 10. Hosted workflow and job identities

See D-CA21. Green at the candidate and at the canonical revision; all four `ci`
jobs on all three platforms plus both registry-assurance contexts.

## 11. Required checks before and after

Unchanged: `registry-assurance (windows-latest)`, `registry-assurance
(ubuntu-latest)`, `test (windows-latest)`, `test (ubuntu-latest)`,
`test (macos-latest)`, `pack`. No protection change was required because the
Verse suite runs inside the existing product jobs.

## 12. Protected integration mechanism and evidence reconciliation

Squash-and-merge of PR #13 through the mandatory checks; canonical commit
`083d911` re-qualified by hosted CI. History: linear append; the only merge
commit in the chain is the predecessor's (`e929965`), documented there.

## 13. Production source, public API and serialization impact

**None.** Changed files: two test files, one workflow, one evidence script, and
commission documentation. No `src/` change; no public API change; no serialization
contract change. The semantic fingerprint is a test-side projection; production
graph facts are byte-identical in shape and provenance.

## 14. Repository governance changes

The three amendments listed in D-CA19; no portfolio-wide change; the workstation
repository-lifecycle standard is referenced as authoritative and was followed.

## 15. Workstation resource and repository safety compliance

| Rule | Compliance |
| --- | --- |
| No Git worktrees created | **compliant** — 12 before, 12 after |
| No clones / side workspaces | **compliant** — the registered canonical checkout was used throughout; verification used a read-only `git archive` export |
| No destructive Git operations | **compliant** — no `clean`, `reset --hard`, `worktree prune/remove`, `gc`, branch deletion or force-push |
| No stash/discard of owner work | **compliant** — the only pre-existing owner change was already reconciled by the predecessor commission and remains preserved on its branch |
| Checkpoint to the approved remote | **compliant** — every commission-owned commit is on `origin/commission/continuous-assurance-01`; the integration candidate is canonical at `083d911` |
| Resource admission / disk checks | disk checked before execution (90 GB free on D:) |
| Respect concurrent work | the concurrent Stryker campaign in an unrelated repository was detected and respected; qualification favoured bounded runs and hosted CI |
| No mutation campaigns, no stress campaigns | **compliant** — bounded repeated targeted execution only |

## 16. Publication, release and tag reconciliation

Unchanged: five tags (identical SHAs), zero GitHub releases, NuGet versions
`0.2.0-preview.7/8/9` only. No synthetic qualification version was published or
tagged.

## 17–18. Gates, deliverables, evidence

17/17 gates PASS; 25/25 deliverables complete. Manifest and detached seal receipt
produced in `manifest.json` / `seal-receipt.md` alongside this report.

## 19. Residual findings and recommended successor scope

| ID | Finding | Severity | Disposition |
| --- | --- | --- | --- |
| CA-R01 | The semantic pin is now version-independent, but the *test* still asserts `.p8`-vintage provider version suffixes. If a future extraction-profile revision lands, the pin changes — by design (semantic contract change). | Low (intended) | Recorded; the sensitivity control detects contract changes |
| CA-R02 | Verse has no coverage threshold in `ci` (it is not in the coverlet-threshold set) | Low | Optional successor: add a threshold if the owner wants the same assurance as the four core projects |
| CA-R03 | The executed-project list is a workflow-maintained file; a future omission still requires a workflow edit | Low | Single edit point documented; mandatory-project guard covers the S6.3 four |
| CA-R04 | GitHub merge mechanics mean a squash changes the canonical SHA relative to the candidate | Informational | Documented; hosted CI re-qualified the canonical revision |

Recommended successor scope: none required. Language intelligence parity
assessment and Elixir enhancement remain explicitly not commenced.

**Stop at owner review.**