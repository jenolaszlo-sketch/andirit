$ErrorActionPreference = 'Continue'
$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Set-Location D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01

$file = 'src/Andirit.Mcp.Tools/Services/SemanticService.cs'
$backup = "$file.e-backup"
Copy-Item $file $backup -Force
$content = Get-Content $file -Raw
$old = '                "partial" => ReconciliationCoverage.Partial,'
$new = '                "partial" => ReconciliationCoverage.Complete, // DEFECT REINTRODUCTION'
if (-not $content.Contains($old)) { Write-Output 'PATCH FAILED'; Remove-Item $backup -Force; exit 1 }
Set-Content -Path $file -Value $content.Replace($old, $new) -NoNewline -Encoding UTF8

foreach ($t in @('FR_01', 'FR_08'))
{
  $run = & dotnet test tests/Andirit.Mcp.FreshnessRecovery.Tests/Andirit.Mcp.FreshnessRecovery.Tests.csproj -c Release --nologo --filter "FullyQualifiedName~$t" 2>&1 | Out-String
  $failed = ($run -match 'Failed!') -or ($run -match '\[FAIL\]')
  $m = [regex]::Match($run, '(?s)Error Message:\s*(.{0,200})')
  Write-Output "$t under defect: detected=$failed reason=$(if ($m.Success) { ($m.Groups[1].Value -replace '\s+',' ').Trim() } else { '' })"
}

Copy-Item $backup $file -Force
Remove-Item $backup -Force
Start-Sleep -Seconds 2
$status = & git status --short
Write-Output "restored; git status: $($status -join ' | ')"

foreach ($t in @('FR_01', 'FR_08'))
{
  $run = & dotnet test tests/Andirit.Mcp.FreshnessRecovery.Tests/Andirit.Mcp.FreshnessRecovery.Tests.csproj -c Release --nologo --filter "FullyQualifiedName~$t" 2>&1 | Out-String
  $passed = ($run -match 'Passed!')
  Write-Output "$t after restore: passed=$passed"
}
Write-Output 'REINTRODUCTION-E DONE'