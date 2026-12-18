# Language documentation hub (D-LI014)

**Status:** hub and maintenance strategy, recorded 2026-12-10, commission
ANDIRIT-LANGUAGE-INTELLIGENCE-01 (Amendment 01).
**Baseline:** commit `c31101d`, released package set `0.2.0-preview.10`.

This folder is the canonical location for per-language capability profiles and
the language-program working documents. It reconciles with, and does not
duplicate, the existing permanent documents:

| Document | Canonical role |
| --- | --- |
| [root README](../../README.md) | Public entry; sections Aâ€“E (overview, common matrix, language-specific summary, links, limitations) |
| [capability-registry.json](capability-registry.json) | Canonical machine-readable registry (schema `1.0.0`): status, evidence, availability, dispositions |
| [registry/](registry/README.md) | Registry package: schema, semantic contract, identity policy, ownership matrix, generation design, validator contract, lifecycle standard, successor charters |
| [../tools/Andirit.LanguageRegistry](../../tools/Andirit.LanguageRegistry/Andirit.LanguageRegistry.csproj) | Validator/generator/controls tooling |
| `csharp.md`, `typescript.md`, `javascript.md`, `elixir.md`, `verse.md` | Full 17-section profiles per language (Â§5 tables are registry-generated) |
| [language-feature-matrix.md](../language-feature-matrix.md) | Canonical feature catalogue: stable IDs, four dimensions, evidence anchors, per-candidate dispositions |
| [improvement-backlog.md](improvement-backlog.md) | Prioritized improvement backlog (D-LI011) |
| [competitive-differentiation.md](competitive-differentiation.md) | Differentiation inventory + comparative assessment backlog (D-LI012, D-LI013) |
| [verification-report.md](verification-report.md) | Capability-claim verification (D-LI015) |
| [../language-support-roadmap.md](../language-support-roadmap.md) | Approved language phases (unchanged) |
| [../evidence-quality-and-provider-strategy.md](../evidence-quality-and-provider-strategy.md) | Evidence/provider ADR (unchanged) |
| [../ecmascript-symbol-identity.md](../ecmascript-symbol-identity.md), [../ecmascript-module-resolution.md](../ecmascript-module-resolution.md) | ECMAScript identity and resolver policy (unchanged) |
| [../verse-structural-profile.md](../verse-structural-profile.md) | Pointer page; profile consolidated in `verse.md` |
| [../verse-structural-coverage.csv](../verse-structural-coverage.csv) | Verse construct inventory (unchanged) |

## 1. What developers and AI agents can reliably accomplish

Reliability statements are bounded by each profile; nothing here overrides a
profile's documented scope.

- **C#:** find exact symbols and declarations; follow resolved callers, callees,
  references, implementations and explicit inheritance; inspect project and
  declared package dependencies; get bounded impact sets and allowlisted
  test-exercise candidates; obtain per-relationship coverage counts that
  distinguish an empty answer from an incomplete analysis.
- **TypeScript:** find declarations and containment in a documented subset;
  answer "which classes implement this interface, and which files import it"
  with witness-backed results and classified unknowns (EC-6D); resolve relative
  module specifiers to indexed target files; read positive-only export names.
- **JavaScript:** the same structural surface plus Derived prototype-inheritance
  observations; never resolved calls or references.
- **Elixir:** map modules and functions with arities, follow written
  alias/import/require/use targets and invocation spellings; nothing resolved.
- **Verse:** navigate a bounded structural projection of local `.verse` files
  with diagnostics, ambiguity reporting and revision comparison.

For agents: every answer carries evidence quality, provenance and truncation
state; "unknown" is an explicit answer class, not an empty result.

## 2. Consistency requirements

The following must stay consistent; the consistency check (D-LI015) enumerated
the pairs actually exercised in this commission:

1. README matrices â†” language profiles (status and evidence per capability).
2. Language profiles â†” canonical feature catalogue (status, identifiers,
   dispositions, release availability).
3. Provider capability declarations (`CodeGraphCapabilities` per plugin) â†”
   documented capabilities; `TreeSitterCapabilityContractTests` enforces this
   at runtime, and documentation must track the correction history (finding 8).
4. Qualification evidence (owner decisions, independent reviews) â†” documented
   acceptance status, including preserved qualifications.
5. Released package versions â†” documented release availability (including the
   repository-current vs. released distinction).
6. Improvement backlog â†” catalogue dispositions (every backlog item names its
   capability identifier; every CAND/PLAN disposition has a backlog home or an
   explicit agent-roadmap reference).

## 3. Proposed maintenance process (future)

Proposed, not yet adopted:

1. **Single edit point.** A capability change implements through its
   implementation commission; the documentation edit then lands in the profile
   first, with the README/catalogue/backlog updated in the same change. No
   commit may change a capability status in only one document.
2. **Baseline stamping.** Every capability document records the commit and
   released version it was written against (the profiles and this hub already
   do). CI can compare stamps against the release tag.
3. **Qualification-first.** A capability is "verified" only via the catalogue's
   evidence semantics (named fixture assertions); documentation never upgrades
   an assertion to a feature claim.
4. **Change-triggered review.** Any extraction-profile revision bump, grammar
   pin change, or capability-flag change opens a documentation review task
   before the next release note is written (this commission's EC-6D changelog
   gap is the motivating example).
5. **Link validation in CI.** Markdown link checks over `docs/` and the root
   README (a future CI gate; the manual check in D-LI015 is the interim form).
6. **Re-record version-coupled pins at every release.** Assertions that embed the
   package version (for example the ECMAScript export-shape graph fingerprints)
   must be re-recorded when the package version changes. A failing pin with
   unchanged fact counts is version drift, not a graph change â€” investigate
   before editing the value, and record the independent witness for the change.
   ANDIRIT-CANONICAL-BASELINE-01 established this obligation.

## 4. Machine-readable registry: evaluation (not implemented)

Evaluated as required by the commission; **no generation framework was built or
is authorized here**.

- **Feasible direction.** The catalogue already has stable feature IDs,
  four-dimension notation, per-language matrices and evidence anchors â€” the
  semantics a registry would need. Backlog item `LI-ALL-01` specifies the
  candidate design: a versioned machine-readable catalog binding feature IDs to
  plugin identity/version, grammar identity/version/ABI, language/dialect,
  effective capabilities (including fallback), and the publication, from which
  the README matrices, profile matrices and the per-candidate disposition table
  could be generated.
- **Why not now.** The catalogue's own open design questions (representation
  choices, coverage binding, versioning/compatibility policy) are unresolved;
  generating documents from an unstable model would create a *second* source of
  truth, which the commission explicitly forbids. A registry also has to prove
  round-trip fidelity against the hand-written matrices before either replaces
  the other.
- **Interim position.** Hand-maintained documents with the consistency pairs in
  Â§2, documented stamps, and the periodic review proposed in Â§3.

## 5. Ownership and change control

- Profiles are owned by the language-program documentation work; changes
  require a recorded commission reference (like this one).
- The feature catalogue remains the permanent architecture/capability
  inventory; amendments append a dated section rather than rewriting audit
  history.
- The improvement backlog is the single intake for new improvement ideas;
  dispositions in the catalogue must point into it.
