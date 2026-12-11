# Phase B — Capability inventory and identity reconciliation

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-01 · **Recorded:** 2026-12-11.
Deliverables: **D-LR005** (capability representation inventory), **D-LR006**
(capability identity and relationship model), **D-LR007** (existing feature
reconciliation matrix).

## D-LR005 — Representation inventory

| Representation | Location | Population | Relationship |
| --- | --- | --- | --- |
| Common capability matrix | `README.md` §B | 19 capabilities × 5 languages | Public curated view; generated |
| Catalogue feature matrix | `docs/language-feature-matrix.md` | 46 predecessor features + 1 EC-6D amendment = 47; 4 language columns (no Verse) | Permanent inventory; `A:P/S`-style four-dimension cells |
| Verse construct inventory | `docs/verse-structural-coverage.csv` | CV01–CV26 with classification/guarantee/exclusions | Verse's per-construct record; now mapped into the registry (Verse cells + `verse.*` capabilities) |
| Language profiles | `docs/languages/*.md` | 5 profiles × 17 sections | Narrative + §5 capability tables (now generated) |
| Improvement backlog | `docs/languages/improvement-backlog.md` | 29 `LI-*` items in 5 tiers | Dispositions; now registry-improvement records |
| Competitive inventory | `docs/languages/competitive-differentiation.md` | `COMP-01..06` + classifications | Assessment candidates; now registry records |
| Capability declarations | `src/Andirit.*/…Capabilities` (`CodeGraphCapabilities`) | 5 providers | Live plugin metadata; registrar `ev.capability-correction` + contract tests |

## D-LR006 — Identity and relationship model

1. **Population relationships (not additive):** 19 common capabilities × 5
   languages (95 public cells); 47 features × 5 languages (235 records
   including explicit not-applicability); 22 language-specific capabilities
   (one cell each). A common capability aggregates features plus runtime
   behaviour; a feature can feed several common capabilities; five common
   capabilities are runtime-level with no feature rows. Full statement:
   [semantic-contract.md §2.3](../../languages/registry/semantic-contract.md).
2. **Feature → common mappings** are recorded as `relatedFeatures` per common
   capability (e.g. `resolved-calls` → `relationship.calls`
   `relationship.invokes-name`; `module-resolution` → `module.import`
   `javascript.commonjs`; `type-intelligence` → `type.reference`
   `declaration.type-alias` `declaration.generic-parameter` `type.union`
   `type.intersection` `type.mapped` `type.conditional`).
3. **Verse was previously unrepresented** in the feature matrix; the registry
   adds a Verse cell (or explicit not-applicability) for every one of the 47
   features, plus 9 `verse.*` language-specific capabilities carrying the CSV's
   classifications (CV03/04/14/19/20/21/22/23/25/26).
4. **Identifier preservation:** no predecessor identifier was renamed, merged or
   dropped; the 22 new language-specific identifiers follow the catalogue's
   language-prefix convention; the migration binding is
   [identity-policy.md](../../languages/registry/identity-policy.md) with the
   `REL-BINDING-CATALOGUE`, `REL-BINDING-BACKLOG` and `REL-BINDING-COMPETITIVE`
   checks as the mechanical gate.

## D-LR007 — Existing feature reconciliation matrix

Every catalogue feature is present in the registry with its cells or explicit
not-applicability; every common capability row is present with its five cells;
every backlog and assessment identifier is present. The machine check for this
matrix is the validator's reference/completeness rules (`REL-CELL-COVERAGE`
language accounting, `REF-CAPABILITY`, `REL-BINDING-*`) — all pass on the
canonical registry (`validate`: 0 errors, 0 warnings).

Reconciliation notes (data corrections made during population, each a
documentation-only change to the registry):

| Item | Correction | Reason |
| --- | --- | --- |
| 15 cells with negative fixtures | `qualification` `not-assessed` → `negative-evidence` | A negative fixture proves non-implementation; the "not-assessed" value could not carry evidence references. New enum value documented in the semantic contract. |
| `callable.overload` JavaScript cell | `support` `N` → `NA` | JavaScript has no overload declaration construct; a not-implemented cell implied applicability. |
| `csharp.test-identification` | `coverage` `verified` → `partial` | The allowlisted subset is fixture-verified, but the capability is partial by scope (predecessor catalogue's `P` definition covers both cases). |
| `ev.ec-3d` reference | Local path → branch-preserved identity | The cited document is not on `main`; the evidence record cites the preservation branch. |
| `ev.ec-c`, `ev.ec-5` references | Second test paths fully qualified | Multi-path references must be resolvable. |

**Gate G-LR03 (Capability Identity Integrity): PASS** — complete reconciliation,
stable identity preservation, zero unexplained omissions (the corrections above
are recorded, not silent).