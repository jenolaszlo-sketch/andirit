# Language capability registry — contributor and operator guidance

**Audience:** anyone adding or changing a language capability claim in Andirit.
**Commission:** ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01 (D-LA115).

## 1. Where things live

| Concern | Location |
| --- | --- |
| Canonical registry (machine-readable) | [`docs/languages/capability-registry.json`](../capability-registry.json) |
| Schema contract | [`docs/languages/registry/capability-registry.schema.json`](capability-registry.schema.json) |
| Semantic contract (dimensions, evidence, availability) | [`semantic-contract.md`](semantic-contract.md) |
| Identity/migration rules | [`identity-policy.md`](identity-policy.md) |
| Generated public matrices | README §B, each profile §5 (hash-stamped regions) |
| Public narrative | [`../csharp.md`](../csharp.md) etc. (hand-maintained) |
| Improvement backlog | [`../improvement-backlog.md`](../improvement-backlog.md) |
| Tooling | [`tools/Andirit.LanguageRegistry`](../../../tools/Andirit.LanguageRegistry) |

## 2. Run assurance locally

```powershell
# Full local assurance (validation, drift detection, control fixtures)
powershell -NoProfile -ExecutionPolicy Bypass -File tools/Andirit.LanguageRegistry/assure.ps1

# Individual modes
dotnet run --project tools/Andirit.LanguageRegistry -- validate --root .
dotnet run --project tools/Andirit.LanguageRegistry -- generate --root .          # regenerate
dotnet run --project tools/Andirit.LanguageRegistry -- generate --root . --check  # drift only
dotnet run --project tools/Andirit.LanguageRegistry -- controls --root .          # validator controls
```

## 3. Add or modify a capability record

1. **Pick the right population.** A *common capability* is a public matrix row
   (19 today). A *feature* is a catalogue-level construct (47 today). A
   *language-specific capability* is something that exists only for one language
   (e.g. `elixir.mix-projects`). A *runtime-level* capability (diagnostics,
   incremental indexing, impact analysis, MCP) lives only as a common capability.
2. **Add a cell for every language** — or add the language to
   `notApplicableLanguages` for features. The validator rejects partial
   accounting (`REL-CELL-COVERAGE`).
3. **Fill all four dimensions independently:** `support`, `applicability`,
   `coverage`, `evidence`. Do not collapse them into a maturity label.
4. **State the extent** for any `S`/`P`/`C` cell, and list explicit limitations.
5. **Reference evidence.** `fixture-verified` needs at least one `evidenceRefs`
   entry pointing at a named fixture; qualification claims
   (`independently-qualified`, `accepted-with-qualifications`) need evidence
   references. Use `negative-evidence` when a named negative fixture proves a
   capability is *not* emitted.
6. **Never upgrade silently.** Raise `support` only when the underlying
   implementation and its evidence changed in the same commit. The validator
   enforces the internal consistency of the claim (`EVID-CLAIM-EXCEEDS`,
   `CLS-UPGRADE`), but only review can confirm the claim is *true*.

## 4. Add evidence

Create an `evidence` record with a stable id (`ev.*`), a `type`, the
`capabilityRefs` it supports, a resolvable `reference` (repository path, or a
branch/commit identity for off-branch records), `provenance`, and
`limitations`. Evidence records that point at files must point at files that
exist (`EVID-FILE`).

## 5. Change a maturity or qualification classification

Permitted only with the corresponding implementation or qualification change in
the same commit, and only by the authority recorded in
[`lifecycle-standard.md`](lifecycle-standard.md). A capability may be implemented
and documented while retaining an outstanding test-quality obligation — those
dimensions stay independent.

## 6. Represent publication applicability

- A cell without `release` claims the baseline release (currently
  `0.2.0-preview.9`).
- To mark something not yet released, set `release` to an `unreleased…` or
  `repository-current…` marker **and** add a `notes` explanation; the validator
  rejects an unexplained unreleased marker (`LIFE-RELEASE`) and a non-published
  `releaseStatus` whose cells claim the baseline release (`LIFE-UNPUBLISHED`).
- Never infer public availability from presence on `main`: check the tag
  (`git ls-tree v0.2.0-preview.9`) and the package.

## 7. Generate documentation

```powershell
dotnet run --project tools/Andirit.LanguageRegistry -- generate --root .
```

Generation rewrites only the six marked regions and preserves everything else.
It is deterministic and idempotent (run twice: byte-identical). **Never hand-edit
a generated region** — CI rejects drift. Commit the regenerated output.

## 8. Diagnose a CI failure

The `registry-assurance` workflow fails with a non-zero exit and prints the
failing diagnostic codes. Look the code up in
[`validator-contract.md`](validator-contract.md) §2; each entry names the rule,
the affected entity and the remediation. The remediation guidance step repeats
the regeneration command. CI never repairs the repository automatically — fix
locally, regenerate, inspect the diff, commit.

## 9. Admit a new language provider

1. Add a `language` record (id, provider ids, package ids, approach, variants,
   profile doc).
2. Add its `provider` record with the advertised capabilities it actually emits
   (capability flags must be backed by output — see the 2026-10-22 correction
   history).
3. Add common-capability cells and feature cells (or not-applicable entries)
   for every catalogue feature.
4. Write the 17-section profile and register the link.
5. Regenerate; run full assurance.

## 10. Common capability vs. language-specific capability

A common capability is a question a consumer asks across languages ("can I trace
resolved calls?"). A language-specific capability is what a particular provider
actually implements (`csharp.call-hierarchy`, `verse.subscription`). The same
name can be a common capability row and a language-specific record; the
registry keeps the populations separate and the validator enforces the
identifier namespace.