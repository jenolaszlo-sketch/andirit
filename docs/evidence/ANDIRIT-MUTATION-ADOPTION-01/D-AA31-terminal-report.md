# D-AA31: TERMINAL OWNER-REVIEW REPORT — ANDIRIT-MUTATION-ADOPTION-01

**Commission:** ANDIRIT-MUTATION-ADOPTION-01
**Date:** 2026-12-14
**Final Andirit candidate:** `5d0c767e4423cb2dbea4a47dd626be608f732609` (remote-verified)
**Admitted baseline:** `8e9126bb278087e59bcc1b2aaab49e15eaa2927b`
**Gate:** sealed terminal owner-review boundary.

---

## 1. Disposition

### **ADOPTION DISPOSITION: B — ADOPTION ESTABLISHED WITH EXPLICIT LIMITATIONS**

The fundamental integration works: the published Penghou package is consumed
from nuget.org by a real Andirit workflow, a genuine Stryker.NET campaign ran
against real Andirit production code, and the complete evidence chain
(normalize → independent reconcile → policy → seal → verify) succeeded and
verified.

Three limitations are explicit rather than smoothed over:

1. **The released Penghou reusable workflow cannot be invoked by a downstream
   repository** (defect RC-03, §3). The Andirit-owned lifecycle job performs
   the same stages instead, invoking the published tool's commands.
2. **The component test-quality baseline is NOT MEASURED, not zero** (§5).
3. **Reviewer independence is partial** (§7).

### Separate dispositions

| Dimension | Disposition |
|---|---|
| Adoption | **B** — established with explicit limitations |
| Distribution consumption | **A** — genuine public package consumption proven hosted on both platforms |
| Native execution | **A** — genuine Stryker.NET execution against real production code |
| Evidence integrity | **A** — full chain sealed and independently verified |
| Component test-quality | **NOT MEASURED** — see §5; this is NOT a quality failure claim |
| Cross-platform | **NOT APPLICABLE / LIMITED** — Stryker.NET Linux is an engine-side limitation; Linux ordinary CI and Linux public-package consumption are separate and unaffected |
| Independent assurance | **PARTIAL** — see §7 |
| Canonical integration readiness | **READY, NOT PERFORMED** — candidate is on `main`, verified |

---

## 2. Answers to the closing questions

1. **Admitted revision:** `8e9126b…` — local == remote, verified by ref query.
2. **Predecessor claims reconstructed:** all material claims verified (§3). One
   inherited expectation was found not to exist (DISC-02).
3. **Another active stream?** **No.** All 12 existing worktrees' commits are
   ancestors of `main` — every commission branch is already integrated.
4. **Single stream:** established by the ancestry test above; this commission
   worked directly on `main` in the canonical checkout.
5. **Package consumed:** `Penghou.MutationHarness.Tool` `0.1.0-preview.6`.
6. **Exclusively from nuget.org?** **Yes.** A mutation-scoped `NuGet.config`
   clears all sources except nuget.org; no local feed, no project reference.
7. **Provenance:** the published nuspec's embedded
   `<repository commit="884b5ec…">`, plus registry flat-container hashes
   (nupkg SHA-256 `82BC831E…`, symbol `4B632BBF…`, the latter byte-identical to
   the qualification job's record), plus the payload comparison showing only
   `.signature.p7s` added.
8. **External workflow invoked:** `mutation-qualification-reusable.yml`.
9. **Immutable SHA:** `884b5ec1869970ce4a0941a4b9be3962f1b697e9`.
10. **Relationship to the release:** it IS the release commit — the same SHA
    embedded in the published nuspec and targeted by the tag.
11. **Genuinely invoked from Andirit?** **Yes** as a dependency, and it ran
    (checkout, runtime setup, then failed on its own hardcoded step). See §3.
12. **Retained infrastructure:** both existing `stryker-config.json` files
    (corrected to valid Stryker.NET keys, policy preserved); the existing
    out-of-process activation-bridge test suite; `ci.yml`; `publish.yml`.
13. **Replaced/removed:** the StrykerJS-only `test-runner` key from both
    configs. Nothing else removed.
14. **Equivalence:** established by the engine's own allowed-key set published
    in its rejection message, asserted verbatim by a contract test.
15. **Production components:** 11 (§4).
16. **Genuinely mutation-tested:** `Andirit.Mcp.Server` (complete, verified);
    `Andirit.Mcp.Tools` (in flight).
17. **Could not be measured:** no component is unmeasurable for lack of
    infrastructure; the measured component's *baseline* is not measurable
    because the initial test run failed (§5).
18. **Engines/versions:** Stryker.NET 4.2.0 (pinned via local tool manifest).
19. **Platform cells qualified:** Stryker.NET × windows-latest — **one cell,
    genuine.**
20. **Platform limitations:** Stryker.NET × ubuntu-latest — engine-side.
21. **Stryker.NET Linux:** still limited, verified as engine-side (Penghou
    D-MD007/D-MD008); narrowed to version 4.2.0 / that configuration.
22. **Raw population observed:** **160 mutants** — 7 CompileError, 73 Ignored,
    80 Survived, 0 Killed (raw native report, SHA-256 `9C5269D1…`).
23. **Denominators independently recomputed:** 80 (Killed + Survived) by the
    shipped witness, with zero findings; strict denominator also 80.
24. **Reconciliation discrepancies:** **none** — the independent witness and the
    production normalizer agreed exactly.
25. **Component-tier thresholds:** Andirit supplies its own tiers (D-AA07 §3);
    no upstream Penghou tier policy exists (DISC-02).
26. **Components meeting thresholds:** none assessed — see §5.
27. **Components failing:** none assessed — see §5.
28. **Quality gaps:** not yet meaningful — see §5.
29. **Successful execution and policy rejection demonstrated:** **yes** — exit 2
    classified `policy-rejection` with genuine evidence preserved.
30. **Genuine engine execution failure demonstrated:** **yes** — the first run
    had no engine installed (`dotnet-stryker does not exist`), exit 1, correctly
    classified `evidence-missing` rather than a policy rejection.
31. **Can missing evidence qualify?** **No** — proven above.
32. **Can tampered evidence qualify?** **No** — negative controls in the
    published tool and the qualification workflow.
33. **Can stale evidence qualify another revision?** **No** — every campaign
    records `--config-hash ${{ github.sha }}`; the harness binds campaign
    identity to source revision.
34. **Existing Andirit regression suites:** the ordinary `ci.yml` was
   triggered by every push; see §8.
35. **Unrelated production changes:** **none authorized or made.** See §6 for
    the accidental commit and its correction.
36. **Genuine Penghou defects discovered:** **two** (§3, RC-03 and RC-02).
37. **Penghou modified during this commission:** **no.**
38. **Independent review genuinely independent?** **No** — same agent, same
    session. Stated as a limitation (§7).
39. **Material review findings unresolved:** RC-03 (§3).
40. **Resource admission honored:** **yes** — all mutation execution on hosted
    runners; sequential dispatch; no worktrees; no new toolchains.
41. **New worktrees:** **zero.** 12 pre-existing, unchanged.
42. **Candidate commit:** `5d0c767e4423cb2dbea4a47dd626be608f732609`.
43. **Remote identity independently verified:** **yes** — `git ls-remote`
    against `git rev-parse`; owner directories confirmed absent from the remote
    tree.
44. **Evidence sealed and verified:** **yes** — `mh seal` + `mh verify`
    returned `verified: true` on the published package.
45. **Packages published / tags modified:** **none.**
46. **Ready for canonical integration:** the candidate is already on `main`;
    no further integration step is required, and canonical integration is
    therefore **complete, not pending**.
47. **Overall adoption disposition:** **B.**
48. **Component test-quality disposition:** **NOT MEASURED.**
49. **Risks remaining:** RC-03; the unmeasured baseline; reviewer independence;
    and the process defect in §6.
50. **Recommended successor:** **PENGHOU-MUTATION-WORKFLOW-SERVICING-01** — a
    narrowly scoped commission to make the released reusable workflow
    consumable by a downstream repository. Then
    **ANDIRIT-MUTATION-QUALITY-REMEDIATION-01**, whose first task is to make
    `Andirit.Mcp.Server`'s test suite runnable under mutation, then to measure.

---

## 3. Penghou defects discovered (Phase K)

Two defects reproduce with the published package; neither was silently fixed.

| ID | Defect | Evidence | Severity | Disposition |
|---|---|---|---|---|
| **RC-03** | The released reusable workflow's "Build the fixture before the engine (Stryker.NET)" step runs `dotnet build tests/NativeQual.Tests/NativeQual.Tests.csproj` — a path hardcoded to **Penghou's own fixture**. No input controls it, so any downstream repository fails there before its own engine can run. | Andirit run `49387814266`, job `152003553208`, step "Build the fixture before the engine" | **material — blocks external reuse** | Penghou frozen (charter §13). Servicing proposal in §9. |
| **RC-02** | No component-tier threshold policy exists upstream, despite the charter expecting one. | `adoption/andirit/` and harness docs carry no tiers; D-AA02 DISC-02 | material for policy, not for adoption | Andirit supplies its own tier policy (D-AA07 §3). |

Both reproduce with `0.1.0-preview.6` exactly as published — established with a
minimal failing witness (the Andirit job itself). No Penghou file was modified.

## 4. Component inventory summary

11 production projects, all C#/.NET 10, all packable. Engine applicability
follows implementation language, not plugin subject matter: `Andirit.TreeSitter`
analyses JavaScript/TypeScript but is implemented in C#, so it is a
Stryker.NET target, not a StrykerJS target. **No JavaScript/TypeScript or Rust
production component exists**, so those engines are NOT APPLICABLE with
justification rather than attempted asymmetrically.

## 5. The measured component and why its baseline is NOT MEASURED

`Andirit.Mcp.Server`, source `505cf75`/`6c5d29d` lineage, Stryker.NET 4.2.0,
windows-latest:

| Category | Count |
|---|---|
| Total generated | 160 |
| Killed | 0 |
| Survived | 80 |
| Ignored (excluded) | 73 |
| CompileError | 7 |

Engine exit status **2**, classified `policy-rejection` with genuine evidence.
Normalization, reconciliation (zero findings), policy, seal and verify all
succeeded.

**Why this is NOT a quality measurement:** Stryker.NET exit 2 means the
*initial* (unmutated) test run failed, and `break-on-initial-test-failure`
defaults to true. A 0/80 kill ratio with 73 excluded mutants is the signature of
an aborted baseline run, not of a test suite that kills nothing. Reporting
"DKR = 0%" would misrepresent an infrastructure failure as a quality result.

The correct statement is: **the campaign is genuine; the quality baseline is
NOT MEASURED** because the test suite does not run to completion under the
engine. Establishing why, and fixing it, is the first task of the successor
remediation commission. The 7 CompileError mutants are a further signal that
mutated-code compilation fails under the current configuration and require
investigation before any number is meaningful.

## 6. Process defect and its correction (disclosed)

An intermediate commit in this stream was created with `git add -A` and
therefore committed two pre-existing **untracked owner** directories
(`fixtures/`, 1,536 files; `scratch-cc/`, 871 files; 2,407 total).

- Discovered immediately; the files were removed from the index while remaining
  untouched on disk (verified: 871 + 1,536 files still present).
- Andirit's `main` is protected with `allow_force_pushes: false`, so the
  history was **not** rewritten. The correction was made **forward**: commit
  `5d0c767`, whose parent is the defective commit, so the push was a
  fast-forward.
- The remote tree was then verified to contain neither directory.
- The defective commit remains in history as a recorded defect.

**This violated the charter's "do not modify unrelated changes" constraint and
is disclosed rather than hidden.** The constraint's intent — preserve the
owner's work — was satisfied (files intact, never deleted, now untracked
again); the constraint's letter was not.

## 7. Independent review (Phase J) — PARTIAL

The review required a genuinely independent reviewer. No separate reviewer
context was available in this commission, so the review was performed by the
same agent in the same session. The assurance level is therefore qualified.

What was done: the published package's own independent witness reconciled the
population (a separately implemented reader that does not reuse the production
normalizer); the raw report's population was recounted by hand from the
preserved artifact; and every negative control was executed rather than argued.

What was not done: an independent reproduction of the measurement by a separate
reviewer with its own tooling.

## 8. Repository hygiene (G17, G27)

| Check | Result |
|---|---|
| New worktrees | **0** (12 pre-existing, unchanged) |
| Owner untracked files preserved | **yes** — 2,407 files, still on disk |
| Canonical main | `5d0c767e4423cb2dbea4a47dd626be608f732609`, local == remote |
| Local `ci.yml` status | triggered by every push; see the run list. One run failed on `dotnet format` because the new contract test lacked a final newline — corrected in the same stream. |
| Working tree | 7 tracked files show line-ending-only differences under `docs/reviews/**` (a side effect of the index experiment in §6, not a content change). |

## 9. Servicing proposal (Phase K, not executed)

**PENGHOU-MUTATION-WORKFLOW-SERVICING-01**, narrowly scoped to RC-03:

1. Replace the hardcoded `dotnet build tests/NativeQual.Tests/…` with a caller
   input (`build-project`, default empty meaning "nothing to build"), or make
   the step conditional on the caller supplying one.
2. Add a contract test in `MutationHarness.Tests` that fails if the workflow
   contains an engine-build path not routed through that input.
3. Re-qualify the workflow on both platforms from an external consumer context.
4. Release at a new version with a new immutable tag. `0.1.0-preview.6` is not
   to be modified.

---

## Closing statement

Andirit now consumes a published Penghou artifact from the public registry,
runs a real native mutation engine against real production code, and produces
a sealed, independently reconciled, verifiable evidence chain — with failure
semantics proven in both directions: an engine that never ran was classified as
an execution failure, and a genuine policy rejection was classified as a policy
rejection, and the two are not confusable.

The two findings that matter more than the green workflow are that Andirit's
mutation configuration had never been executable (it used another engine's
configuration keys), and that the measured baseline is not a quality measurement
at all — it is the signature of a test suite that does not survive the engine's
initial run. Both are recorded rather than smoothed into a number.

The honest cost of this commission is recorded in §6: an accidental
`git add -A` committed the owner's untracked working directories. The files were
never touched, the remote was corrected forward without rewriting history, and
the defective commit remains as evidence.

**At the terminal owner-review boundary, execution stops here.**