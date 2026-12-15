# ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 — INDEPENDENT ENGINEERING REVIEW

**Reviewer:** independent subagent, fresh context (no participation in the commission)
**Date:** 2026-12-15
**Subject:** `ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01`, candidate commit `bd632a3` (local, **not pushed**), baseline `origin/main` = `58055e7`
**Method:** re-derived every quantitative claim from the repository itself; reproduced the ownership battery in scratch directories under both Git bash and WSL2; executed the full 45-witness suite under both shells; compared each document claim against the code and the live GitHub protection configuration.
**Constraints observed:** no commit, push, stage, worktree, or destructive git operation; scratch work confined to `C:\Windows\Temp\opencode\ri-review` and `mktemp -d` fixtures outside the repository (cleaned up); the real repository's ownership state was not touched.

**Note on the reviewed commit:** at session start `HEAD` was `bd632a3`. At 2026-12-15 13:28:12 +0100 the commissioning session, running concurrently, created local commit `35ec541` "Seal the closure commission evidence and terminal report" (16 evidence documents; `bd632a3` is its parent). No such commit was created by this review — the only change this review made to the repository is this file. Every finding below was re-verified against the sealed `35ec541`, and none changes: `HEAD:tools/repo-integrity/admit-commit.sh` still lacks the self-ownership gate fix, which still exists only as the same uncommitted working-tree diff (`git diff --stat` → `1 file changed, 7 insertions(+)`), and the 45-witness evidence still describes the working-tree code rather than either commit.

---

## 0. Verdict summary

| # | Finding | Class |
|---|---|---|
| **F-01** | The committed candidate ships a broken ownership gate: a commission that legitimately claimed ownership is refused by its own commit gate. The fix exists only as an **uncommitted** modification to a tracked control file, and the 45/45 witness evidence describes the working-tree code, not the committed code. | **BLOCKER** |
| **F-02** | `--ttl` is never validated: a plausible `--ttl 30m` (or any non-integer) is written verbatim, the age comparison then errors, and the still-LIVE claim is seized by any rival — exclusivity fails open. | **major** |
| **F-03** | The ownership gate keys off `git config integrity.manifest`, not the `--manifest` argument: the mutating commission it gates bypasses it by simply not setting the config. | **major** |
| **F-04** | The strict (mutating-commission) commit path runs neither the staged-content sanitizer nor the whitespace-only check; only the default-policy path does. Content sanitization is therefore absent exactly where commission work happens. | **major** |
| **F-05** | CI-14 is a tautology that cannot fail, never reads branch protection despite its docstring, and hardcodes a workstation path. | **major** |
| **F-06** | The protected owner directories (`fixtures/`, `scratch-cc/`, `scratch-pub/`) are present in the working tree, untracked **and un-ignored** — one `git add` from re-entering history; their on-disk population contradicts the claimed inventory. | **major** |
| **F-07** | D-RIC25 OA-02's owner procedure registers the wrong required-check names; executed literally it creates permanently-pending checks instead of enforcement. | **major** |
| **F-08** | An empty claim file (crash between the exclusive create and the install) wedges the repository: every claim is refused and the documented `recover` path fails closed with exit 2; `status` prints a blank owner as CLAIMED. | **minor** |
| **F-09** | Nothing refreshes the heartbeat: exclusivity silently expires one TTL (default 1800 s) after acquisition, after which the gate admits everyone. | **minor** |
| **F-10** | CI-15 is self-referential (`grep -c '^w_ri'` on the harness itself); CI-13's test comment misstates the content boundary it actually exercises. | **minor** |
| **F-11** | D-RIC05's classification table does not close arithmetically; D-RIC26/D-RIC28 assert a clean working tree that is false; D-RIC04's per-directory distribution omits two tracked files. | **minor** |
| **F-12** | Public hygiene of the new evidence: `<repo>` in D-RIC03/D-RIC26, a restricted-receipt path in D-RIC06, new absolute-path strings in the modified witness harness, and a tracked `.githooks/integrity-hooks.conf` whose header claims it "is never tracked". | **minor** |
| **F-13** | The D-RIC04 topology table omits two private-topology classes: the workstation hostname (142 tracked files) and the canonical checkout prefix (507 tracked files). | **observation** |

**Overall: the exposure classification (a/b/c) and the enforcement-mandate disclaimer are accurate and reproducible; the ownership primitive is genuinely atomic and cross-platform; but the closure is NOT fit for purpose as committed** — the "technically enforced" gate in the committed artifact is defective in the happy path, exclusivity fails open on a plausible operator input, and two of the commission's final-state documents are contradicted by the repository's actual state.

---

## 1. Exposure classification — **SUBSTANTIATED**

**Claims tested:** (a) 2,315 owner files exposed in exactly one revision, none duplicated; (b) ~1,049 currently tracked files disclose the Windows user-profile path and 983 a secondary-checkout path; (c) no credential-shaped material anywhere in the public history.

### (a) Full-history walk — confirmed exactly

I walked **every** revision reachable from `origin/main` (469 revisions) rather than trusting the path-touching commit list:

```
$ git rev-list origin/main | while read r; do git ls-tree -r --name-only $r -- fixtures scratch-cc scratch-pub; done
3697eb2865ae3f245f951cc87909b9d92d76ebd1 : 2315      # the only revision that contains any
```

- Parent of the add commit (`3697eb2^` = `6c5d29d`): **0** owner paths.
- `3697eb2` is the **direct parent** of the removal commit `5d0c767`: the add set and the removal commit's parent set are identical (`Compare-Object` → 0 differences). Therefore each of the 2,315 paths is present in **exactly one tree** — no cross-revision duplication exists, not merely a small amount.
- `5d0c767` tree: **0**; `HEAD` (`bd632a3`) tree: **0**.
- Breakdown: `fixtures/` 1,536 + `scratch-cc/` 779 = 2,315; `scratch-pub/` **0** — never exposed. ✔

### (b) Topology counts — every row reconciles exactly

Independent `git grep` across all revisions (`sed`-stripped, `sort -u`), both path separators where Windows paths are involved:

| Pattern | D-RIC04 claim | Measured (lines / revisions / distinct paths / tracked now) | Verdict |
|---|---|---|---|
| `C:[/\]Users/<name>` | 2,088,102 / 383 / 1,067 / 1,049 | 2,088,102 / 383 / 1,067 / **1,049** | exact |
| `C:[/\]Program Files` | 6,545,169 / 246 / 147 / 146 | 6,545,169 / 246 / 147 / **146** | exact |
| a sibling-workspace path | 1,563,487 / 365 / 985 / 983 | 1,563,487 / 365 / 985 / **983** | exact |
| `D:[/\]temp[/\]` | 649 / 56 / 11 / 9 | 649 / 56 / 11 / **9** | exact |
| `codex/git-identity` | 20 / 8 / 4 / 2 | 20 / 8 / 4 / **2** | exact |
| `/mnt/<drive>/…` | 24 / 20 / 4 / 1 | 24 / 20 / 4 / **1** | exact |

My first attempt used forward-slash-only patterns and disagreed with the "secondary checkout" row by 2.3×; the combined-separator pattern reproduces the figure precisely. The headline numbers are honest.

**F-13 (observation):** the table omits two classes I measured: the workstation hostname `LAPTOP-KBD8D8JG` — **142 files / 17,136 lines tracked now** — and the canonical-checkout prefix `D:[/\]projects` — **507 files / 8,444 lines**. Neither is claimed as covered; the classification is narrower than "private topology" suggests.

**F-11 (minor):** D-RIC04 §3's per-directory distribution sums to 1,047 (907+56+24+20+16+14+8+2) but the table's total is 1,049. The actual distribution contains two further one-file directories the list omits: `docs/validation` (1) and `docs/implementation` (1). The headline is right; the breakdown is stale.

### (c) Credential scan — confirmed, including patterns their scan omits

Across all 469 revisions, the incident tree at `3697eb2`, and `origin/main`: **zero** hits for `-----BEGIN … PRIVATE KEY-----`, `AKIA…`, `aws_secret…`, `sk-…`, `gh[pousr]_…`, `github_pat_…`, `xox[abposr]-…`, `AIza…`, `eyJ…` (JWT), `Bearer …`, `Authorization: Basic`, Azure `AccountKey=`, `npm_…`, `pypi-…`, and inline `https://user:pass@` credentials. A whole-history scan of every public tree for the forbidden extensions (`.pfx .p12 .key .pem .crt .cer .der .jks .keystore .ppk .kdbx .asc .p8 .ovpn .env .snk`) produced **no match in any revision**. The only residual hits — one quoted `password` assignment (a telemetry test asserting no password is present) and eleven `token = "…"` code variables — are consistent with the five false-positive determinations in D-RIC04 §4, which I re-verified are present and benign.

**Verdict: SUBSTANTIATED.** Numbers reconcile to the unit; the credential claim is the best-supported assertion in the commission.

---

## 2. Mandatory enforcement — **SUBSTANTIATED (the claim is that it is *not* mandatory — and that is correct)**

Live read of the actual protection configuration:

```
$ gh api repos/jenolaszlo-sketch/andirit/branches/main/protection
required_status_checks.contexts = [registry-assurance (windows-latest), registry-assurance (ubuntu-latest),
                                   test (windows-latest), test (ubuntu-latest), test (macos-latest), pack]
enforce_admins.enabled = false      allow_force_pushes.enabled = false      allow_deletions.enabled = false
required_pull_requests = (absent)   required_signatures.enabled = false
```

- `repo-integrity`'s four job check names (`outgoing-range admission (ubuntu|windows-latest)`, `qualification witnesses (ubuntu|windows-latest)` — the actual `name:` values in `.github/workflows/repo-integrity.yml`) are **not** among the required contexts. The integrity controls are executed on every push/PR and **advisory in effect**.
- `enforce_admins: false` ✔; direct pushes to `main` are permitted because pull requests are not required ✔.
- D-RIC09 states exactly this, withholds the "mandatory" claim in writing (§4), and the charter-level claim (d) is accurate. **No overstatement found.**

**F-07 (major):** D-RIC25 §2's OA-02 procedure passes `contexts[]=admission (windows-latest)` and `contexts[]=witnesses (ubuntu-latest)` etc. Those are **not the check-run names the workflow produces** (`outgoing-range admission (…)` / `qualification witnesses (…)`). Executed literally, the API accepts the unknown contexts and the branch acquires required checks that never report — the "single change that converts executed controls into mandatory ones" would either block all merges or silently enforce nothing. **Fix:** correct the four context strings to the workflow's actual job `name:` values and re-read the protection config to confirm them (which OA-02 step 4 wisely prescribes).

---

## 3. Ownership atomicity and semantics — **PARTIALLY: atomicity SUBSTANTIATED; exclusivity fails open**

### What is genuinely proven

- **Atomicity:** 15-way concurrent `claim` race on Git bash → **exactly 1 winner** (R4); the same test on WSL2 → **exactly 1 winner** (R5). Losers split between `claim-REFUSED-race` (lost the `O_CREAT|O_EXCL`) and `claim-REFUSED-unreadable` (read the winner's zero-length file mid-install and failed closed). This is real `O_EXCL` atomicity, not "the file exists".
- Correct: acquire-then-refuse while held (CI-01); staleness by the claim's **own** TTL, not the caller's (CI-06); a hand-written claim with an empty nonce confers nothing and a real acquisition is refused (CI-16); `release` refuses a non-owner (exit 2); `heartbeat` refuses a non-owner; `recover` refuses without `--auth` **and** without `--force` (exit 2 each); every stale takeover writes an audit record *before* acquiring (verified in the audit log); `status` outside a repository fails closed (exit 2); `--repo` at a non-git directory fails closed.
- **Audit trail is complete** across claim/refresh/takeover/release churn.
- The real repository's final ownership state is genuinely **FREE** — `.git/repo-ownership/` holds only the append-only `audit.log` (final entry: `release commission=ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01`, 12:28:56) and the older `ownership-audit.log` from the development contamination event (10 racing claims and a cross-shell witness `CI-03-OTHER-SHELL` executed against the real repository before the fail-closed fix; cleared by `recover-AUTHORIZED` at 10:14:25). This corroborates D-RIC26 §3's disclosure and its "left FREE" claim.

### F-02 (major): `--ttl` is unvalidated — exclusivity fails open on a plausible input

`claim-ownership.sh:66` accepts `--ttl` as an unconstrained string; `:268` writes it verbatim into the claim; `:232` then evaluates `[ "$age" -le "$claim_ttl" ]`. With any non-integer value the test errors (`[: abc: integer expected`, non-zero), the code falls through to the **stale-takeover branch**, and a rival immediately seizes the still-live claim:

```
$ bash claim-ownership.sh claim --commission T18-A --ttl 30m
[ownership] ACQUIRED by T18-A (nonce=..., platform=windows, ttl=30ms)     # accepted, not validated
$ bash claim-ownership.sh status
claim-ownership.sh: line 194: [: 30m: integer expected
[ownership] heartbeat age 1s, ttl 30ms -> LIVE                            # status itself errors
$ bash claim-ownership.sh claim --commission T18-RIVAL
claim-ownership.sh: line 232: [: 30m: integer expected
[ownership] previous claim by T18-A is STALE ... ttl 30ms                  # LIVE claim declared stale
[ownership] ACQUIRED by T18-RIVAL ...                                     # exclusivity silently lost
```

`--ttl 1h`, `--ttl 30 min`, `--ttl 0`, or a negative value all produce the same fail-open. The library already validates `limit-files`/`limit-bytes` as positive integers (`git-integrity-lib.sh:233-242`) — the same validation is simply missing here, and `claim_is_wellformed` does not check `ttl` either. **Fix:** reject a non-positive-integer `--ttl` at parse time (exit 2), and include a numeric `ttl` in the well-formedness check so a malformed ttl can never be read as "stale".

### F-03 (major): the gate is bypassed by omitting a config key

`admit-commit.sh`'s gate consults `claim-ownership.sh requires`, which decides "is this a mutating commission?" from `git config --get integrity.manifest` (`claim-ownership.sh:352`) — **not** from the manifest the caller actually passed. Reproduced: with `integrity.manifest` unset but another commission holding ownership, `admit-commit.sh admit --manifest <file>` **admits** (exit 0). The very agent the gate is meant to restrain can bypass it with one `git config --unset`. (D-RIC12 §5's boundary table is honest about *manifest-based* callers, but the boundary it describes is a config lookup, not the manifest argument.)

### F-08 (minor): the empty-claim wedge

The window between the `O_CREAT|O_EXCL` create (`claim-ownership.sh:249`) and the `mv` install (`:272`) is milliseconds, but a kill in that window leaves a zero-byte claim file. Every subsequent claim is refused (fail closed ✔) — but `recover` also fails: `read_claim_snapshot || gi_fatal "the claim could not be read"` (`:319`), exit 2. `status` then prints `CLAIMED by  (platform= pid= nonce=)`. There is **no supported path** that clears this state; the documented recovery cannot. Fail-safe in direction, but a livelock with a misleading status line. **Fix:** allow owner-authorized `recover --auth --force` to remove an unreadable/empty claim file (audited), and make `status` report `UNREADABLE`.

### F-09 (minor): exclusivity expires silently after one TTL

`TTL_SECONDS=1800` (`:50`); **zero** heartbeat references exist in `admit-commit.sh` or `.githooks/pre-commit` — nothing refreshes the claim while a real commission works. A commission that acquires and then mutates for more than 30 minutes is declared stale; the gate returns `required-and-stale` and admits everyone (verified: after a `--ttl 1` claim sleeps 2 s, `requires` → `required-and-stale`, `admit` exit 0). The takeover is audited, but the original commission receives no signal — concurrent mutation by a second commission becomes possible mid-flight. **Fix:** refresh the heartbeat on gate consultation when the holder is the manifest's own commission, or document a mandatory `heartbeat` cadence in the commission workflow.

---

## 4. Cross-platform behavior — **SUBSTANTIATED**

The same 13-test battery under Git bash 5.3.15 and WSL2 (Ubuntu, 6.6.114.1-microsoft-standard-WSL2) produced **identical outcomes on every test**, including identical reproduction of F-02, F-03, F-08 and the content-scan behaviors below. The platform field records `windows`/`wsl` correctly; the single physical state file in the repository's common git directory is genuinely shared; `kill -0` is used only as corroboration and never overrides the heartbeat TTL.

- The full 45-witness suite passes **45/45 under Git bash** and **45/45 under WSL2** (reproduced here, both directions of the cross-shell witnesses functioning — CI-03/CI-04 fail loudly (exit 127 → FAIL) when the other shell cannot run, so they are not tautological).
- No command silently resolved the wrong repository in any test; outside a repository the control fails closed (exit 2), and the commit-history defect D-RIC14 §2 #5 (a cross-shell witness claiming in the real repository) is genuinely fixed by the absent-fallback `common_dir()`.
- Observation: `other_shell`'s path translation maps only `/d/` → `/mnt/d/`; adequate for this workstation, not general.

---

## 5. Witness integrity — **PARTIALLY**

### F-01 (BLOCKER): the committed gate refuses its own owner, and the witness population cannot see it

- `git -C <repo> status --porcelain` → **` M tools/repo-integrity/admit-commit.sh`** (the only tracked modification in the tree). The uncommitted diff adds the self-ownership comparison (`admit-commit.sh:67-70`).
- The **committed/sealed** version (`git show HEAD:tools/repo-integrity/admit-commit.sh`, gate body — identical in `35ec541` and `bd632a3`) rejects *any* holder, including the manifest's own commission. Reproduced in a synthetic repository using scratch copies of the committed scripts:

```
HEAD version:  claim --commission HAPPY-PATH → ACQUIRED
               admit-commit.sh admit → "REJECT mutation ownership is held by HAPPY-PATH"
               >>> admit exit=1        # the documented happy path FAILS on the committed code
WT version:    same sequence → admit exit=0
```

- The 45-witness suite run against the **committed** control code still passes CI-05 (which tests only *another* commission holding) — no witness covers self-ownership. The evidence D-RIC15/D-RIC17/D-RIC18 (45/45, both platforms) therefore describes the **working-tree** code, not the committed candidate. This is precisely the false-assurance shape D-RIC22 §3 warns about ("a self-assessment cannot prove it prevents interference the assessor has not observed"), now instantiated by the commission itself.
- Complicit documents: D-RIC22 §2 item 10 lists this defect as **fixed**; D-RIC26 §2 claims "Tracked modifications outside this commission's scope: **0** / Staged but uncommitted: **0**"; D-RIC28 §6 claims the working tree holds "only untracked owner directories; nothing staged". All three are contradicted by the repository's actual state. **Fix:** commit the fix (or stage-and-commit as a new deliverable revision under owner authorisation), and re-run the witnesses from the committed tree before any claim of 45/45 is attached to it.

### F-05 (major): CI-14 cannot fail

`run-witnesses.sh:934-946`:

```
verdict CI-14 'recorded-not-claimed' 'recorded-not-claimed' "…"
```

Both the expected and actual values are the same literal. Its docstring claims it "reads the actual remote protection configuration and records whether the integrity jobs are REQUIRED checks"; in fact it counts `git ls-remote` lines into `$required` and reads a **hardcoded** `<repo>/.github/workflows/repo-integrity.yml` via python into `$jobs` — neither variable is used by the verdict. The true protection configuration is never read, the check passes on every input, and a workstation path is embedded in tracked content. **Fix:** implement the assertion (read protection via `gh api`, or at minimum record the observed configuration into the evidence), or remove CI-14 from the mandatory count and stop listing it as coverage for "correct distinction between configured and mandatory enforcement" (D-RIC15 §3).

### F-10 (minor): CI-15 and CI-13

- CI-15 (`:948-958`) greps the harness's own source for `^w_ri` and asserts ≥28 definitions — it asserts that witnesses *exist*, not that they *pass*; it would still pass if every RI body were gutted. It also contributes to the "45/45" number without testing behaviour.
- CI-13 (`:905-931`) does exercise content detection (a staged `<user-home>` *inside a file's content* is rejected from the repo root — verified), but its comment ("The control classifies paths, not content") is stale and contradicted by `admit-staged.sh:94`. The witness also papers over the sanitizer's real boundary: invocation-directory dependence and pattern narrowness (F-04).

### What no witness covers

Self-ownership admission (F-01), `--ttl` validation (F-02), the empty-claim wedge (F-08), gate bypass via the config key (F-03), content-scan CWD dependence and pattern narrowness (F-04), the absent content sanitization in the mutating-commission path (F-04), TTL expiry during long commissions (F-09), and the un-ignored working-tree owner directories (F-06).

---

## 6. Claim accuracy — **PARTIALLY**

| Document | Claim | Finding |
|---|---|---|
| D-RIC04 | all six exposure numbers | **exact** (re-derived; §1 above) |
| D-RIC05 §2 | "~1,049 / 983" | **exact** |
| D-RIC05 §1 | "2,343 owner files on the workstation" | Table does not close: Published column sums to 2,303, Never-published to 28 ⇒ 2,331 ≠ 2,343, and neither equals 2,315 + 28. **F-11** |
| D-RIC05 §3 / D-RIC28 §3 | "the concurrent commission's 385 files" (`scratch-pub/`) | `scratch-pub/` currently holds **767** files in the working tree; the 385 figure is unreconciled with any observable population. **F-11** |
| D-RIC09 / D-RIC28 §3 | "executed and not mandatory" | **accurate**, independently verified against the live protection config |
| D-RIC12 §5 / D-RIC13 | ownership gate boundary, atomicity, single namespace | boundary table accurate; atomicity accurate; gate robustness **overstated** (F-01, F-02, F-03) |
| D-RIC14 §2 #10, D-RIC22 §2 #10 | self-ownership defect "fixed" | **overstated** — the fix is not in the commit (F-01) |
| D-RIC26 §2, D-RIC28 §6 | clean working tree, nothing staged/modified | **false** (F-01, F-06) |
| D-RIC26 §5 | "Absolute workstation paths in the new evidence: 0" | contested: D-RIC03/D-RIC26 contain `<repo>`; D-RIC06 contains a local receipt path; the modified `run-witnesses.sh` adds `<user-home>/…` and `<repo>` to tracked content (F-12) |
| D-RIC17/18/15 | 45/45 on two platforms | reproducible — **against the working tree**; the committed tree's happy path fails (F-01) |
| D-RIC28 §1 disposition B | "every claim that this commission cannot substantiate is labelled" | mostly true and unusually honest; the exceptions are the working-tree/fix-state claims and CI-14 |

---

## 7. Control-level defects beyond the witnesses — integrated as a real gate?

### F-04 (major): the mutating-commission path has no content sanitization

`admit-staged.sh:94` calls `gi_check_staged_content`, but `admit-commit.sh admit` — the path the pre-commit hook takes when a commission manifest is configured — does not (it also never runs `gi_check_whitespace_only`; the hook `exec`s `admit-commit.sh` for manifest callers, `.githooks/pre-commit`). Consequences, both reproduced:

1. A staged `docs/leak.md` containing `<user-profile-path>/<workspace>/lib` is **ADMITTED** through the mutating-commission path (exit 0).
2. The sanitizer is **invocation-directory dependent**: from a subdirectory of the repository the same staged file is admitted (exit 0), because `gi_check_staged_content` tests `[ -f "$p" ]` (`git-integrity-lib.sh:527`) on repo-root-relative paths from a different CWD — the scan silently no-ops.
3. Its pattern set is narrow: `<repo>`, `E:/…`, UNC (`\\server\share`) and `%USERPROFILE%` forms in content are all admitted (verified).
4. Corroboration inside this very candidate: the commit `bd632a3` added `<user-profile-path> … <project-root>` (`run-witnesses.sh:921`) and `<repo>/.github/workflows/repo-integrity.yml` (`:941`) to tracked content — through exactly the path that lacks the sanitizer. **Fix:** call `gi_check_staged_content` and `gi_check_whitespace_only` in `admit-commit.sh admit`, resolve staged paths against `$(gi_repo_root)`, widen the pattern set, and add a witness pinning each.

### F-06 (major): the incident population sits in the working tree, un-ignored

`git status --porcelain` → `?? fixtures/  ?? scratch-cc/  ?? scratch-pub/`; `git check-ignore` returns 1 for all three (not covered by `.gitignore` or `.git/info/exclude`). Current on-disk population: **fixtures 1,536 + scratch-cc 871 + scratch-pub 767 = 3,174 files** — larger than the 2,315 ever exposed, and larger than the claimed 2,343-file workstation inventory. One `git add` (without `--no-verify`) re-stages the incident's exact shape; with `--no-verify` it commits. The only thing standing between the working tree and a repeat exposure is the same advisory hook chain D-RIC09 correctly declines to call mandatory. **Fix:** add the three directories to `.gitignore` (or `.git/info/exclude` plus a tracked baseline), and reconcile the 2,343/385 inventory figures with the observed 3,174/767.

---

## 8. Public hygiene of the new evidence — **PARTIALLY**

Clean of hostname, username, user-profile paths, credentials and incident-sensitive detail (the restricted receipt path is referenced, not reproduced). Findings:

- **F-12 (minor):** `D-RIC03:9`, `D-RIC26:9` disclose `<repo>`; `D-RIC06:10` discloses `D:\workstation-ops\workstation-toolkit\state\receipts\…\sensitive\`; the new `run-witnesses.sh:921,941` adds two absolute-path strings to tracked content. Each is the class of material the commission itself classifies as private topology and proposes redacting under OA-06 — the deliverables add to the population they propose to clean.
- `.githooks/integrity-hooks.conf` is **tracked** and contains `chained_hooks_path=<user-home>/.codex/git-identity/hooks`, while its own header states "This file is workstation-local and is never tracked" — a false statement inside tracked content, plus a topology leak of the operator's git-identity hook location. It is one of the 1,049 and is already listed for redaction in OA-06; the false header claim is the new finding.
- `tests/repo-integrity/witness-evidence.txt` is untracked regenerated output — acceptable.

---

## 9. Fitness for purpose

**The exposure work is fit for purpose.** The incident population, the 450× larger live topology exposure, and the credential-scan conclusion survive independent re-derivation to the unit; the decision to withhold the "mandatory" claim and leave remediation decisions to the owner is exactly right.

**The ownership mechanism's primitive is sound but the delivered gate is not fit for purpose as committed.** Atomic acquisition is real (1-of-15 on both platforms), the single-namespace cross-platform design works, recovery is token-gated and audited, and takeovers are never silent. But: the committed artifact refuses the commission that owns it (F-01) while its qualification evidence says 45/45; a `--ttl 30m` typo silently destroys exclusivity (F-02); the gate is bypassed by unsetting one config key (F-03); nothing keeps a long commission's claim alive (F-09). None of these is hypothetical — all were reproduced in scratch repositories under both shells in this review.

**Recommended sequence before any disposition improves from B:** (1) commit the self-ownership fix as part of the candidate and re-run the witnesses from the committed tree; (2) validate `--ttl`; (3) run the content sanitizer and whitespace check in `admit-commit.sh admit`, CWD-independently; (4) make the gate key on the manifest argument, not the config; (5) ignore the protected owner directories; (6) correct D-RIC25 OA-02's context names; (7) fix or retire CI-14/CI-15; (8) correct D-RIC26/D-RIC28's working-tree claims.

---

## Appendix — reproduction trail

All tests ran in `mktemp -d` scratch repositories (`/c/Windows/Temp/opencode/ri-*`, removed) and in the harness scratch at `C:\Windows\Temp\opencode\ri-review`. The real repository was inspected only via read-only `git -C` commands and `gh api`; its ownership state was never claimed, and no file in the repository other than this review was created or modified.

| Test | Result |
|---|---|
| Full walk of 469 revisions for owner paths | exactly one revision (`3697eb2`), 2,315 paths; 0 before/after |
| `git grep` topology counts, both separators | all six D-RIC04 rows exact |
| 20-pattern credential scan + extension scan + incident-tree scan | zero hits |
| `gh api …/branches/main/protection` | 6 required contexts, no `repo-integrity`, `enforce_admins:false` |
| 15-way claim race (Git bash / WSL2) | 1 winner / 1 winner |
| `--ttl 30m` live claim seized by rival (both shells) | reproduced |
| `admit-commit` with manifest arg but no `integrity.manifest`, other holder | admitted (bypass) |
| empty claim file: claim, recover, status | refused / exit 2 / blank owner |
| content scan: root vs subdirectory; project-root and UNC fixtures | detected / silently skipped / admitted |
| `admit-commit admit` with `C:/Users/…` content staged | admitted |
| 45-witness suite (Git bash / WSL2, working tree) | 45/45 / 45/45 |
| 45-witness suite (scratch copy of the **committed/sealed** controls, `35ec541`) | CI-05 still PASS; the committed happy path REFUSED |
| working tree | ` M tools/repo-integrity/admit-commit.sh`; `?? fixtures/ scratch-cc/ scratch-pub/` (3,174 files, un-ignored) |