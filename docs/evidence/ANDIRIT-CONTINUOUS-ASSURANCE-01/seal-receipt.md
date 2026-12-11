# D-CA25 (annex) - Detached seal receipt

**Commission:** ANDIRIT-CONTINUOUS-ASSURANCE-01
**Terminal disposition:** A - Complete continuous assurance established.

## Distinguished identities

| Identity | Value |
| --- | --- |
| Admitted canonical baseline | `e929965c50ae1e4c9dd7f60348125dbea3053048` |
| Qualified candidate (hosted CI) | `7b0f139` (runs 48874631397 / 48874630727) |
| Hosted-qualified merge result | `cc4c9f08` |
| Final canonical `origin/main` | `083d9110b6ee13e1a638264ca435ab0cc50a7d1c` (runs 48877030679 / 48877030598) |
| Sealed commission branch | `b188635` |
| Integration mechanism | protected squash-and-merge of PR #13 |

## Seal

| Item | Identity |
| --- | --- |
| Evidence manifest | `docs/evidence/ANDIRIT-CONTINUOUS-ASSURANCE-01/manifest.json` |
| Manifest SHA-256 | `6aad0e07a3c5fc35605c024ce1e4c06c93e30dc7740e3282f9828bad9fab14d5` |
| Coverage | 11 files (five commission receipts, the terminal report, the corrected test files, the workflow and evidence-script changes) |
| Exclusions | the manifest itself, this receipt |

## Verification recipe (independent)

1. `git checkout 083d9110b6ee13e1a638264ca435ab0cc50a7d1c`
2. Recompute each file's SHA-256 and compare with the manifest (normalize line endings to LF as git does on checkout).
3. Re-run the fingerprint controls under three package versions:
   `dotnet test tests/Andirit.TreeSitter.Tests -c Release --filter FullyQualifiedName~SemanticFingerprint -p:Version=0.2.0-preview.8` (and -p:Version=0.2.0-preview.9), expecting pass in both.
4. Re-run the watcher regression: `dotnet test tests/Andirit.Refresh.Native.Tests -c Release --filter FullyQualifiedName~GitCheckoutBranchSwitch_IsReconciled` repeatedly.
5. Re-run registry assurance: `dotnet run --project tools/Andirit.LanguageRegistry -- validate` and `... controls`.

## Boundary statement

This seal covers documentation, CI tooling, test infrastructure and evidence receipts. It asserts no behavioural qualification of any product capability beyond the executed suites, no package or release operation, and no commencement of any successor commission. Stop at owner review.