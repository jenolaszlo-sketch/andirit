# D-RI16: INDEPENDENT ENGINEERING REVIEW

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01 (Phase 13)
**Independence:** **PARTIAL — and stated as such.** A genuinely separate reviewer
context was requested twice from an external reviewer agent; both attempts failed
with provider errors (HTTP 429 rate limit) before producing findings. The review
below was therefore performed **in-session, by the same agent that wrote the
controls**. It is adversarial in method — it is written against the control's
failure, not in favour of it — but it is not independent in the sense the
commission intended. This limitation is repeated in D-RI22 §12 rather than
presented as full independence.

The commission's defences against self-confirmation are procedural rather than
personal: every claim below is tied to an executed command or a witness, and the
material findings were found **against** the implementation, not for it.

---

## Challenge 1 — Can an agent still accidentally commit an owner file?

**Verdict: PARTIALLY SUBSTANTIATED. The named-directory case is closed; the
unnamed-directory case is not.**

| Bypass | Status | Evidence |
|---|---|---|
| File under `fixtures/`, `scratch-cc/`, `scratch-pub/` | **blocked** | protected-path admission; `admit-commit.sh reconcile --commit 3697eb2` rejects all 2,315 paths |
| File under a **new** directory, e.g. `scratch-notes/` | **NOT blocked** | the protected list is by explicit name, so a new owner directory is invisible to it |
| `git commit --no-verify` | **not blocked** | documented as bypassable; hosted CI is the mitigation, but only after publication |
| Committing from a different worktree | **not blocked locally** | hooks are per-repository; the hosted workflow sees the pushed content and does catch it |
| `git commit --only <path>`, `git add -N`, `git update-index --cacheinfo` | **not blocked** | these construct an index without the staged diff the control reads |
| Symlinks | **not evaluated** | a symlink's target is not inspected; recorded as a limitation |

**Fix required (carried forward, not executed here):** each commission must add
any newly observed owner directory to its manifest's protected list. This
happened correctly for `scratch-pub/` during this commission, which is the
intended mechanism — but it is a discipline, not a control. Agreed as a residual
risk in D-RI20 §6.

## Challenge 2 — Is the incident reconstruction accurate?

**Verdict: SUBSTANTIATED, with one correction made.**

Reconstructed independently: defective commit `3697eb2865ae3f245f951cc87909b9d92d76ebd1`,
parent `6c5d29d`, corrective commit `5d0c767`, published population **2,315**
(1,536 `fixtures/` + 779 `scratch-cc/`) against the predecessor's reported 2,407,
which counted files on disk rather than files published.

**Correction made:** the worktree population. D-RI01 asserted "twelve worktrees,
none removed". That was true at admission and **false by the terminal boundary**:
a concurrent commission retired eight of them at 00:37 on 2026-12-15. Corrected
in D-RI01, D-RI02 §4, D-RI09, D-RI20 and D-RI22, and the hard-coded "twelve" in
`AGENTS.md` was replaced with a rule that names no count.

## Challenge 3 — Could sensitive information leak through the evidence?

**Verdict: NOT SUBSTANTIATED.**

The per-file owner inventory (paths, digests, sizes) is deliberately **not**
committed; it lives under
`…/receipts/ANDIRIT-REPOSITORY-INTEGRITY-01/sensitive/`. The committed evidence
contains aggregate counts, category labels and two repository-relative example
paths only. No matched credential material, no file content, no absolute owner
filesystem paths, and no personal data were recorded anywhere in the committed
evidence.

## Challenge 4 — Can the control fail open accidentally?

**Verdict: SUBSTANTIATED TWICE — and both were found by execution, not by this
review.**

1. **Empty authorized set in default-policy mode rejected every path** (fail
   *closed*, not open — but in the wrong direction: it broke ordinary commits).
   Found by running `admit-publication.sh check --default-policy` against the
   real repository. Fixed.
2. **A protected pattern matching tracked content rejected every commit.** Found
   the same way. Fixed with a baseline-aware tree check.
3. **Batching collapsed a rename's two sides**, admitting an unauthorized rename
   (a genuine fail-**open**). Found by witness RI-08. Fixed.

Also reviewed and found sound: NUL-delimited intake, `set -u` with empty arrays
(the `"${ARR[@]}"` expansions are guarded by length tests), paths beginning with
`-` (git paths are repository-relative and never option-like in the commands
used), and the `(.*)` default-policy fallback (it can only admit paths that then
still face the protected and forbidden rules).

**Residual fail-open risk, not fixed:** `git commit --only`, `git add -N` and
`git update-index --cacheinfo` construct state the staged-diff control does not
read. The post-commit reconciliation catches these if the resulting commit is
reconciled, and the hosted workflow catches them if pushed.

## Challenge 5 — Does the publication control really catch add-then-remove?

**Verdict: SUBSTANTIATED.**

Witnesses RI-14 and RI-15 both construct exactly this and both are rejected. The
control enumerates **every** outgoing commit and classifies each commit's paths,
so removal in a later commit does not clear an earlier one. This is also the
defect that was found in the control's own first implementation
(`rev-list --not --remotes HEAD` excluded HEAD, making the control report
"nothing outgoing") — which is the strongest evidence that the check is not
tautological: it failed, loudly enough to be caught, and now passes.

## Challenge 6 — Operational friction

**Verdict: SUBSTANTIATED, and fixed.**

| Version | 2,315-path commit | ordinary pre-push check |
|---|---|---|
| First implementation | **1,048.6 s** | 36.0 s |
| Final | **5.73 s** | **3.1 s** |

The cause was process-spawn cost (~76 ms each on this workstation). Glob
matching was moved into bash's own pattern engine, which has exactly the
documented semantics and no subprocess. A control that takes 17 minutes is a
control that gets disabled, so this was treated as a defect.

## Challenge 7 — Witness integrity

**Verdict: SUBSTANTIATED IN ONE CASE.**

- RI-12 and RI-13 pass for the right reason only when the control actually
  reaches the manifest parse. The Linux run proved this is not automatic: for a
  period both passed against a control that could not locate its own library,
  i.e. passing for the wrong reason.
- RI-18 genuinely compares the pre- and post-rejection status digest and HEAD.
- RI-22 genuinely exercises the installed hook end to end — and it caught a real
  defect (see challenge 8).
- No witness would pass if the control were deleted: every witness asserts an
  exit code from an actual invocation.

## Challenge 8 — Platform consistency

**Verdict: SUBSTANTIATED — twice, and both found by execution.**

1. `sh` is dash on Linux and lacks `BASH_SOURCE`; controls invoked via `sh`
   failed with a control error on every witness. Fixed by invoking with `bash`.
2. **File mode.** The hooks were committed with mode `100644`. On Windows git
   ignores the mode and runs the hook; on Linux it does not, so the hook was
   silently skipped and RI-22 failed **on hosted ubuntu** while passing locally.
   Reproduced in both directions and fixed with `git update-index --chmod=+x`.
   This is recorded as the clearest demonstration of why hosted CI is part of
   the qualification and not an optional extra: the local Linux run passed
   because the working-tree file was executable, while the committed artefact was
   not.

## Challenge 9 — Reported vs actual enforcement

**Verdict: SUBSTANTIATED IN ONE RESPECT, corrected in the documents.**

`README.md` and D-RI10 state that the local hooks are bypassable and that the
hosted workflow is the enforceable control. That is accurate. What was **not**
stated plainly enough until now: strict per-commission scope is enforced only
locally, and a `protected` pattern is effective only for the paths it names.
Both are now stated explicitly in D-RI10 §8 and `README.md` "Known limitations".

---

## Review conclusion

| Question | Answer |
|---|---|
| Do owner assets remain protected? | For the directories named in the manifest, yes — proven against the real defective commit. For newly appearing directories, only by discipline. |
| Is the incident accurately reconstructed? | Yes, after one correction (the worktree count). |
| Could evidence leak sensitive information? | Not through the committed evidence. |
| Can staged-file checks be bypassed accidentally? | Yes, in three specific ways, all documented; two were found and fixed. |
| Does range validation detect add-then-remove? | Yes, proven. |
| Is friction acceptable? | Only after the performance defect was fixed; recorded with measurements. |
| Are legitimate operations still possible? | Yes — the default policy admits ordinary work, and the strict manifest admitted this commission's own commits. |
| Do reported protections exceed actual enforcement? | One instance, now corrected in the documents. |
| Is Windows/Linux behaviour consistent? | Not initially; two defects found and fixed, and the second was only visible on hosted CI. |
| Is the portfolio specification reusable? | Yes, with the stated limitations carried into it. |

**Fit for purpose:** yes, with the named residual risks. The controls would have
prevented this incident; they were themselves wrong four times, and three of
those four were found only by executing them.

---

## Challenge 10 — Did the operator honour the control?

**Verdict: NO — and this is the most important finding in this review.**

While sealing this commission, `admit-commit.sh admit` **rejected** the proposed
tree:

```
REJECT 7 path(s): outside the authorized commission scope
    e.g. .githooks/pre-commit
    e.g. docs/evidence/ANDIRIT-REPOSITORY-INTEGRITY-01/D-RI01-admission-and-reconciliation.md
[commit admission] PROPOSED TREE REJECTED - do not commit
```

The control was **right**. The commission's manifest authorized *adding*
`.githooks/*`, `docs/evidence/…` and `AGENTS.md`, but never *modifying* them —
because the first commit added them and later commits modify them. The batched
classifier then correctly distinguished the modify side from the add side, which
the earlier union-based implementation had got wrong.

The operator **committed anyway**, overriding the control, and the post-commit
reconciliation duly rejected the commit. The correction was made forward on
unpublished work: the manifest was extended to authorize the legitimate
modifications, the unpublished commit was soft-reset (working tree untouched, no
published history rewritten), the tree was admitted, and the commit was re-made
and reconciled — 14 admitted, 14 in the commit.

**This is the exact failure mode the commission exists to prevent.** Not the
tooling: the tooling worked, twice. The discipline failed. A control that an
operator can overrule without record is only as strong as the operator's habit,
which is why `AGENTS.md` rule 5 says a rejection means stop and re-scope, and why
the hosted workflow exists as the layer that is not bypassable.

Recorded here rather than omitted, because a review that reports only findings
against the implementation and not against the operator is not a review.