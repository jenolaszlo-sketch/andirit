# Phase A — Predecessor admission and controlled documentation integration

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-01 · **Recorded:** 2026-12-11.
Deliverables: **D-LR001** (charter and authority register), **D-LR002**
(predecessor evidence admission ledger), **D-LR003** (repository and active
commission preservation baseline), **D-LR004** (documentation integration and
changelog correction receipt).

## D-LR001 — Charter and authority register

| Item | Value |
| --- | --- |
| Authorized by | Owner disposition on ANDIRIT-LANGUAGE-INTELLIGENCE-01 (Disposition A) with the ANDIRIT-LANGUAGE-REGISTRY-01 commission text |
| Authorized work | Admission/verification of the documentation baseline; local integration of the candidate; retrospective changelog correction for V-01; canonical machine-readable registry; consistency validator; deterministic generation of justified sections; lifecycle/evidence rules; successor charter preparation; dedicated registry validator tests and synthetic fixtures |
| Not authorized | Production implementation changes; production test-suite changes; feature implementation; runtime contract changes; new runtime dependencies; package publication; release tag modification; remote pushes or workflow activation; substantial mutation campaigns; interference with other commissions or uncommitted owner changes |
| Worktree policy | Isolated commission branch in the canonical checkout; other worktrees inspected read-only and untouched |
| Terminal boundary | Owner review |

## D-LR002 — Predecessor evidence admission ledger

Reported claims were treated as claims until verified:

| Reported claim | Verification method | Result |
| --- | --- | --- |
| Candidate branch `commission/language-intelligence-01` at `a22dbbd`, parent `9f64fe7` | `git branch -v`, `git rev-parse` | Admitted |
| Published reference release `v0.2.0-preview.9` | `git tag`, tag tree inspection (`git ls-tree`) | Admitted |
| 14 changed files, documentation-only | `git diff 9f64fe7..a22dbbd --name-only`; no `src/`, `tests/`, `*.csproj`, `*.props` entries | Admitted |
| Five languages; 19 common rows × 5 languages | Programmatic row extraction from README §B (19 capability rows; header `C#, TypeScript, JavaScript, Elixir, Verse`) | Admitted |
| 47 detailed feature identities | Programmatic extraction from `docs/language-feature-matrix.md` (47 unique feature identifiers, incl. `typescript.interface-binding` added by the predecessor amendment) | Admitted |
| Stable capability identifiers incl. `typescript.interface-binding` | Catalogue text and registry reproduction | Admitted |
| Five detailed profiles | File existence check | Admitted |
| Five-tier backlog; COMP-01..COMP-06 | Identifier extraction (29 `LI-*`, 6 `COMP-*`) | Admitted |
| Zero broken relative links | Independent link scan over all predecessor documents | Admitted (0 broken) |
| Zero production source or test modifications | Diff inspection | Admitted |
| **V-01: EC-6D in preview.9 but absent from CHANGELOG** | `git ls-tree v0.2.0-preview.9` lists `src/Andirit/InterfaceImpactQueryV1.cs` and `src/Andirit.TreeSitter/EcmaScriptInterfaceFacts.cs`; `CHANGELOG.md` contains no EC-6D entry | **Confirmed** |
| **V-03: pre-existing uncommitted test modification** | `git status` shows `M tests/Andirit.TreeSitter.Tests/TreeSitterEcmaExportShapeTests.cs` before and throughout | **Confirmed and preserved** |

Additional admission findings:

- **D-F01:** the predecessor catalogue matrix has no Verse column; Verse
  coverage lived only in the CSV/profile. The registry introduces Verse cells
  for all 47 features (see Phase B/D).
- **D-F02:** the roadmap references
  `docs/reviews/ec3-glm-q2-heritage-remediation-verification.md`, which does
  not exist on `main`; the corresponding record is preserved on branch
  `preservation/ec3-glm-q2-heritage-remediation-verification` (`9f39eac`) as
  `docs/reviews/ec3-glm-q2-heritage-remediation-preservation-checkpoint.md`.
  The registry evidence record cites the branch identity; the roadmap pointer
  is recorded as a documentation defect for the owner (not corrected in this
  commission because it changes approved roadmap content).

## D-LR003 — Repository and active commission preservation baseline

| Item | Observed state | Disposition |
| --- | --- | --- |
| Canonical repository | `origin/main` = `9f64fe7`; remote `https://github.com/jenolaszlo-sketch/andirit.git` | No remote operations performed |
| `main` before integration | `9f64fe7` | Fast-forwarded to `a22dbbd` |
| Other commission branches | `codex/andirit-verse-impl-01` (82367aa), `remediation/andirit-verse-rem-01` (400f8ca), `feat/andirit-refresh-prod-01` (05db29c), plus historical decision/review branches | Untouched |
| Other worktrees | 9 worktrees including verse/refresh candidates and `D:/m54b-stage6/baseline-wt` | Inspected read-only only |
| Uncommitted owner modification | `tests/Andirit.TreeSitter.Tests/TreeSitterEcmaExportShapeTests.cs` | Preserved uncommitted; excluded from the commission commit; left for the owner |
| Authorized modification scope | `README.md`, `CHANGELOG.md`, `docs/language-feature-matrix.md` (unchanged this phase), `docs/languages/**` (new), `docs/evidence/ANDIRIT-LANGUAGE-REGISTRY-01/**` (new), `tools/Andirit.LanguageRegistry/**` (new) | Committed on `commission/language-registry-01` |

## D-LR004 — Integration and changelog correction receipt

1. **Integration.** `main` fast-forwarded `9f64fe7` → `a22dbbd`
   (`git merge --ff-only`). Safety checks passed: documentation-only diff, no
   commits on `main` after the candidate parent, no active-commission evidence
   overwritten. A fast-forward is the least invasive mechanism and preserves all
   history.
2. **Commission branch.** `commission/language-registry-01` created from
   integrated `main`.
3. **V-01 correction.** `CHANGELOG.md` gained a clearly-marked retrospective
   entry **inside the existing `0.2.0-preview.9` section**: EC-6D's shipped
   content (additive fact inventory, `GetInterfaceImpactV1Async`, profile p10),
   its preserved qualifications, and an explicit statement that the entry adds
   no release, tag or package. The release heading, tag identity and package
   artifacts are unmodified.
4. **Validator check** `DOC-MISSING-RELEASE` (baseline release must exist as a
   changelog heading) passes, preventing recurrence of this class of gap.

**Gate G-LR01 (Predecessor Admission): PASS.**
**Gate G-LR02 (Documentation Integration Safety): PASS** — V-01 dispositioned by
retrospective correction; V-03 preserved.