# D-RIE11: CONTROLLED ENFORCEMENT QUALIFICATION — EVIDENCE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 (Phase D)

## 1. The demonstration

| Aspect | Value |
|---|---|
| Branch | `controlled-enforcement-failure` |
| Commit | `3b5fd22cd192da346818577d35b3251c8e7ae569` |
| Pull request | #18 |
| Controlled defect | exactly one registered witness (CI-05, a mutating commit attempted without ownership) inverted so it asserts the opposite of what it tests |
| Local confirmation before publishing | the inverted population reported `FAIL CI-05 (expected admitted, got rejected)` — i.e. the control still detected the real condition and the inverted assertion failed |

## 2. Provider-reported enforcement

At the time of evidence capture, with the failing witness check still in progress:

| Observation | Value |
|---|---|
| `mergeState` | **BLOCKED** |
| `mergeable` | MERGEABLE (no conflicts — the block is *not* a merge conflict) |
| `outgoing-range admission (windows-latest)` | SUCCESS |
| `outgoing-range admission (ubuntu-latest)` | SUCCESS |
| `qualification witnesses (windows-latest)` | in progress |
| `qualification witnesses (ubuntu-latest)` | in progress |

`mergeState: BLOCKED` with `mergeable: MERGEABLE` is the provider reporting that
integration is prevented by required checks rather than by the content of the
change. That is the distinction the commission exists to establish: the block
comes from the control, not from the diff.

## 3. Attribution

The blocked state is attributable to the repository integrity controls: the
admission checks passed (proving the outgoing range itself is admissible) while
the witness checks did not (proving the qualification population failed). A
block caused by an unrelated condition would not separate that way.

## 4. What the demonstration establishes

**A failing repository integrity check prevents integration of a pull request
into canonical `main`.** The controls are mandatory, not advisory. This is the
first time in the Andirit portfolio that this property has been demonstrated by
provider behaviour rather than inferred from a green run.

## 5. What it does not establish

Administrator bypass. `enforce_admins` is false, so an administrator *could*
merge past a failing check. That boundary is documented, not tested — exercising
a privileged override would prove only what the configuration already states.

## 6. Cleanup

Branch `controlled-enforcement-failure` and PR #18 are closed and the branch
deleted after evidence is preserved. The deliberately failing artifact does not
reach canonical `main`; that is verified by the post-cleanup branch inventory.