# D-RI07: REPOSITORY HYGIENE RECONCILIATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01

---

## 1. Reconciliation of the predecessor's corrective changes

| Required verification | Result |
|---|---|
| Accidentally committed files absent from the intended current tree | **verified** — `git ls-tree origin/main fixtures` → 0 entries; `scratch-cc` → 0 entries |
| Existing owner files not deleted or overwritten | **verified** — 2,315/2,315 present, 0 missing, 0 content-differs (D-RI03) |
| No additional unrelated files introduced by the correction | **verified** — `3697eb2 → 5d0c767` is exactly 2,315 deletions and nothing else |
| No existing worktrees altered | **verified** — 12 worktrees, same paths and HEADs as at admission; none created, removed or moved |
| No unrelated project functionality changed | **verified** — the intervening commits touch only `.github/workflows/`, `.config/`, two `stryker-config.json`, one test file and `docs/evidence/` |
| No unauthorized release or tag changes | **verified** — no tag reaches the defective commit; no tag was created or moved in this commission |

## 2. The seven `.gitattributes` files — investigated individually

At admission, exactly seven tracked files were modified, all
`docs/reviews/*/.gitattributes`.

**Byte-level finding.** For each file:

| State | Bytes | Content |
|---|---|---|
| Committed blob (identical at `8e9126b`, `6c5d29d`, `3697eb2`, `5d0c767`, `origin/main`, `HEAD`) | 11 | UTF-8 BOM + `* -text` + LF |
| Working tree at admission | 12 | UTF-8 BOM + `* -text` + **CRLF** |

So the difference is a **line-ending change only**: LF → CRLF, one byte added per
file. No content, no attribute semantics and no pattern changed. (The
`.gitattributes` files are one line long, so a whole-file diff shows only that
line.)

**Provenance.** Three independent facts establish the change as agent-created
rather than owner-made:

1. The blob is **11 bytes at every commit**, including the admitted baseline, so
   no owner commit introduced a CRLF version.
2. No commit in the range `8e9126b..HEAD` modifies any path under `docs/reviews/`
   that is an ancestor of `main` (`git diff 6c5d29d 3697eb2 -- docs/reviews` and
   `git diff 3697eb2 5d0c767 -- docs/reviews` are both empty).
3. The CRLF form is precisely what `git checkout-index -a -f` produces under this
   workstation's `core.autocrlf=true`: the predecessor used a **temporary Git
   index** during the correction, and `git checkout-index` rewrote the working
   tree from that index, adding CRLF to text files whose own `-text` attribute
   could not match (the BOM in the file defeats the pattern match, so the
   attribute does not protect it).

The predecessor's session record shows the damage peaked at ten modified tracked
files (eight `.gitattributes` and two `.gitignore`); seven remained at admission.
The three others were already restored to HEAD before this commission began, and
no residue of them remains (they are absent from `git status`).

**Restoration performed.** Because provenance is unambiguous and restoration
cannot overwrite owner work — the target is the owner's own committed content —
the seven files were restored:

```
git -c core.autocrlf=false checkout HEAD -- <file>     (one per file)
```

The `-c core.autocrlf=false` override is required: with `core.autocrlf=true`,
checkout re-adds CRLF on every attempt, which is why two earlier restoration
attempts in the predecessor's session silently failed. After restoration, all
seven files are **byte-identical to their committed blobs** (11 bytes each) and
`git status --porcelain` reports no tracked modification at all.

## 3. State after reconciliation

```
$ git status --porcelain
?? fixtures/
?? scratch-cc/
```

The working tree now contains **only** the two untracked owner directories. No
tracked file is modified, nothing is staged, and nothing was manufactured by
concealing, moving or deleting owner assets.

## 4. Working-tree hygiene note

`git status` refresh may report line-ending noise in other worktrees; this
commission did not touch them. Their dirty state (12, 11 and 20 entries in three
worktrees) is other commissions' in-flight work and is recorded, not reconciled.

## 5. What was deliberately not done

- No `git clean`, `git reset --hard`, `git stash`, `git gc` or reflog expiry.
- No ignore rule added (that would conceal owner work from future status output).
- No attempt to "clean" the working tree by removing owner files.
- No history rewriting, force-push, tag or branch-protection change.
- The temporary Git index used by the predecessor was **not** reused; it no
  longer exists (`$TEMP\aa-correction.index` was consumed by the predecessor's
  work and is not referenced by any live operation).

A working tree containing preserved owner files is the accepted terminal state
for this commission.