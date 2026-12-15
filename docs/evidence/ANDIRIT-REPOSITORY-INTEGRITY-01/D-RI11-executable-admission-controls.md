# D-RI11: EXECUTABLE ADMISSION CONTROLS

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01 (Phase E)
**Nature:** the deliverable that names the executable controls, where they live,
what they refuse, and what evidence proves they work.

---

## 1. Inventory

| Path | Mode | Purpose |
|---|---|---|
| `tools/repo-integrity/git-integrity-lib.sh` | 755 | shared primitives: manifest parsing, pattern matching, batched classification |
| `tools/repo-integrity/admit-staged.sh` | 755 | staged-file admission (E3) |
| `tools/repo-integrity/admit-commit.sh` | 755 | commit admission + post-commit reconciliation (E4) |
| `tools/repo-integrity/admit-publication.sh` | 755 | outgoing-range admission + post-publication verification (E5) |
| `tools/repo-integrity/README.md` | 644 | operational documentation |
| `tools/repo-integrity/admission-manifest.example.txt` | 644 | the commission admission contract, as a template |
| `tests/repo-integrity/run-witnesses.sh` | 755 | the qualification harness (28 witnesses) |
| `.githooks/pre-commit` | 755 | commit-time admission, chained to the pre-existing identity hooks |
| `.githooks/pre-push` | 755 | pre-publication admission, same chaining |
| `.githooks/integrity-hooks.conf` | 644 | records the chained hooks path (workstation-local) |
| `.github/workflows/repo-integrity.yml` | 644 | hosted enforcement: admission on push/PR, witnesses on both platforms |

All five shell artefacts are committed with mode **100755**, because Linux git
honours the executable bit and Windows git does not — a divergence that made the
hooks silently inert on hosted ubuntu until it was fixed (D-RI16 challenge 8).

The **active** admission manifest for this commission is workstation-local and
excluded from tracking by a single line in `.git/info/exclude`, so that a
commission's scope is never applied to future pushes by CI.

## 2. What each control refuses

| Refusal | staged | commit | publication |
|---|---|---|---|
| protected owner path | yes | yes | yes |
| path outside the declared scope | yes | yes | yes |
| unauthorized deletion | yes | yes | yes |
| unauthorized rename (either side) | yes | yes | yes |
| forbidden artifact extension or name | yes | yes | yes |
| population or payload ceiling | yes | — | — |
| line-ending-only staged change | yes | via staged admission | — |
| a protected path anywhere in the tree to be published | — | yes | yes |
| a published ref that differs from the expected commit | — | — | **yes** |

## 3. Deployment in this checkout

`core.hooksPath` is set to `.githooks`, so both hooks are **actually installed**.
They chain to the pre-existing identity hooks first, recorded in
`.githooks/integrity-hooks.conf`, so enabling the control does not disable the
workstation's identity enforcement. Verified by execution: the commit that
introduced these fixes ran the pre-commit hook, which admitted the tree, and the
identity hooks still enforced the required author identity.

## 4. Evidence that they work

| Evidence | Where |
|---|---|
| 28 of 28 witnesses on Windows (Git bash) | D-RI14 |
| 28 of 28 witnesses on Linux (WSL2) | D-RI15 |
| Hosted `repo-integrity.yml` green on ubuntu-latest and windows-latest | run `49462358735` |
| The real defective commit rejected, via both the reconciliation path (3.94 s) and the tree path (1.43 s) | D-RI14 §1 |
| The installed pre-commit hook admitting a real commit | D-RI11 §3 |
| Two defects the independent review found, both fixed and both pinned by a witness | D-RI16 |

## 5. Deployment for another repository

Copy `tools/repo-integrity/` and `.githooks/`, set the protected paths to that
repository's own owner directories **by explicit name**, add the hosted workflow,
add the agent rules, and run the witnesses on both platforms. The full checklist
is D-RI17 §7. No new dependency is introduced.