$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'

Get-Process dotnet -ErrorAction SilentlyContinue | Where-Object { $_.StartTime -lt (Get-Date).AddMinutes(-3) } | ForEach-Object { try { $_.Kill() } catch {} }
Get-Process VBCSCompiler -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch {} }
Start-Sleep -Seconds 3
$freeGB = (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1MB
Write-Output ("free RAM GB: {0}" -f [math]::Round($freeGB, 2))
if ($freeGB -lt 2.2) { Write-Output 'ABORT: insufficient free RAM'; exit 3 }

Set-Location D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\src\Andirit.Mcp.Tools
# SHARD 1 of the PQ-01 Tools requalification: SemanticService.cs (the R2
# query-composition stratum + refresh/freshness logic), measured against the
# 88-witness population. Shard 2 (handlers/extensions/registry) follows as a
# separate declared campaign; shards are reported separately, never combined.
dotnet stryker --configuration Release `
  --test-project "../../tests/Andirit.Mcp.ToolsMutation.Tests/Andirit.Mcp.ToolsMutation.Tests.csproj" `
  -m "**/SemanticService.cs" `
  2>&1 | Out-File 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\stryker-shard1.log' -Encoding utf8
Write-Output "stryker exit: $LASTEXITCODE"
Select-String -Path 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\stryker-shard1.log' -Pattern 'mutants|Killed|Survived|Timeout|Errors|mutation score' | Select-Object -First 14