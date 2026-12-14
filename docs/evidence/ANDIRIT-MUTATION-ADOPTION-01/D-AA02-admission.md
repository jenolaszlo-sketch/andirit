# D-AA02: Predecessor admission and evidence reconciliation

**Commission:** ANDIRIT-MUTATION-ADOPTION-01
**Date:** 2026-12-14
**Status:** admission complete; three discrepancies recorded

---

## 1. Penghou canonical state (admitted)

| Item | Value | Verification |
|---|---|---|
| Canonical main | `1e5d60b808f76e07cd1d4641261e61fa275bbfb5` | `git rev-parse main` == `git ls-remote origin main` |
| Local vs remote | **identical** | ref query, not push exit code |
| Working tree | clean (0 entries) | `git status --porcelain` |
| Worktrees in Penghou | 3 (Penghou + 2 pre-existing Solo research worktrees) | unchanged; none created by this commission |

## 2. Published release identity

| Item | Value | Verification |
|---|---|---|
| Package | `Penghou.MutationHarness.Tool` | registry flat-container index |
| Version | `0.1.0-preview.6` | index lists exactly one version |
| Registry nupkg SHA-256 | `82BC831EF519BE64C5D13A3B57CB1BEBE198A58ABB9A3C39F604A76E380F3B0B` | downloaded and hashed from nuget.org |
| Registry nupkg SHA-512 | `00A9672BE38CBF02CE3D193C1BF67C66138D77A84B3C22396D6A2EB4F013DF550CE5A281524A5B1BDB63BBBB22617D0DBDDBA676963024E8ABA1D93724145BDF` | downloaded and hashed |
| Symbol package SHA-256 | `4B632BBFF6509F185BACA67A6FAE9523E24A6E1A5B2FB68786A9B02918AA3B2F` | downloaded from the symbol endpoint; **byte-identical to the hash the qualification job recorded** |
| License | `Apache-2.0` (`<license type="expression">`) | raw nuspec |
| Package type | `DotnetTool` | raw nuspec |
| Provenance commit | `884b5ec1869970ce4a0941a4b9be3962f1b697e9` | **embedded in the published nuspec's `<repository commit="…">`** |

The provenance commit embedded in the published metadata is authoritative and
independent of any local record: the package itself declares the source it was
built from.

## 3. Release tag and ancestry

| Item | Value |
|---|---|
| Tag object | `32ce70186391b34b2bd57e4a0d51e945ca2d93b4` |
| Tag commit (dereferenced) | `884b5ec1869970ce4a0941a4b9be3962f1b697e9` |
| Relationship to main | **ancestor of `1e5d60b…`** (verified with `merge-base --is-ancestor`) |
| Tag moved by this commission | **no** |

## 4. Signature distinction

The charter requires distinguishing package author signatures from repository-added
signatures.

- **nuget.org author signature** — present as `.signature.p7s`; added by the
  registry during ingestion. It is the reason the published nupkg bytes differ
  from the qualified artifact bytes.
- **Repository (git) signature** — the `<repository type="git" commit="…">`
  metadata above; added by the build, not by the registry.

The published package contains exactly the qualified payload (57 entries,
byte-identical) plus `.signature.p7s`. This is the documented registry
transformation, not a content change.

## 5. Discrepancy register

| ID | Claim inherited from predecessor | Reconstructed reality | Classification |
|---|---|---|---|
| DISC-01 | Andirit adoption handoff exists under `adoption/andirit/` | **confirmed** — 7 files present, refreshed to `0.1.0-preview.6` | none |
| DISC-02 | "The canonical Penghou test-quality governance standard and its applicable component-tier thresholds" | **no such document exists.** The harness defines measurement integrity, metrics and false-assurance controls; it defines no component-tier policy. The Andirit adoption package deliberately defers thresholds ("Stage 1 intentionally sets NO score thresholds"). | **material gap** — Andirit must supply its own tier policy; see D-AA05 |
| DISC-03 | Symbol package bytes | the flat-container endpoint 404s for `.snupkg`; the symbol is served from the symbol endpoint, where its hash matches the qualification record exactly | **resolved** — endpoint difference, not a missing artifact |
| DISC-04 | "Five qualified native cells" | reconstructed from the Penghou evidence set (D-MD006-008) and the preserved native reports; populations and denominators independently recounted | **confirmed** |

DISC-02 is the material finding: the predecessor's adoption package cannot
supply component-tier thresholds because none exist upstream. Andrit must define
its own tier policy, and this commission applies the governance rule that a
component's tier is assigned by criticality, never by its current score.