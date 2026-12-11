$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'

# Preflight: stop stale dotnet processes (file locks) and check free RAM (campaign floor 2.5 GB).
Get-Process dotnet -ErrorAction SilentlyContinue | Where-Object { $_.StartTime -lt (Get-Date).AddMinutes(-3) } | ForEach-Object { try { $_.Kill() } catch {} }
$freeGB = (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1MB
Write-Output ("free RAM GB: {0}" -f [math]::Round($freeGB, 1))
if ($freeGB -lt 2.5) { Write-Output 'ABORT: insufficient free RAM'; exit 3 }

Set-Location D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\src\Andirit.Mcp.Server
dotnet stryker --configuration Release `
  --test-project "../../tests/Andirit.Mcp.Transport.Tests.Mutation/Andirit.Mcp.Transport.Tests.Mutation.csproj" `
  2>&1 | Out-File 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\stryker-server.log' -Encoding utf8
Write-Output "stryker exit: $LASTEXITCODE"
Select-String -Path 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\stryker-server.log' -Pattern 'mutants|Killed|Survived|Timeout|Errors|mutation score' | Select-Object -First 14