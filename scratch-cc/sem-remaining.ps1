$env:NUGET_PACKAGES = 'C:\Users\Laszlos\.nuget\packages'
Set-Location D:\projects\Andirit
Get-Process dotnet,testhost -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch {} }
Start-Sleep -Seconds 2
$names = @('CrossFileReferenceChange','SharedSignatureChange','InheritanceAndInterfaceChange','ProjectConfigurationChange','MixedLanguageRepository')
foreach ($name in $names) {
  $outPath = "C:\Windows\TEMP\sem-$name.out"
  $errPath = "C:\Windows\TEMP\sem-$name.err"
  $p = Start-Process -FilePath 'dotnet' -ArgumentList @(
    'test','tests/Andirit.Refresh.Tests/Andirit.Refresh.Tests.csproj',
    '-c','Release','--nologo','--no-build','--filter',"FullyQualifiedName~$name"
  ) -NoNewWindow -RedirectStandardOutput $outPath -RedirectStandardError $errPath -PassThru
  if (-not $p.WaitForExit(90000)) {
    Write-Output "$name => HANG at 90s"
    try { $p.Kill() } catch {}
  } else {
    $text = Get-Content $outPath -Raw
    $summary = ($text -split "`n" | Where-Object { $_ -match 'Passed!|Failed!' } | Select-Object -Last 1)
    Write-Output "$name => exit=$($p.ExitCode) $summary"
  }
}
Write-Output 'SEM REMAINING DONE'