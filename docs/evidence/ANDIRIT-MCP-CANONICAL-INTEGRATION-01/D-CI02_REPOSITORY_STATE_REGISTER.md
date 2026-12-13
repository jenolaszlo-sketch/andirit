# D-CI02 — Authoritative repository and remote state register

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Verified:** 2026-12-13 (admission)

## Canonical repository identity

- Remote: `https://github.com/jenolaszlo-sketch/andirit.git` (origin, fetch+push)
- Default branch: `main`; canonical head at admission `403fed9c3cfabffa195fa03cad90d17104c8327e`
- Local checkout: `D:\projects\Andirit` (sole active development checkout per charter §2.1)

## Branch heads (ls-remote-verified)

| Ref | Remote SHA |
|---|---|
| `main` | `403fed9c3cfabffa195fa03cad90d17104c8327e` |
| `commission/canonical-closure-01-01` (candidate) | `1ce271d50721d065bf3f639d40ced696c1d507b5` |
| `commission/mcp-operational-adoption-01` | `56c8c6b0f249dc81175d50fdf627b820cf0ef125` |
| `commission/andirit-mcp-production-qualification-01` | `193eb89c803b981c189066fdaf467014332e5b22` |
| `commission/canonical-baseline-01` | `02ef8a7…` (local branch ahead 1 of origin) |
| `archive/*` (10 refs) | archived predecessor history — preserved, untouched |

## Pull requests (GitHub API, verified live)

| PR | State | Head | Mergeable | Note |
|---|---|---|---|---|
| #15 | OPEN | `56c8c6b` | MERGEABLE, CLEAN | operational-adoption delta |
| #16 | OPEN | `1ce271d` | MERGEABLE, CLEAN | canonical-closure candidate (contains #15 content — containment analysis in D-CI07) |

No relevant PR was merged, closed, amended or superseded between the predecessor terminal
reports and this admission (both PRs unchanged; `main` unchanged).

## Branch protection and merge requirements (GitHub API)

- Required status checks: `registry-assurance (windows-latest)`, `registry-assurance
  (ubuntu-latest)`, `test (windows-latest)`, `test (ubuntu-latest)`, `test (macos-latest)`, `pack`.
- `enforce_admins`: **false** — administrative override is technically possible; this
  commission will NOT use it (charter §9.1).
- `allow_force_pushes`: false; `allow_deletions`: false; `required_linear_history`: false
  (merge commits permitted); signatures not required.
- Repo merge settings: merge commit ✓, squash ✓, rebase ✓; `delete_branch_on_merge`: false.

## Tags, releases, packages

- Git tags: `v0.2.0-preview.5` … `v0.2.0-preview.9`.
- GitHub releases: **none**.
- Public nuget.org packages (verified via v3 flat-container + search at admission):
  `Andirit` .7/.8/.9, `Andirit.Abstractions` .7/.8/.9, `Andirit.Refresh` .9,
  `Andirit.LatticeDb` .7/.8/.9, `Andirit.CSharp` .7/.8/.9, `Andirit.Verse` .8/.9.
  `Andirit.Mcp.Server`, `Andirit.Mcp.Abstractions`, `Andirit.Mcp.Tools`: **absent**.
  → No version collision for the MCP tool package; library packages already carry
  `0.2.0-preview.9`, so a future `Andirit.Mcp.Server@0.2.0-preview.9` publication would be
  the first of that package id but shares the version string with published library
  packages (publication-decision note, D-CI16).
