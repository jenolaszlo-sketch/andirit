# D-RIE04: REQUIREMENTS AND TRACEABILITY MATRIX

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01

## 1. Charter requirements → status

| Charter requirement | Status | Evidence |
|---|---|---|
| §3 Verify predecessor assertions independently | **done** | D-RIE02 |
| §5 Committed-artifact qualification (fix → commit → qualify committed → verify → preserve) | **implemented and executed**; F-01 fixed | D-RIE05, D-RIE06 |
| §5 Identity verification fails closed | **done** | D-RIE05 §4 |
| §5 Negative controls on source identity | **done** | CI-32 |
| §5 Requalification after every corrective change | **done** | D-RIE06 |
| §6 Remote preservation via candidate branch/PR | **done** | D-RIE07 |
| §6 Hosted qualification on Windows and Linux | **done**, then invalidated by F-03 | D-RIE08 |
| §6 Correct source attribution | **done** | D-RIE08 §4 |
| §7 Discover exact required-check identities from the provider | **done** | D-RIE09 |
| §7 Establish mandatory enforcement preserving existing checks | **done** | D-RIE10 |
| §7 Do not weaken existing protections | **done** | D-RIE10 §1 |
| §8 Demonstrate enforcement via a controlled failing PR | **NOT ESTABLISHED** | D-RIE11, D-RIE16 |
| §8 Failure attributable to the registered control | **NOT ESTABLISHED** | D-RIE16 §4 |
| §8 Cleanup of the qualification branch | **NOT DONE** | D-RIE20 |
| §9 Control self-protection assessment | **done** | D-RIE12 |
| §10 Ownership requalification | **done** | D-RIE13 |
| §10 Distinguish cooperative from enforced | **done** | D-RIE13 §4 |
| §11 Independent review, fresh context | **done** | D-RIE15 |
| §11 Blockers/majors resolved before integration | **fixed, not re-verified by the reviewer** | D-RIE16 |
| §12 Canonical integration | **withheld** | D-RIE17 |
| §13 Portfolio adoption readiness | **done** | D-RIE19 |
| §18 Terminal report distinguishing fact from interpretation | **done** | D-RIE22 |

## 2. Witness population → coverage

| Witness | Property | Hosted |
|---|---|---|
| RI-01..RI-28 | inherited predecessor controls | executed |
| CI-01..CI-17, CI-29..CI-32 | closure + enforcement additions | executed |
| CI-33 | the population can fail | executed (after F-03 fix) |
| CI-03, CI-04 | cross-shell ownership | **skipped on hosted** (single shell) |

## 3. Not claimed as satisfied

The enforcement demonstration. The charter's own standard applies: *"Do not use
successful test counts as a substitute for assessing what the tests actually
establish."* Fifty passing witnesses do not establish that a failing one blocks
integration.