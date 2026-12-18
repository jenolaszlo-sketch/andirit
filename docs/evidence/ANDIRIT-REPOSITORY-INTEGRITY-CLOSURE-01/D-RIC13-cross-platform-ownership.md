# D-RIC13: CROSS-PLATFORM OWNERSHIP ARCHITECTURE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase D)

## 1. The single-namespace requirement

The charter prohibits separate Windows and Linux lock namespaces that would let
two shells own the same physical checkout simultaneously. The design satisfies
this by construction:

- The state directory is `<common-git-dir>/repo-ownership/`.
- Windows resolves it as `the canonical checkout\.git\repo-ownership\`.
- WSL2 resolves it as `the canonical checkout (as WSL sees it)/.git\repo-ownership\`.
- **These are the same physical directory on the same NTFS volume.** There is no
  second namespace to race against.

## 2. Platform detection, and why it is only informational

`detect_platform` reports `windows`, `wsl` or `unknown`. It is used for two
things only: recording who holds the claim, and deciding whether `kill -0` is a
*meaningful* liveness signal (a Windows process is not visible to WSL's `kill -0`
and vice versa).

**The heartbeat TTL, not process liveness, is the decisive staleness signal.**
An earlier version let a PID check override a fresh heartbeat, and a claim one
second old was declared stale because the claiming shell had already exited.
CI-06 pins the corrected behaviour.

## 3. Path translation between shells

Cross-shell witnesses translate both the tool path and the `--repo` path:

| Direction | Translation |
|---|---|
| Git bash → WSL | `<the drive letter>/...` → `/mnt<the drive letter>/...` |
| WSL → Git bash | `/mnt<the drive letter>/...` → `<the drive letter>/...` |

An early version translated only one of the two and the other shell could not
find the tool; another translated the wrong path entirely and the ownership
control **silently operated on the wrong repository**. That second failure is why
`claim-ownership.sh` now has no fallback repository: if it cannot resolve the
caller's repository, it fails closed (D-RIC14 §5).

## 4. Filesystem atomicity, verified

The acquisition primitive was verified on both platforms with a 20-way race:

| Primitive | Winners on Linux (WSL2) | Winners on Windows (Git bash) |
|---|---|---|
| `set -o noclobber` + `>` (O_CREAT\|O_EXCL) | 1 of 20 | 1 of 20 |
| `mkdir` | 1 of 20 | 1 of 20 |
| `ln` (hard link) | 1 of 20 | 1 of 20 |

All three are atomic on both platforms. The `O_EXCL` create was chosen because it
is the one that also lets the winner verify its own nonce immediately.

## 5. A real concurrency defect found and fixed on Linux only

The first implementation rewrote a **single** claim file in place. Under a 10-way
race on Linux, contenders read that file mid-rewrite and observed an impossible
mixture — `owner` and `heartbeat` absent, `platform` present — which made a
fresh one-second-old claim look 56 years stale and let several racers "take
over". The audit log captured it exactly.

**Fix:** the decision file is now **immutable after creation** and the heartbeat
lives in a separate file written only by the verified owner; and all fields are
read from a **single snapshot** of the file rather than one read per field.
After the fix, 15 consecutive 10-way races on Linux produced exactly one winner
every time, and the defect is pinned by CI-02.
