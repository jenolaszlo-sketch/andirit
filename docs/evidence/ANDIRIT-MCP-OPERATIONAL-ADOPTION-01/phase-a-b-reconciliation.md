# D-OA01 / D-OA02 / D-OA03 - Predecessor acceptance, reconciliation and canonical integration assessment

**Commission:** ANDIRIT-MCP-OPERATIONAL-ADOPTION-01  -  **Recorded:** 2026-12-12.

## D-OA01 - Predecessor acceptance and reconciliation register

| Predecessor claim | Verification | Result |
| --- | --- | --- |
| Canonical `main` = `083d911` | `git ls-remote`; API readback | **Confirmed** - `403fed9` was reached by analysing ancestry: the referenced `083d911` is the parent of the MCP integration squash `403fed9`, so the baseline had advanced by one commit |
| MCP candidate `e02804aa` on `commission/andirit-mcp-production-qualification-01` | branch inspection | **Superseded** - the branch head is `ce5b912`, and `e02804a` is its ancestor (`git merge-base --is-ancestor`, exit 0) |
| Registry/CI state | hosted runs `48908381234`/`48908381244`, six required checks | Confirmed |
| Hosted CI green at 1,097 tests/platform | hosted evidence bindings | Confirmed |
| PR #13 integration | `gh pr view` | Confirmed (squash -> `403fed9`) |

**Critical structural finding:** `git merge-base origin/main
origin/commission/andirit-mcp-production-qualification-01` **fails** (no common
ancestor). The MCP branch is an **orphan delta branch**: 11 commits whose root
(`8295dbe`) contains only the MCP work tree. Its 132 files comprise 131 files
absent from canonical plus a modified `.gitignore`.

## D-OA02 - Repository and candidate ancestry register

| Identity | Value |
| --- | --- |
| Canonical `origin/main` at admission | `403fed9` |
| MCP branch (orphan delta) | `ce5b912`, root `8295dbe`, 11 commits, 132 files |
| Merge base with canonical | **none** |
| Delta content | 3 product projects + 13 test projects + solution/support files |
| Deliberately excluded from delta | `scratch/` probes, `inspect*.csx`, `versions.json.gz`, `stryker-config*.json`, `.config/dotnet-tools.json`, `NuGet.config` (named a local machine feed path), the candidate's 10-line `.gitignore` (would have replaced canonical's 482-line file), and six `*.Mutation.csproj` Stryker sandbox projects (absolute paths, development-only) |

## D-OA03 - Canonical integration assessment

Integration defects found and corrected (never resolved mechanically):

1. **Scratch-checkout paths.** All MCP `ProjectReference`s used either
   `..\..\..\..\..\projects\Andirit\src\...` (five-level) or absolute
   `D:\projects\Andirit\...` paths. Corrected to sibling-relative paths for the
   canonical layout.
2. **Package references instead of project references.** The MCP test projects
   consumed the MCP product projects as NuGet `PackageReference`s from a local
   feed (`NU1101` on canonical restore). Converted to `ProjectReference`s.
3. **Nullable pattern defect.** `FreshnessRecoveryWitnesses` used `is var`
   pattern matching that does not narrow nullability, failing canonical's
   warnings-as-errors. Corrected to a property pattern that still fails closed.

Predecessor qualification applicability: the protocol/security/transport
suites remained applicable because they exercise behaviour, not history;
nothing in the canonical lineage since the branch's base altered the contracts
they test. Integration defects (above) were requalified by the full solution
suite and hosted CI.

**Result:** integrated via PR #14 (protected squash-merge) as `403fed9`, then
requalified on that exact revision (runs `48908381234`, `48908381244`).