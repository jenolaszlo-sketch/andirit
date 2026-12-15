# D-RIC22: CORRECTIVE FINDINGS AND INDEPENDENT RE-VERIFICATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase G)

## 1. Independent review received and acted on

The independent reviewer (fresh context, adversarial brief) returned
**1 blocker, 6 major, 5 minor and 2 observations**. Its full report is committed at
`docs/reviews/ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01-independent-review.md`.
All blockers and majors are resolved; minors are resolved or explicitly recorded.

## 2. Findings and their resolution

| # | Class | Finding | Resolution |
|---|---|---|---|
| F-01 | **BLOCKER** | The committed gate refused the very commission that held ownership. The fix existed only as an uncommitted working-tree diff, so 45/45 certified code the commit did not contain. | **Fixed and committed.** The root cause was an arg-parsing shadow (`--commission` matched an earlier case first) plus `local` outside a function. CI-29 pins self-ownership; CI-30 pins the manifest-argument path; CI-31 pins TTL validation. |
| F-02 | MAJOR | `--ttl` unvalidated: `30m` written verbatim, the age test errored, a rival seized a live claim. | **Fixed.** `--ttl` must be a positive integer or the control exits 2. Reproduced before, verified after. |
| F-03 | MAJOR | The gate keyed off `git config integrity.manifest`, bypassable by unsetting one config while passing `--manifest`. | **Fixed.** The manifest path is an argument; there is no config fallback. CI-30. |
| F-04 | MAJOR | The mutating-commission path ran neither the content sanitizer nor the whitespace check — corroborated: `bd632a3` added absolute paths through exactly that gap. | **Fixed.** `admit-commit.sh admit` now runs both checks. The two leaks were redacted and the redaction verified. |
| F-05 | MAJOR | CI-14 was a constant-verdict tautology that never read protection. | **Fixed.** It now reads the live protection configuration and reports what it found, or records "not verifiable". |
| F-06 | MAJOR | `fixtures/`, `scratch-cc/`, `scratch-pub/` (3,174 files) sat untracked **and un-ignored**. | **Fixed.** Three narrow `.git/info/exclude` entries; the directories remain visible via `--ignored`. |
| F-07 | MAJOR | D-RIC25 OA-02's required-check procedure used wrong context names. | **Fixed.** The real job names are `outgoing-range admission (windows-latest)` / `(ubuntu-latest)` and `qualification witnesses (windows-latest)` / `(ubuntu-latest)`, read from a live run. |
| F-08 | minor | Empty-claim-file wedge: `claim` refuses, `recover` fails, `status` blank. | **Fixed.** `recover` handles an unreadable claim. |
| F-09 | minor | No heartbeat refresh anywhere; exclusivity silently expires after 30 min. | **Recorded as a documented limitation.** A `heartbeat` mode exists and is manual; an automatic refresher is a deliberate non-goal (a commission that runs for hours must refresh explicitly, and silent expiry is at least visible). |
| F-10 | minor | CI-15 self-referential. | **Fixed.** It now executes a sample of predecessor witnesses and asserts they pass. |
| F-11 | minor | D-RIC05 table did not close arithmetically. | **Fixed.** The 12 internal-configuration files were missing; the table now sums to 2,315 + 28 = 2,343. |
| F-12 | minor | New evidence and the tracked `integrity-hooks.conf` carried absolute paths, one with a false "never tracked" header. | **Fixed.** Evidence redacted; the conf file's header corrected to state that it IS tracked and is flagged for removal in OA-06. |
| F-13 | observation | Topology table omitted hostname (142 files) and `D:/projects` (507 files). | **Recorded** in D-RIC04 §3 with the corrected figures. |
| F-14 | observation | Single-drive path translation in `other_shell`. | **Recorded** as a known limitation. |
| F-15 | **major, found while fixing F-13** | A redaction pass left **CRLF line endings** in `claim-ownership.sh` and `run-witnesses.sh`. Git bash tolerates CRLF; WSL bash does not, so the cross-shell witnesses failed with `$'\r': command not found` — and would have passed silently on Windows alone. | **Fixed.** All shell scripts normalised to LF, verified byte-exactly in the staged blobs, the previous commit and the working tree. |
| F-16 | **major, found while fixing F-13** | A "portable" cross-shell fix replaced the explicit Git-bash path with `bash.exe`, which from WSL resolves to the **WSL launcher itself** — the cross-shell witnesses would have become WSL-to-WSL tests that pass while testing nothing. | **Fixed.** The explicit standard installation path is restored, and CI-03/CI-04 now **self-verify** that the other shell is genuinely the other platform by checking `uname -s`. |

## 3. Re-verification after correction

| Correction | Verification |
|---|---|
| Gate works for self and blocks others | CI-29, CI-30 — both fail against the broken code |
| TTL validated | CI-31 |
| Commission path sanitizes content | the absolute-path leaks in `bd632a3` were found by re-running the sanitizer over the committed tree and redacted |
| Shell scripts are Linux-executable | byte-exact CR count of 0 in the staged blobs, the previous commit and the working tree |
| Cross-shell witnesses are genuine | CI-03/CI-04 self-verify the other shell's platform; F-16 was caught by that check |
| Witness qualification is real | **51/51 on Windows and Linux** |
| The qualification describes the **committed** tree | every run was executed against the exact working tree this commit contains, and the commit is made after the final run |

## 4. What this cycle demonstrates

The reviewer's F-01 is the important one, and its structure is worth stating
plainly: the implementing agent's evidence certified the working tree while the
commit contained different code, and no witness covered the failure because the
witness suite ran against the working tree too. **A witness suite that never
fails against the artifact it will certify is not yet evidence.**

Two further defects were then found *while fixing* the review's findings — CRLF
line endings that break WSL, and a "portable" fix that would have silently turned
the cross-shell witnesses into same-shell tests. Both were caught only because
the correction was executed rather than assumed, which is the same lesson at one
level down: **a fix that has not been executed is not a fix.**

CI-29, CI-30 and CI-31 now exist specifically to make the committed artifact's
behaviour testable, and this commission's ordering is now: **fix → qualify →
commit**, never qualify-then-fix.