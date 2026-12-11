. 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\env.ps1'
# Preflight (RAM was ~1GB free at capture): stop ALL non-essential dotnet processes,
# then require >= 2.5GB free before launching a mutation campaign.
Get-Process dotnet -ErrorAction SilentlyContinue | ForEach-Object {
  if ($_.Id -ne $PID) { try { $_.Kill() } catch {} }
}
Start-Sleep -Seconds 3
$freeGB = (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1MB
Write-Output ("free RAM GB: {0}" -f [math]::Round($freeGB, 1))
if ($freeGB -lt 2.5) { Write-Output 'ABORT: insufficient free RAM for mutation campaign'; exit 3 }

Set-Location D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\src\Andirit.Mcp.Server
dotnet stryker --configuration Release `
  --test-project "../../tests/Andirit.Mcp.Transport.Tests.Mutation/Andirit.Mcp.Transport.Tests.Mutation.csproj" `
  -m "**/Program.cs" --concurrency 1 --verbosity info 2>&1 | Out-File 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\stryker-smoke.log' -Encoding utf8
Write-Output "stryker exit: $LASTEXITCODE"
Select-String -Path 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\stryker-smoke.log' -Pattern 'mutants|Killed|Survived|Timeout|mutation score|Test session' | Select-Object -First 14