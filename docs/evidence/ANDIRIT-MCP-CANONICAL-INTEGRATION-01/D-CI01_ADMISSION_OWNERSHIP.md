# D-CI01 — Commission admission and ownership receipt

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Admitted:** 2026-12-13

## Ownership acquisition

- Predecessor `ANDIRIT-MCP-CANONICAL-CLOSURE-01` released exclusive workspace ownership in its
  terminal report (D-CC20 §5, sealed in its package): branch tip `1ce271d` remote-verified,
  tracked tree clean.
- Predecessor `ANDIRIT-MCP-OPERATIONAL-ADOPTION-01` had stopped at its owner-review boundary
  (terminal report, in-repo seal `56c8c6b`).
- At admission (2026-12-13 ~10:00Z): the canonical checkout
  `D:\projects\Andirit` is on `commission/canonical-closure-01-01` @ `1ce271d`, tracked files
  clean, no stashes; the only concurrent processes are this harness session and one stale
  `dotnet …Andirit.Mcp.Server.dll` server process from live build outputs (PID 21208) —
  recorded as an admission finding, terminated before any build activity (see D-CI21, file-lock
  limitation), not a conflicting commission.
- **Exclusive write ownership ACQUIRED** by this commission at admission; held through
  integration; release recorded at closure (D-CI28).

## Admission state snapshot (verified, not assumed)

| Item | State |
|---|---|
| `origin/main` | `403fed9` (unchanged since predecessor reports; verified via ls-remote) |
| Candidate branch remote tip | `1ce271d50721d065bf3f639d40ced696c1d507b5` (ls-remote-verified) |
| PR #15 | OPEN, MERGEABLE, CLEAN, head `56c8c6b` |
| PR #16 | OPEN, MERGEABLE, CLEAN, head `1ce271d` — unchanged since predecessor closure |
| Branch protection | required: registry-assurance (win/ubuntu), test (win/ubuntu/macos), pack; enforce_admins=false; force-push/deletions disabled; linear history NOT required |
| Merge methods | merge commit, squash, rebase all enabled; delete_branch_on_merge=false |
| Tags | `v0.2.0-preview.5` … `v0.2.0-preview.9` exist (git tags) |
| GitHub releases | none |
| Public packages (nuget.org, verified live) | `Andirit` 0.2.0-preview.7–.9, `Andirit.Abstractions` .7–.9, `Andirit.Refresh` .9, `Andirit.LatticeDb` .7–.9, `Andirit.CSharp` .7–.9, `Andirit.Verse` .8–.9; `Andirit.Mcp.Server`/`Mcp.Abstractions`/`Mcp.Tools` ABSENT |
| Divergence from reported baseline | none — PR heads, main, and checks all match predecessor reports; no PR merged/closed/amended in between |

## Resources

- Disk: D: 141.3 GB free, C: 37.2 GB free. RAM: ~3.8 GB free → sequential heavyweight work
  only (charter §8.4); no parallel campaigns.
