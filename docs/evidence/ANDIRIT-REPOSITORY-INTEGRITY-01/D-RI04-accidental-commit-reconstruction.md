# D-RI04: ACCIDENTAL COMMIT RECONSTRUCTION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01

---

## 1. The commit chain

```
8e9126b  admitted baseline for the predecessor commission
  |
2b6e624  Adopt the published Penghou mutation harness for downstream qualification
0e78511  Correct the native-engine invocation and outcome classification
0241e5e  Read the engine identity from the restored tool manifest instead of a nonexistent flag
505cf75  Correct the Stryker.NET configuration so Andirit's components can actually be mutated
6c5d29d  Read the evidence manifest path from the seal output instead of guessing it
  |
3697eb2  <<< DEFECTIVE COMMIT >>>  "Satisfy the repository format analyzers..."
  |       +1,536 fixtures/ files
  |       +779  scratch-cc/ files
  |       +1    tests/Andirit.Mcp.MutationHarness.Tests/StrykerConfigurationContractTests.cs (2-byte change)
  |
5d0c767  Remove accidentally committed owner working directories   <<< CORRECTION (forward) >>
  |       -1,536 fixtures/
  |       -779  scratch-cc/
  |
76ec7b6  Seal the adoption commission evidence and terminal report   (admitted candidate)
```

The corrective commit's parent **is** the defective commit, so the correction is
strictly forward and the push was a fast-forward. History was not rewritten.

## 2. Exact affected population

Measured with `git diff --name-only 6c5d29d 3697eb2`:

| Path class | Files | Authorized by the commission? |
|---|---|---|
| `fixtures/**` | 1,536 | **no** |
| `scratch-cc/**` | 779 | **no** |
| `tests/Andirit.Mcp.MutationHarness.Tests/StrykerConfigurationContractTests.cs` | 1 | **yes** — the commission's own new test |
| **Total** | **2,316** | 2,315 unauthorized |

Note the second commit `c3e62bb` in the predecessor's session (created and then
superseded by the forward correction) is not on any ref that survives; the
reflog records the amend sequence. The defective commit is `3697eb2`, not
`c3e62bb` — `c3e62bb` was a local-only amend that was never pushed.

## 3. Reachability of the defective commit's tree

| Ref | Contains `3697eb2` | Tree contains owner files? |
|---|---|---|
| `main` (local and remote) | **yes** | **no** — removed by `5d0c767` |
| `refs/heads/correction` (local only) | yes | **yes** — tree still holds all 2,315 |
| Any tag | no | — |
| Any other branch | no | — |

The important distinction: the **current tree is clean**, but the **history is
not**. Anyone who can fetch `3697eb2` obtains a tree that still contains all
2,315 files. `refs/heads/correction` is a local ref whose tree is the pre-
correction tree; it is retained (branch deletion is prohibited) and is itself a
local exposure surface.

## 4. How the defective commit was produced (reconstructed)

From the repository facts and the predecessor's session record:

1. A change to one file under `tests/` was intended.
2. The staging command used `git add -A`, which stages **every** untracked file
   in the working tree not matched by ignore rules.
3. `fixtures/` (1,536 files) and `scratch-cc/` (779 of 871 files) were untracked
   and not fully covered by ignore rules, so all 2,315 were staged silently.
4. The commit was created and pushed. Nothing in the toolchain inspected the
   proposed tree, compared it to an authorized scope, or flagged a 2,316-file
   commit against a repository whose ordinary commits are single-digit.
5. The error was noticed only after the push.

This is the root cause expanded in D-RI08.

## 5. Commit-size evidence

| Ref | Files in tree | Files in commit |
|---|---|---|
| `8e9126b` (baseline) | 5,358 | — |
| `3697eb2` (defective) | 7,673 | 2,316 |
| `5d0c767` (correction) | 5,358 | 2,316 (all deletions) |
| `76ec7b6` (candidate) | 5,358 | — |

A 43% jump in tracked files, and a commit 2,316 files against a repository whose
normal commit is a handful of files, is a grossly abnormal signal that no
mechanism observed.