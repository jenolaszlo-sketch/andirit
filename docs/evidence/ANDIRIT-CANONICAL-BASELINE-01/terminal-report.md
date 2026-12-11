# D-CB20 — Terminal commission report and evidence manifest

**Commission:** ANDIRIT-CANONICAL-BASELINE-01
**Terminal disposition: A — Canonical baseline healthy and continuously enforced.**

## 1. Disposition and rationale

The outstanding product regression was root-caused to an **obsolete test
expectation (T1)**, corrected with an independent semantic witness, and qualified
on all three hosted platforms. A second, previously latent CI defect that kept the
canonical baseline red was found and fixed. Canonical `main` is green on product
CI and registry assurance, and both are now mandatory. The owner-owned change was
preserved durably before any correction and reconciled explicitly. Publication,
release and tag state is unchanged.

## 2. Admitted predecessor and final canonical identities

| Identity | Value |
| --- | --- |
| Admitted canonical baseline | `1a27331` |
| Commission branch | `commission/canonical-baseline-01` |
| Final candidate head (qualified) | `c21865e` |
| **Final canonical `origin/main`** | **`e929965`** (merge commit of PR #12) |
| Preservation branch | `preservation/canonical-baseline-01-owner-change` @ `ddcb7d0` |

Integration used a PR merge rather than a direct fast-forward push, deliberately:
it routes integration through the branch-protection required checks instead of an
administrative bypass, and it produces an auditable qualification record. No
rebase, force-push or history rewriting was used. History from `1a27331` is fully
preserved: `1a27331 → ce40b66 → 3fb8ff8 → 819d127 → 10d9f42 → 58b7e6d →
f5ef09b → c4708fa → c21865e → e929965`.

## 3–4. Classification, root cause, correction

- **Classification: T1** — obsolete test expectation; no product defect (T2), no
  ambiguous contract (T3), no environmental cause (T4), evidence sufficient (not
  T5).
- **Root cause:** `PreExportGraphFingerprint` hashes the serialized graph
  including each fact's effective provider version, which folds the package
  version. Pins were recorded for `0.2.0-preview.8` (`4d4e69e`) and not
  re-recorded when `Directory.Build.props` advanced to `0.2.0-preview.9`
  (`938a597`); production code is byte-identical between the release tag and the
  baseline.
- **Correction (`ce40b66`):** re-recorded the two pins to
  `6d859edb…` (TypeScript) and `e9d24303…` (JavaScript) and documented the
  version dependency. Both values were derived independently from the canonical
  baseline before consulting the preserved owner candidate.
- **Independent semantic witness:** rebuilding and running the same code at
  `-p:Version=0.2.0-preview.8` passes with the previously committed pins; the
  current version produces the new values — the graph facts are identical and
  only the embedded version string differs.
- **Second defect (`10d9f42`):** the S6.3 evidence script expected four TRX files
  while the workflow binds six; aligned, strengthening the binding.

## 5. Test inventory and platform qualification

| Platform | Build | Tests | Result |
| --- | --- | --- | --- |
| windows-latest (ci run `48843163500` at candidate; `48845602914` at canonical) | pass | 1,064 / 0 fail / 0 skip | green |
| ubuntu-latest (same runs) | pass | 1,064 / 0 fail / 0 skip | green |
| macos-latest (same runs) | pass | 1,064 / 0 fail / 0 skip | green |
| `pack` | pass | pack + consume smoke | green |
| Local full solution suite | 0 warnings | **1,091 / 0 fail**, exit 0 | green |

Test inventory: **1,091 before and after** (Verse 27 + core 345 + CSharp 372 +
TreeSitter 157 + LatticeDb 131 + Refresh 50 + Refresh.Native 9). No test skipped,
disabled, filtered or weakened; no coverage threshold lowered. `ci` exercises
1,064 of the 1,091 (the 27 Verse tests remain outside `ci.yml`, unchanged and
recorded as CB-R02).

## 6. Owner-owned change preservation

Preserved at `ddcb7d0` before any correction; verified by content-addressed blob
readback (`45a473c…`) and LF-normalized SHA-256 (`9089b94d…`); reconciled in
`ce40b66` with values that coincide after independent derivation (D-CB07).

## 7. Hosted CI run identities

| Run | Event | Result |
| --- | --- | --- |
| `48833341373` | PR at `3fb8ff8` | failure — both pre-existing causes |
| `48837220911` | PR at `10d9f42` | **success** (product CI defect fixed) |
| `48843163298` / `48843163500` | PR at `c21865e` | **success** (final candidate) |
| `48845602925` / `48845602914` | push on canonical `main` @ `e929965` | **success** (post-integration) |

## 8. Required checks before and after

| Context | Before | After |
| --- | --- | --- |
| `registry-assurance (windows-latest)` / `(ubuntu-latest)` | required | required (preserved) |
| `test (windows-latest)` / `(ubuntu-latest)` / `(macos-latest)` | not required | **required** |
| `pack` | not required | **required** |
| reviews / restrictions / force-push / deletion / `enforce_admins` | none / none / disabled / disabled / false | unchanged |

## 9. Governance amendments

1. `verify-s63-results.ps1` project list aligned with the workflow (defect fix).
2. Branch protection extended with the four product CI contexts.
3. `docs/languages/README.md` gained rule 6: version-coupled pins must be
   re-recorded at every release, and a failing pin with unchanged counts is
   version drift. No competing or duplicate policy was introduced.

## 10. Outstanding local modifications

None. The single outstanding owner modification at commission start was preserved
durably and superseded by the committed correction (D-CB07).

## 11. Publication, release and tag reconciliation

Unchanged: five tags (same SHAs), zero GitHub releases, NuGet versions
`0.2.0-preview.7/8/9` only. No package, version bump, tag or release was created.

## 12–13. Gates, deliverables, evidence

14/14 gates PASS; 20/20 deliverables complete; evidence manifest and detached seal
receipt produced below.

## 14. Residual limitations and recommended successor scope

- **CB-R01** (medium): version-coupled pins will fail at the next release unless
  re-recorded. Recommended successor: decide whether the fingerprint should
  exclude provider versions (changes test semantics; needs owner adjudication).
- **CB-R02** (medium): `Andirit.Verse.Tests` is outside `ci.yml`. Recommended
  successor: add it to the workflow (test-scope decision).
- **CB-R03/CB-R04/CB-R05/CB-R06**: recorded in D-CB19 with dispositions.

Not commenced, per the stop boundary: language intelligence parity assessment,
Elixir enhancement, MCP work, publication or any successor commission.

## Manifest and seal

| Item | Value |
| --- | --- |
| Manifest | `docs/evidence/ANDIRIT-CANONICAL-BASELINE-01/manifest.json` |
| Detached seal receipt | `docs/evidence/ANDIRIT-CANONICAL-BASELINE-01/seal-receipt.md` |
| Sealed canonical identity | `e929965` (content `c21865e`) |

## Gate summary

G-CB01, G-CB02, G-CB03, G-CB04, G-CB05, G-CB06, G-CB07, G-CB08, G-CB09,
G-CB10, G-CB11, G-CB12, G-CB13, G-CB14 — **all PASS** (details in the phase
receipts and the gate/deliverable reconciliation).