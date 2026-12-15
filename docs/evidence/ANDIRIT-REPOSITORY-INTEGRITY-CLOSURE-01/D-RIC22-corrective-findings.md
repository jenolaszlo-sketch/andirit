# D-RIC22: CORRECTIVE FINDINGS AND INDEPENDENT RE-VERIFICATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase G)

## 1. Status

Independent re-verification is **outstanding**: the reviewer had not returned
findings when this evidence was sealed (D-RIC21). No corrective action arising
from independent review has therefore been taken, and none can be claimed.

## 2. Corrections already made, from sources other than independent review

Ten defects were found and fixed during this commission, by execution rather than
by review. Each is recorded in D-RIC14 §2:

| # | Defect | Severity | Fix |
|---|---|---|---|
| 1 | Hosted admission was inert (empty range skipped the tree check) | **blocker-class** | unconditional tree check; RI-25 |
| 2 | Range check forgot every rejection except the last commit's | **blocker-class** | accumulate across the range; RI-24 |
| 3 | Two of ten racers acquired on Linux (mid-rewrite read) | major | immutable claim + heartbeat + snapshot reads; CI-02 |
| 4 | A fresh claim declared stale by a PID check | major | heartbeat TTL decisive |
| 5 | Staleness compared against the caller's TTL rather than the claim's | major | claim's own TTL |
| 6 | `local` outside a function; release/heartbeat/recover read without a snapshot | major | both fixed |
| 7 | The ownership control silently operated on the wrong repository | **major** | fail closed; no fallback repository |
| 8 | `grep -c ... \|\| echo 0` produced a two-line value | minor | `\|\| true` |
| 9 | Phantom race winners from shared `/tmp` filenames | minor | per-fixture output |
| 10 | The gate refused the commission that held ownership | major | compare holder to the manifest's commission identity |

Defects 1, 2 and 7 are the ones that would have caused a false assurance claim in
production. All three were found by witnesses or by execution, not by review —
which is precisely why Phase G cannot be marked complete on the strength of
45/45.

## 3. Re-verification performed after corrections

| Correction | Re-verified by |
|---|---|
| Hosted tree check unconditional | the defective commit's tree rejected through that path in 1.4 s |
| Range rejection accumulation | RI-24, which fails against the old behaviour |
| Ownership atomicity | 15 consecutive 10-way races on Linux, exactly one winner each; 45/45 witnesses on Windows and Linux; three consecutive full Linux runs |
| No wrong-repository operation | the real repository's ownership state verified FREE after every platform run |
| Public hygiene | a leak scan of the new evidence; four leaks found and redacted |

## 4. What remains

The independent reviewer's findings, and any corrections they require. Until
those are resolved, the assurance claims in this commission stop at
"implemented, deployed locally, cross-platform qualified, and corrected against
its own witnesses" — not at "independently verified".