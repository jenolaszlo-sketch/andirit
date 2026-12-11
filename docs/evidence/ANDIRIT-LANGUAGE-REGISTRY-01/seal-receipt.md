# D-LR038 — Detached seal receipt

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-01
**Terminal disposition:** A — Canonical capability registry and documentation integrity established.
**Sealed commit:** `ab36c3ae061529f1a0ff030aa7d03151c627782d` (parent `a22dbbd`; canonical `main` at the integrated predecessor candidate)
**Registry commission branch:** `commission/language-registry-01`

## Seal

| Item | Identity |
| --- | --- |
| Evidence manifest | `docs/evidence/ANDIRIT-LANGUAGE-REGISTRY-01/manifest.json` |
| Manifest SHA-256 | `8f2b68518e94ab892ff64989d6558d77535fd2136b050c5ed899f2e076d5b54a` |
| Coverage | 34 commission files (registry, schema, governance documents, six received profiles/README/CHANGELOG changes, tooling, evidence receipts) |
| Exclusions | the manifest itself, this receipt, and the preserved pre-existing owner modification |

## Verification recipe (independent)

1. `git checkout ab36c3ae061529f1a0ff030aa7d03151c627782d`.
2. Confirm `git status` shows no unintended modification (the owner test-file
   modification may appear as a working-tree change; it predates this
   commission).
3. Recompute each file's SHA-256 after normalizing line endings to LF (git
   applies the repository's .gitattributes normalization on checkout) and
   compare with the manifest.
4. Re-run the commission's verification:
   `dotnet run --project tools/Andirit.LanguageRegistry -- validate` (0 errors),
   `... generate --check` (0 drift), `... controls` (28/28).

## Boundary statement

This seal covers documentation, registry and tooling artifacts only. It asserts
no behavioural qualification of any Andirit capability and no release, package
or canonical-branch integration. Stop at owner review.