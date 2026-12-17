# D-RIE15: INDEPENDENT REVIEW

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 (Phase G)

## 1. Status: OBTAINED

A genuinely independent reviewer with fresh context was commissioned, given the
commission's normative requirements and evidence locations, and instructed to
inspect the actual candidate source, configuration and provider state rather than
implementation summaries. Its full report is committed at
`docs/reviews/ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01-independent-review.md`
(11 findings: 3 blocker, 6 major, 1 minor).

## 2. Findings by class

| Class | Count | IDs |
|---|---|---|
| Blocker | 3 | F-01 (evidence path crashes), F-02 (ledger inflation), F-03 (unbounded recursion) |
| Major | 6 | F-04 (wrong `export-ignore` claim), F-05 (tautological CI-14), F-06 (subdirectory sanitizer bypass), F-07 (identity check doesn't bound additions), F-09 (TTL disclosure), F-10 (false cleanup claim) |
| Minor | 1 | F-11 (`AGENTS.md` unchanged) |

## 3. The finding that changed the commission

> *"The provider has never, on any evidence in this commission, blocked on a
> concluded integrity-check failure."*

The reviewer established that a `mergeState: BLOCKED` observation is consistent
with at least two unrelated causes — a pending required check, and an unrelated
failing workflow — and that this commission had not distinguished them. Both open
pull requests were BLOCKED for non-integrity reasons (PR #17: a pre-existing
macOS test failure; PR #18: a witness job that never concluded).

This commission's central claim was therefore unsupported. The disposition is C
rather than B as a direct result.

## 4. Resolution status

| Class | Resolved | Re-verified by the reviewer |
|---|---|---|
| Blocker | **yes** — all three fixed and verified locally | **no** — the reviewer had completed before the fixes |
| Major | **yes** — all six fixed or bounded | **no** |
| Minor | **yes** | **no** |

The charter requires that blockers and majors be corrected **and independently
re-verified** before canonical integration. The corrections are made; the
independent re-verification is outstanding, which is one reason integration was
withheld (D-RIE17).

## 5. What the review confirmed as sound

- The four required-check identities and the preservation of all six pre-existing
  checks.
- The ownership primitives, which the reviewer verified independently: 20-way
  atomicity, `--ttl` validation, the self-ownership and manifest-argument gates,
  and empty-claim recovery — the predecessor's F-01/F-02/F-03/F-08 are genuinely
  fixed.

## 6. Honest statement

The reviewer's judgement is accepted in full: *"The configuration: yes. The claim
it was qualified: no."* This commission's net-new claims did not survive
inspection, and the review is the reason the commission's own disposition is
honest rather than favourable.