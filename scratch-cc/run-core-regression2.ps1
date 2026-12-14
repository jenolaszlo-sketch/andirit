$env:NUGET_PACKAGES = 'C:\Users\Laszlos\.nuget\packages'
Set-Location D:\projects\Andirit
Get-Process testhost -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch {} }
$results = @()
foreach ($p in @(
  'tests/Andirit.Tests/Andirit.Tests.csproj',
  'tests/Andirit.Refresh.Tests/Andirit.Refresh.Tests.csproj',
  'tests/Andirit.Refresh.Native.Tests/Andirit.Refresh.Native.Tests.csproj',
  'tests/Andirit.TreeSitter.Tests/Andirit.TreeSitter.Tests.csproj')) {
  $out = & dotnet test $p -c Release --nologo 2>&1 | Select-String -Pattern 'Passed!|Failed!|error CS' | Select-Object -Last 1
  $line = if ($out) { ($out.Line -replace '\s+', ' ') } else { 'NO RESULT' }
  $results += ("{0} => {1}" -f (Split-Path $p -Leaf), $line)
}
$results | ForEach-Object { Write-Output $_ }
Write-Output 'CORE REGRESSION 2 DONE'