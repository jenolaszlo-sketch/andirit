#!/bin/bash
cd /mnt/d/temp/ANDIRIT-MCP-HARDENING-02/ANDIRIT-MCP-PROD-01 || exit 1
export NUGET_PACKAGES=/mnt/d/temp/ANDIRIT-MCP-HARDENING-02/ANDIRIT-MCP-PROD-01/nupackages
export DOTNET_CLI_HOME=/mnt/d/temp/ANDIRIT-MCP-HARDENING-02/ANDIRIT-MCP-PROD-01/scratch/dotnet-home
export DOTNET_CLI_TELEMETRY_OPTOUT=1
for p in Protocol.Tests Security.Tests Integration.Tests Telemetry.Tests Transport.Tests SemanticWitness.Tests MutationHarness.Tests SemanticAssurance.Tests FreshnessAdversarial.Tests IsolationAdversarial.Tests FreshnessRecovery.Tests; do
  echo "=== $p ==="
  dotnet test "tests/Andirit.Mcp.$p/Andirit.Mcp.$p.csproj" -c Release --nologo 2>&1 | grep -E "Passed!|Failed!|error CS" | tail -3
done
echo "=== NegativeControls ==="
dotnet test tests/Andirit.Mcp.NegativeControls/Andirit.Mcp.NegativeControls.csproj -c Release --nologo 2>&1 | grep -E "Passed!|Failed!|error CS" | tail -3
