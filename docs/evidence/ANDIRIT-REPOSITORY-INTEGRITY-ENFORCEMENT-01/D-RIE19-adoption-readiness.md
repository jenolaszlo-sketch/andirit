# D-RIE19: PORTFOLIO ADOPTION READINESS ASSESSMENT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 (Phase I)

## 1. Repository-independent mechanisms

| Mechanism | Portable? | Notes |
|---|---|---|
| Staged-file admission (scope, protected paths, population ceilings, artifact categories) | **yes** | pure bash + git, no platform dependency |
| Commit admission + post-commit reconciliation | **yes** | |
| Outgoing-range publication admission | **yes** | |
| Committed-artifact qualification (exact-blob materialization + identity verification + ledger reconciliation) | **yes** | the strongest portable artifact; no GitHub dependency |
| Mutation ownership primitives (claim / heartbeat / release / recover / requires) | **yes** | repository-local state in the common git dir |
| Admission manifest grammar | **yes** | line-based, strictly validated |
| Witness population and SKIP semantics | **yes** | 50 witnesses, host-conditional |

## 2. Andirit-specific components

| Component | Why specific |
|---|---|
| Protected path names (`fixtures/`, `scratch-cc/`, `scratch-pub/`) | this repository's owner directories |
| The commission manifest for `ANDIRIT-REPOSITORY-INTEGRITY-*` | this commission series |
| `AGENTS.md` content | this repository's agent instructions |
| Branch-protection check identities | this repository's workflow job names |

## 3. Platform and provider dependencies

| Dependency | Impact |
|---|---|
| GitHub branch protection required status checks | the only mandatory-enforcement mechanism; **not portable** to non-GitHub hosting |
| GitHub check identity = workflow job `name:` + matrix value | configuration must track workflow renames or enforcement silently disappears (recorded hazard) |
| Windows exec-bit absence | tree-hash identity is unreliable; content identity is required (already implemented) |
| Cross-shell ownership witnesses | require both Git bash and WSL2; untestable on single-shell runners |

## 4. Recommendation

**Adopt the qualification and admission mechanisms portfolio-wide; do not adopt
the enforcement configuration as a copy.** The enforcement layer is provider
configuration, not code — each repository must configure its own required checks
against its own workflow identities, and the hazard of identity drift must be
recorded per repository.

The recommended adoption vehicle is the committed-artifact qualification
procedure first, because it is provider-independent, has just demonstrated real
value (it caught an unset-variable crash, an inflated witness count, and an
unbounded recursion), and needs no configuration to be useful.

## 5. Known limitations carried into any adoption

1. Identity verification detects modified committed content, not planted
   untracked files (F-07).
2. The witness population's "cannot pass" guard is a threshold, and a threshold
   can be satisfied by inflation — CI-15's fix removed the known inflation, but
   the structural weakness remains and should be closed by counting distinct
   witness IDs rather than rows.
3. Cross-shell coverage is workstation-only.
4. Local hooks remain bypassable; hosted enforcement is the only real boundary.