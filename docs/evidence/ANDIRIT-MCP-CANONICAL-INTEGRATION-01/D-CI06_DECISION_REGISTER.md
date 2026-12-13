# D-CI06 — Consolidated predecessor owner-decision register

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Sources:** `ANDIRIT-MCP-OPERATIONAL-ADOPTION-01` terminal-report.md §4 (eight ratification
decisions, in-repo seal `56c8c6b`) + `ANDIRIT-MCP-CANONICAL-CLOSURE-01` D-CC20 (owner actions
Q11/Q18/Q22/Q26). Owner authorizations come exclusively from the present commission brief
(§1, §4, §15) — no authorization was invented.

## A. Adoption commission — eight ratification decisions

| # | Original decision (taken) | Present owner authorization | Discharged by this commission? |
|---|---|---|---|
| 1 | Integrated the orphan-delta MCP work via semantic corrections, squash-merged as PR #14 | Owner accepts the substantive engineering outcomes (§1); PR #14 content is canonical | ✅ Yes — recorded as accepted (evidence: D-CI07/D-CI08 reconciliation) |
| 2 | Excluded development-local files (.gitignore, NuGet.config, scratch/, csx, versions.json.gz, Stryker sandboxes) from the delta | Same acceptance; exclusion never contested | ✅ Yes — recorded as accepted |
| 3 | `indexedFiles` = `null` (rejected a convincing wrong number) | **Explicitly ratified §4.4**: accept `null`; no store-wide/estimated/fabricated substitutes; authoritative telemetry = future enhancement | ✅ Yes — retained in behavior; roadmap item recorded (D-CI23) |
| 4 | `shutdown` recorded as a limitation, not implemented | Not explicitly addressed | ⚠️ Partially — retained as a documented limitation (D-CI21); protocol completeness deferred to the ANDIRIT-MCP-CONTRACT-ASSURANCE-01 roadmap scope (transport-level contract witnesses); no further owner action required now |
| 5 | Whole-root indexing recorded as a limitation with scoping guidance | Not explicitly addressed, but this commission re-confirmed the limitation operationally and documents it | ✅ Yes — documented (D-CI21); any scale investigation remains future work |
| 6 | Committed repo-level `AGENTS.md` + `opencode.json` (machine-path-specific config) | Phase I authorizes documentation consolidation; §12.1 requires installed-payload configuration | ✅ Yes — reconciled in Phase I: guidance now points at the qualified unpublished tool package rather than live build outputs (D-CI21); no silent acceptance of machine-path config |
| 7 | Fixed four defects rather than only documenting them | Owner accepts the four operational defect corrections (§1, §3.1) | ✅ Yes — reconciliation D-CI08 |
| 8 | Proposed (did not execute) cross-repository adoption | Not authorized in this charter (§15 forbids unrelated expansion) | ✅ Discharged as "recorded proposal": retained in the residual register (D-CI24) for a future owner decision; NOT initiated |

## B. Canonical-closure commission — owner actions from D-CC20

| Original ask | Present owner authorization | Discharged by this commission? |
|---|---|---|
| Confirm DEF-H03-E correction + token convention | §1: freshness correction accepted in principle; §4.1 ratifies P-CC01 Option A | ✅ Yes — verified preserved (D-CI08/D-CI10) |
| Confirm DEV-01 wording amendment | §4.5: narrow registry correction authorized; six distinctions required | ✅ Yes — reconciled and committed (`d1ee95b`, D-CI11) |
| Approve `andirit-mcp` identity; decide public distribution | §11: package identity to be established and sealed, unpublished; publication authorization WITHHELD | ✅ Yes — identity re-established from frozen canonical source (D-CI16); publication remains withheld |
| Merge PR #16 (canonical promotion) | §1: canonical integration AUTHORIZED subject to mandatory gates; §9 merge authorization | ✅ Yes — merged as `fbd9e06` (D-CI13) |
| P-CC01 Option decision (A/B/C) | §4.1: **Option A** ratified for the canonical baseline; §4.2: Option C recorded as future direction, NOT implemented | ✅ Yes — A retained (verified); C recorded in roadmap (D-CI23) |

## C. Explicitly NOT discharged (remain owner/future decisions)

- Public package publication (WITHHELD; roadmap ANDIRIT-MCP-PUBLICATION-01).
- GitHub release creation / release tagging (not authorized §15).
- Cross-repository adoption proposal (decision #8).
- Historical verbatim governance recovery (unrecoverable; qualification retained — D-CI05).
- Production readiness declaration (outside authorization §19).
