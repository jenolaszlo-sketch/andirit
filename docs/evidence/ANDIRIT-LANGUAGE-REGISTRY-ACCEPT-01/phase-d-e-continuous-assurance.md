# Phase D/E — Continuous assurance architecture and implementation (D-LR112–D-LR115)

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01 · **Recorded:** 2026-12-11.

## D-LR112 — Continuous assurance architecture

| Decision | Rationale |
| --- | --- |
| **Dedicated workflow** `.github/workflows/registry-assurance.yml` rather than a job inside `ci.yml` | The registry check is cheap (measured 11.4 s total) and semantically independent of the product test/coverage matrix. A dedicated workflow gives isolated status contexts, independent triggering and failure triage, and avoids coupling registry governance to a suite that already fails for owner-owned reasons. |
| **Matrix windows-latest + ubuntu-latest** | The determinism defect found in requalification (LA-F01) was exactly a platform difference; a single-OS gate could not have caught it. macOS omitted (cost; tool is platform-neutral; recorded as residual risk R-04). |
| **No path filter** | Registry evidence references files under `docs/`, `src/` and `tests/`. A path filter would silently skip changes capable of invalidating a claim — explicitly forbidden. Measured cost (11.4 s) makes unfiltered execution cheap. |
| **Least privilege** `permissions: contents: read` | No repository writes, no token use beyond checkout. |
| **No automated repair** | CI never regenerates or corrects; it reports and fails. Developers generate, inspect and commit. |
| Tooling kept **out of** `Andirit.slnx` | Registry tooling is engineering infrastructure, not product code; it must not affect the product build, pack or coverage gates. |

## D-LR113 — CI trigger and security assessment

| Property | Value |
| --- | --- |
| Triggers | `push` (all branches) and `pull_request` (all) — no path filter, no branch filter |
| Required status-check identities | `registry-assurance (windows-latest)`, `registry-assurance (ubuntu-latest)` |
| Permissions | `contents: read` only; no `write`, no `packages`, no `id-token` |
| Runtime dependencies | .NET SDK 10.0.x (already used by `ci.yml`); the tool project itself has **zero third-party dependencies** |
| Network dependencies | None during validation/generation (the offline validator reads local files only). NuGet restore of the tool project fetches only the SDK's in-box refs. |
| Fork/PR behaviour | Same checks run; `pull_request` (not `pull_request_target`) → untrusted fork code runs with only the default read-only token in an ephemeral runner; no secrets exposed |
| Resource consumption | measured: validate 0.9 s, drift 0.9 s, controls 9.5 s (full suite 11.4 s locally); hosted wall-clock ~1 m 20 s including SDK restore/build per OS |
| Failure diagnostics | Exit code 1 with per-rule codes and affected entities; a `::error::` remediation step repeats the regeneration command and links the diagnostic catalog |
| Governance ownership | Registry lifecycle standard (D-LR026 of the predecessor commission) plus contributor guidance |
| Enforcement limitations | Consistency only — never semantic truth (D-LR025); no hosted negative-control execution (LA-E03); `ci` is not required (LA-E02) |

## D-LR114 — Assurance implementation inventory

| Artifact | Purpose |
| --- | --- |
| `.github/workflows/registry-assurance.yml` | The CI contract (10 enforced rule classes) |
| `tools/Andirit.LanguageRegistry/assure.ps1` | Local entrypoint — the same three modes as CI |
| `tools/Andirit.LanguageRegistry/assure-controls.ps1` | Assurance-orchestration control fixtures (16) |
| `tools/Andirit.LanguageRegistry/Andirit.LanguageRegistry.csproj` | Zero-dependency net10.0 console tool |
| `Program.cs` / `Model.cs` / `Validation.cs` / `Docs.cs` / `Controls.cs` | CLI, registry model, validator, generation + documentation checks, control fixtures |
| `docs/languages/registry/contributor-guidance.md` | Developer/operator guidance (D-LR115) |
| New validator control `nc-21` | `DOC-MISSING-RELEASE` (missing/misleading release section) |

## D-LR115 — Developer and operator guidance

`docs/languages/registry/contributor-guidance.md` covers: where the registry
lives; how to run assurance locally; how to add/modify capability records (with
the four independent dimensions); how to add evidence; how to change maturity or
qualification classifications; how publication applicability is represented; how
to generate documentation; how to diagnose CI failures; how to admit a new
language provider; and how common vs. language-specific capabilities differ.

**Gate G-LA10: PASS.**
**Gate G-LA11: PASS** (implementation complete; entrypoint verified end-to-end:
`registry assurance: CLEAN`).
**Gate G-LA12: PASS** (guidance is reproducible — every command in it was
executed).