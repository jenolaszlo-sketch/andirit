# D-LR132 - Detached seal receipt

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01
**Terminal disposition:** A - Canonical registry integration and continuous enforcement established.
**Sealed content commit:** d29fdd55341d76df5d0a91d9bbc0a4d7331d9d0c (all commission artifacts)
**Sealed evidence head:** a6c5f935cf9d31b488d6490c66f90618ae82be23 (final canonical origin/main; content sealed at d29fdd5, later commits only align this receipt's identity wording)
**Promotion ancestry:** 9f64fe7 -> a22dbbd -> 9956adf -> d49376d -> 8aa9e3f -> d29fdd5 -> 4336e41 -> f420422 -> 25f5204 -> afeb7d1 -> 82659c1 -> a6c5f93 (strictly linear, no force-push, no rebase, no merge commit)

## Seal

| Item | Identity |
| --- | --- |
| Evidence manifest | `docs/evidence/ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01/manifest.json` |
| Manifest SHA-256 | `b0cd5fd5cb55a6dffe3a8f24c32ae3a4ea1255afa5981d47b07a6806880d1b89` |
| Coverage | 28 commission files (evidence receipts, registry, schema, five profiles, README/CHANGELOG/roadmap corrections, workflow, tooling) |
| Exclusions | the manifest itself, this receipt, and the preserved pre-existing owner modification |

## Distinguished identities

| Identity | Value |
| --- | --- |
| Admitted predecessor documentation candidate | `a22dbbd` |
| Admitted predecessor registry candidate | `9956adf` (head), `ab36c3a` (implementation) |
| Canonical branch after promotion | `origin/main` at `8aa9e3f` |
| Final canonical identity (evidence sealed) | `origin/main` at `d29fdd5` |
| Hosted qualification runs | `48777857177` (PR, success), `48777786774` (branch push, success), `48778715112` / `48781158074` (canonical main, success) |

## Verification recipe (independent)

1. `git checkout d29fdd55341d76df5d0a91d9bbc0a4d7331d9d0c`
2. Recompute each file's SHA-256 and compare with the manifest.
3. Re-run: `dotnet run --project tools/Andirit.LanguageRegistry -- validate` (0 errors),
   `... generate --check` (0 drift), `... controls` (29/29),
   `powershell -NoProfile -ExecutionPolicy Bypass -File tools/Andirit.LanguageRegistry/assure-controls.ps1` (16/16).

## Boundary statement

This seal covers documentation, registry and tooling artifacts plus their
qualification receipts. It asserts no behavioural qualification of any Andirit
capability, no package or release operation, and no canonical-branch merge
beyond the owner-authorized fast-forward. Stop at owner review.
