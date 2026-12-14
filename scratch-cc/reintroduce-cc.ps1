$ErrorActionPreference = 'Continue'
$root = 'D:\projects\Andirit'
$env:NUGET_PACKAGES = 'C:\Users\Laszlos\.nuget\packages'
Set-Location $root

$file = 'src\Andirit\CodeIndexingLifecycle.cs'
$backup = "$file.cc-backup"
Copy-Item $file $backup -Force
$content = Get-Content $file -Raw
$old = 'analysisComplete: warningCodes.Length == 0,'
$new = 'analysisComplete: true, // DEFECT REINTRODUCTION (DEF-H03-E)'
if (-not $content.Contains($old)) { Write-Output 'PATCH FAILED'; Remove-Item $backup -Force; exit 1 }
Set-Content -Path $file -Value $content.Replace($old, $new) -NoNewline -Encoding UTF8

$b = & dotnet build src/Andirit/Andirit.csproj -c Release --nologo 2>&1 | Out-String
if ($b -match 'error CS') { Write-Output 'BUILD FAILED (defect)'; Copy-Item $backup $file -Force; Remove-Item $backup -Force; exit 1 }

$run = & dotnet test tests/Andirit.Refresh.Tests/Andirit.Refresh.Tests.csproj -c Release --nologo --filter 'FullyQualifiedName~FreshnessAnalysisCompletenessWitnesses' 2>&1 | Out-String
$failed = [regex]::Matches($run, 'Failed Andirit\.Refresh\.Tests\.\w+\.(CC_\w+)') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique
$summary = ($run -split "`n" | Where-Object { $_ -match 'Passed!|Failed!' }) -join ' | '
Write-Output "UNDER DEFECT: $summary"
Write-Output "UNDER DEFECT failing witnesses: $($failed -join ', ')"

Copy-Item $backup $file -Force
Remove-Item $backup -Force
(Get-Item $file).LastWriteTime = Get-Date
Start-Sleep -Seconds 2
$b2 = & dotnet build src/Andirit/Andirit.csproj -c Release --nologo 2>&1 | Out-String
$run2 = & dotnet test tests/Andirit.Refresh.Tests/Andirit.Refresh.Tests.csproj -c Release --nologo --filter 'FullyQualifiedName~FreshnessAnalysisCompletenessWitnesses' 2>&1 | Out-String
$summary2 = ($run2 -split "`n" | Where-Object { $_ -match 'Passed!|Failed!' }) -join ' | '
Write-Output "AFTER RESTORE: $summary2"
$git = & git status --short
Write-Output "git status: $($git -join ' | ')"