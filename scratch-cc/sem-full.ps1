$env:NUGET_PACKAGES = 'C:\Users\Laszlos\.nuget\packages'
Set-Location D:\projects\Andirit
Get-Process dotnet,testhost -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch {} }
Start-Sleep -Seconds 2
$p = Start-Process -FilePath 'dotnet' -ArgumentList @(
  'test','tests/Andirit.Refresh.Tests/Andirit.Refresh.Tests.csproj',
  '-c','Release','--nologo','--no-build','--filter','FullyQualifiedName~SemanticInvalidationTests'
) -NoNewWindow -RedirectStandardOutput 'C:\Windows\TEMP\si3.out' -RedirectStandardError 'C:\Windows\TEMP\si3.err' -PassThru
if (-not $p.WaitForExit(300000)) {
  Write-Output 'HANG at 300s'
  try { $p.Kill() } catch {}
} else {
  Write-Output "exit: $($p.ExitCode)"
}
Get-Content C:\Windows\TEMP\si3.out | Select-String -Pattern 'Passed!|Failed!|Failed Andirit' | Select-Object -First 6 | ForEach-Object { $_.Line.Trim() }