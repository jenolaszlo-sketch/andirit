# D-RIC25: OWNER-CONTROLLED REMEDIATION AND CONFIGURATION REGISTER

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase H)
**Nothing in this register was executed.**

## 1. Decisions requiring explicit owner authorisation

| # | Decision | Why it is owner-controlled | Recommended |
|---|---|---|---|
| OA-01 | **Publish this commission's candidate** (`bd632a3` + deliverable commits) to `main` | the charter forbids pushing without authorisation; hosted qualification depends on it | **authorise**, so the hosted witness population runs and the work is preserved on the remote |
| OA-02 | **Make `repo-integrity` a required status check** — add `outgoing-range admission (windows-latest)`, `outgoing-range admission (ubuntu-latest)`, `qualification witnesses (windows-latest)`, `qualification witnesses (ubuntu-latest)` to `required_status_checks` | a repository protection setting | **authorise** — this is the single change that converts executed controls into mandatory ones |
| OA-03 | **Require pull requests for `main`** | a repository protection setting | **authorise**, so a direct push cannot bypass the checks |
| OA-04 | **Enable `enforce_admins`** | a repository protection setting | owner judgement; it also constrains the owner |
| OA-05 | **Precautionary credential rotation** | the scan found no live credentials, but a scan is not a guarantee | **do**, low cost, covers the scan's blind spots |
| OA-06 | **Targeted redaction of tracked files that disclose private topology** (~1,049 files under `docs/reviews/**`, `docs/agent-guidance.md`, `.githooks/integrity-hooks.conf`) | modifies artefacts produced by earlier commissions | **do** — this is 450× the exposure of the incident that prompted the work |
| OA-07 | **History rewriting / force-push** | destroys the published record of a disclosed incident and cannot recall external copies | **do not**, on the evidence available |
| OA-08 | **Repository visibility change** | owner decision | not recommended; does not recall served content |
| OA-09 | **External incident notification** | owner decision | not indicated: no credentials were published |
| OA-10 | **Penghou extraction** (D-RIC24) | a portfolio scope decision | propose after OA-02 lands |

## 2. Exact procedure for OA-02 (the highest-value change)

```
1. Push the candidate (OA-01) and confirm `repo-integrity.yml` runs green.
2. Note the four job check names it produces.
3. gh api -X POST repos/jenolaszlo-sketch/andirit/branches/main/protection/required_status_checks \
     -F 'contexts[]=outgoing-range admission (windows-latest)' \
     -F 'contexts[]=outgoing-range admission (ubuntu-latest)' \
     -F 'contexts[]=qualification witnesses (windows-latest)' \
     -F 'contexts[]=qualification witnesses (ubuntu-latest)'
   (or via the repository settings UI: Settings → Branches → main → Require status checks)
4. Re-read the protection configuration and confirm the four names appear.
5. Verify: open a pull request that deliberately stages a protected path, and
   confirm the required check fails and blocks the merge.
```

**Verification is a deliberate negative test, not a green run.** A green
`repo-integrity` run is not evidence that the check is required.

## 3. What this commission did instead of deciding

Where a control rejected work, the rejection was investigated and either obeyed or
the scope was extended with a recorded justification. No control was bypassed, no
setting was changed, and the acting identity's `admin=true` was not used to make
any of the above changes.