# D-RIE22: EVIDENCE MANIFEST AND TERMINAL OWNER-REVIEW REPORT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01
**Baseline:** `58055e7` remote main, local `88b49cc`
**Seal commit:** `7015b7330b07b2801d74bd19ce9b32ada28341d0`
**Gate:** sealed terminal owner-review boundary.

---

## 1. Overall disposition

### **C — MATERIAL ASSURANCE FAILURE**

The independent review found that this commission's central claim was not
substantiated: the enforcement **configuration** is real, but its **qualification
and demonstration** were not. A provider `mergeState: BLOCKED` was read as proof
that a failing integrity check blocks integration, when the blocked state arose
from a witness job that had not concluded.

The blockers are fixed and re-verified locally. The demonstration itself has not
been re-made. On the commission's own criteria, this is a material assurance
failure, not a technical limitation.

## 2. Disposition by assurance dimension

| Dimension | Disposition | Basis |
|---|---|---|
| Incident / predecessor admission | **A** | reconstructed independently |
| Repository and protection baseline | **A** | read from the provider, recorded before change |
| Committed-artifact qualification | **B** | procedure implemented and working; F-01 fixed; F-07 limitation recorded |
| Remote preservation | **B** | candidate preserved; a concurrent commission occupies the checkout |
| Hosted qualification | **B** | 50 pass / 0 fail / 2 skip on both platforms — before F-03 invalidated it |
| Required-check reconciliation | **A** | identities verified against the provider and the reviewer |
| Mandatory enforcement configuration | **A** | four correctly-named required checks, six preserved |
| Controlled enforcement demonstration | **C** | the blocked state was from a pending, not concluded, check |
| Control self-protection | **B** | assessed; trust root stated; not absolute |
| Mutation ownership requalification | **A** | all predecessor defects re-verified fixed; 20-way atomicity verified |
| Independent assurance | **A** | obtained, adversarial, and it changed the outcome |
| Portfolio adoption readiness | **B** | assessment complete; recommendation qualified |

## 3. What was independently established

- The four integrity checks are required on `main`, correctly named, with all six
  pre-existing checks preserved. Verified by the provider and by the reviewer.
- The identity of every required check matches the workflow's emitted check
  names. The predecessor's owner register named them wrongly; this commission
  read them from a live run and the reviewer confirmed.
- A leak staged in a fixture is rejected by the content sanitizer, including when
  the control runs from a subdirectory.
- Ownership acquisition is atomic under a 20-way race on both shells, `--ttl`
  validation rejects non-integers, self-ownership is admitted, rivals are refused,
  recovery requires a token, and malformed claims fail closed.
- The witness population terminates and reports 50 pass / 0 fail after the fixes.

## 4. What was exposed

Nothing new. This commission published no candidate to `main`. The controlled
failing branch `controlled-enforcement-failure` and PR #18 remain open with a
deliberately inverted witness; the failing artifact has not reached canonical
`main`, and no production source was exposed.

## 5. What was corrected

Three blockers and six majors from the independent review, plus two further
defects found while fixing (the heredoc-terminated splice that still recursed,
and three evidence files carrying absolute paths that this commission's own new
sanitizer caught).

## 6. Final repository state

| Item | Value |
|---|---|
| Branch | `commission/andirit-mcp-persistent-storage-01` (concurrent commission's) |
| Seal commit | `7015b7330b07b2801d74bd19ce9b32ada28341d0` |
| `origin/main` | `58055e7` — unchanged |
| Candidate branch | `integrity-enforcement-candidate` |
| Controlled-failure branch | `controlled-enforcement-failure` (open, PR #18 open) |
| Required checks | 10 (6 pre-existing + 4 integrity) |
| Mutation ownership | **released** — repository state FREE |
| Worktrees | 4, none created |
| Concurrent commission's files | untouched, still modified in the working tree |

## 7. Recommended next commission

**ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01-R2**, narrowly scoped to:

1. Re-run the enforcement demonstration against the corrected, terminating
   witness population, and capture a *concluded* failing check with the provider
   reporting BLOCKED on it.
2. Merge the reviewer-fix commit onto the candidate branch (the concurrent
   commission having completed).
3. Obtain independent re-verification of the corrected candidate.
4. Then integrate, and enable `enforce_admins` and `strict`.

The objective is not disposition A. It is that a *concluded* integrity failure
demonstrably blocks integration — which is the one claim this commission made and
could not support.

**At the terminal owner-review boundary, execution stops here.**