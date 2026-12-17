# D-RIE05: COMMITTED-ARTIFACT QUALIFICATION SPECIFICATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 (Phase A)

## 1. Problem being solved

The predecessor's procedure was fix → qualify → commit. That ordering has a
structural blind spot: qualification executes against the working tree, so a
corrective change made after qualification is never re-tested, and the commit can
contain source that no qualification ever saw. The predecessor's own independent
review found exactly that — a committed artifact whose behaviour differed from
the working tree that had been certified 45/45.

## 2. The stronger procedure

**Fix → commit → qualify the committed revision → independently verify → preserve
remotely → verify the remote revision.**

`tests/repo-integrity/qualify-committed.sh` implements it:

1. Records the candidate commit and tree before anything runs.
2. Materialises the qualification inputs from **that exact commit**, by exact
   blob extraction (`git cat-file blob`), applying no filters and honouring no
   ignore rules.
3. Verifies the materialised source's identity against the candidate tree before
   executing any witness, and aborts if it does not match.
4. Records toolchain, platform, shell identity, witness inventory, exit status and
   an evidence digest.
5. Independently reconciles the harness's own summary against a machine-readable
   ledger of executed witnesses.

## 3. Materialisation choices, and why

| Choice | Rejected alternative | Reason |
|---|---|---|
| `git cat-file blob` per path | `git archive` + `tar` | archive honours `export-ignore`; rebuilding with `git add -A` additionally honours `.gitignore`, which silently skips 334 committed `*.log` files in this repository |
| Content identity via `git hash-object --no-filters --stdin-paths` | rebuilding the tree and comparing tree SHAs | on Windows the exec bit is not carried, so seven 100755 files re-add as 100644 and the trees differ for reasons unrelated to the source. Content identity is the substantive claim. |
| Absolute paths as `hash-object` arguments, for verifying a caller-supplied directory | `--stdin-paths` | `--stdin-paths` resolves against the CWD, which made a verification run against the wrong directory and accept tampered content |
| Export materialised on the shared drive | `${TMPDIR}` | `/tmp` on Windows is invisible to WSL and `/tmp` in WSL is invisible to Git bash, so the cross-shell witnesses could not run at all from an export |

## 4. Identity verification is fail-closed

If the materialised source does not match the registered candidate tree, the
harness exits 2 and executes **no witness**. A qualification run that cannot
establish what it is qualifying never reports a result.

## 5. Negative control

**CI-32** asserts that identity verification detects a source that is not the
committed artifact: it materialises a faithful export, asserts it is admitted,
tamers with exactly one file in that export, and asserts the identity check
refuses it. Three defects in the first version of this witness were found by
execution (documented in the commit that introduced it), including a version that
could never fail because it tampered with the working tree rather than the
materialised export.

## 6. Requalification rule

Every corrective source change after qualification creates a new candidate and
requires requalification from the new commit. This commission followed that rule:
the qualification tooling itself was committed and then the new commit was
qualified, rather than qualifying the working tree and committing afterwards.