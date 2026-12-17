# D-RIE10: MANDATORY ENFORCEMENT CONFIGURATION RECORD

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 (Phase C)

## 1. Before / after

| Required check | Before | After |
|---|---|---|
| `registry-assurance (windows-latest)` | required | required |
| `registry-assurance (ubuntu-latest)` | required | required |
| `test (windows-latest)` | required | required |
| `test (ubuntu-latest)` | required | required |
| `test (macos-latest)` | required | required |
| `pack` | required | required |
| `outgoing-range admission (windows-latest)` | — | **required** |
| `outgoing-range admission (ubuntu-latest)` | — | **required** |
| `qualification witnesses (windows-latest)` | — | **required** |
| `qualification witnesses (ubuntu-latest)` | — | **required** |
| `strict` | false | false (unchanged) |
| `enforce_admins` | false | false (unchanged) |
| allow force pushes | false | false (unchanged) |
| allow deletions | false | false (unchanged) |

**All six pre-existing checks are preserved.** Nothing was removed, renamed or
weakened. The four integrity checks were added.

## 2. Method

`PATCH /repos/{owner}/{repo}/branches/main/protection/required_status_checks`
with the complete union list. The endpoint replaces the whole list, so the six
existing checks had to be re-supplied — omitting them would have been a silent
weakening. The result was verified by reading the configuration back.

## 3. Why the check identities are the ones used

The identities are the provider's own emitted names, read from a live run. The
predecessor's owner-action register named them differently (`admission
(windows-latest)` etc.), which would not have matched any real check. This
commission read them from the provider before configuring anything.

## 4. What the configuration does and does not guarantee

| Guarantee | Provided |
|---|---|
| Canonical integration requires the four integrity checks to pass | **yes** |
| Ordinary integration is prevented when a required check fails or is absent | **yes** |
| An administrator can bypass all of it | **yes** — `enforce_admins` is false, and changing it is an owner decision recorded in D-RIE20 |
| A branch can merge without being up to date with `main` | **yes** — `strict` is false, recorded as a residual limitation with a recommendation |
| Checks bound to a trusted source | not supported beyond the workflow living in this repository |

## 5. Deliberately not changed

`enforce_admins` and `strict`. Enabling `enforce_admins` restricts the owner's
own ability to merge; enabling `strict` requires branches to be rebased before
merge. Both are integrity improvements and both are owner decisions, not
unilateral changes made while establishing enforcement. They are recorded as
owner decisions with recommendations rather than applied.