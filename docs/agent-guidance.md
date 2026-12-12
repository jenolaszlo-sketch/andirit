# Agent guidance — using Andirit

**Commission:** ANDIRIT-MCP-OPERATIONAL-ADOPTION-01 (D-OA18, D-OA19)
**Scope:** repository guidance for coding agents working in this repository.
The workstation-level instruction files (`AGENTS.md`) remain authoritative for
workstation and governance rules; nothing here overrides or duplicates them.

## 1. When Andirit is available

If an Andirit MCP server is configured for this repository (see the
[operational guide](mcp-operational-guide.md)), prefer it over ad-hoc grepping
for questions that are structural:

- Where is a symbol declared, and what does it contain? (`search`, `explore`)
- What calls or references this symbol? (`navigate` with `direction=callers`)
- What would changing it affect? (`impact`)
- What is the public surface of a type or namespace? (`inspect`)
- Is the indexed graph current? (`status`)

Conventional source inspection remains a valid and sometimes better tool for:
reading exact implementation bodies, comments, and formatting; one-off textual
searches with unusual context; and anything the graph's documented capability
boundaries exclude.

## 2. Required disciplines

1. **Freshness first.** Check `status` (or use `refresh`) after source changes
   before treating answers as current. A `Stale` or `Uninitialized` repository
   must trigger a refresh or a direct source read.
2. **Graph results are evidence, not truth.** Verify any material finding
   against the authoritative source before acting on it, especially before
   editing code. A wrong or stale graph fact must be reported as a finding.
3. **Know the capability boundaries.** TypeScript, JavaScript, Elixir and Verse
   extraction is structural: `navigate`/`explore` do not resolve call targets or
   type uses for those languages, and an empty result is never proof that
   nothing exists. See [docs/languages/](../languages/README.md).
4. **Do not spam equivalent queries.** Repeated identical `status`/`search`
   calls within one session are unnecessary; cache the answer or reuse it.
5. **Fail open on absence.** If the graph is unavailable or stale and a refresh
   is not practical, fall back to source inspection. Andirit being unavailable
   must never block the engineering task.
6. **Do not weaken the graph.** Never edit source, tests or configuration to
   make a graph answer look correct.

## 3. Reporting

When a graph answer materially assists an investigation, note the tool and the
result in the commission evidence (see
`docs/evidence/ANDIRIT-MCP-OPERATIONAL-ADOPTION-01/`). When it misleads, record
the exact tool response alongside the source that contradicts it — those cases
are the improvement backlog's input.

## 4. Progressive adoption proposal

Cross-repository adoption is outside this commission; this section records the
verified identities and a proposed order only. All paths were verified present
on this workstation on 2026-12-12.

| Order | Repository | Verified remote / location | Rationale | Prerequisites |
| --- | --- | --- | --- | --- |
| 1 | **Andirit** | `jenolaszlo-sketch/andirit` at `D:\projects\Andirit` | Already indexed and dogfooded by this commission; the dogfooding ledger is the adoption template. | None beyond keeping the graph fresh. |
| 2 | **LatticeDBSharp** | `jenolaszlo-sketch/lattice-db-sharp` at `C:\Users\Laszlos\source\repos\LatticeDBSharp` | Small, dependency-adjacent, and the natural second consumer of Andirit's storage layer — failures there are high-signal. | A clean checkout and a registered repository; no Andirit package release is required. |
| 3 | **Penghou** | `jenolaszlo-sketch/penghou` at `C:\Users\Laszlos\source\repos\Penghou` | Larger mixed codebase; exercises multi-language extraction at scale. | Staged rollout; monitor the repository-root scale limitation. |
| 4 | **policy-store-sharp** | `jenolaszlo-sketch/policy-store-sharp` at `D:\projects\policy-store-sharp` | Independent service; validates adoption outside the Andirit dependency chain. | Confirm build works from a clean clone. |
| 5 | **pilandok** | `D:\projects\pilandok` (no git remote configured) | Local-only repository; adoption is a workstation-local experiment. | Decide whether a remote exists before proposing wider use. |
| 6 | **gremlin-sharp** | `D:\projects\gremlin-sharp` (no git remote; internal working tree) | Active internal work; adopt only after its own stabilization. | None now; record as deferred. |

Each adoption step should record: repositories and scopes indexed, indexing
duration, freshness behaviour, at least ten real investigations with
graph-versus-source outcomes, and any defects discovered. No repository becomes
a mandatory Andirit consumer under this commission.