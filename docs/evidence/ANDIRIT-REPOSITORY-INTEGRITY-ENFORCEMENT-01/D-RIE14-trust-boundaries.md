# D-RIE14: TRUST BOUNDARIES AND RESIDUAL LIMITATIONS

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01

## 1. Trust boundaries, stated plainly

| Boundary | Enforced by | Bypassable by |
|---|---|---|
| Canonical integration requires the integrity checks | GitHub branch protection | an administrator (`enforce_admins: false`) |
| A commit's content is admitted | the commissioned admission controls | `--no-verify`, deleting `.githooks`, changing `core.hooksPath`, or not running the control |
| A push's content is admitted | the hosted `repo-integrity` workflow | nothing, **where the check is required** |
| One mutating commission at a time | cooperative ownership | any process that ignores it |
| The required-check configuration | repository administration | an administrator |
| The controls' own source | admission scope + history immutability | an administrator, or a commission that declares the weakening |

## 2. Residual limitations

| # | Limitation | Consequence | Owner decision |
|---|---|---|---|
| L-01 | `enforce_admins` is false | an administrator can merge past a failing required check | D-RIE20 |
| L-02 | `strict` is false | a branch can merge without being up to date with `main`, so a check may run against an older base | D-RIE20 |
| L-03 | Job-name drift | renaming a workflow job silently breaks the required check | D-RI09 §4; no automated guard implemented |
| L-04 | Cross-shell ownership untestable on hosted runners | that property is workstation-qualified only | none — host limitation |
| L-05 | Heartbeat refresh is manual | a long-running commission's ownership silently expires | none — cooperative mechanism |
| L-06 | Agent instructions govern intent | they are not enforcement | none |
| L-07 | Local hooks are bypassable | local admission is a convenience, not a boundary | none |

## 3. What is explicitly not claimed

- That repository integrity is a security control against a malicious
  administrator.
- That the controls are non-bypassable.
- That hosted qualification covers cross-shell ownership.
- That a green workflow means the workflow is mandatory.