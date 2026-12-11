# Phase B — Regression investigation and semantic reconciliation (D-CB04–D-CB07)

**Commission:** ANDIRIT-CANONICAL-BASELINE-01 · **Recorded:** 2026-12-11.

## Reproduction method (safety-compliant)

No worktree or clone was created. The failure was reproduced against the
admitted canonical baseline `1a27331` in the **pre-existing** verification
checkout `D:\temp\ANDIRIT-CANONICAL-VERIFY` (updated by
`git fetch` + `git checkout --detach origin/main`, zero non-attribute working-tree
changes), with the owner-owned modification absent. The authoritative checkout
was not used for reproduction because its working tree carried the owner change.

## D-CB04 — Regression reproduction evidence

| Item | Observation |
| --- | --- |
| Failing test | `Andirit.TreeSitter.Tests.TreeSitterEcmaExportShapeTests.PublishedGraphAddsExportsWithoutChangingPreChangeP8Facts` |
| Failing assertion | line 391 — TypeScript pre-export graph fingerprint |
| Expected (committed) | `bfc70ecbb5e8e422028a91b4a15f4e7f1743da2db5c08a1b818f47cb816dd19e` |
| Actual (canonical, preview.9) | `6d859edba37b06aaad8b7835327c0eac4b538d3f235d015c03973eff246a4aa1` |
| Second assertion (line 392) | JavaScript: expected `3751993bf0414be128d9de30da76e02c601cb7fcdbe0d1771f5e87bc0b3108ed`, actual `e9d24303466b395ff1d227b6cfcd02164f7cf25197381fd48b41ce75ebf8ab7b` (observed after the first was corrected) |
| Reproducibility | Deterministic; reproduced locally at canonical `1a27331` and identically on hosted windows/ubuntu/macos at the predecessor commits |
| Platform dependence | None (fixtures use relative paths `src/main.ts`, `src/dep.ts`; failure is byte-identical on all three hosted OSes) |
| Failure mechanism | The fingerprint assertion is the first failure; all structural assertions in the same test pass (see below) |

Structural assertions in the same test that **pass** at the canonical baseline
(fact counts, evidence qualities and provider policy are therefore intact):

- `Assert.Equal((5, 12, 4, 12, 17), …)` for TypeScript and JavaScript
  (export nodes, nodes, declarations, non-`ec6d.data` non-Exports edges, total
  non-`ec6d.data` edges)
- Export-entry nodes carry no `SymbolId`; no `exported-as`/`binds` edges
- All `Exports` edges are Structural from the export publisher with
  `+exports1.local-v1`
- All non-Exports plugin edges end `.p8`; resolver edges carry
  `resolver2.relative-v1`
- `Assert.Equal(10, EcmaScriptExtractionProfile.ProfileRevision)`;
  plugin versions end `.p10`

## D-CB05 — Semantic root-cause analysis and classification

**Classification: T1 — incorrect/obsolete test expectation.**

Root-cause chain (established by inspection, not by adopting the candidate
correction):

1. `PreExportGraphFingerprint(Extraction)` serializes the extraction's nodes
   (excluding `Export`), declarations and edges (excluding `Exports` and
   `ec6d.data`-carrying edges) and hashes the JSON. Edge evidence therefore
   enters the hash.
2. The effective provider version recorded on those edges folds the **package
   version** (`TreeSitterPluginSupport.GetPackageVersion()` reads the assembly
   informational version) with grammar version, ABI and extraction-profile
   components.
3. Commit `4d4e69e` — *"release: fold 0.2.0-preview.8 version into
   TreeSitter export-shape fingerprint pins"* — re-recorded the pins for
   package version `0.2.0-preview.8`. Its parent chain shows the pins being
   maintained by hand at each release.
4. Commit `938a597` advanced `Directory.Build.props` to `0.2.0-preview.9`
   without re-recording the pins. Production code is byte-identical between
   `v0.2.0-preview.9` and the current canonical HEAD
   (`git diff v0.2.0-preview.9..HEAD -- src tests` is empty), so no product
   behaviour changed.
5. The version string embedded in the hashed facts therefore differs, the
   hash differs, and the pin fails — with the fact *counts* already matching.

**Independent semantic witness** (why the corrected expectation is valid, and
why this is not "expected value := observed output"):

> Rebuilding and running the *same* production code and the *same* test at
> `-p:Version=0.2.0-preview.8` **passes** with the previously committed pins
> (`bfc70ecb…`/`3751993b…`), while the current version produces
> `6d859edb…`/`e9d24303…`.

This proves the graph facts are identical and the *only* differing contributor
is the package-version string. It also proves the previous expectations were
correctly computed for the state they described, so the correction is a
re-record of a still-true invariant rather than a rubber stamp of observed
output.

Product-code alternatives were considered and rejected:
- Changing the fingerprint to exclude provider versions would alter what the
  test covers and weaken a provider-provenance check — outside the authorized
  scope (test-design change, not a defect fix).
- No product defect (T2), no ambiguous contract (T3), no environmental cause
  (T4), and evidence was sufficient to classify (not T5).

## D-CB06 — Corrective candidate and regression witness

Candidate: `ce40b66` on `commission/canonical-baseline-01`.

1. **Original defect reproducible** — yes, at canonical `1a27331` (D-CB04).
2. **Correction addresses the actual cause** — the correction re-records the
   two version-dependent pins and documents the dependency; the count/quality
   assertions, which all already passed, remain untouched.
3. **Neighbouring behaviour** — the full `TreeSitterEcmaExportShapeTests` class
   (14 tests) passes, and the whole `Andirit.TreeSitter.Tests` suite
   (157 tests) passes with zero failures and zero skips.
4. **No capability inflation** — no production source changed; no registry
   cell, classification, generated document or publication claim changed
   (D-CB10).
5. **Targeted regression witness distinguishing defective from correct** —
   the version experiment above. It can be re-executed as
   `dotnet test tests/Andirit.TreeSitter.Tests -c Release
   --filter FullyQualifiedName~PublishedGraphAddsExportsWithoutChangingPreChangeP8Facts
   -p:Version=0.2.0-preview.8` and must fail-to-pass inversely at the current
   version, proving the pin tracks the version string and nothing else.

## D-CB07 — Outstanding owner-change reconciliation decision

| Item | Record |
| --- | --- |
| Original owner change | two expected fingerprints in `TreeSitterEcmaExportShapeTests.cs`, working-tree SHA-256 `b3b3c662…`, git blob `45a473c…` |
| Durable preservation | remote branch `preservation/canonical-baseline-01-owner-change` @ `ddcb7d0`, verified by content-addressed blob readback and LF-normalized SHA-256 `9089b94d…` (D-CB03) |
| Independent derivation | the commissioned correction's values were derived from the canonical baseline and the version witness *before* consulting the preserved candidate; they are identical to the candidate's values — independent convergence |
| Difference from the candidate | none in assertion values; the commissioned correction additionally carries a witness comment explaining the version dependency and the maintenance obligation |
| Working-tree state | the owner's uncommitted modification is superseded in the authoritative checkout by the committed correction (working tree is clean). The owner's exact bytes remain recoverable from the preservation branch; nothing was stashed, discarded or destroyed |
| Owner authority | the commission does not adjudicate the owner's intent; it records that the owner change was a valid candidate correction that the commission independently verified and adopted in content |

**Gates G-CB03, G-CB04, G-CB05: PASS.**