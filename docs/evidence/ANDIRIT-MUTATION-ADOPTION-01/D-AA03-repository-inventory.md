# D-AA03: Repository and active-workstream inventory

**Date:** 2026-12-14

---

## 1. Admitted baseline

| Field | Value |
|---|---|
| Canonical repository | `jenolaszlo-sketch/andirit` (`D:/projects/Andirit`) |
| Branch | `main` (also `origin/HEAD` → `origin/main`) |
| Full commit SHA | **`8e9126bb278087e59bcc1b2aaab49e15eaa2927b`** |
| Local vs remote main | **identical**, verified by `git ls-remote` against `git rev-parse` |
| Working-tree state | **2 untracked entries** (`fixtures/`, `scratch-cc/`) — owner work, **preserved and untouched** |
| Worktree inventory | **12 existing worktrees** — see §3; none removed, none created |

## 2. Active-workstream determination

The charter required determining whether another Andirit implementation stream
was still active. Every one of the 12 existing worktrees was tested against
`main` with `git merge-base --is-ancestor`:

| Worktree commit | In main? |
|---|---|
| `82367aa` (Verse impl) | yes |
| `05db29c` (refresh-prod) | yes |
| `400f8ca` (verse-rem) | yes |
| `4ef34b5` (consolidation readme) | yes |
| `1a27331` (canonical verify) | yes |
| `8aa9e3f` (language registry accept) | yes |
| `2d1e8ec` (m54b stage6) | yes |

**All 12 worktree commits are ancestors of main.** Every commission branch's work
has already been integrated; no divergent implementation stream exists. Remote
branch listing corroborates: the commission branches (`canonical-closure-01-01`,
`language-registry-01`, `mcp-operational-adoption-01`, `continuous-assurance-01`)
are all present on origin and their content is contained in main.

**Sequencing boundary:** no active stream overlaps this commission's changes
(mutation qualification configuration, one workflow, one evidence directory).
The adoption stream is therefore the single active stream, established on
`main` without creating a worktree.

## 3. Worktree inventory (recorded, preserved)

```
D:/projects/Andirit                                                8e9126b [main]
C:/Users/.../Solo/andirit-consolidation-readme-01                  4ef34b5 (detached)
C:/Users/.../Solo/andirit-verse-impl-01-work                       82367aa [codex/andirit-verse-impl-01]
D:/m54b-stage6/baseline-wt                                         2d1e8ec (detached)
D:/temp/ANDIRIT-CANONICAL-VERIFY                                   1a27331 (detached)
D:/temp/ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01/qualification          8aa9e3f (detached)
D:/temp/ANDIRIT-REFRESH-ACCEPT-01/integration                      05db29c (detached)
D:/temp/ANDIRIT-REFRESH-PROD-01/worktree                           05db29c [feat/andirit-refresh-prod-01]
D:/temp/ANDIRIT-REFRESH-QUAL-01/candidate                          05db29c (detached)
D:/temp/ANDIRIT-VERSE-REM-01-WIN/linux                             400f8ca (detached)
D:/temp/ANDIRIT-VERSE-REM-01-WIN/rejected                          82367aa (detached)
D:/temp/ANDIRIT-VERSE-REM-01-WIN/repo                              400f8ca [remediation/andirit-verse-rem-01]
```

All 12 are preserved. This commission created **zero** worktrees.

## 4. Repository shape

| Area | Contents |
|---|---|
| Production projects | 11 under `src/` (see D-AA04) |
| Test projects | 20 under `tests/` |
| Existing mutation infrastructure | 2 `stryker-config.json` files (`src/Andirit.Mcp.Server/`, `src/Andirit.Mcp.Tools/`) |
| Existing workflows | `benchmarks.yml`, `ci.yml`, `publish.yml`, `registry-assurance.yml` |
| Solution | `Andirit.slnx` (all production + test projects) |
| CI SDK | 10.0.x; matrix `windows-latest`, `ubuntu-latest`, `macos-latest` |