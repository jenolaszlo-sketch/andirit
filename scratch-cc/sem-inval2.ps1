$env:NUGET_PACKAGES = 'C:\Users\Laszlos\.nuget\packages'
Set-Location D:\projects\Andirit
Get-Process dotnet,testhost -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch {} }
Start-Sleep -Seconds 2
$p = Start-Process -FilePath 'dotnet' -ArgumentList @(
  'test','tests/Andirit.Refresh.Tests/Andirit.Refresh.Tests.csproj',
  '-c','Release','--nologo','--filter','FullyQualifiedName~SemanticInvalidationTests',
  '--logger','console;verbosity=detailed'
) -NoNewWindow -RedirectStandardOutput 'C:\Windows\TEMP\si2.out' -RedirectStandardError 'C:\Windows\TEMP\si2.err' -PassThru
if (-not $p.WaitForExit(300000)) {
  Write-Output 'HANG at 300s; killing'
  try { $p.Kill() } catch {}
} else {
  Write-Output "exit: $($p.ExitCode)"
}
$text = Get-Content C:\Windows\TEMP\si2.out -Raw
Write-Output '=== last 25 lines ==='
($text -split "`n" | Select-Object -Last 25) -join "`n"