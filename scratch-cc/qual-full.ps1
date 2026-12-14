$env:NUGET_PACKAGES = 'C:\Users\Laszlos\.nuget\packages'
Set-Location D:\projects\Andirit
Get-Process testhost,dotnet -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch {} }
Start-Sleep -Seconds 3

# Full solution restore + Release build
$build = & dotnet build Andirit.slnx -c Release --nologo 2>&1 | Out-String
($build -split "`n" | Where-Object { $_ -match 'Build succeeded|Build FAILED|error CS|Warning\(s\)' } | Select-Object -First 4) | ForEach-Object { Write-Output $_.Trim() }

# Sequential full test pass over every test project
$projects = Get-ChildItem tests -Directory | ForEach-Object { Get-ChildItem $_.FullName -Filter '*.csproj' | Select-Object -First 1 } | Select-Object -ExpandProperty FullName
$totalPassed = 0; $totalFailed = 0; $results = @()
foreach ($p in $projects) {
  $name = (Split-Path $p -Leaf) -replace '\.csproj',''
  $outPath = "C:\Windows\TEMP\ciq-$name.out"
  $proc = Start-Process -FilePath 'dotnet' -ArgumentList @('test',$p,'-c','Release','--nologo') -NoNewWindow -RedirectStandardOutput $outPath -RedirectStandardError "$env:TEMP\ciq.err" -PassThru
  if (-not $proc.WaitForExit(1200000)) {
    Write-Output "$name => TIMEOUT at 1200s"
    try { $proc.Kill() } catch {}
    $results += "$name => TIMEOUT"
    continue
  }
  $text = Get-Content $outPath -Raw
  $m = [regex]::Match($text, 'Passed!\s+-\s+Failed:\s+(\d+),\s+Passed:\s+(\d+),\s+Skipped:\s+(\d+),\s+Total:\s+(\d+)')
  if ($m.Success) {
    $f = [int]$m.Groups[1].Value; $p2 = [int]$m.Groups[2].Value; $t = [int]$m.Groups[4].Value
    $totalFailed += $f; $totalPassed += $p2
    $results += "$name => passed=$p2 failed=$f total=$t"
  } else {
    $results += "$name => NO RESULT (build error?)"
  }
}
$results | ForEach-Object { Write-Output $_ }
Write-Output "SOLUTION TOTAL: passed=$totalPassed failed=$totalFailed"
Write-Output 'FULL QUAL DONE'