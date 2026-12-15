# D-RI15: CROSS-PLATFORM QUALIFICATION EVIDENCE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01
**Platform:** Linux — WSL2, kernel 6.6.114.1-microsoft-standard-WSL2, bash 5.3.9, git 2.53.0
**Harness:** `tests/repo-integrity/run-witnesses.sh`, identical file, no platform branch
**Result:** **23 of 23 witnesses passed.**

```
  PASS  RI-01 ... RI-23   (all)
RESULT: 23 passed, 0 failed
ALL MANDATORY WITNESSES PASSED
```

Both platforms run the **same** script with no conditional logic, so a pass on
both is evidence about one implementation rather than two.

## 1. Platform prerequisites verified before the run

```
shell: Linux 6.6.114.1-microsoft-standard-WSL2
  ok: git, sed, grep, mktemp, tr, awk, date, (bash built-ins)
bash: 5.3.9
```

## 2. A real cross-platform defect was found and fixed

The first Linux run failed **20 of 23** witnesses with exit code 2 (control
error). Cause: on Linux `sh` is **dash**, which does not provide
`${BASH_SOURCE[0]}`, so the control could not locate its own library and every
witness that expected a decision got a control error instead. Two of the three
witnesses that "passed" (RI-12, RI-13) passed **for the wrong reason** — they
expect a control error, and they received one from the wrong cause.

Fixes:

1. All control invocations use `bash` explicitly, never `sh`.
2. Script self-location falls back to `$0` where `${BASH_SOURCE[0]}` is unset.

This is recorded because it is the exact failure mode that makes a control look
qualified when it is not: a witness that expects failure will "pass" against a
control that is broken in a different way.

## 3. Deliberate platform consistency choices

| Choice | Reason |
|---|---|
| bash only, no `sh` | dash compatibility is not required once invocation is explicit |
| `mktemp -d` with a template | portable between cygwin and Linux |
| `date +%s%N` avoided in the controls | nanosecond `date` is not portable |
| `[[ $p == $pat ]]` for matching | identical glob semantics in both bashes, and subprocess-free |
| `read -r -d ''` for git intake | NUL-delimited on both platforms |
| No reliance on `wc -l` formatting | output is normalised with `tr -d ' '` where used |

## 4. What cross-platform evidence does and does not prove

**Proves:** the controls classify identically on Windows and Linux for all 23
scenarios, and the qualification harness itself is portable.

**Does not prove:** behaviour on macOS, on a case-insensitive filesystem other
than Windows, or with a different git version's `--name-status -z` encoding. The
hosted CI job runs ubuntu-latest and windows-latest, which extends the evidence
to hosted runners but not to macOS.

## 5. Hosted execution note

The hosted `repo-integrity` workflow runs the witnesses on `ubuntu-latest` and
`windows-latest` on every push, so this evidence is refreshed continuously
rather than frozen at commissioning time. Executing it did not require publishing
the implementation candidate first — the workflow is part of the commit that
introduces it.