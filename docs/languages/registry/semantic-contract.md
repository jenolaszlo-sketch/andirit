# D-LR009 — Capability and evidence semantic contract

**Status:** accepted contract, 2026-12-11, commission ANDIRIT-LANGUAGE-REGISTRY-01.
**Schema version:** `1.0.0` ([capability-registry.schema.json](capability-registry.schema.json)).

## 1. Purpose

Define precisely what each registry dimension means, so that a reader can answer
the commission's eleven questions (what is supported, by which provider, how
far, with which evidence, under which limitations, on what evidence, at which
revision, in which release, with which qualification, with which improvements,
and how it compares) from one artifact.

## 2. Independent capability dimensions

The registry never collapses these into a single maturity label. Predecessor
terminology (`docs/language-feature-matrix.md`) is preserved verbatim:

| Dimension | Values | Meaning |
| --- | --- | --- |
| `support` | `S` `P` `N` `C` `NA` `U` | S supported within documented scope; P partially supported; N not implemented; C context-dependent; NA not applicable; U not assessed. |
| `applicability` | `applicable` `conditional` `not-applicable` `undetermined` | Predecessor `A`/`C`/`N`/`U`: whether the construct exists for the language at all. |
| `coverage` | `verified` `partial` `not-implemented` `not-applicable` `not-assessed` | Predecessor `V`/`P`/`NI`/`NA`/`NY`: extraction coverage, where `verified` means a named fixture assertion for the stated subset — never exhaustive language support. |
| `evidence` | `St` `R` `D` `I` | Predecessor evidence qualities: Structural, Resolved, Derived, Inferred. Records how a fact was established, not confidence. |
| `qualification` | `independently-qualified` `accepted-with-qualifications` `fixture-verified` `inspected` `negative-evidence` `not-assessed` `not-applicable` | How thoroughly the claim has been qualified (see §3). |

### 2.1 Derivation rule for feature and language-capability cells

For catalogue features and language-specific capabilities, `support` is
**derivable** from `applicability` and `coverage`, and the validator enforces the
mapping:

- `applicability = not-applicable` ⇒ `support = NA` and `coverage = not-applicable`
- `coverage = not-implemented` ⇒ `support ∈ {N, C}`
- `coverage = verified` ⇒ `support ∈ {S, C}` and `evidence` non-empty
- `coverage = partial` ⇒ `support ∈ {P, C}`
- `support = C` ⇔ `applicability = conditional`
- `support = U` ⇒ `coverage = not-assessed`

### 2.2 Common capability cells are curated, not derived

A common capability (the 19 public matrix rows) aggregates many features plus
runtime behaviour, so its `support` is a curated public judgement and is not
mechanical from any single feature. A purely Structural capability **S** cell is
full support, not partial: "structural" describes the technique, not a lesser
support class. Compiler-backed resolution does not automatically raise the
common-capability class; neither does a Structural implementation lower it.

### 2.3 Consequence: the 19 and 47 populations are not additive

- 19 common capability rows × 5 languages = 95 public cells.
- 47 catalogue features × 5 languages = 235 feature-level records (cells plus
  explicit `notApplicableLanguages`).
- A common capability maps to many features (`relatedFeatures`); a feature can
  feed several common capabilities (e.g. `module.import` feeds
  `import-discovery`, `module-resolution` and `export-intelligence`).
- Some common capabilities are runtime-level (`diagnostics`, `partial-source`,
  `incremental-indexing`, `impact-analysis`, `mcp-query`) and have no feature
  rows; their evidence is implementation-level.

## 3. Evidence and qualification semantics

Distinguished exactly as the commission requires:

| State | Meaning |
| --- | --- |
| Implementation inspected | The source was read; `qualification = inspected`. A source reference alone is not behavioral evidence. |
| Test existence verified | A named fixture/test identifier is recorded in an evidence record. A test name is not proof the test passed; `fixture-verified` asserts the named assertion exists and its scope. |
| Historical test results admitted | Results quoted from an existing qualification record (e.g. EC6D-QUAL-02 "authority 40/0") are admitted as recorded history, never re-derived here. |
| Tests independently executed | This commission did **not** execute product tests. Where a record says "independently qualified", that is admitted from the qualification artifact. |
| Qualification evidence admitted | `independently-qualified` / `accepted-with-qualifications` require at least one evidence reference (validator-enforced). |
| Published release contents verified | `baseline.release` plus per-cell `release` claims; verified by Git object inspection for the current baseline. |
| Capability claim awaiting verification | `qualification = not-assessed` with no evidence references. |
| Absence evidence | `qualification = negative-evidence`: a named negative fixture proves the capability is *not* emitted (e.g. no tree-sitter `calls` edges). |

Silent promotion rules: a claim may not be promoted between these states by
editing text alone — promotion requires the corresponding evidence record, and
"published" requires release verification.

## 4. Availability semantics

- Every cell without an explicit `release` claims the baseline release.
- A cell may claim `unreleased…` or `repository-current…` **only** with an
  explanatory note; these markers describe repository-present-but-unpublished
  capability and must never be represented as available to package users.
- A feature may declare `releaseStatus` (`published`, `repository-current`,
  `unreleased`); a non-published feature whose cells claim the baseline release
  is a `LIFE-UNPUBLISHED` violation.

## 5. Lifecycle states

- Feature `origin`: `language-feature-matrix` (identity established in the
  permanent catalogue) or `registry-extension` (new in this registry).
- Improvement `disposition`: `improvement-candidate`, `planned-improvement`,
  `deferred-pending-prerequisites`, `requires-feasibility-investigation`.
- Assessment `status`: `not-started`, `planned`, `in-progress`,
  `evidence-admitted`, `concluded`.

## 6. Relationships the registry asserts

See [identity-policy.md](identity-policy.md). Structural rules enforced by the
validator: identifier uniqueness; language/provider/evidence/improvement
reference resolution; per-language cell accounting (cells plus
`notApplicableLanguages` must cover every language); no duplicate cells; no
dependency cycles; catalogue and backlog binding; and the classification,
claim, release and documentation invariants in
[validator-contract.md](validator-contract.md).