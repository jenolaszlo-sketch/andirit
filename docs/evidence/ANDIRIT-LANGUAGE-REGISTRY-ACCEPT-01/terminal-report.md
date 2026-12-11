# D-LR131 — Terminal commission report

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01
**Terminal disposition: A — Canonical registry integration and continuous enforcement established.**

## 1. Disposition and rationale

The accepted capability registry, its documentation, generation tooling,
validation tooling and governance artifacts were integrated into canonical
`main` by fast-forward (`9f64fe7 → 8aa9e3f`, no merge commits). Continuous
assurance is **active** (a dedicated `registry-assurance` workflow passing on
windows-latest and ubuntu-latest at the canonical head) and **mandatory**
(both contexts configured as required status checks on `main`). The pre-existing
`ci` failure was characterized as baseline-identical and is explicitly not
required (LA-E02, owner action R-01). All 22 gates and 32 deliverables pass.
Hosted negative-control execution is explicitly bounded (LA-E03) — the only
qualification on an otherwise complete integration.

## 2–4. Admitted predecessor identities, final canonical identity, integration

| Item | Value |
| --- | --- |
| Admitted predecessor | ANDIRIT-LANGUAGE-REGISTRY-01, disposition A |
| Predecessor artifacts admitted | `a22dbbd` (documentation), `ab36c3a` (registry), `9956adf` (sealed head) |
| Final local canonical | `main` = `8aa9e3f` |
| Final remote canonical | `origin/main` = `8aa9e3f` |
| Mechanism | fast-forward push (no force, no rebase, no merge commit); PR #11 recorded merged because the base received the exact commits |

## 5. Registry counts before and after integration

| Population | Before (accepted) | After integration |
| --- | --- | --- |
| Languages | 5 | 5 |
| Providers | 5 | 5 |
| Common capabilities | 19 (95 cells) | 19 (95 cells) |
| Features | 47 (151 cells + 84 not-applicable) | unchanged |
| Language-specific capabilities | 22 | 22 |
| Evidence records | 30 | 30 |
| Improvements | 29 | 29 |
| Assessments | 6 | 6 |
| Cell records | 268 | 268 |
| Validator controls | 28 | **29** (added nc-21: `DOC-MISSING-RELEASE`) |

## 6. Classification changes

**No capability status, evidence class, limitation, identifier or availability
claim changed.** The only modifications were (a) the generated-region hash
canonicalization (LA-F01) and (b) one added control. The two predecessor
lowerings remain lowered; no claim was raised.

## 7–8. Historical reference and publication-state reconciliation

D-F02 resolved by citing the durable preservation-branch identity
(`preservation/ec3-glm-q2-heritage-remediation` @ `9f39eac`, actual artifact
`…preservation-checkpoint.md`). Publication state independently verified: tag
tree contains EC-6D/EC-6B/EC-6C.2 sources, `git diff v0.2.0-preview.9..HEAD --
src tests` is empty, and the *published* NuGet `0.2.0-preview.9` assemblies
expose the corresponding markers. No unknown/unverified designation was needed
for any shipped capability.

## 9–10. Registry validation and controls

| Item | Result |
| --- | --- |
| `validate` at canonical identity (clean checkout) | 0 errors, 0 warnings |
| `generate --check` | 0 drift |
| Validator controls | 29/29 |
| Assurance (orchestration) controls | 16/16 rejected as required |
| Positive assurance controls | 5/5 |

## 11–14. Hosted CI, activation, enforcement

| Item | Value |
| --- | --- |
| Hosted runs | PR `48777857177` (registry-assurance success ×2 OS), push `48777786774` (success), canonical-main `48778715112` (success) |
| Workflow activation | active on `push` and `pull_request`, all branches, no path filter |
| Mandatory enforcement | `registry-assurance (windows-latest)` + `(ubuntu-latest)` required on `main` |
| Branch protection changes | added (main was unprotected): only the two registry contexts required; `enforce_admins: false`; no reviews, no restrictions, force-push/delete disabled |
| `ci` enforcement | **not** required (pre-existing baseline failure, owner action) |

## 15–16. Preservation and change counts

| Item | Value |
| --- | --- |
| Owner modification `TreeSitterEcmaExportShapeTests.cs` | present, uncommitted, unmodified (SHA-256 `b3b3c662…` in the canonical checkout) |
| Product source changes | **0** |
| Existing product test changes | **0** |

## 17–19. Gates, deliverables, evidence

22/22 gates PASS; 32/32 deliverables complete; evidence manifest and detached
seal receipt produced (D-LR132, sealed below).

## 20. Readiness for ANDIRIT-LANGUAGE-COMPETITIVE-01

Ready. The registry supplies the comparison dimensions, semantics to normalize,
and a required-check-governed claim set; `comp-01`…`comp-06` remain
`not-started` with method constraints and evidence requirements already
recorded. The competitive commission must tier competitor claims exactly as the
registry tiers Andirit's, and must not convert documentation presence into
demonstrated capability.

## State separation (as required)

| State | Applies to |
| --- | --- |
| Implemented | all capability records in the registry |
| Inspected | cells with `qualification: inspected` (7) |
| Fixture-verified | cells with `fixture-verified` (146) and `negative-evidence` (15) |
| Independently verified | `independently-qualified` (12) and `accepted-with-qualifications` (11) cells |
| Locally verified | registry validation, generation determinism, controls, regressions |
| Hosted-CI verified | `registry-assurance` positive runs only |
| Canonically integrated | registry, docs, tooling, workflow, protection |
| Operationally enforced | the registry status check on `main` (not `ci`) |
| Publicly released | only `0.2.0-preview.9` (verified); the registry itself is documentation infrastructure, not a shipped package |

## Stop boundary

No competitive or Elixir work commenced; no package, tag or release created; no
provider change. Evidence sealed; owner review pending.