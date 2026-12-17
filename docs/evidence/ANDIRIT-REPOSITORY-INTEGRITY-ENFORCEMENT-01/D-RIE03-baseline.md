# D-RIE03: REPOSITORY AND PROTECTION BASELINE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01

## 1. Baseline configuration (before this commission)

| Setting | Value |
|---|---|
| Required status checks | 6 — `registry-assurance (windows-latest)`, `registry-assurance (ubuntu-latest)`, `test (windows-latest)`, `test (ubuntu-latest)`, `test (macos-latest)`, `pack` |
| `strict` (branch up to date) | false |
| `enforce_admins` | false |
| Allow force pushes | false |
| Allow deletions | false |
| Required pull request reviews | not configured |
| Repository rulesets | none |

## 2. Existing workflow identities (independently read from a live run)

| Job name (workflow) | Emitted check identity |
|---|---|
| `admission` (repo-integrity) | `outgoing-range admission (windows-latest)`, `outgoing-range admission (ubuntu-latest)` |
| `witnesses` (repo-integrity) | `qualification witnesses (windows-latest)`, `qualification witnesses (ubuntu-latest)` |

A workflow name is **not** the enforceable check identity. The identities above
were read from the provider's own status output for a live run, not inferred from
the workflow file — which is how the predecessor's owner-action register came to
carry wrong check names.

## 3. Enforcement mechanism available

No repository rulesets exist, so **branch protection required status checks** is
the only mandatory-enforcement mechanism available on this repository's plan. That
mechanism supports: requiring named checks before merge. It does not support
binding a check to a trusted source beyond the workflow living in the repository,
and it cannot prevent an administrator bypass while `enforce_admins` is false.

## 4. Repository ownership

The acting identity is the repository owner with `admin` and `push`. That
authority existed and was **not** used to weaken anything. Changing
`enforce_admins` would restrict the owner as well and is recorded as an owner
decision (D-RIE20) rather than made unilaterally.