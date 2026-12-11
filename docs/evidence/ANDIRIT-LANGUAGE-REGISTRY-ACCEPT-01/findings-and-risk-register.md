# D-LA129 — Findings, exceptions and residual risk register

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01 · **Recorded:** 2026-12-11.

## Findings

| ID | Finding | Severity | Disposition |
| --- | --- | --- | --- |
| LA-F01 | **Generated-region hashes were platform-dependent.** `StringBuilder.AppendLine` emits `Environment.NewLine`, so the predecessor tool recorded CRLF-derived hashes on Windows; Linux validation reported six `DOC-STALE-REGION` errors on byte-identical content. | High (determinism defect in the accepted tooling) | **Fixed** in this commission (`d49376d`); hashes are LF-canonical; verified on Windows and WSL2. All six recorded hashes changed, content unchanged. |
| LA-F02 | **`ci` on canonical `main` was already failing** before this commission: `TreeSitterEcmaExportShapeTests.PublishedGraphAddsExportsWithoutChangingPreChangeP8Facts` fails at `9f64fe7` on windows/ubuntu/macos. The owner's fix is the uncommitted V-03 modification, deliberately excluded here. | High (blocks "existing CI checks pass") | **Bounded, not remediated.** Recorded as an owner action; `registry-assurance` was made the required check instead of `ci` so the pre-existing failure does not block registry governance. |
| LA-F03 | **Assurance-entrypoint defect** found while qualifying my own harness: a three-argument `Join-Path` and an over-broad masking heuristic produced false control results. | Medium | Fixed in the harness; both corrected controls re-run and pass. No canonical artifact changed. |
| LA-F04 | D-F02 (predecessor) resolved: the EC-3D verification record is cited by its preservation-branch identity; the non-existent local path no longer appears in live documentation. | Low (predecessor, now closed) | Closed. |
| LA-F05 | **Native watcher test flake in the isolated worktree**: `Refresh.Native.Tests.NativeWatcherTests.GitCheckoutBranchSwitch_IsReconciled` fails in the qualification worktree but passes in the canonical checkout and passes at baseline `9f64fe7` in isolation; reproduces identically at `9f64fe7` in the same worktree when run as a suite. | Low (environmental) | Recorded; not candidate-introduced (candidate has zero `src/`/`tests/` changes); hosted CI does not exhibit it. |

## Exceptions

| ID | Exception | Basis |
| --- | --- | --- |
| LA-E01 | The accepted predecessor's Windows-only qualification missed the LF/CRLF hash defect. | Commission §B explicitly requires Linux/WSL2 verification; the defect was found by doing it. No predecessor artifact was altered except the tool fix. |
| LA-E02 | Required-check configuration covers only `registry-assurance`; `ci` is deliberately **not** required. | `ci` fails at the canonical baseline for an owner-owned reason (LA-F02). Requiring it would make the registry gate hostage to an unrelated defect. |
| LA-E03 | Local assurance-control execution is emulation of the workflow, not hosted negative-control execution. | Commission §F.2 permits local emulation with explicit labeling; no deliberate defects were pushed to GitHub. |
| LA-E04 | Branch protection was *added* (main was previously unprotected). | Commission authorizes narrowly scoped activation; `enforce_admins: false` preserves the owner's existing direct-push workflow; no reviews, restrictions, force-push or deletion rules were added. |

## Residual risks

| ID | Risk | Mitigation / owner action |
| --- | --- | --- |
| R-01 | The pre-existing `ci` failure remains on canonical `main`; the owner's V-03 fix is still uncommitted and may resolve it or may need a production decision. | Owner decision: commit V-03 (or its equivalent) and re-enable `ci` as a required check. |
| R-02 | The registry remains hand-authored; the validator enforces *consistency*, never truth. A coherent but false cell passes. | Review obligation recorded in the ownership matrix; behavioral qualification remains with feature commissions (gap register). |
| R-03 | `enforce_admins: false` means an administrator push can bypass the required check. | Intentional (owner's existing workflow); the check still runs and reports. Owner may enable `enforce_admins` if stricter enforcement is wanted. |
| R-04 | macOS is not in the assurance matrix (windows + ubuntu only). | Platform-determinism defect was Windows/Linux-specific; macOS runners are expensive and the tool is platform-neutral. Revisit if a macOS-specific divergence appears. |
| R-05 | The registry's release claims are bound to `0.2.0-preview.9`; a future release requires an explicit baseline update, otherwise new claims silently claim the old release. | `DOC-MISSING-RELEASE` guard catches a changed baseline release without a changelog heading; release updates are a lifecycle-standard operation. |
| R-06 | The qualification worktrees under `D:\temp\…` remain for owner inspection and consume storage. | Intentionally preserved (no destructive cleanup); owner may remove them. |