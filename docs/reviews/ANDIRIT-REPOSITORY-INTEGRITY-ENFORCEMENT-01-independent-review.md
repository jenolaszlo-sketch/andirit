# ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 — INDEPENDENT ENGINEERING REVIEW

**Reviewer:** independent subagent, fresh context (no participation in the commission)
**Date:** 2026-12-17
**Subject:** `ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01`, candidate `6609b4a` / demonstration branch `3b5fd22` (local `controlled-enforcement-failure`), `origin/main` = `58055e7`
**Method:** read every commissioned deliverable against the committed code, the workflow, the provider, and live branch protection; reproduced the committed-artifact qualification, the witness population, the ownership battery and the enforcement demonstration in scratch repositories under Git bash and WSL2; ran the hosted check logs from the provider's own run records.
**Constraints observed:** no commit, push, stage, worktree, or destructive git operation; scratch work confined to `a temp directory\ri-enforce-review` and `a scratch directory ri-qualify-*` and `a temp directory\ri-*` (removed); the real repository's ownership state was never claimed; no repository file other than this review was created or modified.

**Headline:** the enforcement *configuration* is real and correctly named. The evidence for it is largely **not** real: the commission's own qualification tool crashed on the exact run it used as evidence, the witness population was miscounted by three duplicate rows, the demonstration of blocking used an incomplete run rather than a failing check, and the `--evidence` path silently produced a truncated artifact. **Mandatory enforcement has genuinely been established as a provider configuration; the claim that it was qualified is not supported.**

---

## 0. Verdict summary

| # | Finding | Class |
|---|---|---|
| **F-01** | `qualify-committed.sh` references an unset `exported_tree` under `set -u`; with `--evidence` it **always aborts** after printing a fully green result and produces a **truncated 2-line evidence file**. The commission's own Phase A evidence could only have been produced through a different (broken) path. | **BLOCKER** |
| **F-02** | The witness population is **49 witnesses, not 52**. `ledger` writes one row **per `verdict()` call**, and CI-15 re-executes 3 RI witnesses, so a full run emits **52 rows for 49 distinct witnesses**. The "52 executed / 53 registered" arithmetic is inflated by exactly those three duplicate rows. | **BLOCKER** |
| **F-03** | CI-33 (`control-can-fail`) recursively re-runs the **entire** harness per level, spawning unbounded nested processes. It has made PR #18's witness job hang for **>4.5 h**, so the "demonstrated" block is caused by *non-termination*, not by a failing check. | **BLOCKER** |
| **F-04** | `git archive` + `tar` materialises **all 5 424 candidate blobs, not "334 fewer"**; no `export-ignore` attribute is set anywhere in the candidate tree. The spec's entire rejection rationale for `git cat-file` is factually false. | **major** |
| **F-05** | CI-14 is **still a tautological constant verdict** (`verdict CI-14 'answered-not-assumed' 'answered-not-assumed'`) — the predecessor's F-05 was never fixed. The `jobs` half is dead (hardcoded `<repo>` → `unknown` on every host). | **major** |
| **F-06** | The content sanitizer is **invocation-directory dependent**: from a subdirectory of the repository, a staged file containing `<user-home>` is **ADMITTED** (exit 0) by both `admit-staged.sh` and `admit-commit.sh`. The predecessor's F-04 is unfixed. | **major** |
| **F-07** | The absolute-path identity check **does not detect an untracked file planted into the export** ("MATCH 2/2"). It only re-hashes paths the candidate tree lists. | **major** |
| **F-08** | `--ttl` validation, the empty-claim recovery path, the self-ownership gate and the `--manifest`-argument gate are all genuinely fixed (predecessor F-01/F-02/F-03/F-08). Atomic acquisition verified. | — |
| **F-09** | Nothing refreshes the ownership heartbeat: exclusivity silently expires after the default 1800 s and a mutating commission is then **ADMITTED**. Accurately disclosed as L-05, but classified as a "limitation" when it is the default behaviour. | major (disclosure weak) |
| **F-10** | D-RIE05's rejection table, D-RIE06's witness counts, and D-RIE11's attribution and cleanup claims are overstated or false. | major (each) |
| **F-11** | AGENTS.md is byte-identical before and after the commission and is **silent on ownership, heartbeats, required checks and branch protection**. The manifest grammar itself is fine. | minor |

---

## 1. Enforcement is real — **SUBSTANTIATED**, with one caveat that matters

**Configuration.** Live read:

```
$ gh api repos/jenolaszlo-sketch/andirit/branches/main/protection/required_status_checks
strict: false
contexts: ["registry-assurance (windows-latest)","registry-assurance (ubuntu-latest)",
           "test (windows-latest)","test (ubuntu-latest)","test (macos-latest)","pack",
           "outgoing-range admission (windows-latest)","outgoing-range admission (ubuntu-latest)",
           "qualification witnesses (windows-latest)","qualification witnesses (ubuntu-latest)"]
```

`enforce_admins: false`, `allow_force_pushes: false`, `allow_deletions: false`, `required_signatures: false`. All six pre-existing contexts are preserved and the four integrity checks were added. D-RIE10's before/after table is **exact**.

**Name drift — none.** `.github/workflows/repo-integrity.yml` (HEAD) defines `name: outgoing-range admission (${{ matrix.os }})` and `name: qualification witnesses (${{ matrix.os }})` over `os: [ubuntu-latest, windows-latest]`. The provider's check-run identities for a live run of that workflow are exactly those strings, both on the green PR #17 run (`49732581277`) and on PR #18. The required contexts match the emitted identities exactly. This is the single most important thing the commission got right, and it is the reason the mechanism is real at all.

**The caveat (F-03, blocker).** What the provider reports as blocking, on the only branch that was deliberately made to fail, is a **hang**, not a failure:

```
$ gh api repos/.../actions/runs/49910636452/jobs          # PR #18, head 3b5fd22
qualification witnesses (windows-latest)  in_progress     started 2026-12-16T21:35:28Z, still running 4h40m later
qualification witnesses (ubuntu-latest)   in_progress     started 2026-12-16T21:35:21Z
outgoing-range admission (windows|ubuntu)  success
$ gh pr view 18 --repo jenolaszlo-sketch/andirit --json statusCheckRollup
mergeStateStatus: BLOCKED   mergeable: MERGEABLE
```

Both witness jobs have been executing "Execute the qualification witnesses" for over four hours against a suite that completes in **2 minutes** on a green run. The workflow declares no `timeout-minutes`, so the default 6-hour job limit applies — the check will eventually be killed by the platform rather than by the control. See §4 for the cause.

**Verdict: PARTIALLY SUBSTANTIATED.** The *configuration* claim is fully substantiated. The *demonstrated enforcement* claim (D-RIE11 §4) is not: what was demonstrated is that an unfinished required check blocks a merge. GitHub blocks on pending checks too, so the observation "mergeState is BLOCKED" is consistent with a sixth-grade misconfiguration just as it is with a failing check. The commission never produced a run in which an integrity check **concluded FAILURE** and the provider blocked.

---

## 2. Committed-artifact qualification is real — **PARTIALLY: mechanism SUBSTANTIATED, arithmetic and identity scope NOT**

### 2.1 It really does qualify the committed revision

Reproduced in a scratch repository (`a temp directory\ri-enforce-review`), materialising the tooling from `6609b4a`:

```
[qualify] candidate blobs  : 12 / matched blobs : 12 / identity match : yes
[qualify] witness exit     : 0
[qualify] RESULT: 52 passed, 0 failed
[qualify] ledger           : 52 pass / 0 fail / 0 skip / 52 executed
```

No working-tree file participated: the export was built by `git cat-file blob` against the registered commit, and the harness was resolved *from the export*. A dirty working tree (`M README.md`) does not affect the outcome. D-RIE05 §2's procedure is genuinely implemented.

**But F-04 (major): the spec's stated reason for using `cat-file` is fabricated.** D-RIE05 §3 claims `git archive` + `tar` "honours `export-ignore` … silently omits 334 files from this candidate". It does not:

```
$ git -C <canonical-checkout> archive c3c8dc0 | tar -x -C <scratch>
  files materialised by git archive+tar: 5424
  blobs in the candidate tree          : 5424
$ git -C <canonical-checkout> grep export-ignore c3c8dc0 -- '*.gitattributes'
  c3c8dc0:tests/repo-integrity/qualify-committed.sh:114:   <-- the only hit is the claim itself
```

`git check-attr export-ignore` returns `unspecified` for the candidate tree, and there is no root `.gitattributes` at all. The "334 committed `*.log` files" figure is also wrong: the candidate tracks **1 647** `.log` files, and `git archive` materialises all of them. The `cat-file` choice is defensible on other grounds (`--no-filters`), but the documented justification is a fabricated measurement.

### 2.2 The identity check can be fooled — **F-07 (major)**

The check re-hashes every path the candidate tree lists and compares to the recorded blob SHAs. It never enumerates the export directory, so an **untracked file planted into the export is invisible**:

```
B. PLANT an untracked file that is NOT in the candidate tree
[identity] MATCH (2/2)     exit=0
```

(whereas modifying a tracked file → MISMATCH exit 2, and deleting a tracked file → MISMATCH exit 2). D-RIE05 §4's "a qualification run that cannot establish what it is qualifying never reports a result" is therefore one-directional: an export that is a **superset** of the committed tree passes. Fix: enumerate the export set and assert it contains no path absent from `.cand-paths`.

### 2.3 The ledger does not count executed witnesses — **F-02 (BLOCKER)**

`verdict()` writes a ledger row on **every call**, and CI-15 invokes three RI witnesses *inside itself*:

```
$ AA_ONLY="w_ci15" ... bash run-witnesses.sh
RI-01	pass	...
RI-15	pass	...
RI-28	pass	...
CI-15	pass	28 predecessor witnesses defined; 3 of 3 sampled witnesses executed and passed
--- row count: 4
```

So a full published run of the 49-witness population at `6609b4a` writes **49 + 3 = 52 rows**, which the reconciliation prints as "52 executed". The hosted logs confirm the double count exactly:

```
47 distinct PASS ids + 2 SKIP = 49 distinct outcomes; PASS counter = 47 + 3 = 50; ledger rows = 52
```

The commissioning evidence inherits this. D-RIE06 §2/§3 report "`RESULT: 52 passed, 0 failed`" and "`ledger : 52 pass / 0 fail / 52 executed`" — both true, both inflated. The actual witness population at `6609b4a` is **49** (28 RI + 20 CI + CI-32), and at `3b5fd22` it is **50**. The `if [ "$actual_total" -lt 53 ]` guard is aimed at the duplicate-inflated number, and the working tree carries an **uncommitted** edit raising it from 52 to 53 (`git status` → ` M tests/repo-integrity/qualify-committed.sh`) — i.e. an uncommitted control change is being carried into a sealed evidence package, exactly the failure mode the predecessor's review flagged as F-01.

This matters because it is the *only* thing standing between the qualification claim and a short run: "an unexecuted witness cannot be reported as passed" is enforced by a row-count threshold that is satisfied by re-executing three witnesses. Browser of a partial population still reports a complete one. Fix: emit the ledger row keyed by witness identity, deduplicate on read, and assert `distinct_ids == 49`/`50` explicitly.

### 2.4 The `--evidence` path is broken — **F-01 (BLOCKER)**

`qualify-committed.sh` runs under `set -uo pipefail` and writes `exported-tree: $exported_tree` into the evidence block, but `exported_tree` is **never assigned** in any revision (`bc51a3b` … `3b5fd22` and the working tree: one *reference*, zero *assignments*). Reproduced on a fully green qualification:

```
$ bash tests/repo-integrity/qualify-committed.sh <cand> --evidence evB.txt
  ...witness exit : 0 / RESULT: 52 passed, 0 failed / harness reported : 52 pass / 0 fail
tests/repo-integrity/qualify-committed.sh: line 240: exported_tree: unbound variable
EXIT WITH --evidence = 1
--- evidence file contains only:
ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 committed-artifact qualification
candidate-commit: a7a1302...
candidate-tree:   2db5205...
```

**A qualification run asked to record its evidence aborts after printing a green result and exits 1**, leaving a 3-line stub. Without `--evidence` the same run exits 0 and prints `OUTCOME: QUALIFIED`. That is a textbook fail-closed-shaped-fail-open: the harness's own reproducibility artifact cannot be produced by the harness. D-RIE06's transcript output is consistent with a run *without* the crash, so either the evidence blocks were captured by a different invocation than the script supports, or the transcript is not the script's real output. Fix: compute `exported_tree` (e.g. hash the file list) or delete the field, and add `--evidence` to the qualification of the fix.

---

## 3. Witness integrity — **PARTIALLY**

### 3.1 Controls deleted → witnesses fail (good)

Reproduced by deleting each control from a scratch copy and re-running the affected witnesses:

| Control removed | Outcome |
|---|---|
| `claim-ownership.sh` deleted | CI-01/02/05/16/17/29/30/31/07 **all FAIL** (exit 127) |
| `claim-ownership.sh` gutted to `exit 0` | **all FAIL** (winners=10, advertised-away) |
| `admit-commit.sh` gutted to `exit 0` | CI-05 FAIL, CI-30 FAIL (CI-29 still passes — it tests the *self* case) |
| `admit-staged.sh` gutted to `exit 0` | RI-04 / CI-10 / CI-12 / CI-13 **all FAIL** |
| `qualify-committed.sh` deleted | CI-32 FAIL (`harness-missing`) |

This is honest: no witness passes while its control is missing or neutered. The SKIP semantics are also honest — a skip is a distinct verdict that increments neither `PASS` nor `FAIL` and is recorded as `skip` in the ledger; the hosted CI-03/CI-04 skips were genuine single-shell skips and were not counted as passes anywhere.

### 3.2 CI-33 never fails the population it claims to fail — **F-03 (BLOCKER)**

CI-33's stated purpose is "the population must FAIL when a registered witness is broken". Its implementation copies the harness into a synthetic repository and **executes the whole population**, which includes CI-33 itself, which copies and executes again. Measured:

```
$ AA_ONLY="w_ci33" ... timeout 100 bash run-witnesses.sh
  ... 14 nested "CI-33 fail" rows, each reporting "exit 143"
  process tree: bash → bash → bash → bash → bash → bash (6+ deep, each new /tmp/ri-ci33-*)
```

There is no depth bound, no guard variable, and no exclusion of CI-33 from the nested copy. This is not merely a slow witness: it is unbounded self-embedding. It is the direct cause of F-01's cascade — PR #18's witness job has been "in progress" for four and a half hours — and it means CI-33 can never deliver its own verdict, so the "control-can-fail" property the commission added specifically to answer the predecessor's blocker is itself untested. Fix: pass an environment guard (e.g. `AA_IN_CI33=1` plus a depth counter) that causes the nested copy to skip CI-33, and assert the nested run's own exit status and stdout rather than re-running the suite.

### 3.3 CI-13 does not detect an absolute path in content — **F-06 (major)**, and F-05

CI-13's fixture is `C:/Us""ers/somebody/sou""rce/repos/Andirit`, assembled at runtime. The sanitizer's user-segment class is `[A-Za-z0-9._-]+`, which the assembled path does satisfy, and the file is rejected from the repository root — so CI-13 passes and the check does work *from the root*. The finding is elsewhere:

- **F-06 (major).** From a **subdirectory** of the repository the same staged content is admitted by **both** controls:

```
  -- from the REPO ROOT:      REJECT staged file contains an absolute workstation path   exit 1
  -- from the SUBDIRECTORY:   OUTCOME: ADMITTED                                         exit 0
```

`gi_check_staged_content` tests `[ -f "$p" ]` (`git-integrity-lib.sh:527`) against the caller's CWD with repo-root-relative paths, and `git check-ignore -q "$p"` similarly. The mutating-commission path in `admit-commit.sh` now *does* call it (`admit-commit.sh:91`), which is the predecessor's fix, but the CWD dependence was never repaired. AGENTS.md rule 5 tells an agent to run `admit-commit.sh admit` from wherever it happens to be.

- **F-05 (major).** CI-14 remains a constant verdict. Reproduced with a fake `gh` reporting only `test`/`pack` as required:

```
  ledger: CI-14  pass  workflow jobs: unknown; integrity checks mandatory: no (required checks: test (ubuntu-latest) pack)
```

`verdict CI-14 'answered-not-assumed' 'answered-not-assumed'` cannot fail on any input. The `jobs` half is dead code — it reads a hardcoded `<repo>/.github/workflows/repo-integrity.yml` that does not exist on any host, so `jobs` is always `unknown`. The predecessor's F-05 ("CI-14 cannot fail … hardcodes a workstation path") was **not** fixed: the witness was rewritten, but the verdict literal-to-literal shape is unchanged and a red-under-test `gh` exit is indistinguishable from a genuinely non-mandatory configuration. D-RIE13 §3 lists CI-14 nowhere and D-RIE14 lists nothing about it.

### 3.4 Other witness notes

- **CI-15** is a real execution test now (it runs RI-01/RI-15/RI-28), which is the predecessor's F-10 concern and is fixed — but its side effect is the F-02 double count.
- **Cross-shell platform self-verification** in CI-03/CI-04 is genuine and correctly refuses to run when the other shell is absent.
- **CI-32 covers content tampering well** (append → MISMATCH, delete → MISMATCH) but not the addition case (F-07).

---

## 4. Mandatory enforcement claims — D-RIE11 is **NOT SUBSTANTIATED**

| D-RIE11 claim | Reality |
|---|---|
| §2 "the failing witness check" / "qualification witnesses … in progress" | The checks are **still in progress 4h40m later** because of CI-33's unbounded recursion. No witness has reported FAILURE. |
| §3 "the admission checks passed while the witness checks did not" | The witness checks have not *completed*, so "did not [pass]" is being read as "failed". The attribution argument ("A block caused by an unrelated condition would not separate that way") does not hold: a **pending** required check also produces exactly this separation. |
| §4 "A failing repository integrity check prevents integration" | Not demonstrated. What is demonstrated: a **non-terminating** required check prevents integration. |
| §4 "This is the first time in the Andirit portfolio that this property has been demonstrated by provider behaviour" | The correct observation *is* in the corpus — but D-RIE11 attributes it to the wrong cause. |
| §6 "Branch `controlled-enforcement-failure` and PR #18 are closed and the branch deleted after evidence is preserved" | **False.** PR #18 is `OPEN` (`gh api .../pulls/18` → `"state": "open"`) and the branch exists on the remote (`gh api .../branches` → `controlled-enforcement-failure`). |
| §5 "Administrator bypass … documented, not tested" | Accurate. |

For comparison, PR #17's `mergeStateStatus` is **BLOCKED** for an unrelated reason — `test (macos-latest)` FAILURE from `Andirit.Refresh.Native.Tests.NativeWatcherTests.NativeOverflow_BoundedAttemptConvergesRegardlessOfOutcome` — with all four integrity checks green. So both open PRs are BLOCKED, and in neither case is the block attributable to a *concluded* integrity-check failure. The provider does not, on any evidence in this commission, distinguish them the way D-RIE11 §3 asserts.

**Fix:** make CI-33 terminate, then re-run the demonstration on a fresh branch so that the witness check *reports FAILURE* and `mergeStateStatus` is BLOCKED with `mergeable: MERGEABLE` while the failing check is **completed**. Delete the branch and close the PR afterwards, and correct D-RIE11.

---

## 5. Ownership semantics — **SUBSTANTIATED with one disclosed-but-underweighted gap**

All tests in a scratch repository under Git bash (`a temp directory\ri-enforce-review/own`).

| Test | Result |
|---|---|
| 20-way concurrent `claim` | **exactly 1 winner** (RACER-1); 13 `claim-REFUSED` (lost the race), 6 `claim-REFUSED-unreadable` (read a half-installed claim and failed closed); 20 audit lines, all attributed. **Genuine `O_EXCL` atomicity on NTFS.** |
| `release` by a non-owner | exit 2, `refusing to release …'s claim on behalf of …`; owner release exit 0 |
| `recover` without `--auth` | exit 2, `recover requires --auth <owner-authorization-token>` |
| `recover` with `--auth` but no `--force` | exit 2, `recover requires --force <reason>` |
| forged claim, well-formed, fresh heartbeat, live pid | honest commission **REFUSED** (fail closed); forged-then-stale claim is **audited** and taken over |
| empty claim file (the crash window) | `claim` → REFUSED (fail closed); **`recover --auth --force` now clears it** (predecessor F-08 **fixed**); `status` prints `CLAIMED by  (platform= pid= nonce=)` with a blank owner |
| stale takeover | `claim-STALE-TAKEOVER … previous=ORIG age=3s claim-ttl=1s holder-process-alive=no` written to `audit.log` before acquisition — never silent |
| `--ttl` non-integer (`30m`, `1h`, `30 min`, `0`, `-5`, `abc`, `12.5`) | **all exit 2** (predecessor F-02 **fixed**) |
| `heartbeat` by a non-owner | exit 2, `refusing to refresh another commission's claim` |
| self-ownership admission | exit 0 (predecessor F-01 **fixed** — CI-29/30 pin it, and gutting `admit-commit.sh` to `exit 0` makes CI-30 FAIL) |
| `--manifest` argument gate with no `git config` | rejected (exit 1) when a rival holds (predecessor F-03 **fixed**) |
| `requires` after TTL expiry (`--ttl 1`, sleep 2) | `required-and-stale` → `admit` exit 0 — **admitted** |

**F-08:** all four predecessor defects in this area are genuinely remediated and are now pinned by witnesses that fail when the control is removed. Atomicity is real.

**F-09 (major as a disclosure defect):** the TTL gap is correctly *disclosed* (L-05, D-RIE13 §3), but it is classified as "a limitation … a long commission does not refresh" when the truth is stronger: **nothing refreshes it ever**. `grep -rn heartbeat` over `admit-commit.sh` and `.githooks/*` returns no reference. Every mutating commission therefore loses exclusivity silently 30 minutes after acquisition, and `requires` then returns `required-and-stale` and the gate **admits**. The claim "exclusivity, decisive" in D-RIE13 §3 is only true within a 30-minute window that no component maintains.

**Fail-open review:** nothing fails open. `recover` without `--auth` closes; a forged claim closes; `--ttl` validation closes; an empty claim closes. The only admission-ish path is TTL expiry, and it is auditable on the next `claim`.

---

## 6. Claim accuracy — **PARTIALLY**

| Document | Claim | Finding |
|---|---|---|
| D-RIE05 §2 | fix → commit → qualify the committed revision | **accurate** and implemented |
| D-RIE05 §3 | `git archive` omits 334 files; 334 `*.log` files | **false** — archive yields 5 424/5 424; candidate tracks 1 647 `.log` (F-04) |
| D-RIE05 §4 | identity verification fail-closed | **partly** — holds for out-of-tree-tamper and deletion, not for untracked additions (F-07) |
| D-RIE05 §4/§6 | qualification refuses when fewer than the registered count executes | **overstated** — the guard is a row count inflated by CI-15's three re-executions (F-02) |
| D-RIE06 §2/§3 | 52 pass / 0 fail / 52 executed, both platforms | **as printed**, but the population is 49; the 3-row inflation is unremarked |
| D-RIE06 §4 | "no working-tree file could participate" | **accurate** |
| D-RIE06 §5 | ledger = one row per executed witness, both platforms 52 rows | **misleading** — the 52 rows include 3 re-executions of RI-01/RI-15/RI-28 |
| D-RIE06 §6 | "Total executed 52" with a population table summing to 49 | **false arithmetic** (F-02) |
| D-RIE08 §2 | hosted 50 pass / 0 fail / 2 skip, both platforms | **exactly reproduced** from the hosted logs (47 distinct PASS + 2 SKIP + 3 re-executions) |
| D-RIE08 §4 | "both were green on the same SHA that was locally qualified" | **partly** — the hosted green SHA is `6609b4a`; the *local* qualification evidence is D-RIE06's, which §2.4 shows cannot be produced with `--evidence` |
| D-RIE09 §2 | the four emitted identities, read from the provider | **accurate** |
| D-RIE09 §4 | job-name drift is an unguarded hazard, self-check "not implemented" | **accurate and honest** |
| D-RIE10 | before/after required checks; six pre-existing preserved | **accurate**, verified by live readback |
| D-RIE11 §2–4 | provider blocks on the failing check | **not substantiated** (§4); the checks never completed (F-03) |
| D-RIE11 §6 | branch and PR closed and deleted | **false** — both still exist |
| D-RIE12 §2 | admission refuses an out-of-scope control change | **accurate** for the strict path; but the **default-policy path (hosted workflow, local hook) admits a control-weakening commit** (`admit-staged.sh --default-policy` → `OUTCOME: ADMITTED (1 entries)`) and so does the hosted outgoing-range admission. Only the *witnesses* detect it, and the witness harness is unprotectable. The "strong" rating for "a push weakens a control" is **overstated**. |
| D-RIE13 §1 | each predecessor witness's result | **accurate** (reproduced) |
| D-RIE13 §3 | Acquisition "atomic among cooperating processes"; refresh "manual, limitation" | accurate for the first; **understates** the second (F-09) |
| D-RIE14 §1 | boundary table incl. "a push's content is admitted … nothing, where the check is required" | **accurate**, with the §6 caveat above |
| D-RIE18 §1 | canonical integration not performed | **accurate** — `origin/main` is still `58055e7` |

---

## 7. Governance — **PARTIALLY**

- **AGENTS.md is unchanged by this commission.** `git diff origin/main HEAD -- AGENTS.md` is empty; the file is byte-identical. It sets out nine mandatory rules covering admission, reconciliation, publication and history, and never mentions: mutation ownership, `claim`/`heartbeat`/`release`/`recover`, the `--manifest` argument, the heartbeat refresh cadence, or the fact that four integrity checks are now *required* on `main`. An agent following AGENTS.md will run `admit-commit.sh admit --manifest …` while holding no claim, and will be admitted — because nothing tells it to claim first. D-RIE13 documents a control that AGENTS.md, the file the commission's own scope (`authorized-modify AGENTS.md`) covers, does not reference. **Minor**, but it is the governance half of a control the commission calls mandatory.
- **Manifest grammar matches the parser.** The library parses exactly `commission`, `baseline`, `limit-files`, `limit-bytes`, `authorized-add|modify|delete`, `protected`, `allow-whitespace`, `forbidden-ext`, `forbidden-name` — that is the grammar both `admission-manifest.example.txt` and the active `admission-manifest.txt` document. Verified by positive control (the active manifest's key set parses) and by negative controls: `authorize-add`, a separator-less line, a blank-prefixed value, a duplicate `commission`, and an undocumented-but-plausible `scope-add`/`comment`/`revision` all exit 2 with a precise message. **Substantiated.**
- **The active manifest is excluded from tracking** via `.git/info/exclude:/tools/repo-integrity/admission-manifest.txt`, and `admission-manifest.example.txt` (tracked) still tells the operator to configure `git config integrity.manifest` — a path the *admission controls* no longer use for their ownership decision (the hook does). Minor documentation drift.

---

## 8. Fitness for purpose

**Established and real:** the four required-check contexts on `main`, with the exact identities the workflow emits; the six pre-existing checks preserved; `admit-commit.sh`'s ownership gate, TTL validation, content sanitization and manifest-argument gate; atomic single-winner acquisition with a complete audit trail; the hosted green qualification on `6609b4a` (50 pass / 0 fail / 2 skip) with honest skip semantics; and the correction of the predecessor's F-01/F-02/F-03/F-08.

**Not established:** that the qualification corpus describes the artifact it claims (F-01, F-02); that the mandatory enforcement was *demonstrated* rather than inferred from a hang (F-03/F-04 in §3); that the identity check bounds what it qualifies (F-07); that CI-14 can fail (F-05); that control-weakening is prevented rather than merely detectable (D-RIE12 §2).

**Blocking sequence before this commission's disposition can improve:**

1. Fix CI-33's unbounded recursion (depth guard / `AA_IN_CI33`) — this unblocks PR #18 and is a blocker on the demonstration branch.
2. Fix or remove `exported_tree` in `qualify-committed.sh` and re-qualify the fix *from the new commit*, since the qualification's own evidence path currently cannot run.
3. Revise the ledger to one row per distinct witness id, deduplicate on read, and assert the population count explicitly (49 at `6609b4a`, 50 at `3b5fd22`); commit the working-tree edit rather than carrying it.
4. Re-run the controlled demonstration so that a witness check **concludes FAILURE** while `mergeable: MERGEABLE`, then close PR #18 and delete the branch; correct D-RIE11 §2–§4 and §6.
5. Add an untracked-file check to identity verification (F-07).
6. Repair the content sanitizer's CWD dependence (resolve against `gi_repo_root`) (F-06) and make CI-14 assert rather than record (F-05), with a witness pinning each.
7. Update AGENTS.md to cover ownership, heartbeats and the required checks, or record that it is intentionally out of scope.

---

## Appendix — reproduction trail

Scratch directories: `a temp directory\ri-enforce-review` (removed) and `a scratch directory ri-qualify-*` and `a temp directory\ri-*` (removed). The real repository was inspected only with read-only `git -C` and `gh api`; its ownership state was never claimed; no repository file other than this review was created or modified.

| Test | Result |
|---|---|
| `gh api …/branches/main/protection/required_status_checks` | 10 contexts; the 4 integrity names match the workflow's `name:` and the live check-run identities |
| `qualify-committed.sh` on scratch material from `6609b4a` | identity 12/12, green, exit 0 **without** `--evidence`; **exit 1 + truncated evidence file with** `--evidence` (`exported_tree` unbound) |
| identity check: append to a tracked file / delete a file / plant an untracked file | MISMATCH / MISMATCH / **MATCH** |
| `git archive c3c8dc0 \| tar -x` vs `ls-tree -r` | 5 424 vs 5 424; zero `export-ignore` attributes; 1 647 tracked `.log` (spec claims 334) |
| Witness population, scratch copy from `6609b4a` and `3b5fd22` | 49 and 50 distinct witnesses; `w_ci15` alone emits 4 ledger rows for 3 witnesses |
| Hosted logs, PR #17 run `49732581277` | 47 distinct PASS + 2 SKIP = 49; `RESULT: 50 passed, 0 failed, 2 skipped`; CI-03/CI-04 SKIP with the single-shell reason |
| Hosted logs, PR #18 run `49910636452` | both witness jobs `in_progress` 4h40m after start; admission jobs success in 20 s |
| Controls deleted / gutted (`claim-ownership.sh`, `admit-commit.sh`, `admit-staged.sh`, `qualify-committed.sh`) | every covering witness FAILs; nothing passes on a neutered control |
| CI-33 in isolation | 6+ nested harness levels within 100 s; 14 nested `CI-33 fail` rows, `exit 143` each |
| CI-14 with a fake `gh` reporting only `test`/`pack` as required | **PASS** (`jobs: unknown`, `mandatory: no`) — the verdict cannot fail |
| Content scan, repo root vs `docs/` subdirectory | REJECT / **ADMIT** (both `admit-staged.sh` and `admit-commit.sh`) |
| 20-way concurrent `claim` (Git bash) | exactly 1 winner; 20 audit records; 6 failed closed on the unreadable claim |
| `release`/`recover`/`heartbeat` by a non-owner; `recover` without `--auth`/`--force`; forged claim; empty claim | exit 2 in every unauthenticated case; recovery of the empty claim works |
| `--ttl` 30m / 1h / "30 min" / 0 / -5 / abc / 12.5 | all exit 2 |
| `requires` after `--ttl 1` + 2 s | `required-and-stale` → `admit` exit 0 |
| Control-weakening commit under the default policy (hosted path) | `admit-staged.sh --default-policy` → ADMITTED; `admit-publication.sh check --default-policy` → ADMITTED |
| Manifest grammar: active manifest, `authorize-add`, missing separator, blank-prefixed value, duplicate `commission`, `scope-add`/`comment`/`revision` | parses / all exit 2 with a line-precise message |
| `origin/main` vs local `main` vs `HEAD` | `58055e7` / `6609b4a` / `3b5fd22` |
| Working tree | ` M tests/repo-integrity/qualify-committed.sh` (the 52→53 edit); `?? docs/evidence/ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01/` |
| `AGENTS.md`, `origin/main` vs `HEAD` | byte-identical |