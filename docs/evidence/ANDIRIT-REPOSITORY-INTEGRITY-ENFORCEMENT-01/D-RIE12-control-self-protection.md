# D-RIE12: CONTROL SELF-PROTECTION ASSESSMENT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 (Phase E)

## 1. Components under assessment

| Component | Governed by |
|---|---|
| `.github/workflows/repo-integrity.yml` | admission manifest scope; the hosted workflow itself |
| `tools/repo-integrity/*.sh` | admission manifest scope; the commissioned admission controls |
| `tests/repo-integrity/run-witnesses.sh` | admission manifest scope |
| `tools/repo-integrity/admission-manifest.example.txt` | tracked template |
| Active admission manifest | **local only**, excluded from tracking |
| `.githooks/*` | admission manifest scope |
| `.git/info/exclude` | local, narrow entries |
| `AGENTS.md` | admission manifest scope |
| Branch protection required checks | repository administration |

## 2. How a weakening would be prevented

| Scenario | Prevention | Strength |
|---|---|---|
| A commit weakens a control without declaring it | `admit-staged.sh` refuses an out-of-scope path (CI-10) | **strong** — the control path must be in the declared scope |
| A commit weakens a control by declaring it | the declaration is recorded in a manifest that is itself part of the commission record and the evidence chain | **detectable, not preventable** |
| A push weakens a control | the hosted `repo-integrity` workflow runs admission on the outgoing range | **strong where the check is required** |
| A required check is removed from branch protection | repository administration; no technical control in this repository | **not prevented** — an owner/admin action |
| The workflow's job names change | the required checks silently stop matching | **not prevented** — recorded as a hazard in D-RIE09 |
| The local hooks are removed | the hosted workflow remains | **strong** |
| The admission manifest is widened locally | it is local and excluded, so it cannot be published by a push | **strong for publication, none locally** |

## 3. The honest trust root

The trust root is **the repository administrator together with the required-check
configuration**. Nothing in this commission's controls can prevent an
administrator from weakening them, because the controls live inside the
repository the administrator governs. The mitigation is not technical but
procedural: every change to a control is a commit, every commit is in history,
and force-push is disabled. A weakening is therefore **visible and permanent**
rather than silent and reversible.

## 4. What is deliberately not claimed

- That self-protection is absolute.
- That the controls are a security boundary against a determined administrator.
- That a locally widened admission manifest would be detected.

## 5. Recommendation carried to the owner

Enabling `enforce_admins` would raise the floor by binding the administrator to
the same checks. It is an owner decision (D-RIE20) because it constrains the
owner's own ability to merge. It is recommended and not applied.