# Repository integrity controls

Portable, executable controls that prevent a repeat of the 2026-12-14 incident,
in which an agent's broad `git add -A` committed 2,315 pre-existing owner files
(`fixtures/`, `scratch-cc/`) to a **public** repository.

Everything here is bash + git. No package dependency, no service dependency, no
new toolchain. It runs on Windows (Git bash) and Linux (verified: 23/23
qualification witnesses on both).

## The controls

| Control | Phase | Question it answers |
|---|---|---|
| `admit-staged.sh` | E3 | "May this staged tree become a commit?" |
| `admit-commit.sh` | E4 | "Does the commit that was actually created contain only admitted changes?" |
| `admit-publication.sh` | E5 | "May this entire outgoing range be published?" |

All three are **read-only**: they never write to the index, the working tree or
any ref. Exit codes are a contract:

| Code | Meaning |
|---|---|
| `0` | admitted (warnings may have been emitted) |
| `1` | **rejected** — a rule was violated |
| `2` | **control error** — missing/malformed manifest, unexpected git state. Always fails closed; never an admission. |

## The two policy modes

**Default policy** (`--default-policy`) — always available, narrow, and the
thing that would have stopped the incident:

- rejects any staged change under `fixtures/**` or `scratch-cc/**` (owner assets)
- rejects credential-shaped artifacts (`.pfx`, `.key`, `.pem`, `*.env`,
  `*secret*`, `*token*`, `*credential*`, `*password*`, `id_rsa*`, ...)
- rejects an abnormally large staged population (>25 files)
- reports deletions and line-ending-only changes as warnings without blocking
  ordinary work

**Strict commission scope** (`--manifest <file>`) — a commission declares its
authorized add/modify/delete paths, its protected paths, and its population
limits. Anything outside the declared scope is rejected. A missing or malformed
manifest is a control error (exit 2), never an admission.

Start from `admission-manifest.example.txt`. The **active** manifest is
commission-local and deliberately untracked (see `.git/info/exclude`): a
manifest committed to the repository would be applied to every future push by
CI, which is not any single commission's decision to make.

## Enforcement boundaries — read this before trusting it

| Layer | Protects against | Bypassable? |
|---|---|---|
| Agent instructions (`AGENTS.md`) | the agent deciding to do the wrong thing | yes — instructions are not enforcement |
| `.githooks/pre-commit`, `pre-push` | local mistakes, early and cheap | **yes** — `--no-verify`, deleting `.githooks`, changing `core.hooksPath`, or `git commit` from a different checkout |
| `.github/workflows/repo-integrity.yml` | anything actually pushed | effectively no by the agent, but it only sees content **after** publication |
| Branch protection | hiding a bad push afterwards | no — force-push and deletion are disabled on `main` |

Do not present the local hooks as a security control. They are an early-warning
control; the hosted workflow is the enforceable one; branch protection is what
makes an escape visible and permanent rather than silent.

### Installing the hooks on this workstation

This checkout has `core.hooksPath` pointing at an external identity-hooks
directory, so `.git/hooks` is ignored. To install without disabling the existing
identity enforcement:

```
git config core.hooksPath .githooks        # from the repository root
```

`.githooks/integrity-hooks.conf` records the previously active hooks path so the
identity hooks are chained first, not replaced.

## Running the controls

```
# what may I commit right now?
bash tools/repo-integrity/admit-staged.sh --default-policy
bash tools/repo-integrity/admit-commit.sh admit --manifest tools/repo-integrity/admission-manifest.txt

# after committing, prove the commit is what was admitted
bash tools/repo-integrity/admit-commit.sh reconcile --manifest tools/repo-integrity/admission-manifest.txt --commit HEAD

# before pushing, and again after pushing
bash tools/repo-integrity/admit-publication.sh check --default-policy --head HEAD
bash tools/repo-integrity/admit-publication.sh verify-remote --remote origin --branch main --expect "$(git rev-parse HEAD)"
```

`verify-remote` re-queries the remote and asserts the published ref equals the
expected commit. A successful `git push` exit code is not publication evidence.

## Qualifying the controls

```
bash tests/repo-integrity/run-witnesses.sh
AA_KEEP_REPOS=1 bash tests/repo-integrity/run-witnesses.sh        # keep the synthetic repos for inspection
AA_WITNESS_EVIDENCE=/path/evidence.txt bash tests/repo-integrity/run-witnesses.sh
```

Every witness builds an **isolated synthetic repository** in a temporary
directory. No Git worktree is created; no real owner asset is used as a test
subject; sensitive-material tests use synthetic content only. A witness that has
not executed is never reported as passed — the harness exits non-zero if any
mandatory witness fails.

## Known limitations

1. Filenames containing **newlines** are not handled by the line-based manifest
   grammar. Spaces and non-ASCII characters are handled correctly (witnesses
   RI-10, RI-11).
2. `core.autocrlf=true` on this workstation converts LF to CRLF on checkout, so
   a line-ending-only staged change is a real, recurring possibility. That is
   precisely why `admit-staged.sh` classifies it separately instead of ignoring
   it.
3. The controls inspect paths and sizes, not content, apart from the
   credential-shaped artifact categories. They are not a secret scanner.
4. Strict scope is enforced locally. The hosted workflow enforces the deny-list
   only, because a commission's scope is not repository policy.