# D-CI24 — Residual findings and owner-decision register

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Everything below is OPEN or DEFERRED; nothing here was discharged by silent assumption.**

## Owner decisions still required

| # | Decision | Required authorization | Status |
|---|---|---|---|
| R-01 | Canonical `main` @ `8258494`: confirm acceptance of the integrated baseline (post-integration docs commit) | Owner review | OPEN (canonical, all checks green pending final `ci` on this head) |
| R-02 | Public publication of `Andirit.Mcp.Server` (+ the version-string coexistence question with published library packages at `0.2.0-preview.9`) | Explicit owner publication authorization (charter §19: WITHHELD) | OPEN — never published by this commission |
| R-03 | P-CC01 Option A persistence until CONTRACT-ASSURANCE-01 | none (ratified) | SETTLED (ratified); revisit at roadmap item 1 |
| R-04 | DEV-01 wording | none (reconciled) | SETTLED (D-CI11) |
| R-05 | Worktree retirement decisions (12 historical entries; `codex/andirit-verse-impl-01` + `feat/andirit-refresh-prod-01` + `remediation/andirit-verse-rem-01` hold checked-out branches; detached revisions `4ef34b5`/`2d1e8ec`/`1a27331` reachability check) | Owner-authorized disposition (deletion prohibited by charter; NOT performed) | OPEN |
| R-06 | Cross-repository adoption proposal (predecessor decision 8) | Separate owner authorization | OPEN (proposal only) |
| R-07 | `shutdown` protocol tool (predecessor decision 4) | Product decision | DEFERRED to CONTRACT-ASSURANCE-01 scope |
| R-08 | Unrecovered operational-adoption verbatim requirements | Owner supply of the original brief would enable unconditional historical governance closure | OPEN (historical qualification retained, D-CI05) |

## Residual findings (no new product defects discovered)

| # | Finding | Class | Disposition |
|---|---|---|---|
| F-01 | Real C# scopes with `PackageReference`s reconcile `Stale` (honest, P-CC01 Option A) | expected consequence of the accepted correction | Documented limitation (D-CI21); Option C future architecture (D-CI23) |
| F-02 | Search matches identifier names, not source string literals | contract boundary | D-CI19 obs.1 → CONTRACT-ASSURANCE-01 |
| F-03 | `inspect` returns `no_public_surface` for a type `explore` resolves | contract asymmetry | D-CI19 obs.2 → CONTRACT-ASSURANCE-01 |
| F-04 | Notification with `id` rejected `-32601`; session stays healthy | strict/correct behavior | D-CI19 obs.4; client harness lesson |
| F-05 | Predecessor's Linux false alarm traced to a corrupted fixture (not a product defect) | historical record | D-CC05 §6 preserved; fixture preflight now mandated (D-CI17/D-CI18) |
| F-06 | In-memory stdio server: restart re-indexes; durable reopen at store layer (LatticeDb witness) | documented baseline | D-CI17 §lifecycle |
| F-07 | osx/linux-arm native installed-payload not qualified | qualification boundary | D-CI18 → PUBLICATION-01 |
| F-08 | Mutation-test queue from RQ-01 (78 entries) preserved; the core-correction code paths not mutation-tested in this commission | residual qualification | recommended targeted campaign: `CodeAnalysisCompleteness.LimitsAnalysis` + the `IncompleteAnalysis` terminal branch — a bounded future commission |

## Compliance negatives (explicitly recorded)

- No new product feature implemented (§15).
- No orthogonal freshness architecture, no repository-selection redesign, no telemetry
  redesign.
- No public publication, no GitHub releases, no release tags.
- No unrelated dependency upgrades, no broad refactoring.
- No historical evidence rewriting (successor evidence kept separate; predecessors' blobs
  manifest-verified untouched, D-CI04).
- No destructive workspace cleanup; no worktrees created or removed.