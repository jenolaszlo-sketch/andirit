Set-Location D:\projects\Andirit
git add src/Andirit.Refresh/RefreshCoordinator.cs tests/Andirit.Refresh.Tests/SemanticInvalidationTests.cs tests/Andirit.Mcp.Integration.Tests/HostConfigurationWitnesses.cs tests/Andirit.LatticeDb.Tests/LatticeCodeGraphStoreTests.cs
[IO.File]::WriteAllText('D:\projects\Andirit\scratch-cc\followup-msg.txt', (@'
fix(refresh): incomplete analysis is a terminal outcome, not a retryable failure

The IncompleteAnalysis post-verification branch returned a retryable cycle
result, so the reconcile loop scheduled a retry delay that never completes
under a manual clock (registration waits hung) and, on a real clock, burned
retries before mislabelling the deterministic condition as an operational
degradation. The cycle now completes successfully: the publication is
retained, the invariant held, and the state is reported as Stale with the
explicit detail.

Two pre-existing fixtures pinned the defective behavior with Verse content
outside the provider's supported grammar (SemanticInvalidationTests mixed
language, HostConfigurationWitnesses DEF-OA01); both are corrected to
supported module syntax so they qualify their original intent - mixed-language
currency and production host language coverage. The incomplete-analysis case
remains qualified by CC-W01..CC-W10. A durable-store witness now extends the
restoration coverage (CC-W07) to LatticeDb reopen.

Sweep after this change: Refresh 60, Tests 346, Native 9, TreeSitter 163,
LatticeDb 132, Mcp.Integration 17, SemanticAssurance 33, CSharp 372,
Verse 27 - all green.
'@).Replace("`r`n", "`n"))
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\followup-msg.txt 2>&1 | Select-Object -Last 1
git log --oneline -4
git status --short