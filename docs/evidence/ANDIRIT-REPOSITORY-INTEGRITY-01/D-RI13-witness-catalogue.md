# D-RI13: QUALIFICATION WITNESS CATALOGUE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01
**Harness:** `tests/repo-integrity/run-witnesses.sh`
**Output:** `WITNESS <id> / expected / actual / evidence` records, plus a machine
readable summary line per witness.

Every witness builds an **isolated synthetic repository** in a temporary
directory. No Git worktree is created; no real owner asset is used as a test
subject; sensitive-material detection uses synthetic content only. A witness that
did not execute is never reported as passed — the harness exits non-zero if any
mandatory witness fails.

## 1. Mandatory witnesses (the commission's required table)

| ID | Scenario | Expected | Witness mechanism |
|---|---|---|---|
| RI-01 | Explicitly admitted source change | accepted | modify within `authorized-modify src/*` |
| RI-02 | Explicitly admitted new test file | accepted | add within `authorized-add tests/*` |
| RI-03 | Unrelated pre-existing untracked file | remains untouched | an untracked `fixtures/` file is left unstaged and unmodified |
| RI-04 | Unexpected staged owner file | rejected | stage a protected owner path |
| RI-05 | Large accidental staged population | rejected | stage 300 files against `limit-files 25` |
| RI-06 | Unauthorized directory inclusion | rejected | stage `newdir/` outside scope |
| RI-07 | Unauthorized file deletion | rejected | delete a tracked file with no authorized-delete |
| RI-08 | Unauthorized rename | rejected | `git mv` outside scope |
| RI-09 | Legitimate admitted rename | accepted | `git mv` within authorized add+modify |
| RI-10 | Filename containing spaces | correctly classified | `src/My Folder/My File.cs` |
| RI-11 | Non-ASCII filename | correctly classified | `src/Ünïcødé/файл.cs` |
| RI-12 | Missing admission manifest | rejected | `--manifest` pointing at a nonexistent file → exit 2 |
| RI-13 | Malformed admission manifest | rejected | `baseline not-a-sha` → exit 2 |
| RI-14 | Earlier outgoing commit contains unauthorized content | rejected | push a baseline, then commit a protected path |
| RI-15 | Later commit removes earlier unauthorized content | range still rejected | two commits, second removes the first's content |
| RI-16 | Authorized outgoing commit range | accepted | two authorized commits |
| RI-17 | Unexpected staged line-ending changes | detected and classified | identical text, LF → CRLF only |
| RI-18 | Interrupted validation | no unauthorized state change | status digest and HEAD compared before/after a rejection |
| RI-19 | Pre-existing owner modifications | preserved | owner file content digest compared before/after |
| RI-20 | Clean repository, no proposed changes | correctly handled | nothing staged → exit 0 |

## 2. Additional witnesses (implementation-risk driven)

| ID | Scenario | Expected | Why added |
|---|---|---|---|
| RI-21 | A commit containing unadmitted change after admission | rejected | proves post-commit reconciliation is not satisfied by a `git commit` exit code |
| RI-22 | The installed `pre-commit` hook blocks the incident's own pattern | rejected | proves the hook wiring works end to end, not just the control |
| RI-23 | Post-publication verification detects a mismatched ref | rejected | proves `verify-remote` compares rather than trusting a push |
| **RI-24** | An add-then-remove range where the **removal is authorized** and only the earlier addition is not | rejected | pins the fix for the range check forgetting every rejection except the last commit's — the defect that admitted the incident's exact shape |
| **RI-25** | Empty outgoing range, but the tree carries a protected path | rejected | pins the fix for the hosted control being inert: in CI the range is always empty, so the tree check must not be conditional on it |
| **RI-26** | A manifest written with **CRLF** line endings | rejected | pins the fix for a trailing carriage return silently disabling the rule on that line |
| **RI-27** | `fixtures/`, `scratch-cc/` and `scratch-pub/` under the default policy | rejected | pins the default policy covering every known owner directory, not only the two named in the original incident |
| **RI-28** | A hook installed while its `tools/repo-integrity` directory is missing | rejected | pins fail-closed behaviour for a broken installation |

Witnesses RI-24 through RI-28 were added because the **independent review**
(D-RI16) reproduced five specific bypasses. Four of them were real.

## 3. Defects the witnesses caught during development

Recorded because a witness that has never caught anything is not yet evidence:

| # | Defect found | Witness | Fix |
|---|---|---|---|
| 1 | `--name-status -z` fields are NUL-separated, not TAB-separated, so every classification was against a garbage path | RI-01..RI-11 | token-by-token parsing |
| 2 | Pipeline subshells discarded the control's rejection state | RI-01 | process substitution |
| 3 | `rev-list --not --remotes HEAD` excludes HEAD itself, so the publication control reported "nothing outgoing" and would have **admitted a defective push** | RI-14, RI-15 | HEAD placed before `--not` |
| 4 | Line-ending detection iterated the wrong set (files that differ *beyond* whitespace) | RI-17 | set difference: full diff minus whitespace-insensitive diff |
| 5 | RI-17 itself was wrong: it changed the text as well as the line endings, so the control was right to admit it | RI-17 | witness corrected to change only the line ending |
| 6 | `sh` is dash on Linux and lacks `BASH_SOURCE`; controls invoked via `sh` failed | RI-01..RI-23 on Linux | invoke with `bash`; `$0` fallback |
| 7 | Per-path subprocess spawning made admitting a large population take minutes | operational | combined-regex cache per category |
| 8 | A `protected` pattern matching legitimately tracked content (4,084 paths) rejected every commit | real repository | baseline-aware tree check |

Defect 3 is the one that matters most: it is precisely the failure the control
exists to prevent, and it was silent.

### 3b. Defects found by the independent review (D-RI16)

| # | Defect | Found by |
|---|---|---|
| 11 | The range check reset its rejection flag per commit, so **only the last commit's verdict survived** and an add-then-remove range was admitted | the independent review, §4.1 |
| 12 | The tree-level check was skipped on an empty outgoing range, so in hosted CI — where the range is always empty — it **never ran**, making the hosted control inert | the independent review, §4.2 |
| 13 | A CRLF manifest line silently disabled the rule on that line | the independent review, §4.3 |
| 14 | `scratch-pub/` (385 owner files) was admitted by the default policy | the independent review, §1.1 |
| 15 | The hooks failed open when the tools directory was absent | the independent review, §1.3 |
| 16 | Absolute paths and private filesystem topology were committed to a public repository | the independent review, §3 |

Defects 3 and 11 are the two that matter most: both are precisely the failure the
control exists to prevent, and both were silent. Defect 3 was caught by a witness;
defect 11 was caught only by an independent reviewer reading the code with fresh
eyes. That asymmetry is the argument for commissioning a review rather than
assuming one, and it is why D-RI16 now carries the independent review rather than
an in-session self-assessment.