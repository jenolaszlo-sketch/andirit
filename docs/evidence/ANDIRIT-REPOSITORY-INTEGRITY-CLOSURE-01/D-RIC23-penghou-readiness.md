# D-RIC23: PENGHOU EXTRACTION READINESS ASSESSMENT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase F)
**No extraction was performed.**

## 1. Separation of generic and repository-specific

| Component | Generic | Andirit-specific | Notes |
|---|---|---|---|
| Staged-file admission logic | **yes** | no | pure bash + git; no Andirit knowledge |
| Manifest grammar and scope model | **yes** | no | the contract is portable verbatim |
| Outgoing-range publication admission | **yes** | no | |
| Commit admission + reconciliation | **yes** | no | |
| Ownership primitives (claim/heartbeat/release/recover/requires) | **yes** | no | repository-agnostic by design |
| Cross-shell path translation | **yes** | no | part of the cross-platform adapter |
| Protected path **values** | no | **yes** | `fixtures/`, `scratch-cc/`, `scratch-pub/` are Andirit facts |
| Forbidden artifact categories | mostly | partly | credential categories are generic; the list is a policy choice |
| `AGENTS.md` rules | no | **yes** | must be re-expressed per repository |
| Hosted workflow thresholds | partly | partly | platform matrix is generic; check names are per-repo |
| `.githooks` installation procedure | **yes** | no | but the chained-hooks conf is workstation-local |

**Conclusion:** roughly 80% of the mechanism is generic and the remainder is
configuration. That is the shape the charter asked for.

## 2. Proposed portable architecture for Penghou

```
penghou/governance/repo-integrity/
  primitives/     glob-to-regex, manifest parsing, batched classification
  controls/       admit-staged, admit-commit, admit-publication
  ownership/      claim-ownership (the atomic primitives)
  adapters/       windows-git-bash, wsl2, linux (path translation, process view)
  contracts/      manifest schema, hook contract, CI contract, evidence contract
  policies/       default policy, per-repository overrides
tests/            the 45-witness population, parameterised by fixture path
```

**Reusable mechanism, repository-specific configuration** — rather than copying
scripts that diverge independently.

## 3. What must stay externally enforced

| Control | Why it cannot live in a reusable library |
|---|---|
| Required status checks | a repository setting, not code |
| Branch protection | a repository setting |
| `CODEOWNERS` for the control paths | a repository setting |
| Local hook installation | workstation state |
| The active admission manifest | by design local, so a commission cannot widen its own scope by pushing it |

A reusable library can *check* that these are configured and report when they are
not — which is exactly what CI-14 and D-RIC09 do today — but it cannot enforce
them.

## 4. Compatibility concerns across the portfolio

| Concern | Assessment |
|---|---|
| Repositories without `core.hooksPath` conflicts | straightforward |
| Repositories with an external `core.hooksPath` (as Andirit has) | needs the chaining pattern, already solved |
| `core.autocrlf` differences | handled: line-ending changes are classified, not assumed away |
| Case-insensitive filesystems (Windows, macOS) | not exercised here; macOS is untested |
| Non-NTFS shared storage (WSL on ext4) | single-namespace design assumes the same physical directory is visible to both shells |
| Repositories whose owners legitimately commit untracked scratch directories | each repository must decide its own protected list explicitly |

## 5. Readiness verdict

**Ready to propose, not ready to extract.** The mechanism is small, tested
45/45 on two platforms, and mostly generic. What is missing is a second adopter
to prove the configuration model generalises — and a home for it that is not
Andirit's own `tools/` directory.