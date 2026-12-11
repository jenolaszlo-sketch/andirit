# Phase C — Historical reference and publication-state reconciliation (D-LR109–D-LR111)

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01 · **Recorded:** 2026-12-11.

## D-LR109 — Historical reference reconciliation (D-F02)

| Question | Answer |
| --- | --- |
| Does the referenced artifact exist elsewhere? | **Yes.** `docs/language-support-roadmap.md` cited `docs/reviews/ec3-glm-q2-heritage-remediation-verification.md`, which is absent from `main`. The record exists on branch `preservation/ec3-glm-q2-heritage-remediation` at `9f39eacbb3c979e14f61a55212cb5a3e05ca017e`, as `docs/reviews/ec3-glm-q2-heritage-remediation-preservation-checkpoint.md`. |
| Authoritative historical identity | Branch `preservation/ec3-glm-q2-heritage-remediation` @ `9f39eac` (mirrored on `origin`); review identity `review/ec3-glm-q2` @ `1287590ee0c46bd863873d30baea633c3b04ef13` |
| Nature of the reference | Historical provenance (a verification record preserved off `main`), not a working-tree navigation target |
| Durable representation used | Immutable branch+commit identity plus the actual preserved filename |
| Historical meaning preserved? | Yes — the review identity and the "VERIFIED WITH QUALIFICATIONS" closure are untouched; only the broken path is replaced by the durable identity |
| Artifacts fabricated / evidence rewritten? | No |
| Residual limitation | The record remains off `main`; nothing here implies it was re-verified. The registry's `ev.ec-3d` cites the branch identity and is excluded from file-existence checks (documented in D-LR025) |

Correction applied to `docs/language-support-roadmap.md` (one row), marked as a
documentation correction by this commission. The predecessor admission record's
mention of the old path remains (it records the finding itself).
**Gate G-LA07: PASS.**

## D-LR110 — Publication-state evidence matrix

Independent evidence gathered (not inferred from `main`):

| Source | Observation |
| --- | --- |
| Git tags | `v0.2.0-preview.5/6/7/8/9`; no new tags; no tag modification |
| GitHub releases | **none exist** — publication identity is tags + NuGet |
| NuGet feed (`api.nuget.org`) | `andirit`, `andirit.csharp`, `andirit.treesitter`, `andirit.verse` all list `0.2.0-preview.7/8/9` |
| Tag content | `v0.2.0-preview.9` tree contains `EcmaScriptInterfaceFacts.cs`, `InterfaceImpactQueryV1.cs`, `EcmaScriptExportGraphPublisher.cs` |
| Tag vs HEAD | `git diff v0.2.0-preview.9..HEAD -- src tests` is **empty** — no development-branch production change after the release |
| Published package content | Packages downloaded and inspected: `Andirit.dll` exposes `GetInterfaceImpactV1`, `InterfaceImpactResultV1` (EC-6D); `Andirit.TreeSitter.dll` exposes `imports-name`, `heritage-context`, `export-reference`, `export-attribution`, `declaration-context`, `interface-profile`, `ecmascript-module-resolver`, `relative-v1`, `exports1.local-v1` (EC-6B/EC-6C.2/EC-6D vocabulary); `Andirit.Verse.dll` exposes `andirit.verse.structural`, `verse-structural-v1`, `verse-declaration-site`; `Andirit.CSharp.dll` exposes `penghou.hetu.csharp`; Tree-sitter natives ship for win/linux/osx-arm64 |

Per-capability publication classification:

| Population | Publication applicability | Evidence |
| --- | --- | --- |
| All C# capability claims | **published** in `0.2.0-preview.9` | tag tree + empty src diff + published DLL markers |
| ECMAScript structural catalogue features | **published** | tag tree + published DLL markers |
| EC-6B/EC-6C.2 fact vocabulary | **published** | published DLL markers |
| `typescript.interface-binding` (EC-6D) | **published** | tag tree + published DLL markers |
| Verse profile claims | **published** | published DLL markers + tag tree |
| Refresh-driven incremental claims | **published** | tag tree; qualification scope recorded (Windows x64 + Linux x64 demonstrated) |
| Platform caveats | macOS ARM64 native assets are **asset-evidence level**; Linux scope limited to the demonstrated hosted environments (preserved qualifications, unchanged) | release recovery record |
| Improvement records (29) | **not published** — none is an implementation claim | registry `improvements` is a planning population |

**No schema extension was required**: existing per-cell `release` (default =
baseline release) and `releaseStatus` already express availability, and every
capability claim is publication-consistent with `0.2.0-preview.9`. No
"unknown/unverified" designation was needed for any shipped capability.
**Gate G-LA08: PASS.**

## D-LR111 — CHANGELOG integrity verification (V-01 protection)

| Check | Result |
| --- | --- |
| Retrospective EC-6D entry present inside the existing `0.2.0-preview.9` section | Yes (added by the predecessor) |
| No new release heading/tag/package implied | Confirmed: entry states it adds no release, tag or package; tags unchanged; NuGet versions unchanged |
| Cannot confuse the development branch with the published package | The entry names the tag; the registry baseline carries the same release identity; `DOC-MISSING-RELEASE` guard enforces the release-heading invariant |
| Machine guard | `DOC-MISSING-RELEASE` (new control `nc-21`) rejects a baseline release without a corresponding CHANGELOG heading — 29/29 controls |

**Gate G-LA09: PASS.**