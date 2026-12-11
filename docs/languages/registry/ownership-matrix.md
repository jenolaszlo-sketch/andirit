# D-LR014 — Canonical ownership and documentation responsibility matrix

**Status:** accepted, 2026-12-11 · **Commission:** ANDIRIT-LANGUAGE-REGISTRY-01.

## 1. Canonical ownership

| Attribute | Canonical authority | Consumers |
| --- | --- | --- |
| Stable capability identity (common, feature, language-specific) | [Registry](../capability-registry.json) | All documents |
| Common support classification | Registry (curated cells) | README §B (generated), profiles |
| Language-specific implementation status | Registry | Profile §5 tables (generated) |
| Evidence classifications and relationships | Registry | Verification report, catalogue |
| Release availability | Registry (baseline + per-cell claims) | README, CHANGELOG check |
| Dispositions and backlog linkage | Registry `improvements` | [Improvement backlog](../improvement-backlog.md) |
| Detailed explanatory examples | Language profiles | README links |
| Architectural explanation | Profiles / [roadmap](../language-support-roadmap.md) / design docs | — |
| Historical execution evidence | Sealed qualification artifacts (`docs/evidence/…`, `docs/decisions/…`, `docs/reviews/…`) | Evidence records reference them |
| Grammar pins | `src/Andirit.TreeSitter/native/grammar-pins.md` | Evidence record `ev.grammar-pins` |
| Verse construct inventory | `docs/verse-structural-coverage.csv` | Registry `origin` references CV ids in provenance text |

## 2. Generated versus manually maintained boundaries

| Section | Maintenance | Marker |
| --- | --- | --- |
| README §B common capability matrix | Generated | `registry:begin common-matrix` |
| Profile §5 capability table (all five languages) | Generated | `registry:begin feature-matrix` |
| README §§ A, C, D, E prose | Manual | none |
| Profile §§ 1–4, 6–17 (overview, install, architecture, examples, queries, limitations, tests, release notes) | Manual | none |
| [Improvement backlog](../improvement-backlog.md) | Manual; identifiers and dispositions validated against the registry | none |
| [Competitive inventory](../competitive-differentiation.md) | Manual; identifiers validated | none |
| [Catalogue](../language-feature-matrix.md) | Manual amendments appended; feature identifiers validated | none |

## 3. Single-update rule

A fact has exactly one authoritative representation. If a fact exists in a
manually maintained document *and* the registry, the document must either state
it as derived/pointer prose or be moved into the registry. The introduced
pointer pattern: manual prose references the registry identifiers (e.g. the
backlog rows) and the validator binds them.

## 4. Review obligations for manual sections

Manual sections contain registry-backed claims (e.g. profile §14 "future
improvement opportunities" references backlog identifiers). Their consistency
obligation: any change to a capability status must be accompanied by the
corresponding registry edit in the same commit. The validator enforces the
identifier bindings (REL-BINDING-BACKLOG, REL-BINDING-COMPETITIVE,
REL-BINDING-CATALOGUE); prose accuracy remains a human review obligation,
recorded here as such.