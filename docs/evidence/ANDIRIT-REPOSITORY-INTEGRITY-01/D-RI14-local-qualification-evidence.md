# D-RI14: LOCAL QUALIFICATION EVIDENCE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01
**Platform:** Windows, Git bash 5.3.15 (cygwin), git 2.55.0.windows.3
**Harness:** `tests/repo-integrity/run-witnesses.sh`
**Result:** **28 of 28 witnesses passed.**

```
================================================================
ANDIRIT-REPOSITORY-INTEGRITY-01 - executable qualification witnesses
================================================================
  PASS  RI-01   PASS  RI-02   PASS  RI-03   PASS  RI-04   PASS  RI-05
  PASS  RI-06   PASS  RI-07   PASS  RI-08   PASS  RI-09   PASS  RI-10
  PASS  RI-11   PASS  RI-12   PASS  RI-13   PASS  RI-14   PASS  RI-15
  PASS  RI-16   PASS  RI-17   PASS  RI-18   PASS  RI-19   PASS  RI-20
  PASS  RI-21   PASS  RI-22   PASS  RI-23   PASS  RI-24
  PASS  RI-25   PASS  RI-26   PASS  RI-27   PASS  RI-28
----------------------------------------------------------------
RESULT: 28 passed, 0 failed
ALL MANDATORY WITNESSES PASSED
```

Per-witness expected/actual/evidence records are emitted by the harness; the
commission's copy of the run output is preserved with the local receipt set
(not committed, because it contains synthetic paths only and adds nothing).

## 1. Controls proven against the real repository

These are not synthetic results. They run against `D:\projects\Andirit` and the
real defective commit.

| Check | Result | Elapsed |
|---|---|---|
| `admit-staged.sh --default-policy`, nothing staged | NOTHING TO ADMIT, exit 0 | 1.4 s |
| `admit-staged.sh --manifest <commission manifest>`, nothing staged | NOTHING TO ADMIT, exit 0 | — |
| `admit-commit.sh reconcile --commit 3697eb2` (the defective commit) | **REJECTED** — 2,315 protected owner paths + 1 out-of-scope path, exit 1 | 5.73 s |
| `admit-commit.sh reconcile --commit 5d0c767` (the corrective commit) | **REJECTED** — unauthorized deletions, exit 1 | — |
| `admit-commit.sh reconcile --commit 374375a` (this commission's own commit) | **RECONCILED** — 12 admitted entries, 12 in the commit, exit 0 | 5.33 s |
| `admit-publication.sh check --default-policy` | ADMITTED, exit 0 | 3.1 s |
| `admit-publication.sh check --default-policy --head <defective commit>` | **REJECTED** — protected owner paths in the tree, exit 1 | **1.43 s** |

**The defective commit is rejected by the control that did not exist when it was
created** — through the tree-level check, which is the path hosted CI actually
takes. That is the acceptance criterion that matters.

## 1a. Two further defects found by the independent review and fixed

The independent reviewer (D-RI16) reproduced two defects that invalidated the
commission's central claim. Both are fixed, and each now has a witness:

| Defect | Effect | Fix | Witness |
|---|---|---|---|
| The range check reset its rejection flag per commit, so **only the last commit's verdict survived** | an add-then-remove range was **admitted** | rejections accumulate across the whole range | RI-24 |
| `check` exited 0 on an empty outgoing range **before** the tree check | in hosted CI the range is *always* empty, so the tree check **never ran** and the hosted control was inert | the tree check runs unconditionally | RI-25 |

Timings after the fixes: ordinary staged admission **1.61 s**, reconciliation of
this commission's commit **2.40 s**, and the defective-commit tree check
**1.43 s**.

## 2. Performance, and why it is recorded

The first implementation took **1,048.6 s** (17.5 minutes) to classify that same
2,315-path commit. Profiling showed the cause: ~76 ms per process spawn on this
workstation, and the control forked `sed` and `grep` per pattern per path.

| Version | 2,315-path commit | 12-path commit (publication check) |
|---|---|---|
| First implementation | 1,048.6 s | 36.0 s |
| After batching by category | 8.1 s | 11.6 s |
| Final (subprocess-free glob matching) | **5.73 s** | **3.1 s** |

A control that takes 17 minutes is a control an operator disables, so this was
treated as a defect, not a footnote.

## 3. Defects found by the witnesses during development

Recorded because a witness that has never caught anything is not yet evidence:

| # | Defect | Caught by |
|---|---|---|
| 1 | `--name-status -z` fields are NUL-separated, not TAB-separated | RI-01..RI-11 |
| 2 | Pipeline subshells discarded the rejection state | RI-01 |
| 3 | `rev-list --not --remotes HEAD` excludes HEAD, so the publication control reported "nothing outgoing" and would have **admitted a defective push** | RI-14, RI-15 |
| 4 | Line-ending detection iterated the wrong set | RI-17 |
| 5 | RI-17 itself was wrong (changed the text as well as the endings) | RI-17 |
| 6 | `sh` is dash on Linux and lacks `BASH_SOURCE` | the Linux run |
| 7 | Per-path subprocess spawning (the 17-minute control) | operational measurement |
| 8 | A `protected` pattern matching legitimately tracked content (4,084 paths) rejected every commit | the real repository |
| 9 | Empty authorized set in default-policy mode rejected **every** path | the real repository |
| 10 | Batching collapsed a rename's modify-side and add-side, admitting an unauthorized rename | RI-08 |

Defect 3 is the one that matters most: it is precisely the failure the control
exists to prevent, and it was silent.