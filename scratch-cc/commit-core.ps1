Set-Location D:\projects\Andirit
git add src/Andirit/CodeFreshness.cs src/Andirit/CodeGraphStoreModels.cs src/Andirit/CodeIndexingLifecycle.cs src/Andirit.Refresh/RefreshCoordinator.cs src/Andirit.Refresh/RefreshSnapshot.cs tests/Andirit.Refresh.Tests/FreshnessAnalysisCompletenessWitnesses.cs
$msg = @'
fix(core): DEF-H03-E - incomplete provider analysis must not be certified current

The graph lifecycle previously discarded provider warning codes, so a
republication whose analysis was incomplete could still be certified as
Current. Provider coverage now propagates into CodeRepositoryIndexState
(AnalysisComplete / AnalysisWarningCodes), CheckFreshnessAsync reports
IncompleteAnalysis distinctly, and the coordinator refuses Current while
retaining the last usable graph. Qualified by CC-W01..CC-W10, including
controlled defect reintroduction (5 witnesses fail, 10/10 pass restored).
'@
$msg | Out-File scratch-cc\core-msg.txt -Encoding utf8
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\core-msg.txt 2>&1 | Select-Object -Last 1
git rev-parse HEAD