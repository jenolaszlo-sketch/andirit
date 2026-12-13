# D-CI13 — Merge and remote verification receipt

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13

## Integration record

| Item | Value |
|---|---|
| PR merged | #16 (`ANDIRIT-MCP-CANONICAL-CLOSURE-01: DEF-H03-E core freshness correction, registry truth, dotnet tool packaging`) |
| Head merged | `d1ee95b8b0f11e1413aa151ded86f6960c684bd2` |
| Integration method | **Merge commit** (repository-supported; preserves commit provenance; `required_linear_history` false; no squash/rebase rewrite) |
| Canonical revision | `fbd9e0676ae3b08fbed6c2b43d513c0d84b38614` (merge commit; parents `403fed9` = previous main, `d1ee95b` = candidate) |
| mergedAt | 2026-12-13T12:38:24Z |
| Remote verification | `git ls-remote origin refs/heads/main` → `fbd9e067…` immediately after merge; local `git fetch` + `git log --format='%H %P' -1` confirms parents |
| Force-push / rewrite / bypass / admin override | **none used** (enforce_admins=false was present and NOT exploited) |
| Branch deletion | none (delete_branch_on_merge=false; candidate branch intentionally retained) |

## Content equivalence proof (charter §9.1)

- Merge-commit **tree hash** `7960f016a8927e1b602dc27798b461c153faeb83` == candidate
  `d1ee95b^{tree}` — the integrated tree is byte-identical to the independently qualified
  candidate (`git diff --stat d1ee95b fbd9e06` empty).
- Merge performed WITHOUT the need for provenance reconstruction: the original candidate
  commits (including the adoption-tip merge `12900a5`) are in main's history verbatim.

## Local canonical checkout transition (charter §9.3)

- `git checkout main` + `git pull origin main` → local main `fbd9e06`, tracking
  `origin/main`, **tracked workspace clean**, unique untracked material preserved
  (`scratch-cc/` evidence scripts, `fixtures/` predecessor material).
- No branches or worktrees deleted as a side effect.
