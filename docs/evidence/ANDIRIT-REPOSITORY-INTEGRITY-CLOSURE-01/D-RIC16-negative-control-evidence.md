# D-RIC16: NEGATIVE-CONTROL EXECUTION EVIDENCE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase E)
**Result:** all mandatory negative controls executed and passed on both platforms.

## 1. Principle applied

Every mandatory negative control introduces a real defect or a real attack and
demonstrates that the control **detects** it. A control that cannot detect its
own failure is not a control.

## 2. Negative controls and their demonstrated detections

| ID | Defect or attack introduced | Detection demonstrated |
|---|---|---|
| RI-04 | a protected owner file staged | refused (`protected owner path`) |
| RI-05 | 300 files staged against a 25-file ceiling | refused (population ceiling) |
| RI-07 | a tracked file deleted without authorization | refused (unauthorized deletion) |
| RI-08 | an unauthorized rename | refused (out of scope) |
| RI-12/13 | manifest absent / malformed | control error, exit 2, never an admission |
| RI-14/15 | an outgoing commit that added unauthorized content, later removed | refused across the whole range |
| RI-21 | a commit containing a change that was never admitted | refused by reconciliation |
| RI-22 | the installed hook presented with the incident's own pattern | commit refused |
| RI-24 | an add-then-remove range where only the addition is inadmissible | refused |
| RI-25 | an empty outgoing range while the tree carries a protected path | refused (the hosted path) |
| RI-26 | a manifest written with CRLF line endings | still refused — the rule is not silently disabled |
| RI-28 | a hook installed with its tools missing | fails closed |
| CI-01 | a second acquisition while one is held | refused |
| CI-02 | ten concurrent acquisitions | exactly one wins |
| CI-05 | a mutating commit while another commission owns | refused by the ownership gate |
| CI-06 | an abandoned claim with a 1-second TTL | detected stale and audited |
| CI-07 | recovery without an owner token | refused |
| CI-09 | hooks installed, control tools absent | fails closed |
| CI-10 | an integrity control modified outside scope | refused |
| CI-12 | an internal receipt directory staged | refused |
| CI-13 | a staged report containing an absolute workstation path | refused by content scan |
| CI-16 | a hand-written ownership claim with no valid nonce | confers nothing; a real acquisition is refused as in-progress |
| CI-17 | a stale takeover | appears in the audit log; a takeover with zero records would be a failure |

## 3. Negative controls that found real defects during development

Recorded because a negative control that has never caught anything is not yet
evidence: ten defects in the controls were found by these witnesses during this
and the predecessor commission, including the two that invalidated the
predecessor's central claim (D-RIC14 §2).

## 4. What no negative control covers

- A determined or privileged attacker who edits the control before running it.
- A `git commit --no-verify` from a checkout whose hooks are removed.
- A push that is merged despite a failed hosted check, because the check is not
  required (D-RIC09).