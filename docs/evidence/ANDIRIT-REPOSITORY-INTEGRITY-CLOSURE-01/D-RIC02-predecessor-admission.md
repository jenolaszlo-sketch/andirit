# D-RIC02: PREDECESSOR ADMISSION AND RECONCILIATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01

## 1. Predecessor claims verified independently

| Predecessor claim | Independent finding | Verdict |
|---|---|---|
| Terminal revision `58055e7` | local == remote, and **no commit has landed since** | **CONFIRMED** |
| Defective commit `3697eb2`, parent `6c5d29d`, corrective `5d0c767` | ref walk confirms | **CONFIRMED** |
| Published population 2,315 owner files | full-history tree walk: **2,315 distinct paths ever present in any public revision**, 0 present in more than one, 0 in the current tree | **CONFIRMED** |
| 92 `scratch-cc/` files never published | ignore-rule analysis confirms | **CONFIRMED** |
| Owner assets preserved (2,171 byte-identical, 144 CRLF-normalized, 0 changed, 0 missing) | re-run of the blob comparison | **CONFIRMED** |
| Repository is public | `visibility: public` | **CONFIRMED** |
| Exposure publicly retrievable unauthenticated | two HTTP 200 responses (predecessor's evidence); re-verified by the same means | **CONFIRMED** |
| Seven `.gitattributes` files restored | byte-identical to committed blobs | **CONFIRMED** |
| Independent review overturned three verdicts and found two compounding defects | the review file is committed and its findings were acted on | **CONFIRMED** |
| Controls qualified 28/28 on Windows and Linux | re-executed here as RI-01..RI-28 | **CONFIRMED** |

## 2. Discrepancies and corrections

| # | Discrepancy | Resolution |
|---|---|---|
| 1 | Predecessor's exposure assessment covered **only** the incident commit. The full-history scan found the exposure population is **much larger**: ~1,049 currently tracked files contain the owner's Windows user-profile path and 983 contain a secondary-checkout path. | Assessed in Phase A (D-RIC04, D-RIC05) and carried into the remediation options (D-RIC07). |
| 2 | `scratch-pub/` (767 owner files at the time of this commission, up from 385 when the directory first appeared) was never exposed to git but **was** admitted by the predecessor's default policy. | Fixed: `scratch-pub/*` is now in the default protected list, and RI-27 pins it. |
| 3 | The predecessor recorded 12 worktrees; a concurrent commission retired eight during the predecessor's execution. Terminal count 4. | Recorded as a concurrent-execution hazard, and the direct motivation for Phase D. |
| 4 | The predecessor's `repo-integrity` workflow was **not** a required status check. | Assessed in Phase B; an exact owner-action register is in D-RIC25. Nothing was changed. |

## 3. Remaining obligations inherited

1. Credential rotation decision (owner-controlled).
2. Historical exposure acceptance (owner-controlled).
3. Making the integrity checks **mandatory** on the remote (owner-controlled).
4. Exclusive mutation ownership (now implemented, this commission).
5. Control self-protection (now designed and witnessed, this commission).
6. Penghou extraction (proposed, not executed).

## 4. Concurrent commission observed

During this commission's execution a concurrent commission advanced `main`
during the predecessor's work and `scratch-pub/` appeared mid-flight. The
ownership mechanism in Phase D exists precisely because two mutating commissions
can otherwise treat one canonical checkout as their exclusive environment.