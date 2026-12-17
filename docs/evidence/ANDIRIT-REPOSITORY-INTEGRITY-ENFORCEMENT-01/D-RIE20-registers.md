# D-RIE20: DEFECT, LIMITATION AND OWNER DECISION REGISTERS

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01

## 1. Defect register — found by this commission

| ID | Defect | Found by | Status |
|---|---|---|---|
| D-01 | `qualify-committed.sh` referenced unset `$exported_tree`, aborting green runs at the evidence step | independent review (F-01) | **fixed** |
| D-02 | Witness ledger inflated by three duplicate rows per run; registered count wrong | independent review (F-02) | **fixed** |
| D-03 | CI-33 recursed unboundedly; witness jobs ran 4h40m without concluding | independent review (F-03) | **fixed** |
| D-04 | Content sanitizer invocation-directory dependent | independent review (F-06) | **fixed** |
| D-05 | CI-14 satisfiable by a fake reporter | independent review (F-05) | **fixed** |
| D-06 | TTL/heartbeat disclosure understated | independent review (F-09) | **fixed** |
| D-07 | D-RIE11 falsely claimed branch/PR closed and deleted | independent review (F-10) | **fixed** |
| D-08 | The specification attributed file omission to `export-ignore`, which does not exist | independent review (F-04) | **fixed** |
| D-09 | First CI-33 "fix" still recursed (indented heredoc terminator) | this commission | **fixed** |
| D-10 | Three evidence files carried absolute workstation paths | this commission's own sanitizer | **fixed** |

## 2. Limitation register

| ID | Limitation | Consequence |
|---|---|---|
| L-01 | Identity verification does not detect planted untracked files | a qualification could run against a doctored export with extra files |
| L-02 | The witness-count guard is a threshold | satisfiable by inflation; CI-15's fix removes the known case, not the class |
| L-03 | Cross-shell ownership untestable on hosted runners | workstation-only coverage |
| L-04 | Heartbeat refresh is manual and never automatic | ownership silently expires for long commissions |
| L-05 | Local hooks bypassable; `enforce_admins` false | only hosted checks constrain, and only for non-admins |
| L-06 | Required-check identity drifts silently if workflow job names change | enforcement disappears without error |
| L-07 | `strict: false` | a branch can merge without being up to date with `main` |

## 3. Owner decision register

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| OD-01 | Publish the reviewer-fix candidate and re-run hosted qualification | **authorize** | outstanding |
| OD-02 | Perform the enforcement demonstration with a *concluded* failing check | **authorize** — the corrected population terminates | outstanding |
| OD-03 | Canonical integration of the integrity candidate | after OD-01/OD-02 | outstanding |
| OD-04 | Enable `enforce_admins` | **authorize** — binds the owner too, but raises the floor | outstanding |
| OD-05 | Enable `strict` | **authorize** — requires rebases before merge | outstanding |
| OD-06 | OA-06 privacy redaction | separate commission | outstanding |
| OD-07 | OA-07 history rewriting | **do not** | outstanding |

## 4. Concurrent commission register

| ID | Commission | Observed | Handling |
|---|---|---|---|
| CC-01 | `ANDIRIT-MCP-PERSISTENT-STORAGE-01` | working in the same checkout, 3 commits ahead, 4 files modified | isolated; files untouched; committed above its branch |

This commission did not delete, overwrite, stash or reset any of its work.