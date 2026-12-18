# D-RIE21: FINAL DISPOSITION AND OPERATIONAL HANDOVER

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01

## 1. Disposition

**C — material assurance failure.** The enforcement configuration is established
and independently verified. Its qualification and demonstration were not, and the
independent review established precisely why.

## 2. What a successor must know on day one

| Fact | Value |
|---|---|
| Required checks on `main` | 10 — the 6 pre-existing plus `outgoing-range admission (windows-latest)`, `outgoing-range admission (ubuntu-latest)`, `qualification witnesses (windows-latest)`, `qualification witnesses (ubuntu-latest)` |
| `enforce_admins` | false — an administrator can merge past a failing check |
| `strict` | false — a branch can merge without being up to date |
| Candidate branch | `integrity-enforcement-candidate` |
| Controlled-failure branch | `controlled-enforcement-failure`, PR #18 open, deliberately inverted CI-05 |
| Reviewer-fix commit | `7015b7330b07b2801d74bd19ce9b32ada28341d0`, committed on the concurrent commission's branch |
| Witness population | 50 registered; must terminate; CI-33 must not recurse |
| Ownership state | FREE (released) |

## 3. Traps that cost this commission time

1. **Do not re-run the harness from a copy that still contains CI-33.** It recurses
   until the runner is killed. The splice helper exists for this reason.
2. **Do not count ledger rows as witnesses.** CI-15's re-execution inflated the
   count by three; count distinct witness IDs instead.
3. **Do not read `mergeState: BLOCKED` as enforcement.** Confirm the integrity
   check *concluded* FAILURE first, and that no unrelated check is failing.
4. **Do not rebuild a tree to verify identity on Windows.** The exec bit is lost;
   use content identity.
5. **Do not edit a heredoc's terminator indentation.** The first CI-33 fix failed
   for exactly that reason.
6. **Check for concurrent commissions before switching branches.** This commission
   nearly overwrote another commission's four modified files.

## 4. Recommended successor

`ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01-R2` (D-RIE22 §7). Its first task is the
enforcement demonstration with a concluded failing check; everything after that
is mechanical.

## 5. Ownership state at seal

Mutation ownership was claimed, exercised and **released**. The repository's
ownership state is FREE. No branch, tag or protection setting was left in an
intermediate state by this commission.