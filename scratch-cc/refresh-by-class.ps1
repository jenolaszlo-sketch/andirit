$env:NUGET_PACKAGES = 'C:\Users\Laszlos\.nuget\packages'
Set-Location D:\projects\Andirit
Get-Process dotnet,testhost -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch {} }
Start-Sleep -Seconds 2
foreach ($cls in @('CoordinatorDeterministicTests','LifecycleTests','NegativeControlTests','ObservabilityTests','StorageOutcomeTests')) {
  $out = & dotnet test tests/Andirit.Refresh.Tests/Andirit.Refresh.Tests.csproj -c Release --nologo --filter "FullyQualifiedName~$cls" 2>&1 | Select-String -Pattern 'Passed!|Failed!|error CS' | Select-Object -Last 1
  $line = if ($out) { ($out.Line -replace '\s+', ' ') } else { 'NO RESULT (hang?)' }
  Write-Output "$cls => $line"
  if (-not $out) { Get-Process dotnet,testhost -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch {} }; Start-Sleep -Seconds 2 }
}
Write-Output 'BY-CLASS DONE'