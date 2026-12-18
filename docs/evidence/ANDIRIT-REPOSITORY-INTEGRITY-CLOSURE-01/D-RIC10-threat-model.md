# D-RIC10: INTEGRITY CONTROL THREAT MODEL AND TRUST BOUNDARIES

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase C)

## 1. Trust boundary inventory

| Component | Who can change it | Consequence of an unauthorised change |
|---|---|---|
| `tools/repo-integrity/*.sh` (controls, helpers) | anyone with write access | weaken the control that evaluates every commit |
| `tools/repo-integrity/admission-manifest.example.txt` | anyone | change the documented scope contract |
| `tools/repo-integrity/admission-manifest.txt` (active, **local only**) | this workstation | silently widen a commission's authorised scope |
| `.githooks/*` | anyone | disable or subvert local admission |
| `.github/workflows/repo-integrity.yml` | anyone | disable hosted admission; the workflow evaluates itself |
| `AGENTS.md` | anyone | weaken the rules the agent follows |
| branch protection settings | repository admin | remove the required checks entirely |
| `core.hooksPath` / `core.autocrlf` | anyone on this workstation | silence the hooks; silently rewrite line endings |
| `.git/info/exclude` | anyone on this workstation | conceal owner assets from `git status` and `git add` |

The hard problem: **the mechanism that evaluates a change is itself a change.**
A workflow that validates commits can be edited by the very commit it is
supposed to reject.

## 2. What actually protects each component

| Component | Real protection | Not protection |
|---|---|---|
| integrity scripts | their paths must be inside a commission's declared `authorized-modify` scope, or the control refuses the change | `CODEOWNERS` (unconfigured here), the hooks themselves |
| active manifest | local-only and excluded from tracking, so it cannot be changed by a push; but it *is* changeable by anyone on this workstation | nothing technical |
| hosted workflow | branch protection prevents force-push, so a weakening is visible and permanent | the workflow cannot block its own weakening |
| `AGENTS.md` | none technical | — |
| branch protection | owner admin rights | `enforce_admins: false` |
| git config | none | — |

## 3. Residual bypass authorities, stated

1. **A repository administrator can change everything**, including branch
   protection, and `enforce_admins` is false.
2. **Anyone with write access can weaken the hosted workflow in a commit**; the
   commit is then evaluated by the *weakened* workflow.
3. **Anyone on this workstation can change `core.hooksPath`** or delete
   `.githooks`, silencing local admission.
4. **Anyone on this workstation can edit the active admission manifest** and
   widen their own scope.
5. **The controls are cooperative, not adversarial.** They detect mistakes and
   concurrent commissions; they do not resist a determined or privileged actor.

## 4. Mitigations actually implemented

- The integrity control paths are **subject to the same admission policy** as
  everything else: a change to them outside a declared scope is refused
  (witness CI-10), and a legitimate evolution is accepted when declared
  (witness CI-11).
- A hook whose tools are missing **fails closed** rather than skipping
  (witness CI-28).
- The governance control that silently operated on the wrong repository was
  changed to **fail closed** (D-RI14 §5).
- All control mutations appear in published history, which force-push protection
  makes hard to erase.