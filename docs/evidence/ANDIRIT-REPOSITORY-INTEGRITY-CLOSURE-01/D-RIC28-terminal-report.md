# D-RIC28: TERMINAL OWNER-REVIEW REPORT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01
**Baseline:** `58055e7` (predecessor terminal, verified)
**Local candidate:** `bd632a3` — **not pushed**
**Gate:** sealed terminal owner-review boundary.

---

## 1. Overall disposition

### **B — Technical closure substantially established, with owner-controlled limitations and one incomplete qualification phase**

The technical work is done and qualified: the exposure is classified, the
controls are corrected and cross-platform qualified, exclusive mutation
ownership is implemented and gated, and every claim that this commission cannot
substantiate is labelled rather than asserted.

Three things stop it being A: the owner-controlled remediation decisions, the
absent mandatory enforcement, and the incomplete independent review.

## 2. Per-dimension dispositions

| Dimension | Disposition | Basis |
|---|---|---|
| Historical exposure assessment | **A** | full-history reconciliation; population established exactly; credential scan conclusive |
| Incident remediation | **B** | alternatives prepared and ranked; nothing executed; owner decision (D-RIC07, D-RIC25) |
| Mandatory enforcement | **C→B** | the gap is precisely identified and an exact owner procedure exists (D-RIC08, D-RIC09, D-RIC25 OA-02) |
| Control self-protection | **B** | architecture implemented and witnessed; residual bypass authorities documented, not hidden (D-RIC10, D-RIC11) |
| Mutation ownership | **B** | implemented, gated, 45/45 on two platforms; a Linux-only data race found and fixed (D-RIC12, D-RIC13) |
| Platform qualification | **A** (local) / **not performed** (hosted) | Windows and Linux 45/45; hosted blocked on publication authorisation (D-RIC19) |
| Independent assurance | **incomplete** | commissioned, not returned at seal (D-RIC21, D-RIC22) |
| Canonical integration | **not performed** | push requires OA-01 |

These are not averaged.

## 3. What was independently established

- The incident population is **exactly 2,315 files**, in exactly one revision,
  with no cross-revision duplication, and none in the current tree.
- `scratch-pub/` (385 concurrent-commission files) was **never exposed**.
- **No credential-shaped material exists anywhere in the public history**; five
  candidates classified as false positives with reasoning recorded.
- **The exposure is roughly 450× larger than the incident**: ~1,049 currently
  tracked files disclose the owner's Windows user-profile path and 983 disclose a
  secondary-checkout path. The incident is not the largest disclosure in this
  repository's history; it is the one that was noticed.
- The integrity controls are **executed and not mandatory** — `repo-integrity`
  is not a required status check, direct pushes to `main` are permitted, and
  `enforce_admins` is false.

## 4. What was built and qualified

Exclusive mutation ownership: atomic acquisition, single Windows/WSL2 namespace,
heartbeat staleness, explicit release, token-gated owner recovery, audited
takeovers, and a real gate in the commit-admission path. **45/45 witnesses on
Windows and Linux**, including five consecutive full Linux runs after a
Linux-only data race was found and fixed.

Plus four control corrections, two of which fixed defects that had produced
false assurance: the hosted control was inert, and the range check forgot every
rejection except the last commit's.

## 5. What is prevented, what is not

| Prevented | Not prevented |
|---|---|
| An owner file under a protected path entering a commit | a file under a **new** directory nobody named |
| An out-of-scope change | `git commit --no-verify` locally |
| An add-then-remove range being published | a push merged despite a failed check, because the check is not required |
| Two mutating commissions committing concurrently | an administrator, or anyone who edits the control first |
| A claim file that exists being mistaken for ownership | a process that deletes the claim file |

## 6. Final state

| Item | Value |
|---|---|
| `origin/main` | `58055e7` — unchanged |
| Local commit | `bd632a3` — **not pushed** |
| Working tree | only untracked owner directories; nothing staged |
| Worktrees | 4, none created |
| Tags / packages | none |
| Other repositories | none modified |
| Ownership | **released**; real repository left FREE and uncontaminated |
| Controls bypassed | **none** — three rejections were investigated and obeyed or the scope was extended with a recorded justification |

## 7. What requires the owner

D-RIC25 lists ten decisions. The three that matter most:

1. **OA-01 — authorise publication**, so the hosted witness population runs and the work is preserved.
2. **OA-02 — make `repo-integrity` a required status check**, with the exact procedure and a negative-test verification. This is the single change that turns executed controls into mandatory ones.
3. **OA-06 — targeted redaction of the tracked files that disclose private topology**, because that is where 450× the exposure actually is, and it does not require history rewriting.

**OA-07 (history rewriting) is not recommended** on the evidence available.

## 8. Recommended successor

`PENGHOU-REPOSITORY-GOVERNANCE-ADOPTION-01` (D-RIC24) — after OA-02 lands, so the
capability is adopted portfolio-wide with enforcement already proven rather than
assumed.

## 9. The honest cost

Ten defects were found in this commission's own controls, three of them serious,
and one of them (a control silently acting on the wrong repository) was found
only because a witness happened to exercise a path nobody had designed for. The
ownership race failed intermittently on Linux while passing repeatedly on
Windows. Four private-path leaks were found in the deliverables by the
implementing agent's own hygiene scan. None of these was hidden, and all are
recorded with the fix and the witness that now pins them.

**At the terminal owner-review boundary, execution stops here.**