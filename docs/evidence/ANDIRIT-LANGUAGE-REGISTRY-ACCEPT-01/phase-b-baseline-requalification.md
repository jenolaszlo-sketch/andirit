# Phase B — Registry and documentation baseline requalification (D-LA106–D-LA108)

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01 · **Recorded:** 2026-12-11.
All requalification executed from a **clean worktree** of the sealed candidate
(`D:\temp\ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01\qualification`, detached at
`9956adf`, `git status` empty), never from the owner-modified working copy.

## D-LR106 — Registry baseline reproduction report

| Check | Result |
| --- | --- |
| `validate` | 0 errors, 0 warnings |
| `generate --check` | 0 drifting regions |
| Counts (languages/providers/common/features/language capabilities/evidence/improvements/assessments/cells) | 5 / 5 / 19 / 47 / 22 / 30 / 29 / 6 / 268 — exactly the accepted baseline |
| Schema version | `1.0.0` |
| Feature identifiers unchanged | 46 catalogue ids + `typescript.interface-binding` present, none renamed |
| All five language profiles represented | present, each §5 generated |
| Verse represented in the common capability catalogue | present as a matrix column and as feature cells |
| 15 negative-evidence corrections preserved | 15 cells with `qualification: negative-evidence` |
| 2 classification lowerings preserved | `csharp.test-identification` (coverage `partial`), `callable.overload` JS (support `NA`) |
| Qualification distribution | fixture-verified 146 · not-assessed 74 · negative-evidence 15 · not-applicable 3 · independently-qualified 12 · accepted-with-qualifications 11 · inspected 7 |

**A genuine defect was found**: Linux/WSL2 validation failed with six
`DOC-STALE-REGION` errors on byte-identical content (see LA-F01 / Phase B
cross-platform finding). Fixed in `d49376d`; all six recorded hashes changed,
generated content unchanged.

## D-LR107 — Documentation determinism evidence

| Platform | `validate` | `generate --check` | two successive generations |
| --- | --- | --- | --- |
| Windows (`D:\projects\Andirit`, after fix) | 0 errors | 0 drift | byte-identical; second run reports `0 region(s) updated`; `git status` unchanged |
| WSL2 Ubuntu (`dotnet 10.0.114`) | 0 errors | 0 drift | byte-identical; second run reports `0 region(s) updated`; `git status` unchanged (after normalizing the WSL `core.autocrlf` artifact) |
| Windows (before fix, `9956adf`) | 0 errors | 0 drift | byte-identical |
| WSL2 Ubuntu (before fix, `9956adf`) | **6 errors** | n/a | n/a |

Post-fix hashes are LF-canonical and therefore platform-independent
(verified: the recomputed hash of the LF-normalized elixir profile content
equals the recorded hash `e901f48b…`).

Investigated and dismissed: WSL `git status` reports many files as modified.
Cause: WSL's git has `core.autocrlf` unset while Windows has `true` (no
`.gitattributes` normalization is in play), so CRLF worktrees differ from LF
blobs. `git -c core.autocrlf=true status` is empty → **no content drift**;
configuration artifact only, irrelevant to CI runners.

## D-LR108 — Predecessor control reproduction ledger

Executed from the clean worktree at `9956adf` and again after the fix at
`8aa9e3f`: **28/28 PASS** (PC-01…PC-08; NC-01…NC-20). With the new nc-21
(`DOC-MISSING-RELEASE`, the missing-release-section class not previously
exercised) the suite is **29/29**.

**Gate G-LA04: PASS** (baseline reproduced; the discovered determinism defect
was fixed and re-verified on both platforms).
**Gate G-LA05: PASS** (deterministic, drift-free, cross-platform).
**Gate G-LA06: PASS** (controls and classifications preserved; one control added
without weakening any existing check).