# D-RI20: FINAL REPOSITORY AND OWNER ASSET RECONCILIATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01
**Nature:** the terminal state, reconciled item by item.

---

## 1. Repository state

| Item | Value |
|---|---|
| Canonical checkout | `D:\projects\Andirit` |
| Branch | `main` |
| Commit at admission | `76ec7b6ac34bd5ea919c0ec71fbfea20a27094be` |
| Baseline during the commission | `0b69a8413e083727943bd39c936e0d931425166d` (a concurrent commission advanced `main` mid-commission; its 3-file change was verified not to repeat the incident) |
| Commission commit | `374375a` (controls, hooks, CI, AGENTS.md) |
| Evidence commit | this commission's second commit (deliverables D-RI01..D-RI22) |
| Local == remote | verified by ref query before and after publication |
| New worktrees | **0** — this commission created none |
| Worktrees at admission / at the terminal boundary | **12 / 4** — the reduction was made by a **concurrent commission** at 00:37 on 2026-12-15, not by this one (D-RI02 §4). The three worktrees that carried uncommitted work were not removed. |
| Worktrees removed, pruned, moved or re-created by this commission | **none** |
| Force-push / history rewrite | **none** |
| Tags created or moved | **none** |
| Packages published | **none** |
| Branches deleted | **none** (`refs/heads/correction` retained) |
| Penghou / other repositories modified | **none** |

## 2. Owner asset reconciliation

| Population | Count | State |
|---|---|---|
| `fixtures/` files | 1,536 | present, byte-identical to the published blobs, untracked |
| `scratch-cc/` files | 871 | present; 779 published and content-preserved, 92 never published, untracked |
| `scratch-pub/` files | 385 | appeared mid-commission from a concurrent commission; preserved, untracked, protected |
| Published owner files, raw-byte identical to the published blob | **2,171** | verified |
| Published owner files identical after CRLF→LF normalization | **144** | verified; line endings differ because of this workstation's `core.autocrlf=true` |
| Published owner files with changed content | **0** | verified |
| Published owner files missing | **0** | verified |
| Tracked files modified by this commission beyond its own scope | **0** | verified by reconciliation |

## 3. Tracked-file damage from the predecessor's repair

| Population | At admission | Now |
|---|---|---|
| `.gitattributes` files modified | 7 | **0** — all seven restored byte-identically to their committed blobs |
| `.gitignore` files modified | 0 (already restored) | 0 |
| Temporary Git index | present | removed |

## 4. Working tree at the terminal boundary

```
?? fixtures/
?? scratch-cc/
?? scratch-pub/
```

Nothing staged, no tracked file modified. The working tree legitimately contains
preserved owner assets; that is the accepted terminal state, not a defect to be
cleaned away.

## 5. What was published by this commission

Two commits on `main`, pushed with outgoing-range admission and post-publication
remote verification. The implementation candidate is on `main` and the remote ref
was verified to equal the expected local commit.

## 6. Residual items that are NOT resolved (stated, not smoothed)

1. **Historical exposure remains.** The 2,315 files stay publicly retrievable
   from the defective commit in `origin/main` history. Preventative controls do
   not retract publication.
2. **External retention is unknown** (forks, caches, CI logs, downloads).
3. **Reviewer independence is partial** — see D-RI16.
4. The **local hooks are bypassable** by design of the toolchain; the hosted
   workflow is the enforceable control.
5. `refs/heads/correction` still points at a tree containing the 2,315 files.
   Deleting it is prohibited and is an owner decision.