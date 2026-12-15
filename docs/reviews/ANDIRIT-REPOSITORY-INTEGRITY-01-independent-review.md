# ANDIRIT-REPOSITORY-INTEGRITY-01 — Independent Engineering Review

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01
**Reviewer:** independent subagent, fresh context, no access to the preceding session
**Repository:** `D:\projects\Andirit` — `main`. HEAD was `23545c2ad440932a52bcc4b9db2844de94d61beb` at the start of this review and `f55ecb54e1e363824e3c2cbc537270e03cca551c` when it closed (**a concurrent commission committed four times during the review**; none of those commits changed `tools/repo-integrity/`, `.githooks/` or `.github/workflows/repo-integrity.yml`, which still date from `374375a`). `HEAD == origin/main` throughout.
**Method:** read all 8 named files in full; re-derived every git fact with `git -C D:\projects\Andirit`; reproduced every bypass in `mktemp -d` scratch directories **outside** the repository and outside every worktree (no `git worktree add`, no destructive git command, no commit, no stage, no push).
**Scope of change made by this review:** this file only.

> **This review is a genuine second opinion, not a variant of D-RI16.** D-RI16 was written in-session by the agent that wrote the controls and says so. Three of its nine verdicts are wrong, and this document corrects them.

---

## Verdict summary

| # | Challenge | Verdict |
|---|---|---|
| 1 | Can an agent still commit an owner file? | **PARTIALLY** — 5 concrete bypasses, one of them undocumented |
| 2 | Incident reconstruction accuracy | **PARTIALLY** — core facts verified, 5 numbers do not reconcile |
| 3 | Evidence leakage | **SUBSTANTIATED** — absolute paths and private topology are committed |
| 4 | Accidental fail-open | **SUBSTANTIATED** — 3 real fail-opens found by execution |
| 5 | Range detection | **PARTIALLY** — the headline claim is **false** |
| 6 | Operational friction | **SUBSTANTIATED** — 1.9 s for ordinary work, but 18.5 min for the incident population |
| 7 | Witness integrity | **PARTIALLY** — RI-15 passes for the wrong reason |
| 8 | Platform consistency | **PARTIALLY** — one real divergence, one piece of dead code |
| 9 | Reported vs actual | **SUBSTANTIATED** — the hosted control is inert |

**Substantiated findings: 9. Most serious: the hosted CI control is inert and the range check forgets every rejection except the last commit's (they compound).**

---

## 1. Can an agent still commit an owner file?

**Verdict: PARTIALLY SUBSTANTIATED.** The two directories named in the 2026-12-14 incident are genuinely closed. Five other routes remain open, and one of them is not in any "known limitation" list.

### What is blocked (verified by execution, not by reading)

| Vector | Result | Evidence |
|---|---|---|
| staged `fixtures/*`, `scratch-cc/*` (default policy) | blocked | `REJECT M fixtures/o.txt : protected`, exit 1 |
| protected path with spaces, non-ASCII **and** a leading `-` | blocked | `REJECT 1 path(s): protected owner path — e.g. fixtures/-dash dir/-weird namé.txt` |
| `git update-index --add --cacheinfo 100644,<blob>,fixtures/o.txt` | blocked | `REJECT 1 path(s): protected owner path` |
| commit with a pathspec naming a protected path (`--only`), via a private index | blocked | `[commit admission] PROPOSED TREE REJECTED` |
| `git add -N` then `git commit -a` | blocked | hook prints `REJECT M fixtures/o.txt : protected`, commit refused |
| pre-commit hook installed, plain `git commit` | blocked | commit-exit 1, 0 owner files in the tree |

### What is not blocked

**1.1 Any owner directory that is not named in the deny-list.** The default policy's protected list is hardcoded:

```
git-integrity-lib.sh:256   GI_PROTECTED=("fixtures/*" "scratch-cc/*")
```

Reproduced: a brand-new `brandnew-owner-dir/` with **12 files of confidential content** → `OUTCOME: ADMITTED`, exit 0. A `scratch-pub/` directory with **24 files** → `OUTCOME: ADMITTED`, exit 0 (24 is under the 25-file ceiling of `git-integrity-lib.sh:252`).

This is not a hypothetical directory. `scratch-pub/` (385 files) appeared mid-commission from a concurrent commission; the commission's own `admission-manifest.txt:51` protects it. But that manifest is **workstation-local and excluded from tracking** (`.git/info/exclude`), and the hosted CI deliberately does not apply commission scope. So in the layer the README calls "the enforceable one", `scratch-pub/` is unprotected — and so is every directory an owner or another agent creates tomorrow.

**1.2 `git commit --no-verify`.** Owner file committed, exit 0, tree contains it. Documented as bypassable; but see challenge 5 — the layer that is supposed to catch it does not.

**1.3 Deleting `.githooks`, or any checkout whose `tools/repo-integrity` is absent.** Verified: with `.githooks` removed, plain `git commit` → exit 0 and the owner file is committed. The same hole is reachable without touching anything: the hook self-disables on any revision that does not carry the tools.

```
.githooks/pre-commit:41-44
    if [ ! -f "$TOOLS/admit-commit.sh" ]; then
        echo "[repo-integrity] control not installed in this checkout; skipping"
        exit 0            <-- fails OPEN
    fi
```

Reproduced by `git checkout <a commit before 374375a>` and committing `fixtures/o.txt`: the hook printed `control not installed in this checkout; skipping` and the owner file was committed. `.githooks/pre-push:34-37` has the identical branch. This fail-open is **not** listed in `tools/repo-integrity/README.md` "Known limitations", and it is the most likely accidental route: `git checkout` an older revision (a release tag, a bisect, an archive branch) is ordinary work.

**1.4 `core.hooksPath` unset or moved — which is the state of a fresh clone, and of *this* checkout.** A fresh clone elsewhere with `core.hooksPath` unset commits `fixtures/o.txt` unopposed. More immediately: **in `D:\projects\Andirit` the integrity hook is not installed at all.**

```
$ git config --get core.hooksPath
C:/Users/Laszlos/.codex/git-identity/hooks
```

(The case-insensitive `core.hookpath` recorded in D-RI02 §6 is the same key.) `tools/repo-integrity/README.md:65-74` presents `git config core.hooksPath .githooks` as the workstation install step; it has not been performed. The identity hooks are chained by `.githooks/pre-commit`, not the reverse, so nothing reaches the integrity control. The local early-warning layer documented as active is dormant in the very repository the incident happened in.

**1.5 A symlink to owner content under the default policy.** `ln -s fixtures/o.txt link.txt` then `git add link.txt` → `OUTCOME: ADMITTED`, exit 0. (In strict mode the same thing is rejected, but only incidentally, as out of scope.) D-RI16 records symlinks as "not evaluated".

**1.6 Verdict staleness.** A file that appears after an admission was issued does not invalidate it. Reproduced: index admitted (exit 0), another process writes `fixtures/racy.txt`, `git add -A` — the only thing that catches it is re-running the control. `admit-commit.sh` writes `.git/integrity-admission.receipt` and nothing ever re-validates it.

### Fix

1. `git-integrity-lib.sh:256` — replace the hardcoded pair with a configurable, additive list: seed it from `git config --get-all integrity.protected` (repo-local, set once by the commission, survives clones of *this* repo only when the config is `--local`), and additionally compute a **structural** default: every top-level untracked directory that is not `.gitignore`d is owner material. That single rule covers `fixtures/`, `scratch-cc/`, `scratch-pub/` and everything after them.
2. `.githooks/pre-commit:41-44` and `.githooks/pre-push:34-37` — change the "not installed" branch from `exit 0` to a hard refusal (or resolve the tools path from an absolute, repo-independent location). Failing open on a missing control is the wrong default for a control whose stated contract is "never admit on error".
3. `git config core.hooksPath .githooks` in the primary checkout, per `tools/repo-integrity/README.md:70`, and record it as a commissioning step rather than prose.
4. Add symlink targets to the default policy: for every staged entry with mode `120000`, resolve the link target and re-classify it under the protected list.

---

## 2. Incident reconstruction accuracy

**Verdict: PARTIALLY SUBSTANTIATED.** The structural facts are correct and I could not break them. Five quantitative claims do not reconcile.

### Verified exactly

| Claim | Independent check | Result |
|---|---|---|
| defective commit `3697eb2…`, parent `6c5d29d…` | `git log -1 --format='%H %P %s' 3697eb2` → `3697eb2865ae3f245f951cc87909b9d92d76ebd1 6c5d29d8b5c53b158b255af2e15904fa5ab4d78a …` | **correct** (D-RI04 §1) |
| corrective commit `5d0c767…`, parent = defective commit, strict fast-forward | `%P` of `5d0c767` is `3697eb2…` | **correct** (D-RI04 §1) |
| defective commit population = 2,316 (1,536 `fixtures/` + 779 `scratch-cc/` + 1 test file) | `git diff --name-only 6c5d29d 3697eb2` → 2,316; `-- fixtures` → 1,536; `-- scratch-cc` → 779; everything else → exactly `tests/Andirit.Mcp.MutationHarness.Tests/StrykerConfigurationContractTests.cs` | **correct** (D-RI04 §2) |
| correction is exactly 2,315 deletions and nothing else | `git show --name-status 5d0c767` → 2,315 lines, all `D` | **correct** (D-RI07 §1) |
| defective commit still reachable from `origin/main` | `git merge-base --is-ancestor 3697eb2 origin/main` → exit 0 | **correct** (D-RI05 §2) |
| no tag reaches it | `git tag --contains 3697eb2` → empty | **correct** (D-RI04 §3) |
| `refs/heads/correction` still holds both populations | 1,536 `fixtures/` + 779 `scratch-cc/` | **correct** (D-RI04 §3) |
| `scratch-cc` on disk = 871, published 779, never published 92 | 871 files on disk; 779 tracked at `3697eb2`; 92 not | **correct** (D-RI01 §3) |

### Does not reconcile

**2.1 `8e9126b` tree count is wrong by 9.** D-RI04 §5 asserts 5,358 files at the `8e9126b` baseline. `git ls-tree -r 8e9126b` = **5,349**. 5,358 is the count of `6c5d29d`, the defective commit's *parent*. The table mislabels the parent as the baseline.

**2.2 `76ec7b6` tree count is wrong by 1.** D-RI04 §5 asserts 5,358; `git ls-tree -r 76ec7b6` = **5,359** (the seal commit adds one file under `docs/`).

**2.3 A third, wrong population number survives: 2,343.**
```
D-RI05-…:94  A credential-shaped content scan across all 2,343 owner files …
D-RI06-…:16  Population: all 2,343 owner files on the workstation — 2,315 published
             by the defective commit and 92 never published.
```
2,315 + 92 = **2,407**, which is the number D-RI01 §3 goes to the trouble of establishing. 2,343 is arithmetic that cannot be derived from either figure, and it is not reconciled anywhere.

**2.4 D-RI06 §2 classifies only 28 of the 92 never-published files.** The "Never published" column totals 28 (8 + 20 + 0 + 0 + 0 + 0). So 64 of the 92 files the same document claims to have scanned are unaccounted for. The content-scan population inherits the gap.

**2.5 D-RI07 §1 still claims twelve worktrees.**
```
D-RI07-…:14 | No existing worktrees altered | verified — 12 worktrees, same paths
             and HEADs as at admission; none created, removed or moved | verified |
```
`git worktree list` returns the primary checkout plus **3** linked worktrees (`baseline-wt`, `ANDIRIT-CANONICAL-VERIFY`, `rejected`). D-RI01 §2 row 7, D-RI02 §4, D-RI20 §1 and D-RI22 were all corrected to the 12-at-admission / 4-at-terminal framing. D-RI07 — one of the two documents the review was specifically asked to check — was not, and still asserts a count that no longer exists and a "none removed" that a concurrent actor did remove.

### Fix

- D-RI04 §5: `8e9126b` → 5,349; `76ec7b6` → 5,359; or relabel the first row `6c5d29d (parent of the defective commit)` and keep 5,358 there. The "43% jump" is correct either way (7,673 / 5,358).
- D-RI05 L94 and D-RI06 L16: 2,343 → 2,407, and reconcile D-RI06 §2's never-published column to 92 or state the 64-file exclusion explicitly.
- D-RI07 §1 row 4: adopt the same admission/terminal framing used in D-RI01, D-RI02, D-RI20 and D-RI22 (`12 at admission / 4 at the terminal boundary, reduced by a concurrent commission at 2026-12-15 00:37`).

---

## 3. Evidence leakage

**Verdict: SUBSTANTIATED.** No credential material leaks. Absolute paths, workstation topology and the locations of the "local-only" sensitive artefacts do — and D-RI16 Challenge 3 states the opposite.

I scanned all 20 committed files in `docs/evidence/ANDIRIT-REPOSITORY-INTEGRITY-01/` with patterns for absolute drive paths, POSIX paths, 32/40/64-hex digests, the local username, and the credential shapes listed in D-RI06 §1 (private-key blocks, `AKIA…`, `gh[pousr]_…`, `sk-…`, `xox…`, JWTs, bearer tokens, password assignments, connection strings).

**Credential-shaped content: none.** The only pattern matches were the words "secret" and "token" in prose. That part of the commission's work holds.

### What is committed and public

**3.1 Twelve absolute filesystem paths with SHAs and branch names — D-RI02 §4.**

```
| `D:/m54b-stage6/baseline-wt`                            | `2d1e8ec` | detached |
| `D:/temp/ANDIRIT-CANONICAL-VERIFY`                      | `1a27331` | detached |
| `D:/temp/ANDIRIT-VERSE-REM-01-WIN/linux`                | `400f8ca` | detached |
| `C:/Users/Laszlos/source/repos/Solo/andirit-verse-impl-01-work` | `82367aa` | codex/andirit-verse-impl-01 |
… 12 rows, plus ``D:/temp/ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01/…``, ``…/REFRESH-PROD-01/worktree`` …
```

This is private drive layout, unrelated project directory names, worktree naming conventions and branch topology. It is reconnaissance value for anyone targeting the owner's workstation, and it is not needed to substantiate any claim in the commission (the claim is "a concurrent commission retired eight of them", which needs a count, not twelve paths).

**3.2 The username and the external hooks path — D-RI02 §6, D-RI10 §75.**
```
| `core.hooksPath` | `C:/Users/Laszlos/.codex/git-identity/hooks.gitconfig` | points outside the repository |
```
The effective value is `.../hooks`, not `.../hooks.gitconfig` — the evidence records a value that is not the one in force. It discloses the Windows username and an out-of-repo tooling directory.

**3.3 The absolute paths of the artefacts the documents call local-only — D-RI03 L7, D-RI06 L9.**
```
`D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-REPOSITORY-INTEGRITY-01\sensitive\owner-asset-integrity.csv`
```
D-RI03 L5-7 says this is "deliberately not committed or published" — and then publishes its full path, including that its parent directory is named `sensitive`. Publishing the location of the sensitive inventory is the leak, and it directly contradicts the sentence above it.

**3.4 The absolute primary checkout path — D-RI01 L72, D-RI14 L28, D-RI20 L12.**

**3.5 The retrieval URLs for already-published owner content — D-RI05 L42-43.** The raw.githubusercontent and API URLs are a ready-made index into the 2,315 already-public files. The exposure is pre-existing, but re-publishing the map is a re-disclosure vector, and the "HTTP 200 / N bytes" results add nothing beyond "the content is reachable".

**Not present, and worth saying so:** file contents, digests of individual blobs, the per-file inventory, personal data, and any credential material.

### Fix

- Replace every absolute path in D-RI02 §4 with an opaque label (`worktree-07`, `aux-repo-03`) and keep the count in prose.
- Remove the absolute path from D-RI02 §6 and D-RI10 §75 and state "an external `core.hooksPath` outside the repository" (and correct the value to `hooks`).
- Remove the absolute path to the `sensitive/` receipt directory from D-RI03 and D-RI06; say "a workstation-local artefact excluded from the published evidence" and stop naming its directory.
- Drop the two URLs in D-RI05 L42-43; keep "verified reachable by SHA without authentication".
- Correct D-RI16 Challenge 3 from NOT SUBSTANTIATED to **PARTIALLY SUBSTANTIATED**: no credential material, but absolute owner filesystem paths and private structure are committed.

---

## 4. Can the control fail open accidentally?

**Verdict: SUBSTANTIATED — three real fail-opens, found by execution.** Several of the vectors the commission asked about are sound; I tested each rather than assuming.

### 4.1 Real: the publication range forgets every rejection except the last commit's

`gi_consume_name_status` unconditionally resets the verdict:

```
git-integrity-lib.sh:325-326
    GI_REJECTED=0
    GI_ENTRY_COUNT=0
```

`admit-publication.sh:96` calls it once per commit in the outgoing range, so each iteration destroys the verdict the previous commits accumulated. Instrumented trace over a 3-commit range (commit 2 adds an out-of-scope owner file, commit 3 is a clean change):

```
after commit e32fed98 : GI_REJECTED=0
  REJECT 1 path(s): outside the authorized commission scope
      e.g. fixtures/o.txt
after commit 09b2259d : GI_REJECTED=1        <-- correctly detected
after commit 608b96cb : GI_REJECTED=0        <-- reset by the last commit
[publication admission] OUTCOME: ADMITTED (3 commits examined)
```

**Fix.** In `admit-publication.sh`, save and restore the accumulator around each call, or (better) stop resetting in the library and have the caller set it once before the loop:

```
# admit-publication.sh, before the loop
GI_REJECTED=0; GI_ENTRY_COUNT=0; GI_BYTES=0
while IFS= read -r c; do
    ...
    local before_rej=$GI_REJECTED before_cnt=$GI_ENTRY_COUNT
    gi_consume_name_status < <(git show --name-status -z --format= "$c")
    GI_REJECTED=$(( GI_REJECTED + before_rej ))
    GI_ENTRY_COUNT=$(( GI_ENTRY_COUNT + before_cnt ))
done <<< "$COMMITS"
```
(and have `gi_consume_name_status` leave `GI_ENTRY_COUNT` and `GI_REJECTED` alone once the caller owns them). A new witness must cover it: default policy, c1 adds a protected path, c2 deletes it, expecting `rejected`.

### 4.2 Real: the tree-level check is skipped whenever the range is empty

```
admit-publication.sh:74-77     if [ -z "$COMMITS" ]; then … exit 0; fi
admit-publication.sh:99-107    PUBLISHED_PROTECTED=$(gi_protected_in_tree "$HEAD_REV")
```

The "belt and braces" check runs only when at least one commit is outgoing. Reproduced: a repository whose HEAD tree contains `fixtures/o.txt`, pushed and fetched, has an empty outgoing range — the control reports `NOTHING OUTGOING (HEAD is already on every remote)` and exits 0.

**Fix.** Move the `gi_protected_in_tree "$HEAD_REV"` block (and a forbidden-ext/name tree scan) **above** the empty-range early exit. The empty-range case is precisely the state in which nobody has looked at the tree yet.

### 4.3 Real: a CRLF in the manifest silently disables the rule on that line

`gi_load_manifest` never strips `\r` (`git-integrity-lib.sh:186-198`). A pattern becomes `fixtures/*\r`, which matches nothing in **both** matchers — `[[ $p == $pat ]]` (`:69`) and the escaped-regex path (`:39`).

Reproduced with the realistic Windows shape — the `baseline` line written normally, one rule appended with a CRLF (what `Out-File -Append` produces):

```
manifest line 4 bytes: p r o t e c t e d   f i x t u r e s / *  \r \n
commission=X strict-scope=yes
[staged-file admission] OUTCOME: ADMITTED (1 entries, 13 bytes)
```

with `authorized-add fixtures/*` present. The `protected fixtures/*` rule no-ops and the owner file is admitted. (A manifest in which *every* line is CRLF fails closed only by accident, because `baseline` then measures 41 characters and trips the 40-hex test at `:229`. The mixed manifest — the realistic case — fails **open**.)

**Fix.** `line="${line%$'\r'}"` immediately after `read -r line`, and add a hard control error if a CR is found anywhere in the manifest, so the failure is loud in both cases.

### 4.4 Vectors tested and found SOUND

| Vector asked about | Test | Result |
|---|---|---|
| empty arrays under `set -u` | manifest with no `protected`/`forbidden-*` lines at all; bash 5.3.15 | fine — length guards plus bash ≥4.4 semantics |
| `read -r -d ''` dropping the final token | single staged file → 1 entry; `git mv` → 2 entries | fine — git's `-z` terminates the last token |
| trailing blank manifest line / missing final newline | both variants | both rejected correctly |
| paths beginning with `-` (and manifest patterns too) | `-weird/a.txt` staged, `authorized-add -weird/*` | fine — all paths travel via `-z` and process substitution |
| `sort -u` on a rejected population | 60 files | all 60 reported |
| the `(.*)` default-policy fallback | default policy | it admits only into the *scope* dimension; the protected and forbidden rules still apply |
| `gi_pair_field` mis-parsing tabs | a TAB in a path | latent only (cannot be created reliably on this host); would truncate a reported path, not produce a miss |

### 4.5 One latent inconsistency worth recording

The two matchers disagree for patterns containing a character class. `[[ "$p" == $pat ]]` (`:69`) is bash globbing, where `fixtures/[a-z]*` is a class; `gi_glob_to_regex` (`:39`) escapes `[` and `]`, so the regex path reads it literally. Tested: the effect is a different *category label*, never a different verdict, because the admitted-set path uses globbing and the rejected-set path uses regex. Not a fail-open, but the pattern grammar documented in D-RI10 §4 ("everything else is literal") is only true of one of the two engines.

---

## 5. Range detection

**Verdict: PARTIALLY SUBSTANTIATED. The claim in the code comment, the README and AGENTS.md is false.**

### 5.1 The argument-order fix is real

`admit-publication.sh:73` is `git rev-list --reverse "$HEAD_REV" --not --remotes`. HEAD precedes `--not`, so HEAD is not excluded. The comment at `:65-72` describes a bug that genuinely existed and is genuinely fixed. Verified: a range of 3 commits is enumerated.

### 5.2 A protected path in the first commit of a brand-new branch with no remote-tracking ref — CAUGHT

Fresh repository, no remotes at all, `brandnew` branching from the seed commit, first commit adds `fixtures/o.txt`:

```
remote-tracking refs: 0
range size: 2
[publication admission] commission=X strict-scope=yes outgoing-commits=2
  REJECT 1 path(s): outside the authorized commission scope
      e.g. fixtures/o.txt
[publication admission] OUTCOME: REJECTED (2 commits examined)
```

**Caught.** This sub-claim holds.

### 5.3 "Earlier commit added unauthorized content, later commit removed it" — MISSED

Two shapes, both the exact incident shape:

**Default policy** (what the hosted workflow uses):
```
[publication admission] commission=default-policy strict-scope=no outgoing-commits=3
  -- commit 9b85ca494a --     (seed)
  -- commit 331036f5b7 --
  REJECT M fixtures/o.txt : protected            <-- detected
  -- commit 331036f5b7 --     (c2: removes it)
  WARNING: deletion(s) reported and not authorized in default policy mode (1): fixtures/o.txt
[publication admission] OUTCOME: ADMITTED (3 commits examined)     exit=0
```

**Strict manifest, deletion authorized** (`authorized-delete fixtures/*`):
```
  -- commit ec6d6a26df --
  REJECT 1 path(s): protected owner path
      e.g. fixtures/o.txt                          <-- detected
  -- commit e54d9047b5 --     (c2: authorized deletion)
[publication admission] OUTCOME: ADMITTED (3 commits examined)     exit=0
```

**Both miss.** RI-15 passes only because in its manifest the deletion is *itself* out of scope, which independently sets `GI_REJECTED=1` on the last commit and masks the reset. Change the manifest to authorize the deletion, or switch to the default policy, and RI-15's shape is admitted.

### 5.4 And the hosted CI is in a state where nothing is examined at all

`actions/checkout@v4` (any `fetch-depth`) leaves `refs/remotes/origin/<branch>` pointing at the commit it checks out, i.e. at HEAD. Simulated on a repository that had *already pushed* a commit containing `fixtures/owner.txt`:

```
refs/remotes/origin/main -> 6efbdf2   HEAD = 6efbdf2
git rev-list HEAD --not --remotes  ->  0 commits
[publication admission] OUTCOME: NOTHING OUTGOING (HEAD is already on every remote)
CONTROL EXIT=0
git ls-tree -r --name-only HEAD -- fixtures  ->  fixtures/owner.txt
```

The range is empty, so the early exit at `:74-77` fires, so the tree check at `:99-107` never runs, so the push that put owner content on the remote is admitted. The PR branch of the workflow is likewise vacuous: `admit-staged.sh --default-policy` against a clean checkout reports `NOTHING TO ADMIT (index matches HEAD)` and exits 0, and the `admit-publication.sh check --head "$base"` step it precedes is wrapped in `|| true`.

**The advertised non-bypassable control does not run a meaningful check.** An agent can reproduce the 2026-12-14 incident today, push it, and the `repo-integrity` workflow will be green.

### Fix

1. Accumulate `GI_REJECTED` across the range (§4.1).
2. Run `gi_protected_in_tree "$HEAD_REV"` and a forbidden-ext/name tree scan before the empty-range early exit (§4.2).
3. In `.github/workflows/repo-integrity.yml`, on `push` do not use `--not --remotes`: the range is definitionally empty in CI. Use the `before`/`after` SHAs from the push event payload (`github.event.before`, `github.sha`) to derive the range — `git rev-list "$before..$after"` — and enforce the deny-list against every commit's tree and name-status. On `pull_request`, enforce the deny-list against `git diff --name-only "$base" "$head"` rather than against an empty index.
4. Change `admit-publication.sh:75`'s message from `NOTHING OUTGOING` to a warning plus the tree check result, so an empty range is never silently an admission.

---

## 6. Operational friction

**Verdict: SUBSTANTIATED — tolerable for ordinary work, but the incident population still costs 18.5 minutes, so the performance claim is not closed.** Timed with `date +%s%N` from the repository root under Git bash 5.3.15.

| Step | Wall clock |
|---|---|
| `bash tools/repo-integrity/admit-staged.sh --default-policy` (clean index, nothing staged) | **1.254 s** |
| `bash tools/repo-integrity/admit-staged.sh --default-policy` (1 harmless new file staged under `docs/evidence/`) | **1.949 s** |
| `bash tools/repo-integrity/admit-publication.sh check --default-policy --head HEAD --max-commits 200` | **0.366 s** |
| `git restore --staged <files>` (2,301 staged files) | **0.421 s** |
| `bash tools/repo-integrity/admit-staged.sh --default-policy` with **2,301 files staged** | **1,112.758 s (18 min 33 s)** |
| `bash tests/repo-integrity/run-witnesses.sh` (23 witnesses) | 23/23 pass, whole suite inside a 120 s foreground budget |

1.9 s for an ordinary commit is fine. **1,112 s for the population the incident actually produced is not** — and it is the exact number that decides whether an operator disables the control, which is the argument D-RI16 §6 itself uses.

### Localisation of the cost (measured, not guessed)

600-file population, three controlled variants:

| Variant | Wall clock |
|---|---|
| (a) full `admit-staged.sh --default-policy` | 172.882 s |
| (b) same, with `gi_check_whitespace_only` short-circuited to a no-op | 159.629 s |
| (c) same, with `gi_check_whitespace_only` rewritten as one `grep -Fxf` set difference | 176.077 s |

The whitespace check is **not** the bottleneck: replacing it entirely saves 13 s and rewriting it as O(N) saves nothing. Isolated micro-benchmarks on the same 600-path population:

| Component | Wall clock |
|---|---|
| the staged-byte loop (`admit-staged.sh:62-70`), 600 paths | 82.457 s / 99.810 s (two runs) |
| the two whitespace-scan `git diff` calls (`admit-staged.sh:58-59`) | 0.358 s |
| the full control | 172.882 s / 222.694 s |
| the batched equivalent of the byte loop | 0.424 s |

The cost is the staged-byte accounting loop:

```
admit-staged.sh:62-70
STAGED_BYTES=0
while IFS= read -r -d '' path; do
    if git rev-parse --verify -q HEAD >/dev/null 2>&1; then
        sz=$(git cat-file -s ":$path" 2>/dev/null || echo 0)     # <-- one git PROCESS PER PATH
    else
        sz=$(git cat-file -s ":$path" 2>/dev/null || echo 0)     # <-- identical branch, dead code
    fi
    STAGED_BYTES=$((STAGED_BYTES + ${sz:-0}))
done < <(git diff --cached --name-only -z 2>/dev/null)
```

Two `git` processes (plus `rev-parse`) per staged file. On this workstation that is the ~267 ms/path figure implied by 600 paths → 160 s. **This is the same class of defect D-RI16 §6 claims to have fixed by moving per-path work out of subprocesses; the fix addressed the glob matchers and left the per-path `git cat-file` in place.** The whitespace set-difference code that is now in `gi_check_whitespace_only` is byte-identical in behaviour to the 374375a version (only the `gi_any_match` signature changed), so D-RI16's 5.73 s figure for 2,315 paths cannot be reproduced against `HEAD` and should not be quoted as current.

**Fix (verified).** Replace the loop with a single pass over `git diff --cached --raw -z`, whose post-image column is the staged blob SHA; `git cat-file --batch-check` sizes them all in one process. Measured on the same 600-path population that includes an add, a delete and a modify:

```
STAGED_BYTES=$( git diff --cached --raw -z \
  | tr '\0' '\n' \
  | awk 'NF>=4 && $4 !~ /^0+$/ {print $4}' \
  | git cat-file --batch-check='%(objectsize)' \
  | awk '{s+=$1} END{print s+0}' )
```

| | per-path loop (current) | one-pass replacement |
|---|---|---|
| wall clock | 99.810 s | **0.425 s** |
| bytes computed | 1,208 | **1,208** (identical) |

The `$4 !~ /^0+$/` guard is required: `--raw` prints an all-zero SHA for the missing side of a deletion, and `git cat-file` on the zero OID would return the size of the empty tree rather than zero.

### Other friction findings

- **`gi_check_whitespace_only` is still quadratic in principle** (`git-integrity-lib.sh:502-515` iterates every staged path and calls `gi_in_list` at `:74-82`, itself a `while read` over the whole list). It is not today's bottleneck (variant (c) above), but it becomes one the moment the `cat-file` loop is fixed. Fix it at the same time.
- **`admit-commit.sh` computes a value it never uses.** `admit-commit.sh:48` sets `GI_WHITESPACE_ONLY_NAMES` and no code reads it (3 references: two assignments, no consumer). Strict-mode whitespace detection costs one extra `git diff` and buys nothing, because `gi_check_whitespace_only` is never called from the commit control. Either call it or delete the assignment.
- `admit-staged.sh:64-68` has two identical branches (`if git rev-parse --verify -q HEAD … then sz=$(…) else sz=$(…)`). Dead code — see above.

---

## 7. Witness integrity

**Verdict: PARTIALLY SUBSTANTIATED.** I ran the suite: **23/23 pass**. None is tautological in the strict sense — every witness asserts an exit code from a real invocation, so deleting the control turns each into a FAIL (RI-03 would return 127). But three witnesses do not prove what their descriptions claim.

**7.1 RI-15 passes for the wrong reason.** Its shape is only the shape it claims to test if the *removal* commit is clean. In its manifest, `fixtures/*` is protected and nothing authorizes its deletion, so commit 2 is independently rejected and `GI_REJECTED` is 1 when the loop ends. Flip the manifest to authorize the deletion — or switch to the default policy — and the same shape is admitted (§5.3). **RI-15 does not test the property in D-RI13 §1 ("Later commit removes earlier unauthorized content | range still rejected") and in AGENTS.md:114-116.** Fix: add RI-15b with `authorized-delete fixtures/*` plus a protected path, and RI-15c under the default policy, both expecting `rejected`.

**7.2 RI-18 does not prove "no state change".** It compares `git status --porcelain | md5sum` and HEAD before and after a rejection. That is blind to anything which leaves `git status` unchanged: an index refresh, a mode change on a blob already staged, or the `.git/integrity-admission.receipt` that `admit-commit.sh` writes on every `admit`. It does not check the reflog, the object database, or mtimes. It is not tautological (a control that ran `git checkout .` would still be caught), but it is weak. Fix: also compare `git ls-files -s`, `git rev-parse HEAD`, `git reflog -1` and the object count (`git count-objects -v`).

**7.3 RI-22 exercises the hook — but only its default-policy branch.** It copies the real controls and the real `.githooks/pre-commit`, sets `core.hooksPath`, and the commit is refused. It never sets `integrity.manifest`, so the strict branch of the hook is untested, and it never exercises the hook's "control not installed → skip" fail-open (§1.3). Fix: RI-22b with `git config integrity.manifest <file>`; RI-22c with `$TOOLS` removed, expecting the commit to be **refused**.

**7.4 RI-12 / RI-13 pass for the right reason** — they reach `gi_fatal` in `gi_load_manifest` on `[ -f "$mf" ]` and on the 40-hex test respectively. But they cover only the two easiest manifest faults. Nothing tests an unknown key, an empty value, a duplicate single-valued key, or a CRLF line — and the CRLF line is the one that fails **open** (§4.3).

**7.5 Dead code and over-determination.**
- `witnesses:282` computes `rc=$( run_admit "$d" --manifest "$d/commission.txt" )` in RI-14 and never uses it; the verdict rests only on `pubrc`.
- RI-05 stages 300 files under `flood/`, which would be rejected by scope alone. It does not isolate `limit-files`, so the limit rule is effectively untested. Fix: give RI-05 an `authorized-add flood/*` scope so the population ceiling is the only rule that can fire.
- RI-17 runs `admit-staged.sh` twice in the same state (once to grep for the finding, once for the exit code) — one assertion split across two runs.

**7.6 The witness catalogue documents the wrong lesson.** D-RI13 §3 defect 2 reads "Pipeline subshells discarded the control's rejection state … Fixed by process substitution." That is the same class of bug that survives in `admit-publication.sh`'s per-commit reset (§4.1), undiscovered by any witness. The catalogue proves the class was seen once and closed in the wrong place.

---

## 8. Platform consistency

**Verdict: PARTIALLY SUBSTANTIATED.** Mostly consistent, with one real behavioural divergence and one piece of dead code that would misbehave if it were ever wired up.

Platform facts established here: Git bash **5.3.15**, `OSTYPE=cygwin`, `TMPDIR` unset so `mktemp -d` resolves `/tmp` to the per-user temp directory; `date +%s%N` returns a full nanosecond epoch.

| Construct asked about | Git bash | Linux | Finding |
|---|---|---|---|
| `mktemp -d "${TMPDIR:-/tmp}/ri-$1-XXXXXX"` | works, `/tmp` fallback valid | works, `TMPDIR` set on runners | consistent |
| `date +%s%N` | works | works (GNU date) | consistent; unused by the controls |
| `[[ "$p" == $pat ]]` | bash glob | bash glob | **divergent** — see 8.1 |
| `head -n`, `sort -u`, here-strings, `read -r -d ''`, `(( ))` | GNU/bash on both | GNU/bash on both | consistent |
| `awk` pairing regexes | bundled awk, POSIX ERE | gawk/mawk, POSIX ERE | consistent |
| `tr '\037'` / `tr '\0'` | GNU coreutils | GNU coreutils | consistent |

**8.1 The two matchers diverge for character classes** (`git-integrity-lib.sh:39` vs `:69`) — covered in §4.5.

**8.2 `gi_paths_field` is dead code with a silent truncation bug.**
```
git-integrity-lib.sh:99-102
gi_paths_field() {
    tr '\037' '\n' | sed -n '2p'      # keeps only the SECOND line
}
```
One reference in the whole tree: its own definition. If it were ever connected to a multi-record stream it would silently report the wrong field. Delete it, or make it emit every field.

**8.3 `core.autocrlf=true` is set in the system gitconfig** (`C:/Program Files/Git/etc/gitconfig`), so every `git diff --cached` the controls run on Windows is subject to clean-filter rewriting. It is correct to classify line-ending changes separately, and the `git-integrity-lib.sh:489-515` set-difference design is right; but this is a Windows-only recurring false-positive source and the two `git diff` invocations it costs are part of the 1.9 s measured in challenge 6. Not a defect.

**8.4 `sh` and `BASH_SOURCE`.** D-RI16 records that `sh` is dash on Linux and lacks `BASH_SOURCE`. The controls use `${BASH_SOURCE[0]:-$0}` and are invoked with `bash` everywhere in the hooks and the workflow; `.githooks/pre-commit` and `pre-push` are `#!/bin/sh` and use only `$0`. I found no remaining case where a control is reached through `sh`. That fix holds.

**8.5 Hook file mode.** `.githooks/pre-commit` and `pre-push` are committed `100755` in `HEAD` (verified with `git ls-tree`), so D-RI16's challenge-8 finding is genuinely closed. But it means the *control only works on hosts whose Git honours the executable bit*; combined with `core.filemode=false` locally, a mode regression is invisible locally and only visible on Linux.

**8.6 macOS is untested.** The branch protection required checks include `test (windows/ubuntu/macos)`, but `repo-integrity.yml`'s matrix is `[ubuntu-latest, windows-latest]`. macOS ships bash 3.2, where `"${arr[@]}"` on an empty array under `set -u` is an error. The controls are therefore unqualified on a platform the repository's own CI matrix exercises. Either add `macos-latest` to the matrix or state the bash ≥4.4 requirement in `tools/repo-integrity/README.md`.

---

## 9. Reported vs actual

**Verdict: SUBSTANTIATED.** The understated claims are honest; three claims are overstated, and one of them is load-bearing.

| Claim | Source | Reality |
|---|---|---|
| the hosted workflow "protects against anything actually pushed", "effectively no" bypass | `tools/repo-integrity/README.md:56`, D-RI10 §5 | **Inert.** Empty range + skipped tree check + clean index = green on a push containing owner files (§5.4) |
| "an earlier commit that added unauthorized content is rejected even when a later commit removed it" | `AGENTS.md:114-116` (a *mandatory rule*), `tools/repo-integrity/admit-publication.sh:8-13`, `tools/repo-integrity/README.md:15`, `.githooks/pre-push:5-9`, D-RI16 §5 | **False** (§5.3). Also false in the code's own comment. |
| "rejects any staged change under `fixtures/**` or `scratch-cc/**`" | `tools/repo-integrity/README.md:33` | true of the code, but the README never says these are the *only* protected paths; `scratch-pub/` — an owner directory the commission itself discovered — is unprotected in the hosted layer (§1.1) |
| `.githooks` hooks are the active local control | `tools/repo-integrity/README.md:63-74`, D-RI10 §6, D-RI20 | **Not installed.** `core.hooksPath` points at the identity hooks (§1.4) |
| `git commit --only`, `git add -N`, `git update-index --cacheinfo` are "not blocked" | D-RI16 §1 | **Overstated in the other direction** — all three are blocked by the local hook (§1). The self-review reports a residual risk that does not exist, which is the mirror image of the one it misses. |
| no absolute owner filesystem paths in the committed evidence | D-RI16 §3 | **False** (§3) |
| All controls are "read-only … never write to the index, the working tree or any ref" | `git-integrity-lib.sh:11-12`, D-RI10 §2, `tools/repo-integrity/README.md:20` | `admit-commit.sh` **writes** `$ROOT/.git/integrity-admission.receipt` on every `admit` (`admit-commit.sh:43,58-63`). Inside `.git/`, so harmless in practice, but it is a write the header denies. |
| `--default-policy` refuses "abnormally large staged populations" (>25) | `tools/repo-integrity/README.md:37`, `git-integrity-lib.sh:252` | true — but it admits a 24-file population, so a staged owner population only has to be chunked (§1.1) |

**Accurate and worth crediting:** the exit-code contract is honoured throughout (0/1/2 with `gi_fatal` never returning 0); `verify-remote` really re-queries the remote rather than trusting the push exit code; the manifest grammar really is strictly validated; the NUL-delimited intake really does handle spaces and non-ASCII, which I verified with a path containing a space, a non-ASCII character and a leading `-`; `tools/repo-integrity/README.md:50-61` states plainly that the local hooks are bypassable and the hosted workflow is the enforceable one — which is exactly the sentence that §5.4 falsifies.

### Fix

- Correct `AGENTS.md:113-116` rule 7 to state the accumulated-range behaviour once §4.1 is fixed, and until then to state that only the final commit's classification is decisive.
- Rewrite `tools/repo-integrity/README.md:50-61` and D-RI10 §5 to say what the hosted workflow actually does after §5 is fixed: the deny-list applied to the pushed trees and to the commits in `$before..$after`.
- Add to "Known limitations": the empty-range early exit, the per-commit reset, the CRLF manifest fail-open, the hook's "control not installed → skip" fail-open, the unnamed-directory gap, and the fact that `.githooks` is not installed in this checkout.
- Amend the read-only sentence in `git-integrity-lib.sh:11-12` and `admit-commit.sh`'s header to name the receipt file it writes.

---

## Fit for purpose

**Not yet.** The staged-file control is genuinely good: it is fast, read-only, NUL-safe, path- and name-aware, and it would have rejected the 2026-12-14 commit at the pre-commit gate. I verified that directly by installing the hook against a synthetic repository reproducing the incident's shape — it refused.

But two defects make the system non-functional as a *prevention* control:

1. **The layer the commission designates as non-bypassable is inert.** The hosted workflow's outgoing-range check always computes an empty range, always takes the early exit, and never reaches the tree check. This is verified, not inferred (§5.4). Everything else the commission relies on — the local hook, the commission manifest — is either dormant in this checkout or bypassable with one flag.
2. **The outgoing-range check cannot hold a rejection across commits.** It detects a bad commit and then forgets it if any later commit is clean (§4.1). This is the exact property the control exists to provide, it is asserted in AGENTS.md as a mandatory rule, and RI-15 cannot detect the failure because its own shape masks it.

Neither is hard to fix: accumulate the verdict (a few lines), move the tree check above the early exit (a move), and derive the CI range from the push payload's `before`/`after` SHAs instead of `--not --remotes`. Add the CRLF strip and the hook fail-open fix, extend the protected list so a newly created owner directory is covered structurally rather than by name, and run `git config core.hooksPath .githooks`.

Until then, the honest description of this system is: a strong local staged-tree check that is too slow to use on a large population, a weak local commit gate that is not currently installed, an inert hosted check, and a discipline layer in `AGENTS.md` that is doing most of the actual work — which is precisely what the commission was created to stop relying on.

### Priority order for the fixes (cost, then consequence)

| # | Fix | Where | Effort | Why first |
|---|---|---|---|---|
| 1 | accumulate `GI_REJECTED` across the range | `admit-publication.sh:86-97` | ~4 lines | closes the incident-shaped hole |
| 2 | run the protected-path tree check before the empty-range exit | `admit-publication.sh:74-107` | a move | restores the belt-and-braces layer |
| 3 | derive the CI range from `github.event.before…github.sha` | `.github/workflows/repo-integrity.yml` | one step | makes the hosted control real |
| 4 | one-pass staged-byte total | `admit-staged.sh:62-70` | 4 lines | 18.5 min → <1 s, identical result |
| 5 | strip CR in the manifest parser; hard error on CR | `git-integrity-lib.sh:186-198` | 2 lines | closes a silent fail-open |
| 6 | hook: refuse instead of `exit 0` when tools are absent | `.githooks/pre-commit:41-44`, `pre-push:34-37` | 2 lines | closes a silent fail-open |
| 7 | protected list: structural default from untracked top-level dirs, plus `git config --get-all integrity.protected` | `git-integrity-lib.sh:249-259` | ~10 lines | closes the unnamed-directory gap |
| 8 | `git config core.hooksPath .githooks` | workstation | one command | makes the local gate real |
| 9 | reconcile the 5 bad numbers; redact the evidence paths | `docs/evidence/…` | editorial | the evidence is public |

---

*Review performed with `git -C D:\projects\Andirit` for inspection only. All counterexamples were built in `mktemp -d` directories outside the repository and outside every worktree. No commit, push, stage, branch, worktree or destructive git operation was performed by this review; the only file it created or modified is this one.*

---

## Appendix — reproduction

Every finding above is reproducible. All commands below are safe to re-run; none of them touches the repository under review except the read-only `git -C` invocations.

```bash
B='C:\Program Files\Git\bin\bash.exe'
T=D:/projects/Andirit/tools/repo-integrity
W=$(mktemp -d /tmp/ri-XXXXXX)

# ---- §5.3 / §4.1 : the range check forgets every rejection but the last commit's
d=$W/r1; mkdir -p $d/no-hooks $d/src; git init -q -b main $d
git -C $d config user.name w; git -C $d config user.email w@e.invalid
git -C $d config core.autocrlf false; git -C $d config core.hooksPath $d/no-hooks
printf 'seed\n' > $d/src/A.cs; git -C $d add src/A.cs; git -C $d commit -q -m seed
base=$(git -C $d rev-parse HEAD)
printf 'commission X\nbaseline %s\n' "$base" > $d/m.txt
mkdir -p $d/fixtures; printf 'owner\n' > $d/fixtures/o.txt
git -C $d add fixtures/o.txt; git -C $d commit -q -m 'c1 adds owner file'
git -C $d rm -q fixtures/o.txt;  git -C $d commit -q -m 'c2 removes owner file'
( cd $d && bash $T/admit-publication.sh check --default-policy --head HEAD )
# prints "REJECT M fixtures/o.txt : protected" then "OUTCOME: ADMITTED"; exit 0   <-- BUG

# ---- §5.4 : the hosted CI state (remote-tracking ref == HEAD) skips the tree check
d=$W/r2; mkdir -p $d/no-hooks $d/src; git init -q --bare -b main $d/up.git
git init -q -b main $d/w; cd $d/w
git config user.name w; git config user.email w@e.invalid; git config core.hooksPath $d/no-hooks
mkdir -p src fixtures; printf 'a\n' > src/A.cs; printf 'owner\n' > fixtures/owner.txt
git add -A; git commit -q -m 'pushes an owner file'; git remote add origin $d/up.git
git push -q origin main; git fetch -q origin     # <- exactly what actions/checkout@v4 leaves behind
bash $T/admit-publication.sh check --default-policy --head HEAD --max-commits 200
# prints "NOTHING OUTGOING"; exit 0, while `git ls-tree -r HEAD -- fixtures` shows the owner file

# ---- §4.3 : a CRLF manifest line silently disables the rule on that line
d=$W/r3; mkdir -p $d/no-hooks $d/src; git init -q -b main $d
git -C $d config user.name w; git -C $d config user.email w@e.invalid
git -C $d config core.hooksPath $d/no-hooks
printf 'seed\n' > $d/src/A.cs; git -C $d add src/A.cs; git -C $d commit -q -m seed
base=$(git -C $d rev-parse HEAD); mkdir -p $d/fixtures; printf 'owner\n' > $d/fixtures/o.txt
{ printf 'commission X\n'; printf 'baseline %s\n' "$base"
  printf 'authorized-add fixtures/*\n'; printf 'protected fixtures/*\r\n'; } > $d/m.txt
git -C $d add fixtures/o.txt
( cd $d && bash $T/admit-staged.sh --manifest $d/m.txt )   # ADMITTED, exit 0
# replace the CRLF line with an LF one and the identical staged file is REJECTED

# ---- §6 : the staged-byte loop is the friction
d=$W/r4; mkdir -p $d/no-hooks $d/src $d/flood; git init -q -b main $d
git -C $d config user.name w; git -C $d config user.email w@e.invalid
git -C $d config core.autocrlf false; git -C $d config core.hooksPath $d/no-hooks
printf 'seed\n' > $d/src/A.cs; git -C $d add src/A.cs; git -C $d commit -q -m seed
for i in $(seq 1 600); do printf 'x\n' > $d/flood/f$i.txt; done; git -C $d add flood
s=$(date +%s%N); ( cd $d && bash $T/admit-staged.sh --default-policy >/dev/null 2>&1 ); e=$(date +%s%N)
printf 'full control, 600 paths: %s.%03ds\n' $(( (e-s)/1000000000 )) $(( ((e-s)/1000000)%1000 ))
# ~173 s, versus 0.43 s for the one-pass replacement given in §6

# ---- §2 : the numbers that do not reconcile
git -C D:/projects/Andirit log -1 --format='%H %P' 3697eb2 5d0c767
git -C D:/projects/Andirit diff --name-only 6c5d29d 3697eb2 | wc -l      # 2316
git -C D:/projects/Andirit ls-tree -r --name-only 8e9126b | wc -l        # 5349  (D-RI04 says 5358)
git -C D:/projects/Andirit ls-tree -r --name-only 76ec7b6  | wc -l        # 5359  (D-RI04 says 5358)
git -C D:/projects/Andirit worktree list                                 # 4     (D-RI07 line 14 says 12)