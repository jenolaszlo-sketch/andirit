Set-Location D:\projects\Andirit
# Local-only commits (never pushed): fold into one clean commit without a BOM.
git reset --soft 12900a5
$msg = @'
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
'@
[IO.File]::WriteAllText('D:\projects\Andirit\scratch-cc\core-msg.txt', $msg.Replace("`r`n", "`n"))
git add src/Andirit/CodeFreshness.cs src/Andirit/CodeGraphStoreModels.cs src/Andirit/CodeIndexingLifecycle.cs src/Andirit.Refresh/RefreshCoordinator.cs src/Andirit.Refresh/RefreshSnapshot.cs tests/Andirit.Refresh.Tests/FreshnessAnalysisCompletenessWitnesses.cs
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\core-msg.txt 2>&1 | Select-Object -Last 1
git rev-parse HEAD
git log --oneline -3