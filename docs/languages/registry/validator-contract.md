# D-LR020 / D-LR021 / D-LR025 — Validator contract, diagnostic catalog and limitations

**Status:** accepted, 2026-12-11 · **Commission:** ANDIRIT-LANGUAGE-REGISTRY-01.
**Tool:** `tools/Andirit.LanguageRegistry` (net10.0 console, zero dependencies).

## 1. Invocation modes (D-LR021)

| Mode | Effect | Exit codes |
| --- | --- | --- |
| `validate [--root <repoRoot>] [--skip-docs]` | Read-only; never modifies the working tree | 0 clean · 1 violations · 2 usage/invocation error |
| `generate [--root <repoRoot>]` | Rewrites generated regions | 0 · 1 · 2 |
| `generate --check` | Drift detection only, no writes | 0 no drift · 1 drift · 2 |
| `controls [--root <repoRoot>]` | Executes 28 positive/negative fixtures in isolated temp roots | 0 all pass · 1 failures · 2 |

Diagnostics are printed one per line as `severity: CODE: message`. Severities:
`error` (fails the command) and `warning` (informational; none are currently
emitted — every emitted invariant is either enforced or documented as a review
obligation).

## 2. Diagnostic catalog (D-LR020)

### Schema and identity

| Code | Detects |
| --- | --- |
| `REG-STRUCTURE` | Missing mandatory collections/attributes, malformed JSON, invalid baseline dates |
| `REG-SCHEMA-VERSION` | Unsupported `schemaVersion` |
| `REG-VERSION` | Invalid `registryVersion` |
| `REG-DUPLICATE-ID` | Duplicate identifiers in any collection; duplicate language cells |
| `REG-ATTR-MISSING` | Missing mandatory attributes per collection |
| `CLS-INVALID` | Unknown enum values: support, applicability, coverage, evidence, qualification, evidence type, priority, complexity, disposition, assessment status, advertised capability, origin, releaseStatus, language id convention |

### Relationships

| Code | Detects |
| --- | --- |
| `REF-LANGUAGE` | References to nonexistent languages (cells, providers, not-applicable lists, language capabilities, improvements) |
| `REF-PROVIDER` | Languages referencing nonexistent providers |
| `REF-CAPABILITY` | Dangling references in `relatedFeatures`, `capabilityRefs`, `evidenceRefs`, `improvementRefs`, `dependencies` |
| `REL-CELL-COVERAGE` | Feature cell derivation violations; a language that is neither a cell nor declared not applicable; a language listed as both |
| `REL-CYCLE` | Improvement dependency cycles |
| `REL-ORPHAN-IMPROVEMENT` | Improvements with no capability references (exception: `li-all*` registry-infrastructure items) |
| `REL-BINDING-CATALOGUE` | Catalogue-origin feature identifiers absent from `docs/language-feature-matrix.md` (obsolete/reassigned identifier without migration record) |
| `REL-BINDING-BACKLOG` | Registry improvements absent (by display identifier) from the backlog document |
| `REL-BINDING-COMPETITIVE` | Registry assessments absent from the competitive inventory |

### Evidence integrity

| Code | Detects |
| --- | --- |
| `EVID-FILE` | Evidence records or language profile documents referencing files that do not exist (path-like tokens only) |
| `EVID-CLAIM-EXCEEDS` | Verified coverage with no evidence class; full support (`S`) claimed with `inspected`/`not-assessed` qualification |
| `EVID-QUALIFICATION` | Qualified claims without evidence references; `not-assessed` claims carrying evidence references |

### Release and lifecycle

| Code | Detects |
| --- | --- |
| `CLS-UPGRADE` | Unimplemented/not-applicable cells carrying evidence; `S` support with `not-implemented` coverage |
| `LIFE-RELEASE` | Release claims that are neither the baseline release nor an explicit unreleased/repository-current marker; unreleased markers without an explanatory note |
| `LIFE-UNPUBLISHED` | Non-published `releaseStatus` with cells claiming the baseline release |
| `EXTENT-MISSING` | `S`/`P`/`C` cells without an extent statement |

### Documentation

| Code | Detects |
| --- | --- |
| `DOC-MISSING-MARKER` | Missing expected document, generated region or hash marker |
| `DOC-DUP-MARKER` | Duplicate or misplaced generated-region markers |
| `DOC-STALE-REGION` | Region content or hash diverging from fresh generation (drift) |
| `DOC-MISSING-ROW` | README matrix row count/order/labels inconsistent with the registry |
| `DOC-MISSING-RELEASE` | Baseline release missing from `CHANGELOG.md` headings |
| `DOC-BROKEN-LINK` | Relative links in README and `docs/languages/*.md` that do not resolve |

## 3. Limitations (D-LR025)

The validator does **not** establish semantic correctness. Specifically:

1. **No JSON Schema engine.** .NET ships no schema validator in-box; the schema
   file is the readable contract and the validator enforces it
   programmatically. New schema constraints must be taught to the validator in
   the same change — the two can drift, which is why `REG-ATTR-MISSING` and
   the classification checks are hand-enforced.
2. **Source paths and test names are not execution.** Evidence records prove
   that a file or named test exists, not that it passes, nor that a claim
   behaves correctly. `fixture-verified` asserts scope, never behaviour.
3. **Historical qualification is admitted, not re-established.** Numbers such
   as "authority 40/0" are quoted from the sealed qualification records.
4. **Structure checks are not text-matching heuristics presented as semantics.**
   Markdown parsing is limited to the marker syntax and the generated regions'
   table shapes; prose consistency remains a human/agent review obligation
   (recorded in [ownership-matrix.md](ownership-matrix.md)).
5. **Coverage of the registry itself.** The validator detects duplicate ids,
   dangling references, classification contradictions, lifecycle contradictions
   and documentation drift. It does not detect a *plausible-but-wrong* extent
   string, an unsupported capability that is internally consistent, or a
   capability whose implementation changed without its record changing.
6. **Unverifiable references.** Evidence references that are branch identities
   or git tags (e.g. the EC-3D verification preserved on a branch) are not
   file-existence-checked; their provenance fields carry the binding.

## 4. Residual assurance obligations

- Behavioral qualification of capabilities remains with the readiness and
  feature commissions ([readiness handoff](../evidence/ANDIRIT-LANGUAGE-REGISTRY-01/phase-j-readiness.md)).
- Mutation/test-quality evidence for capabilities remains governed by the
  Penghou standard ([lifecycle-standard.md](lifecycle-standard.md)).
- CI activation is a future recommendation, not a current state
  ([lifecycle-standard.md](lifecycle-standard.md)).