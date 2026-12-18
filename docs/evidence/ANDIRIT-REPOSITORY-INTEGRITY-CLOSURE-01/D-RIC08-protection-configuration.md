# D-RIC08: REPOSITORY PROTECTION CONFIGURATION ASSESSMENT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase B)
**Method:** read-only `gh api` against `branches/main/protection`. **No setting
was created, modified or removed.**

## 1. Observed configuration

| Setting | Value | Consequence |
|---|---|---|
| Required status checks | `registry-assurance (windows-latest)`, `registry-assurance (ubuntu-latest)`, `test (windows-latest)`, `test (ubuntu-latest)`, `test (macos-latest)`, `pack` | six checks are enforced on `main` |
| Required check `strict` (branch up to date) | **false** | a branch need not be rebased |
| Enforce for administrators | **false** | the owner can bypass every rule |
| Required signatures | false | commits need not be signed |
| Required linear history | false | merge commits allowed |
| Allow force pushes | **false** | history cannot be rewritten on the remote |
| Allow deletions | **false** | `main` cannot be deleted |
| Required pull request reviews | **not configured** | **direct pushes to `main` are permitted** |
| Repository visibility | **public** | everything tracked is world-readable |
| Actor permissions | `admin=true`, `push=true` | the acting identity could change all of this — and did not |

## 2. The decisive finding

**The `repo-integrity` workflow is not a required status check.**

The workflow defines two jobs — `admission` and `witnesses`, each with a
`windows-latest` and `ubuntu-latest` matrix leg, so the check names that *would*
be required are:

```
outgoing-range admission (windows-latest)   outgoing-range admission (ubuntu-latest)
qualification witnesses (windows-latest)   qualification witnesses (ubuntu-latest)
```

None of these appears in the required list above.

**Therefore:** the repository integrity controls are **executed** on every push
and **not enforced**. A commit that fails them can still be merged if the pusher
chooses, because nothing requires the checks to pass.

## 3. Configured vs mandatory — stated plainly

| Question | Answer |
|---|---|
| Are the controls implemented? | **yes** |
| Are they configured to run? | **yes**, on push and pull request, on two platforms |
| Do they execute? | **yes**, and they have caught real defects (run `49448288204` failed on a genuine defect and was fixed) |
| Are they **mandatory**? | **NO** — not a required status check, and direct pushes to `main` are permitted |
| Are they independently verified as mandatory? | **no** — and this deliverable withholds that claim rather than assuming it |

A green `repo-integrity` run is not evidence that the workflow is mandatory.

## 4. Can the checks be bypassed?

| Actor | Bypass |
|---|---|
| The owner (administrator) | `enforce_admins: false` — every rule, including the required checks |
| Any pusher with write access | direct push to `main`; nothing requires the integrity checks |
| The agent | `--no-verify` for local hooks; deletion of `.githooks`; `git config core.hooksPath` |
| Nobody | force-push and branch deletion remain disabled, so an escape is at least visible and permanent |