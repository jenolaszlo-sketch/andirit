$env:NUGET_PACKAGES = 'C:\Users\Laszlos\.nuget\packages'
Set-Location D:\projects\Andirit
Get-Process dotnet,testhost -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch {} }
Start-Sleep -Seconds 2
$suites = @(
  @{ P = 'tests/Andirit.Refresh.Tests/Andirit.Refresh.Tests.csproj'; T = 600 },
  @{ P = 'tests/Andirit.Tests/Andirit.Tests.csproj'; T = 300 },
  @{ P = 'tests/Andirit.Refresh.Native.Tests/Andirit.Refresh.Native.Tests.csproj'; T = 300 },
  @{ P = 'tests/Andirit.TreeSitter.Tests/Andirit.TreeSitter.Tests.csproj'; T = 300 },
  @{ P = 'tests/Andirit.LatticeDb.Tests/Andirit.LatticeDb.Tests.csproj'; T = 300 },
  @{ P = 'tests/Andirit.Mcp.Integration.Tests/Andirit.Mcp.Integration.Tests.csproj'; T = 600 },
  @{ P = 'tests/Andirit.Mcp.SemanticAssurance.Tests/Andirit.Mcp.SemanticAssurance.Tests.csproj'; T = 600 },
  @{ P = 'tests/Andirit.CSharp.Tests/Andirit.CSharp.Tests.csproj'; T = 300 },
  @{ P = 'tests/Andirit.Verse.Tests/Andirit.Verse.Tests.csproj'; T = 300 }
)
foreach ($s in $suites) {
  $proj = $s.P
  $name = (Split-Path $proj -Leaf)
  if (-not (Test-Path $proj)) { Write-Output "$name => MISSING PROJECT"; continue }
  $outPath = "C:\Windows\TEMP\sweep-$($name -replace '\.csproj','').out"
  $p = Start-Process -FilePath 'dotnet' -ArgumentList @(
    'test',$proj,'-c','Release','--nologo'
  ) -NoNewWindow -RedirectStandardOutput $outPath -RedirectStandardError "C:\Windows\TEMP\sweep.err" -PassThru
  if (-not $p.WaitForExit([int]($s.T) * 1000)) {
    Write-Output "$name => HANG at $($s.T)s"
    try { $p.Kill() } catch {}
    Get-Process dotnet,testhost -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch {} }
    Start-Sleep -Seconds 2
  } else {
    $text = Get-Content $outPath -Raw
    $summary = ($text -split "`n" | Where-Object { $_ -match 'Passed!|Failed!|error CS|error MSB' } | Select-Object -Last 1)
    $line = if ($summary) { $summary.Trim() } else { 'NO RESULT' }
    Write-Output "$name => exit=$($p.ExitCode) $line"
  }
}
Write-Output 'SWEEP DONE'