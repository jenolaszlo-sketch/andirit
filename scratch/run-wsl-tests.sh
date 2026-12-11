#!/bin/bash
cd /mnt/d/temp/ANDIRIT-MCP-HARDENING-02/ANDIRIT-MCP-PROD-01 || exit 1
export NUGET_PACKAGES=/mnt/d/temp/ANDIRIT-MCP-HARDENING-02/ANDIRIT-MCP-PROD-01/nupackages
export DOTNET_CLI_HOME=/mnt/d/temp/ANDIRIT-MCP-HARDENING-02/ANDIRIT-MCP-PROD-01/scratch/dotnet-home
export DOTNET_CLI_TELEMETRY_OPTOUT=1
for p in Protocol Security Integration Telemetry NegativeControls; do
  echo "=== $p ==="
  dotnet test "tests/Andirit.Mcp.${p}.Tests/Andirit.Mcp.${p}.Tests.csproj" -c Release --nologo 2>&1 | grep -E "Passed!|Failed!|error CS" || echo "NO-RESULT-LINE for $p"
done
