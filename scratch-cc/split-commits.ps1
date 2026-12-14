Set-Location D:\projects\Andirit
# 90787f6 mixed the core correction with the registry documentation change.
# Nothing is pushed: restructure into two clean, reviewable commits.
git reset --soft 12900a5
git restore --staged .

# --- commit 1: core correction (+ the public API snapshot it requires) ---
git add src/Andirit/CodeFreshness.cs src/Andirit/CodeGraphStoreModels.cs src/Andirit/CodeIndexingLifecycle.cs src/Andirit.Refresh/RefreshCoordinator.cs src/Andirit.Refresh/RefreshSnapshot.cs tests/Andirit.Refresh.Tests/FreshnessAnalysisCompletenessWitnesses.cs tests/Andirit.Tests/RuntimePublicApiContractTests.cs
[IO.File]::WriteAllText('D:\projects\Andirit\scratch-cc\core-msg.txt', (@'
fix(core): DEF-H03-E - incomplete provider analysis must not be certified current

The graph lifecycle previously discarded provider warning codes, so a
republication whose analysis was incomplete could still be certified as
Current. Provider coverage now propagates into CodeRepositoryIndexState
(AnalysisComplete / AnalysisWarningCodes), CheckFreshnessAsync reports
IncompleteAnalysis distinctly, and the coordinator refuses Current while
retaining the last usable graph.

Analysis-limiting warning codes follow the documented token convention in
CodeAnalysisCompleteness (incomplete, unsupported, undecodable, parse-error,
unavailable, fallback); benign codes such as unresolved-relationship reports
do not block currency. Qualified by CC-W01..CC-W10, including controlled
defect reintroduction (5 witnesses fail, 10/10 pass restored).
'@).Replace("`r`n", "`n"))
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\core-msg.txt 2>&1 | Select-Object -Last 1

# --- commit 2: registry/documentation truth ---
git add docs/languages/capability-registry.json docs/languages/README.md docs/languages/csharp.md docs/languages/typescript.md docs/languages/javascript.md docs/languages/elixir.md docs/languages/verse.md README.md
[IO.File]::WriteAllText('D:\projects\Andirit\scratch-cc\reg-msg.txt', (@'
docs(registry): Andirit ships an MCP surface in canonical source

The registry asserted "Andirit ships no MCP surface in this release" while
main carries src/Andirit.Mcp.*. Corrected to state the measured position:
implemented and canonically integrated, executably qualified (fixture-verified
over the in-repository suites), locally distributable, not publicly published.
Derived documentation regenerated with the canonical tooling (validate 0
errors, generate --check 0 drift, controls 29/29).
'@).Replace("`r`n", "`n"))
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\reg-msg.txt 2>&1 | Select-Object -Last 1
git log --oneline -4
git status --short