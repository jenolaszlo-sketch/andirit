# D-RI16: INDEPENDENT ENGINEERING REVIEW

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01 (Phase 13)
**Reviewer:** an independent subagent with fresh context, no access to the
implementing session. It re-derived every git fact itself and reproduced every
bypass in scratch directories outside the repository.

**Full review:** `docs/reviews/ANDIRIT-REPOSITORY-INTEGRITY-01-independent-review.md`
(602 lines, one section per challenge, with a reproduction appendix).

---

## 0. How this review came about, and what it changed

The first version of this deliverable was written **in-session by the agent that
wrote the controls**, and said so. An external reviewer context was then obtained
and the review it produced **overturned three of the in-session review's nine
verdicts** and found two defects that broke the commission's central claim.

The in-session review's conclusion was "fit for purpose, with named residual
risks". The independent review's conclusion was **"not yet"**. The independent
review is correct, and the controls were fixed accordingly.

This is recorded in full because the sequence is the finding: a self-review that
looks adversarial is not an independent review, and the difference was not
cosmetic — it was the difference between a control that appeared to hold and one
that did not.

---

## 1. Findings from the independent review

| # | Challenge | Verdict |
|---|---|---|
| 1 | Can an agent still commit an owner file? | **PARTIALLY** — 5 routes remain |
| 2 | Reconstruction accuracy | **PARTIALLY** — core facts verified, 5 numbers do not reconcile |
| 3 | Evidence leakage | **SUBSTANTIATED** — absolute paths and private topology were committed |
| 4 | Accidental fail-open | **SUBSTANTIATED** — 3 real fail-opens, found by execution |
| 5 | Range detection | **PARTIALLY** — the headline claim is **false** |
| 6 | Operational friction | **SUBSTANTIATED** — 1.9 s ordinary, 18.5 min at incident scale |
| 7 | Witness integrity | **PARTIALLY** — RI-15 passes for the wrong reason |
| 8 | Platform consistency | **PARTIALLY** — one divergence, one dead-code bug |
| 9 | Reported vs actual | **SUBSTANTIATED** — the hosted control is inert |

### The two compounding defects (most serious)

**A. The hosted CI control was inert.** `admit-publication.sh` exited 0 on an
empty outgoing range *before* running the tree-level protected-path check. After
`actions/checkout`, `origin/<branch> == HEAD`, so the range is **always** empty in
CI, which meant the hosted control printed "NOTHING OUTGOING" and exited 0 while
the published tree still carried protected owner paths. The layer the
documentation called "the enforceable one" admitted a re-run of the 2026-12-14
incident.

**B. The range check forgot every rejection except the last commit's.**
`gi_consume_name_status` resets its per-call `GI_REJECTED` flag, so the
per-commit loop in the publication control discarded all earlier verdicts. The
reviewer instrumented this: `after commit 09b2259d : GI_REJECTED=1` →
`after commit 608b96cb : GI_REJECTED=0` → `OUTCOME: ADMITTED`. The add-then-remove
shape — the exact scenario the control was built for — was admitted.

These compounded: the local layer had defect B, the hosted layer had defect A,
and neither caught the other.

### Other substantiated findings

- A CRLF line ending in an admission manifest silently disabled the `protected`
  rule on that line (a genuine fail-**open**).
- The default policy protected only `fixtures/` and `scratch-cc/`, so
  `scratch-pub/` — 385 owner files that appeared during this commission — was
  admitted in the hosted layer.
- The local hooks **failed open** when `tools/repo-integrity` was absent.
- `core.hooksPath` still pointed at the identity hooks, so the integrity hook
  was **not installed in this checkout at all** — the control was documented,
  not deployed.
- Absolute paths and the owner's filesystem topology were committed to a public
  repository.

## 2. Fixes made, and the witnesses that now pin them

| Finding | Fix | Witness |
|---|---|---|
| A — inert hosted control | the tree-level protected-path check runs **unconditionally**, including on an empty range; the empty-range message now states that the check passed | **RI-25** |
| B — range forgets rejections | rejections accumulate across the whole range (`GI_RANGE_REJECTED`) | **RI-24** |
| CRLF manifest fail-open | trailing carriage returns are stripped from every manifest value | **RI-26** |
| `scratch-pub/` unprotected | added to the default policy's protected list | **RI-27** |
| Hooks fail open | a hook whose tools are missing now **fails closed** and refuses | **RI-28** |
| Hooks not installed | `core.hooksPath` set to `.githooks` in this checkout; the identity hooks are chained, not replaced | exercised by every commit in this commission since |
| Evidence leakage | absolute paths replaced with placeholders in all committed deliverables | D-RI06 |
| Dead code | unused `gi_paths_field` removed | — |
| Friction | the per-path `git cat-file` loop replaced with a single `--batch-check` | measured |

RI-24 is the witness that would have caught defect B: it constructs an
add-then-remove pair in which the **second** commit's removal is explicitly
authorized, so only the first commit's addition is inadmissible. Before the fix
that range was admitted; now it is rejected.

## 3. Remaining risk accepted, not solved

1. **Any owner directory not named in the deny-list is unprotected.** The list is
   explicit by design (a broad pattern would conceal legitimate work). Adding a
   new directory is a commission decision, recorded in its manifest.
2. **`git commit --no-verify`.** The hosted layer now genuinely covers it — the
   pushed tree is checked — but only after publication.
3. **Deleting `.githooks`.** Same as above.
4. **`core.autocrlf`-style inherited settings and symlink targets** remain
   outside the control's reach.

## 4. Review conclusion

**Fit for purpose: yes, after the fixes — and the fixes are what makes it so.**
The staged-file control's logic was sound from the start and would have refused
the incident commit. What was broken was everything around it: the range check
could not hold a rejection, the hosted check never ran, the local control was
never installed, and the evidence leaked the owner's filesystem layout.

The most useful thing this review produced is not any single defect. It is the
demonstration that the in-session review of this commission reached a different
conclusion from the independent review of the same code, and that the independent
one was right.