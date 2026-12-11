# Phase D — Registry implementation and population

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-01 · **Recorded:** 2026-12-11.
Deliverables: **D-LR012** (canonical capability registry), **D-LR013**
(population and migration ledger), **D-LR014** ([canonical ownership and
documentation responsibility matrix](../../languages/registry/ownership-matrix.md)).

## D-LR012 — Canonical capability registry

| Artifact | Path | Version |
| --- | --- | --- |
| Registry | `docs/languages/capability-registry.json` | `registryVersion` `1.0.0` |
| Schema | `docs/languages/registry/capability-registry.schema.json` | `schemaVersion` `1.0.0` (JSON Schema draft 2020-12) |

Populations (counted from the file, not restated from the commission):

| Population | Count |
| --- | --- |
| Languages | 5 (`csharp`, `typescript`, `javascript`, `elixir`, `verse`) |
| Providers | 5 (`penghou.hetu.csharp`, `penghou.hetu.tree-sitter.typescript`, `penghou.hetu.tree-sitter.javascript`, `penghou.hetu.tree-sitter.elixir`, `andirit.verse.structural`) |
| Common capability definitions | 19 (95 cells) |
| Catalogue feature records | 47 (151 applicable/conditional cells + 84 explicit not-applicable language declarations) |
| Language-specific capability records | 22 (one cell each) |
| Evidence records | 30 |
| Improvement records | 29 |
| Competitive assessment records | 6 |
| Total language-specific cell records | 268 (95 common + 151 feature + 22 language capability) |

Baseline binding: the registry records the commission branch, the admitted
predecessor commit `a22dbbd` as the documentation baseline commit, and release
`0.2.0-preview.9`.

Every existing limitation is preserved: feature-level `limitations`,
capability-level `limitations` and cell-level `limitations` carry the
predecessor's documented limits; cells carry `extent` statements; improvements
carry `currentLimitation` and `objective`; assessments carry `knownQualifications`.

## D-LR013 — Population and migration ledger

Migration ledger (predecessor → registry):

| Predecessor artifact | Registry representation | Change |
| --- | --- | --- |
| 46 catalogue feature IDs | `features[]` with `origin: language-feature-matrix` | None |
| EC-6D amendment ID | `features[]` (`typescript.interface-binding`, origin `language-feature-matrix`, verified present in the catalogue text) | None |
| 19 README matrix rows | `commonCapabilities[]` + generated README region | Cells transcribed to registry semantics; row set and order preserved; evidence annotations added per commission §3B |
| Profile §5 tables | generated `feature-matrix` regions | Regenerated from registry; table superset of prior rows (common + features + language capabilities + not-applicable footer) |
| 29 `LI-*` backlog items | `improvements[]` with `id` `li-*` | Identity preserved; display form `LI-*` bound by `REL-BINDING-BACKLOG` |
| 6 `COMP-*` assessments | `competitiveAssessments[]` with `id` `comp-*` | Identity preserved; bound by `REL-BINDING-COMPETITIVE` |
| Evidence anchors (CS-D/CS-R/CS-P, EC-*, EL-*, EC6D,…) | `evidence[]` records `ev.*` | Anchors referenced from cells and features |
| Verse CSV classifications | Verse cells + `verse.*` capabilities | CV ids cited in extent/provenance text |

No public capability claim was upgraded: every status in the registry is at or
below the predecessor documentation's claim level, and the two data corrections
that *lowered* a classification are recorded in Phase B.

**Gate G-LR05 (Registry Population Integrity): PASS.**