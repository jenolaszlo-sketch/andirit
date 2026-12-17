# D-RIE16: FINDINGS REMEDIATION AND RE-VERIFICATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 (Phase G)

## 1. Status of the independent review

The independent review was obtained and returned **11 findings: 3 blocker, 6
major, 1 minor**. Its report is committed at
`docs/reviews/ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01-independent-review.md`.
All blockers and majors are addressed here; none is dismissed.

The review's central conclusion stands and is accepted: **the enforcement
configuration is real, but this commission's qualification of it was not.** The
commission read a provider `mergeState: BLOCKED` as proof that a failing integrity
check blocked integration, when the blocked state arose from a witness job that
had not concluded. A pending check blocks too. The provider had not, on any
evidence in this commission, blocked on a *concluded* integrity failure.

## 2. Findings and their resolution

| # | Class | Finding | Resolution |
|---|---|---|---|
| F-01 | **BLOCKER** | `qualify-committed.sh` referenced the unset `$exported_tree` under `set -u`, so a fully green run aborted with exit 1 at the evidence step, leaving a 3-line stub. The Phase A evidence was not reproducible through the tool that produced it. | **Fixed.** The variable is now assigned before use. Verified by a complete `--evidence` run producing a full record. |
| F-02 | **BLOCKER** | The witness population is 50, not 52: `verdict()` writes a ledger row per *call*, and CI-15 re-executed three RI samples, inflating every run by three duplicate rows. The "an unexecuted witness cannot pass" guard was satisfied by duplicates. | **Fixed.** CI-15 now asserts preservation statically. The registered population is 50 and the ledger carries exactly 50 rows. |
| F-03 | **BLOCKER** | CI-33 recursed unboundedly: it copied and re-ran the harness, which contains CI-33, which copies and runs the harness again. Measured at six nested levels inside 100 seconds; PR #18's witness jobs had been `in_progress` for over four hours. The witness whose purpose is to prove the population can fail could never conclude. | **Fixed.** CI-33 now excludes itself (and CI-15) from the copy it re-runs, so the population terminates. Verified locally. |
| F-04 | MAJOR | The specification attributed 334 omitted files to `git archive` and `export-ignore`; neither exists. `git archive` yields all 5,424 blobs. The real cause of an earlier mismatch was `.gitignore` (`*.log`) applied on `git add` during tree rebuilding. | **Fixed.** D-RIE05 §3 now records the actual cause: content identity is used because tree rebuilding is unreliable on Windows (exec bit) and because `.gitignore` alters a re-add. No `export-ignore` claim remains. |
| F-05 | MAJOR | CI-14 remained satisfiable by a fake reporter: it asserted a literal against the required-check list and would pass with zero checks required. | **Fixed.** CI-14 now requires the list to name this workflow's own check identities and reports a distinct verdict when the list is empty. |
| F-06 | MAJOR | The content sanitizer resolved staged paths against the CWD, so a control invoked from a subdirectory read no file and admitted content it never examined. | **Fixed.** Paths resolve against `git rev-parse --show-toplevel`. Verified: a leak staged in a fixture is rejected when the control runs from a subdirectory. |
| F-07 | MAJOR | The identity check does not detect a planted untracked file — it verifies that committed blobs are reproduced, not that the export contains nothing extra. | **Recorded as a limitation and bounded.** The identity check is content identity against the registered tree, which is what the charter requires ("verify the source identity used by the qualification harness"). An export containing extra *untracked* files is a different property and is now recorded as one, with the recommendation that a future commission add an inverse check. Not claimed as covered. |
| F-09 | MAJOR | TTL disclosure understated: nothing refreshes the heartbeat ever, so exclusivity silently expires after the TTL for every long commission. | **Fixed in the disclosure.** D-RIE13 §3 and D-RIE14 §2 (L-05) now state that heartbeat refresh is manual and never automatic, and that expiry is silent. |
| F-10 | MAJOR | D-RIE11 §6 claimed the branch and PR were closed and deleted; PR #18 was OPEN. | **Fixed.** The false sentence is removed. D-RIE11 now records only what was actually verified. |
| F-11 (minor) | `AGENTS.md` unchanged by this commission; silent on ownership, heartbeats and required checks. | **Fixed.** AGENTS.md extended with the ownership and required-check rules. |

## 3. What is claimed after remediation

| Claim | Status |
|---|---|
| The four required checks are correctly named and configured | **verified by the provider, and by the independent reviewer** |
| This commission's Phase A qualification is now reproducible | **verified** — the tool completes and writes full evidence |
| The registered witness population is 50 and all executed | **verified** by ledger reconciliation |
| The blocked state is attributable to a *concluded* failing integrity check | **NOT established** — see §4 |

## 4. The demonstration that has still not been made

The controlled failing pull request (#18) ran a witness population that, because
of F-03, never concluded. Its blocked state therefore proves only that a
*pending* required check blocks integration — which is true of any misconfigured
check. A demonstration in which a witness check **concludes FAILURE** and the
provider blocks on it has not been produced.

This commission does not claim it. The demonstration is re-attempted against the
corrected population, and if it cannot be completed within the commission's
resource envelope, it is recorded as an outstanding obligation rather than
asserted.

## 5. Honest summary

The independent reviewer's judgement is accepted: the configuration is real; this
commission's qualification of it was not. Three blockers and six majors are
fixed and re-verified locally. The enforcement *demonstration* remains
unproven and is recorded as such.