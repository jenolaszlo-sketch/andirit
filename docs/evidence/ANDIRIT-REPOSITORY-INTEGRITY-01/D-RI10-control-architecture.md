# D-RI10: REPOSITORY INTEGRITY CONTROL ARCHITECTURE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01
**Implementation:** `tools/repo-integrity/`, `.githooks/`, `.github/workflows/repo-integrity.yml`
**Reference:** `tools/repo-integrity/README.md` (operational documentation)

---

## 1. Design constraints accepted

| Constraint | Consequence for the design |
|---|---|
| No new heavyweight dependency | bash + git only; no package, service, or toolchain added |
| Portable across the portfolio | no PowerShell-only or Windows-only constructs |
| Must not obstruct ordinary work | two policy modes; strict scope is opt-in per commission |
| Must not conceal owner work | no broad ignore rules; protected paths are named explicitly |
| Must be testable without touching owner assets | all qualification uses synthetic repositories |
| Workstation has `core.hooksPath` outside the repository | hooks are chained, not assumed; hosted CI is the real enforcement |

## 2. Control inventory

| Control | Phase | Invocation | Exit contract |
|---|---|---|---|
| `admit-staged.sh` | E3 | `--manifest <file>` / `--default-policy` | 0 admitted / 1 rejected / 2 control error |
| `admit-commit.sh admit` | E4 | validates the proposed tree, records a receipt | same |
| `admit-commit.sh reconcile` | E4 | re-derives admission from the manifest and compares the actual commit | same |
| `admit-publication.sh check` | E5 | validates the entire outgoing range | same |
| `admit-publication.sh verify-remote` | E5 | re-queries the remote and asserts the published ref | same |

All controls are **read-only** with respect to the index, the working tree and
refs. The only file written is the local admission receipt under `.git/`, which
is never tracked and never pushed.

## 3. What each control detects

| Class of failure | staged | commit | publication |
|---|---|---|---|
| Unexpected file | yes | yes | yes |
| Unauthorized path (outside declared scope) | yes | yes | yes |
| Pre-existing owner asset (protected path) | yes | yes | yes |
| Unexpected deletion | yes | yes | yes |
| Unauthorized rename | yes | yes | yes |
| Abnormal file population | yes | — | — |
| Abnormal aggregate staged size | yes | — | — |
| Prohibited artifact category | yes | yes | yes |
| Line-ending-only change | yes | via staged admission | — |
| Earlier outgoing commit that added unauthorized content, removed later | — | — | **yes (the control's reason for existing)** |
| Published ref not matching the expected commit | — | — | **yes (verify-remote)** |

## 4. Pattern grammar

`*` matches any run of characters including `/`; `?` matches exactly one
character; everything else is literal. `tools/**` and `tools/*` are therefore
equivalent **by design** — there is no separate `**` token to misuse. Category
patterns are compiled into one combined regular expression and cached, so
admitting a population costs one grep per category rather than one subprocess
per path.

## 5. Enforcement boundaries

| Layer | Protects against | Bypassable by the agent? | Sees content |
|---|---|---|---|
| `AGENTS.md` rules | intent | **yes** — instructions are not enforcement | before |
| `.githooks/pre-commit`, `pre-push` | local mistakes | **yes** — `--no-verify`, deleting `.githooks`, changing `core.hooksPath` | before |
| `.github/workflows/repo-integrity.yml` | published content | effectively no | **after publication** |
| Branch protection | hiding an escape | no — force-push and deletion disabled | — |

This is stated plainly rather than exaggerated: the local hooks are an
early-warning control, the hosted workflow is the enforceable one, and branch
protection is what turns an escape into a visible, permanent record instead of a
silent rewrite.

## 6. Install note for this workstation

`core.hooksPath` points at `C:/Users/Laszlos/.codex/git-identity/hooks`, so
`.git/hooks` is ignored. Installing with:

```
git config core.hooksPath .githooks      # from the repository root
```

does not disable the identity hooks: `.githooks/integrity-hooks.conf` records
the previously active hooks path and both `pre-commit` and `pre-push` chain to
it before applying the integrity admission.

## 7. Commission change admission (E2) as implemented

A commission records its scope in an admission manifest (`admission-manifest.example.txt`
is the template; the active file is workstation-local and excluded from tracking
by a single line in `.git/info/exclude`). Scope expansion is allowed but must be
recorded — which is exactly what happened when `scratch-pub/` appeared mid-
commission: the protected list was extended, and the extension is recorded in the
manifest and in D-RI09.

## 8. Deliberate non-decisions

- **No broad ignore rules.** `.git/info/exclude` received exactly one narrow
  line, for the active manifest. Owner directories stay visible in
  `git status`.
- **No strict scope in hosted CI.** A commission's scope is not repository
  policy; CI applies the deny-list only.
- **No attempt to detect secrets in content.** The controls classify artifact
  *categories*, not content. They are not a secret scanner and are not
  represented as one.