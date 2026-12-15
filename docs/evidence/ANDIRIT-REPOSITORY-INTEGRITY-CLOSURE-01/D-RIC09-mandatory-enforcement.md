# D-RIC09: MANDATORY ENFORCEMENT VERIFICATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase B)

## 1. What was established

| Control layer | Implemented | Configured | Executes | Mandatory | Independently verified |
|---|---|---|---|---|---|
| Agent governance (`AGENTS.md`) | yes | n/a | n/a | **no** — instructions govern intent only | n/a |
| Local `.githooks/pre-commit`, `pre-push` | yes | **yes — installed in this checkout** (`core.hooksPath=.githooks`) | **yes — fired on this commission's commits** | **no** — bypassable with `--no-verify`, by deleting `.githooks`, or by changing `core.hooksPath` | verified by execution |
| Hosted `repo-integrity.yml` | yes | yes | yes | **no — not a required status check** | verified by execution |
| Remote branch protection | pre-existing owner configuration | six checks required; **integrity not among them** | — | partially (six checks) | verified read-only |
| Owner-controlled administrative mechanisms | available | force-push and deletion disabled | — | enforced for everyone, bypassable by admins | verified read-only |

## 2. The gap, precisely

The integrity controls are **executed** on every push and **advisory** in
effect. The specific missing enforcement is:

1. `repo-integrity`'s four job names are not in `required_status_checks`.
2. Pull requests are not required, so a direct push to `main` is permitted and
   the required checks do not gate it in the way a PR would.
3. `enforce_admins` is false, so even the six existing checks can be bypassed by
   an administrator.

## 3. What was **not** done

No protection setting was created, modified or removed. Changing them is an
owner decision, and the acting identity holds `admin=true` and could have made
the change unilaterally. The exact owner-action register is D-RIC25.

## 4. Withheld assurance claim

**This commission does not claim that repository integrity is mandatory.** The
claim it makes is narrower and defensible: the controls are implemented,
deployed in this checkout, executed on every push, cross-platform qualified
45/45, and have caught four real defects in themselves. Their enforcement on the
remote is absent and is an owner decision recorded in D-RIC25.