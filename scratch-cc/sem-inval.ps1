$env:NUGET_PACKAGES = 'C:\Users\Laszlos\.nuget\packages'
Set-Location D:\projects\Andirit
Get-Process dotnet,testhost -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch {} }
Start-Sleep -Seconds 2
$p = Start-Process -FilePath 'dotnet' -ArgumentList @(
  'test','tests/Andirit.Refresh.Tests/Andirit.Refresh.Tests.csproj',
  '-c','Release','--nologo','--filter','FullyQualifiedName~SemanticInvalidationTests'
) -NoNewWindow -RedirectStandardOutput 'C:\Windows\TEMP\si.out' -RedirectStandardError 'C:\Windows\TEMP\si.err' -PassThru
if (-not $p.WaitForExit(420000)) {
  Write-Output 'HANG: SemanticInvalidationTests did not complete within 420s'
  try { $p.Kill() } catch {}
} else {
  Write-Output "exit: $($p.ExitCode)"
}
$text = Get-Content C:\Windows\TEMP\si.out -Raw
$tail = ($text -split "`n" | Select-Object -Last 10) -join "`n"
Write-Output $tail
$fails = [regex]::Matches($text, 'Failed Andirit\.\S+\.(\w+)') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique
Write-Output "failing tests: $($fails -join ', ')"
$msgs = [regex]::Matches($text, '(?m)^\s*(Error Message.*|Expected:.*|Actual:.*)$') | ForEach-Object { $_.Groups[1].Value } | Select-Object -First 10
Write-Output "asserts: $($msgs -join ' | ')"