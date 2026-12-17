# D-RIE01: COMMISSION CHARTER AND AUTHORITY REGISTER

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01
**Predecessor:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Disposition B)
**Baseline:** `58055e7` remote main, local `88b49cc`

## 1. Objective

Establish, independently qualify and canonically integrate **mandatory**
repository integrity enforcement for Andirit. The objective is not successful CI
results but demonstrated, provider-enforced gating of canonical integration.

## 2. Owner authorisation exercised

| ID | Authorised | Exercised |
|---|---|---|
| OA-01 | Preserve the qualified candidate remotely and execute hosted qualification | **yes** — candidate branch `integrity-enforcement-candidate` pushed; PR #17 opened; hosted qualification executed |
| OA-02 | Establish mandatory repository integrity checks on the canonical integration boundary | **yes** — four integrity checks added to `main` branch protection |
| — | Corrective implementation necessary to satisfy the commission | **yes** |
| — | Creation of narrowly scoped qualification branches and PRs | **yes** |
| — | Canonical integration following successful qualification and independent assurance | **pending** — see D-RIE17 |

## 3. Explicitly NOT authorised, and not done

| Item | Status |
|---|---|
| OA-06 bulk/targeted historical privacy redaction | **not done** — deferred to a separate commission |
| OA-07 Git history rewriting | **not done** |
| Package publication or release version changes | **not done** |
| Changes to unrelated repositories | **not done** — Penghou verified untouched |
| Weakening existing repository protections | **not done** — all six pre-existing required checks preserved |
| Introducing additional permanent administrators or privileged identities | **not done** |

## 4. Constraints observed

No worktrees. No clones. No destructive Git operations. No force-push. No
history rewrite. No deletion of owner files. Temporary source exports are made
from an exact commit for immutable-artifact qualification and are not Git
checkouts or persistent repositories. Sequential, bounded execution. No
indefinite polling or orphaned processes.

## 5. The distinction the commission exists to enforce

The predecessor established controls that *executed*. This commission's subject
is whether those controls are *mandatory* — whether canonical integration is
blocked when they fail. Those are different properties and are never represented
as equivalent in this corpus.