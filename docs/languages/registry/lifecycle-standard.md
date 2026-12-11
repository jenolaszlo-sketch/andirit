# D-LR026 / D-LR027 / D-LR028 — Capability lifecycle, assurance alignment, future automation

**Status:** accepted, 2026-12-11 · **Commission:** ANDIRIT-LANGUAGE-REGISTRY-01.

## 1. Lifecycle operations (D-LR026)

Each operation lists required registry changes, evidence, documentation changes,
verification and authority. "Owner authority" means the recorded commissioning
authority for this document's domain; production capability changes additionally
need their own commission.

| Operation | Registry changes | Evidence required | Documentation changes | Verification | Authority |
| --- | --- | --- | --- | --- | --- |
| Add a language | New `language`, its `provider(s)`, cells for every common capability and feature (or `notApplicableLanguages`), profile link | Provider capability declaration; discovery/grammar evidence record | New profile (17 sections); README row availability automatically | `validate`; `generate`; controls | Owner commission |
| Add a provider | New `provider` (+ language linkage), cell provider inheritance note | Grammar pin or analysis-context evidence | Profile provider section | idem | Owner commission |
| Introduce a common capability | New `commonCapability` + 5 cells + `relatedFeatures` mapping | Implementation evidence per language | README §B regenerated | idem | Owner commission |
| Introduce a language-specific feature | New capability with origin `registry-extension` + cell + evidence | Fixture names or implementation record | Profile table regenerated | idem | Owner commission |
| Extend a capability | Add/adjust cells (coverage, evidence, extent) | New fixtures or accepted qualification | Regenerate | idem | Owner commission |
| Correct a capability claim | Adjust the specific cell only; record the reason in `notes` and the commission log | Evidence justifying the correction | Regenerate; amend qualification records if status changes | idem + control re-run | Owner commission |
| Record a regression | Lower `support`/`coverage`/`qualification` conservatively | Failing fixture reference | Regenerate | idem | Owner commission |
| Record a limitation | Add to feature/capability `limitations` or cell `limitations` | — | Regenerate | idem | Owner commission |
| Record qualification evidence | New `evidence` record with type, refs, revision, provenance | The qualification artifact itself | Reference in verification report | `validate` (file existence) | Owner commission |
| Record release availability | Update `baseline` (new release) or cell `release` | Git tag identity; package qualification record | CHANGELOG heading check | idem | Owner authority |
| Retire/supersede a capability | Keep identity, set `support = N`, note replacement, update migration records | Decision reference | Regenerate | idem | Owner decision |
| Update the improvement backlog | Add/adjust `improvements`; bind `capabilityRefs` | Limitation evidence or investigation requirement | Backlog document (display ids) | `REL-BINDING-BACKLOG` | Owner commission |
| Record a competitive result | Add/adjust `competitiveAssessments`; populate only independently established facts | Independent comparison evidence | Competitive inventory | idem | Owner decision |

## 2. Penghou assurance alignment (D-LR027)

Reconciled with the workstation's Test Quality Engineering Standard
(ANDIRIT-MCP-PROD-01-R1) without duplicating or weakening it:

| Standard obligation | Registry/lifecycle support |
| --- | --- |
| Mutation testing baseline | The registry records `qualification` and `evidence` for capabilities; mutation evidence is attached to implementations, never inferred from capability status. A capability can be `fixture-verified` while its implementation carries an outstanding mutation obligation. |
| Negative control coverage | The validator suite itself is control-qualified (PC/NC fixtures). Capability-level negative fixtures are recorded through evidence records of type `fixture-assertion` with named negative assertions. |
| Test coverage vs mutation gap | Not a registry concern; the gap register ([phase-j-readiness.md](../evidence/ANDIRIT-LANGUAGE-REGISTRY-01/phase-j-readiness.md)) flags capability populations whose assurance is inspection-only. |
| Evidence artifacts per commission | Receipt structure under `docs/evidence/<commission>/`, hash manifest, detached seal receipt. |
| CI integration | Future recommendation only (below). |

Explicit separation: **a mutation score is not a capability status, and a
capability status is not an assurance obligation.** The registry keeps the
capability dimension and the assurance dimension independent.

## 3. Future automation recommendation (D-LR028)

Recommendations for a future commission (nothing activated here):

1. **CI gate:** run `validate`, `generate --check` and `controls` as a read-only
   job on PRs touching `docs/languages/**`, the registry, or the tool. No
   workflow change is made by this commission.
2. **Change-triggered review:** a practical maintenance obligation rather than a
   semantic change detector: when the plugin capability declarations
   (`CodeGraphCapabilities`), the extraction-profile revisions or grammar pins
   change, the owning commission must re-check the corresponding registry cells
   in the same change. Using Andirit itself to identify impacted evidence
   anchors is a future enhancement: it would require Andirit's own query surface
   over this repository to be independently qualified first — circular
   dependence is explicitly avoided, so no such automation is built here.
3. **Machine-readable publication of the registry** (e.g. shipping the registry
   with packages) requires a separate decision: it is currently documentation
   infrastructure with no runtime consumer.