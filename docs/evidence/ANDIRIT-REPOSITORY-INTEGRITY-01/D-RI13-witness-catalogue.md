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