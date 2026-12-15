# D-RI02: INITIAL REPOSITORY STATE INVENTORY

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01
**Observed:** 2026-12-15, before any repository change in this commission.

---

## 1. Repository identity

| Item | Value |
|---|---|
| Canonical checkout | `D:\projects\Andirit` |
| Remote `origin` | `https://github.com/jenolaszlo-sketch/andirit.git` (fetch + push) |
| Default branch | `main` (`origin/HEAD -> origin/main`) |
| Visibility | **public** (`private: false`) |
| Canonical main | `76ec7b6ac34bd5ea919c0ec71fbfea20a27094be` |
| Local == remote | true (ref query) |
| Current branch | `main` (single active workstream) |

## 2. Reference state at admission

```
main                     76ec7b6  (candidate, == origin/main)
origin/main              76ec7b6
defective commit         3697eb2865ae3f245f951cc87909b9d92d76ebd1
defective commit's parent 6c5d29d…
corrective commit        5d0c767e4423cb2dbea4a47dd626be608f732609
adopted baseline         8e9126bb278087e59bcc1b2aaab49e15eaa2927b
```

Refs reaching the defective commit at admission:

```
refs/heads/main
refs/heads/correction            (local, pre-existing, not pushed)
refs/remotes/origin/HEAD
refs/remotes/origin/main
```

No tag reaches it. No remote branch other than `main` exists.
`refs/heads/correction` is a local artefact of the predecessor's correction
work; it is **not** deleted (branch deletion is prohibited) and is recorded here
as local exposure retention.

## 3. Working-tree population at admission

| Class | Count | Contents |
|---|---|---|
| Staged | 0 | nothing staged |
| Modified (tracked) | 7 | `docs/reviews/*/.gitattributes` — line-ending only, agent-created |
| Untracked directories | 2 | `fixtures/`, `scratch-cc/` (owner property) |
| Untracked files (total, recursive) | 2,407 | 1,536 `fixtures/` + 871 `scratch-cc/` |
| Ignored files | 92 | git-ignored, never published |

`git status --porcelain` was exactly:

```
 M docs/reviews/CI1A-S2.4-S24-FINAL-Q1-evidence/.gitattributes
 M docs/reviews/CI1A-S2.4-S24-READER-Q1-evidence/.gitattributes
 M docs/reviews/CI1A-S2.4-S24-READER-Q2-evidence/.gitattributes
 M docs/reviews/CI1A-S2.4-S24-SURFACE-Q1-evidence/.gitattributes
 M docs/reviews/CI1A-S2.4-WP-S24-1-IMPL-01-evidence/.gitattributes
 M docs/reviews/CI1A-S2.4-WP-S24-1-R1-IMPL-01-evidence/.gitattributes
 M docs/reviews/CI1A-S2.4-WP-S24-2-QUAL-PREP-01-evidence/.gitattributes
?? fixtures/
?? scratch-cc/
```

## 4. Worktree inventory at admission (12, all pre-existing, none created or removed)

> **CORRECTION recorded during the commission.** At admission there were 12
> worktrees and this commission created none. **At 00:37–00:39 on 2026-12-15 a
> concurrent commission working in the same checkout retired eight of them**
> (its `scratch-pub/retire-safe-worktrees.ps1` and `scratch-pub/worktree-reconcile.csv`
> carry exactly those timestamps, and the surviving worktree metadata under
> `.git/worktrees/` was last written at 00:37). This commission ran no worktree
> command of any kind; the only worktree operation it performed is the read-only
> `git worktree list` used to take this inventory.
>
> The eight removed were all clean at admission. The three that carried
> uncommitted work — `baseline-wt` (12 entries), `ANDIRIT-CANONICAL-VERIFY` (11)
> and `.../rejected` (20) — **were not removed and are still present**. No
> uncommitted work of any commission is known to have been lost.
>
> The terminal worktree count is therefore **4**, not 12. Every deliverable in
> this commission that cites the worktree population cites it *as at admission*.

| Path | HEAD | Branch |
|---|---|---|
| `D:/projects/Andirit` | `76ec7b6` | `main` |
| `C:/Users/Laszlos/source/repos/Solo/andirit-consolidation-readme-01` | `4ef34b5` | detached |
| `C:/Users/Laszlos/source/repos/Solo/andirit-verse-impl-01-work` | `82367aa` | `codex/andirit-verse-impl-01` |
| `D:/m54b-stage6/baseline-wt` | `2d1e8ec` | detached |
| `D:/temp/ANDIRIT-CANONICAL-VERIFY` | `1a27331` | detached |
| `D:/temp/ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01/qualification` | `8aa9e3f` | detached |
| `D:/temp/ANDIRIT-REFRESH-ACCEPT-01/integration` | `05db29c` | detached |
| `D:/temp/ANDIRIT-REFRESH-PROD-01/worktree` | `05db29c` | `feat/andirit-refresh-prod-01` |
| `D:/temp/ANDIRIT-REFRESH-QUAL-01/candidate` | `05db29c` | detached |
| `D:/temp/ANDIRIT-VERSE-REM-01-WIN/linux` | `400f8ca` | detached |
| `D:/temp/ANDIRIT-VERSE-REM-01-WIN/rejected` | `82367aa` | detached |
| `D:/temp/ANDIRIT-VERSE-REM-01-WIN/repo` | `400f8ca` | `remediation/andirit-verse-rem-01` |

Three worktrees other than the primary carry pre-existing dirty state
(`baseline-wt` 12 entries, `ANDIRIT-CANONICAL-VERIFY` 11, `.../rejected` 20).
These are other commissions' in-flight work, recorded and **left untouched**.

## 5. Branch protection (`gh api …/branches/main/protection`)

| Setting | Value |
|---|---|
| Required status checks | `registry-assurance (windows/ubuntu)`, `test (windows/ubuntu/macos)`, `pack` |
| Allow force pushes | **false** |
| Allow deletions | **false** |
| Enforce admins | false |
| Required signatures | false |
| Required linear history | false |

Force-push and deletion are disabled, which is why the predecessor's correction
had to be made forward and why this commission makes no history rewrite.

## 6. Git configuration relevant to integrity

| Setting | Source | Value |
|---|---|---|
| `core.autocrlf` | system gitconfig | **true** |
| `core.hooksPath` | `C:/Users/Laszlos/.codex/git-identity/hooks.gitconfig` | points outside the repository |
| `core.filemode` | local | false |
| `core.ignorecase` | local | true |
| Local (non-sample) hooks in `.git/hooks` | — | **none** |

Two consequences drive the controls in D-RI10:

1. **Repo-local hooks would not run.** `core.hooksPath` points at an external
   directory, so Git ignores `.git/hooks` entirely in this repository.
2. **`core.autocrlf=true` silently rewrites line endings on checkout**, which is
   how the seven `.gitattributes` files were damaged and would damage further
   files.

## 7. Hosted workflow state

| Workflow | Run | Result |
|---|---|---|
| `ci.yml` | `49399538281` | **success** (8m29s) — on the candidate |
| `ci.yml` | `49396770972` | success (14m15s) |
| `ci.yml` | `49390798672` | success (7m42s) |
| `mutation-qualification.yml` | `49387814266` | mixed — genuine measurement + external-workflow defect (recorded by the predecessor) |

## 8. Workstation resources at admission

| Resource | Observed |
|---|---|
| Physical RAM | 15.5 GiB total, **2.7 GiB free** |
| `C:` | 270.6 GiB used / 300 GiB (29.4 GiB free) |
| `D:` | 513.5 GiB used / 631.7 GiB (118.2 GiB free) |

The workstation toolkit's heavy-work floor is 4 GiB available RAM and 50 GiB
preferred free on `C:`. Neither is met, and this commission does no heavy work;
all execution is git- and script-level, and heavier verification is delegated to
hosted runners.