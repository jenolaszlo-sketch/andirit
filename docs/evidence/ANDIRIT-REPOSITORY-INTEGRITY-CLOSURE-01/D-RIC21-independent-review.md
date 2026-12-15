# D-RIC21: INDEPENDENT ENGINEERING REVIEW

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase G)

## 1. Status: COMMISSIONED, IN PROGRESS AT SEAL

A genuinely independent reviewer was commissioned with fresh context and an
adversarial brief: to re-derive the exposure figures itself, to re-read the
branch protection configuration, to reproduce the ownership atomity and
fail-open behaviour in scratch repositories, to test cross-platform behaviour
under both shells, to challenge witness integrity, and to compare every
assurance claim against the code and the repository.

**The reviewer had not returned findings at the moment this evidence was
sealed.** Its output, when it arrives, belongs in
`docs/reviews/ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01-independent-review.md` and
in D-RIC22.

This is recorded rather than papered over: **Phase G is incomplete**, and this
commission's disposition accounts for it (D-RIC28 §2).

## 2. What was reviewed by the implementing agent, and is not independent

A self-assessment was performed against the charter's Phase G challenge list. It
is **not** a substitute for independent review and is not counted as one. Its
conclusions are:

| Challenge | Self-assessed answer |
|---|---|
| Exposure classification completeness | the full-history scan covers every reachable revision; five credential-shaped candidates classified as false positives with reasoning; blind spots stated |
| Sensitive evidence handling | restricted set is local; four private-path leaks found by the implementing agent's own scan and redacted |
| Mandatory enforcement claims | **withheld** — the controls are executed, not mandatory (D-RIC09) |
| Integrity control trust boundaries | documented, including five residual bypass authorities (D-RIC10 §3) |
| Ownership acquisition atomicity | verified over 15 consecutive 10-way races on Linux and repeated runs on Windows |
| Cross-platform ownership behaviour | CI-03/CI-04 executed in both directions from both platforms |
| Stale ownership and recovery semantics | CI-06, CI-07, CI-17 |
| Interference with concurrent commissions | the mechanism's purpose; but a self-assessment cannot prove it prevents interference the assessor has not observed |
| Negative-control effectiveness | ten control defects found by these witnesses during development |
| Predecessor regression preservation | RI-01..RI-28 unchanged and executed (D-RIC20) |
| Public repository hygiene | scanned; four leaks found and redacted |
| Accuracy of terminal assurance claims | every withheld claim is labelled (D-RIC09, D-RIC19, D-RIC28) |

## 3. Why the self-assessment is not the deliverable

The predecessor commission's in-session review reached "fit for purpose"; the
independent review that followed overturned three of its nine verdicts and found
two defects that invalidated its central claim. **Self-assessment has already
been shown, in this repository, to be unreliable.** Phase G is therefore recorded
as incomplete rather than discharged by assertion.

## 4. What the independent review must resolve before disposition A

1. Whether the exposure classification is complete or misses a class.
2. Whether any assurance claim is overstated.
3. Whether the ownership mechanism fails open in a way the witnesses do not cover.
4. Whether the closure evidence leaks anything.