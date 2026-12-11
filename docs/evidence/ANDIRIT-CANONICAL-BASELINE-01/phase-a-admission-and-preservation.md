# Phase A — Predecessor admission and preservation (D-CB01–D-CB03)

**Commission:** ANDIRIT-CANONICAL-BASELINE-01 · **Recorded:** 2026-12-11.

## D-CB01 — Predecessor admission report

| Predecessor claim | Verification | Result |
| --- | --- | --- |
| Canonical `origin/main` = `1a27331` | `git ls-remote --heads origin`; local `main` also `1a27331` | **Confirmed** — no canonical advancement beyond `1a27331`; no reconciliation required |
| Strictly linear integration history | `git log` ancestry `9f64fe7 → a22dbbd → 9956adf → d49376d → 8aa9e3f → d29fdd5 → … → 1a27331` | Confirmed |
| Sealed evidence manifest `b0cd5fd5…` | predecessor receipt present; manifest referenced by `ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01` seal receipt | Admitted (not re-verified in full; proportionate) |
| Registry validation 0 errors / 0 drift; 29/29 validator controls; 16/16 assurance controls | re-executed on the corrective candidate (D-CB10) | Confirmed |
| Product regression baseline: 1,091 tests, one failure | full solution suite at candidate (D-CB09) | Reconciled |
| V-03 / LA-F02 / R-01 concerning `TreeSitterEcmaExportShapeTests.cs` | targeted reproduction and root-cause analysis (D-CB04/D-CB05) | Confirmed and resolved |
| Owner modification SHA-256 prefix `b3b3c662…` | recomputed from the working tree | **Confirmed exactly**: `b3b3c6626d7e3c9e3286282d8279ba7661c31fc81a3bdf66abe5d9f4e5357b14` |
| Published NuGet version `0.2.0-preview.9`; tags/releases | `git ls-remote --tags`, GitHub releases API (none), NuGet flat container | Confirmed unchanged |
| Required checks: registry-assurance (windows/ubuntu) | protection API readback | Confirmed |

## D-CB02 — Repository and workstation safety inventory

| Item | Observation |
| --- | --- |
| Authoritative repository | `D:/projects/Andirit`, remote `https://github.com/jenolaszlo-sketch/andirit.git` (public) |
| Local state | `main` at `1a27331`; working tree carried exactly one modification (the owner change), nothing staged |
| Branch protection | enabled; required: `registry-assurance (windows-latest)`, `registry-assurance (ubuntu-latest)`; `enforce_admins: false` |
| Workflows | `benchmarks.yml`, `ci.yml`, `publish.yml`, `registry-assurance.yml` |
| Open PRs at admission | #8, #9, #10 — all DRAFT and unrelated to this commission |
| Worktrees existing | 12 (pre-existing; **none created** by this commission) |
| Disk | D: 91.1 GB free; C: 33.6 GB free |
| Active build/test processes | none at commission start |
| Concurrent repository operations | none detected |
| Changed files | only `tests/Andirit.TreeSitter.Tests/TreeSitterEcmaExportShapeTests.cs` (2 insertions, 2 deletions) |
| Secret scan of the preserved change | zero hits across password/secret/api-key/token/private-key/connection-string/AKIA patterns |

## D-CB03 — Outstanding-change preservation receipt

The outstanding change was **not** recoverable from any durable remote
reference (it existed only in the local working tree). It was preserved without
touching the owner's working-tree or index state, using Git plumbing:

1. `git hash-object -w` wrote the owner bytes as blob
   `45a473c7b0045334c42966c3521f582e36441fd2`.
2. A tree was built from `1a27331` with that blob substituted, using a
   temporary `GIT_INDEX_FILE` (the real index was never modified) —
   tree `bed8bdc2c77334ae59965af4769e53d644b6018d`.
3. `git commit-tree` produced `ddcb7d0f98449049acd6a287d76f9d59b910e731`,
   parented on canonical `1a27331`, with a message that explicitly states the
   preservation does **not** imply acceptance of the proposed correction.
4. Branch `preservation/canonical-baseline-01-owner-change` was pushed to the
   remote.

Verification by remote readback:

| Check | Result |
| --- | --- |
| `git rev-parse <ref>:<path>` after `git fetch` | `45a473c7b0045334c42966c3521f582e36441fd2` — **matches** (content-addressed proof of byte-exact preservation) |
| LF-normalized SHA-256 of the preserved blob vs the working-tree file | `9089b94df7b7ac23afb61056dc76f9ffa4e0078e7eeb2e968003247d98d379e3` — **matches** (the working-tree SHA-256 `b3b3c662…` differs only by CRLF line endings, which Git normalizes on commit) |
| Diff of the preservation commit | `1 file changed, 2 insertions(+), 2 deletions(-)` — the two expected-fingerprint lines only |
| Real index and working tree afterwards | untouched (`git status` still showed the modification; no stash, no reset, no clean) |

**Gate G-CB01: PASS. Gate G-CB02: PASS.**