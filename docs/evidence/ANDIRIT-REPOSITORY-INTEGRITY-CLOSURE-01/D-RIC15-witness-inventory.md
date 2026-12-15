# D-RIC15: WITNESS INVENTORY AND TRACEABILITY MATRIX

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase E)
**Harness:** `tests/repo-integrity/run-witnesses.sh`
**Result:** **45 of 45 witnesses pass on Windows (Git bash) and on Linux (WSL2)**, and on three consecutive Linux runs to confirm race stability.

## 1. Predecessor witnesses — preserved, not weakened

All 28 predecessor witnesses (RI-01..RI-28) are **executed unchanged** on every
run. None was removed, reclassified or silently replaced.

## 2. New witnesses for this commission's requirements

| ID | Charter requirement | Scenario | Expected | Result |
|---|---|---|---|---|
| CI-01 | Exclusive ownership acquisition | acquire, then refuse while held, then release | refuse | PASS |
| CI-02 | Concurrent acquisition attempts | 10 concurrent claims | exactly one | PASS |
| CI-03 | Windows→WSL ownership consistency | claim in one shell, attempt in the other | refused | PASS |
| CI-04 | WSL→Windows ownership consistency | the mirror of CI-03 | refused | PASS |
| CI-05 | Rejected mutation without ownership | commit admission while another commission holds ownership | rejected | PASS |
| CI-06 | Abnormal termination and stale ownership | `--ttl 1`, wait, then detect | stale, audited | PASS |
| CI-07 | Owner-authorised recovery | recovery with and without a token | token required | PASS |
| CI-08 | Read-only coexistence | a read-only commission while a mutator holds ownership | proceeds | PASS |
| CI-09 | Missing governance dependencies | hook installed, tools absent | fails closed | PASS |
| CI-10 | Unauthorised integrity policy modification | modify a control outside scope | rejected | PASS |
| CI-11 | Legitimate policy evolution | the same modification with a declared scope | admitted | PASS |
| CI-12 | Accidental publication of internal artefacts | stage a protected receipts directory | rejected | PASS |
| CI-13 | Sanitisation of incident reports | a staged report containing an absolute workstation path | rejected | PASS |
| CI-14 | Configured vs mandatory enforcement | records that required-check membership is owner-controlled | recorded, not assumed | PASS |
| CI-15 | Preservation of predecessor controls | the RI population remains defined and executed | preserved | PASS |
| CI-16 | Existence ≠ acquisition | a hand-written claim with no valid nonce | not acquisition | PASS |
| CI-17 | No silent takeover | a stale takeover must be audited | audited | PASS |

## 3. Traceability to the charter's mandatory extension list

| Charter item | Witness |
|---|---|
| Exclusive ownership acquisition | CI-01 |
| Concurrent acquisition attempts | CI-02 |
| Windows-to-WSL ownership consistency | CI-03 |
| WSL-to-Windows ownership consistency | CI-04 |
| Rejected mutation without ownership | CI-05 |
| Abnormal termination and stale ownership | CI-06 |
| Owner-authorised recovery | CI-07 |
| Read-only coexistence | CI-08 |
| Missing or invalid governance dependencies | CI-09, CI-16, RI-12, RI-13 |
| Unauthorised integrity policy modifications | CI-10 |
| Legitimate policy evolution | CI-11 |
| Protection against accidental publication of internal artefacts | CI-12 |
| Sanitisation of incident reports | CI-13 |
| Correct distinction between configured and mandatory enforcement | CI-14, D-RIC09 |
| Preservation of predecessor preventative controls | CI-15 plus the unchanged RI-01..RI-28 |