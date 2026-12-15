# D-RI17: PORTABLE REPOSITORY INTEGRITY GOVERNANCE SPECIFICATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01 (Phase G)
**Status:** specification, independently reviewed (D-RI16), ready for adoption.
**Applies to:** any software repository, independent of language or architecture.

This specification is the portable form of what Andirit now runs. It is written
to be adoptable verbatim by Penghou, Pilandok, Mamag, GremlinSharp,
LatticeDBSharp, Policy Store Sharp, Gagamba and future repositories. No new
product or repository is created by it.

---

## 1. Mandatory operating rules

| # | Rule |
|---|---|
| R1 | **Owner assets are property, never material.** Anything not created by the current commission is preserved exactly: not staged, deleted, moved, renamed, normalized or tidied. |
| R2 | **No indiscriminate staging.** `git add -A`, `git add .`, `git commit -a` and equivalents are prohibited. Stage by explicit path. |
| R3 | **No Git worktrees by default.** Creating one requires a recorded owner exception. Existing worktrees are protected: never remove, prune, move or re-create them. |
| R4 | **Single active implementation workstream** in the canonical checkout. |
| R5 | **A commission declares its scope before it stages anything**, and any expansion is recorded and justified. |
| R6 | **Commit admission before committing; independent reconciliation after.** A command exit code is not evidence of commit contents. |
| R7 | **Outgoing-range admission before publishing; remote verification after.** A push exit code is not publication evidence. |
| R8 | **No unauthorized history rewriting.** Never force-push, never rewrite published history, never use a temporary Git index to bypass safeguards. Correct forward and disclose. |
| R9 | **No destructive Git cleanup** (`clean`, `reset --hard` as an escape, `gc`, `reflog expire`, branch deletion) as a routine mechanism. |
| R10 | **Incident escalation before repair.** Stop, preserve the tree, record, report. |
| R11 | **Sensitive inventories stay local** and are never committed or published. |
| R12 | **Local controls are not security boundaries.** State what they prevent and what they cannot. |

## 2. Recommended executable controls

| Control | Question | Minimum behaviour |
|---|---|---|
| Staged-file admission | "may this tree become a commit?" | reject protected paths, out-of-scope paths, unexpected deletions and renames, abnormal populations, prohibited artifact categories; **fail closed** on missing/invalid admission information |
| Commit admission | "does the actual commit contain only admitted changes?" | validate the index before commit; reconcile the commit afterwards |
| Publication admission | "may this outgoing range be published?" | examine **every** outgoing commit, not the final tree; detect add-then-remove; verify the published ref afterwards |
| Deny-list in CI | "did something unauthorized get published?" | re-apply the protected-path and artifact rules on every push, on every platform |

Design constraints for any implementation: no heavyweight dependency; portable
across platforms; NUL-delimited git intake so spaces and non-ASCII filenames are
correct; exit codes that distinguish *rejected* from *control error*; read-only
with respect to the index, working tree and refs.

## 3. Commission admission contract

Before staging, a commission records:

```
commission  <id>
baseline    <full commit sha>
authorized-add <pattern>       (repeatable)
authorized-modify <pattern>    (repeatable)
authorized-delete <pattern>    (repeatable)
protected <pattern>            (repeatable - owner assets, must never enter the tree)
limit-files <positive integer>
limit-bytes <positive integer>
forbidden-ext <extensions>
forbidden-name <patterns>
```

Rules: unknown keys, empty values, duplicate single-valued keys and missing
required keys are **control errors**, never admissions. `protected` means paths
that are *not* tracked content — protecting tracked content belongs to the scope
rules. The active manifest is workstation-local; a template, not the active
file, is what gets committed.

## 4. Pattern semantics

`*` matches any run of characters including `/`; `?` matches one character;
everything else is literal. There is deliberately **no separate `**` token**, so
`a/**` and `a/*` cannot diverge in meaning.

## 5. Incident classification model

| Class | Definition | Required response |
|---|---|---|
| I1 Staged only | never committed | unstage, record |
| I2 Committed locally | not pushed | amend or correct forward, record |
| I3 Pushed, reachable from a remote branch | published | correct the tree forward; exposure is **not** undone |
| I4 Pushed to a public repository | publicly retrievable | owner decision: history rewrite, rotation, visibility, notification |
| I5 Externally retained | forks, caches, CI logs, downloads | **unknown** unless proven otherwise |

Rule: **never conflate local remediation with elimination of exposure.** State
which class applies and which cannot be established.

## 6. Qualification witness catalogue (minimum set)

| ID | Scenario | Expected |
|---|---|---|
| W-01 | admitted source change | accepted |
| W-02 | admitted new test file | accepted |
| W-03 | unrelated pre-existing untracked file | untouched |
| W-04 | unexpected staged owner file | rejected |
| W-05 | large accidental staged population | rejected |
| W-06 | unauthorized directory inclusion | rejected |
| W-07 | unauthorized deletion | rejected |
| W-08 | unauthorized rename | rejected |
| W-09 | legitimate admitted rename | accepted |
| W-10 | filename with spaces | correctly classified |
| W-11 | non-ASCII filename | correctly classified |
| W-12 | missing admission manifest | rejected (control error) |
| W-13 | malformed admission manifest | rejected (control error) |
| W-14 | earlier outgoing commit has unauthorized content | rejected |
| W-15 | later commit removes it | range still rejected |
| W-16 | authorized outgoing range | accepted |
| W-17 | unexpected line-ending change | detected and classified |
| W-18 | interrupted validation | no unauthorized state change |
| W-19 | pre-existing owner modification | preserved |
| W-20 | clean repository, nothing proposed | handled |

Add witnesses where implementation risk justifies them; at minimum: post-commit
reconciliation catching a smuggled change, the installed hook blocking the
incident pattern end to end, and post-publication ref verification.

## 7. Adoption checklist

1. Copy `tools/repo-integrity/` and `.githooks/` into the repository.
2. Set the protected paths to that repository's known owner-asset directories,
   **by explicit name**.
3. Add the hosted CI job (deny-list on push, witnesses on both platforms).
4. Add the agent rules to the repository's `AGENTS.md`, without contradicting
   workstation instructions.
5. Run the witnesses on Windows and Linux; record the evidence.
6. Record where `core.hooksPath` points and chain to it rather than replacing it.
7. State the enforcement boundaries in the repository's own README.

## 8. Known enforcement limitations

1. Local Git hooks are bypassable (`--no-verify`, deleting the hook directory,
   changing `core.hooksPath`).
2. Hosted CI sees content only **after** publication; it prevents recurrence and
   makes an escape visible, but not the escape itself.
3. Strict per-commission scope is local by design; CI applies the deny-list.
4. Inherited workstation settings (e.g. `core.autocrlf=true`) can rewrite line
   endings; controls must detect and classify that rather than assume it away.
5. Filenames containing newlines are outside the line-based manifest grammar.
6. The controls classify artifact categories, not content; they are not secret
   scanners.
7. A protected pattern that matches tracked content will reject every commit
   unless the tree check is baseline-aware.
8. Agent instructions govern intent only; they are not enforcement.

## 9. Where these controls should live

They are **repository-local tooling with a shared specification**, not a new
product. Adopt the specification portfolio-wide; each repository carries its own
copy of the controls and its own protected-path list, because owner-asset
directories are per-repository facts. If a shared engineering toolkit later
hosts a common implementation, the specification in this document is the
interface it must satisfy — but creating that toolkit is outside this
commission.