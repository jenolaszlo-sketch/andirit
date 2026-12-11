# Phase I — Improvement roadmap reconciliation and successor preparation

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-01 · **Recorded:** 2026-12-11.
Deliverable: **D-LR029** (registry-linked language improvement backlog).
Successor execution packages are canonical documents, referenced below.

## D-LR029 — Registry-linked backlog reconciliation

The predecessor backlog (29 items, five tiers) is now mirrored one-for-one in
the registry `improvements` collection, each with `capabilityRefs`, priority,
complexity, dependencies, qualification requirements and disposition. Binding is
enforced by `REL-BINDING-BACKLOG` (every registry improvement appears by display
identifier in `docs/languages/improvement-backlog.md`) and by `REF-CAPABILITY`
(every capability reference resolves).

Reconciliation summary:

| Tier | Registry ids | Theme | Dispositions present |
| --- | --- | --- | --- |
| 1 | `li-elx-01` … `li-elx-08` | Elixir modernization (primary) | improvement-candidate ×6, requires-feasibility-investigation ×2 |
| 2 | `li-ecm-01` … `li-ecm-10` | ECMAScript member/identity completion; CI-2/DI-3 | improvement-candidate ×4, requires-feasibility-investigation ×5, (js) improvement-candidate |
| 3 | `li-cs-01` … `li-cs-06` | C# semantic deepening | planned-improvement ×3, improvement-candidate ×2, requires-feasibility-investigation ×1 |
| 4 | `li-vrs-01` … `li-vrs-03` | Verse profile completion | deferred-pending-prerequisites ×1, improvement-candidate ×2 |
| 5 | `li-all-01`, `li-all-02` | Registry infrastructure (documented exception to the capability-reference rule) | planned-improvement, requires-feasibility-investigation |

Evaluation criteria applied (developer usefulness, agent usefulness, language
semantics, navigation quality, symbol identity correctness, cross-file
resolution, graph correctness, impact analysis quality, query expressiveness,
engineering feasibility, assurance and maintenance cost) are recorded in the
backlog document per item; no delivery estimates exist or were invented.
Elixir modernization remains the first language-specific priority; the ranking
of individual items within it remains a decision for its own commission.

## Successor readiness

| Successor | Execution package | State |
| --- | --- | --- |
| ANDIRIT-ELIXIR-MODERNIZATION-01 | [`docs/languages/registry/successor-elixir-modernization.md`](../../languages/registry/successor-elixir-modernization.md) (D-LR030) | Execution-ready: entry criteria, investigation requirements, candidate work items bound to registry improvement ids, assurance obligations, non-goals, exit criteria |
| ANDIRIT-LANGUAGE-COMPETITIVE-01 | [`docs/languages/registry/successor-competitive-assessment.md`](../../languages/registry/successor-competitive-assessment.md) (D-LR031) | Execution-ready: methodology, comparator categories, initial assessment matrix bound to registry assessment ids, classification rules, boundaries |

**Gate G-LR13 (Improvement Roadmap Integrity): PASS.**
**Gate G-LR14 (Successor Readiness): PASS** — both charters are executable
without reconstructing the capability inventory.