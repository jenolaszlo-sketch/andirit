# D-CB20 (annex) - Detached seal receipt

**Commission:** ANDIRIT-CANONICAL-BASELINE-01
**Terminal disposition:** A - Canonical baseline healthy and continuously enforced.

## Distinguished identities

| Identity | Value |
| --- | --- |
| Admitted canonical baseline | `1a27331f16281a19ab83bc488625eb1b01344545` |
| Qualified candidate | `c21865e` (registry-assurance `48843163298`, ci `48843163500`) |
| Final canonical `origin/main` | `e929965c50ae1e4c9dd7f60348125dbea3053048` (merge of PR #12) |
| Post-integration canonical runs | ci `48845602914`, registry-assurance `48845602925` (both success) |
| Sealed commission branch (inherited receipts + terminal report) | `1fe52e774237ce137038034eb9e815a154e2b9a4` |
| Owner-change preservation | `ddcb7d0f98449049acd6a287d76f9d59b910e731` |

## Seal

| Item | Identity |
| --- | --- |
| Evidence manifest | `docs/evidence/ANDIRIT-CANONICAL-BASELINE-01/manifest.json` |
| Manifest SHA-256 | `b8d4c3c817479a2d04f52cfa57a475518de020bae3d87af7f12fde092e045dfb` |
| Coverage | 10 files (all commission receipts, the corrected test file, the corrected CI script, the amended hub rule) |
| Exclusions | the manifest itself, this receipt |

## Verification recipe (independent)

1. `git checkout e929965c50ae1e4c9dd7f60348125dbea3053048`.
2. Recompute each file's SHA-256 and compare with the manifest (git normalizes
   line endings to LF on checkout; apply the same normalization).
3. Re-run: `dotnet run --project tools/Andirit.LanguageRegistry -- validate`
   (0 errors), `... generate --check` (0 drift), `... controls` (29/29).
4. Re-run the regression witness:
   `dotnet test tests/Andirit.TreeSitter.Tests -c Release
   --filter FullyQualifiedName~PublishedGraphAddsExportsWithoutChangingPreChangeP8Facts`
   (passes at the current version; fails when reverted to the obsolete pins).

## Boundary statement

This seal covers documentation, CI tooling and evidence receipts. It asserts no
behavioural qualification beyond the test suites executed, no package or release
operation, and no commencement of any successor commission. Stop at owner review.