#!/usr/bin/env bash
set -u
ROOT=/mnt/d/temp/ANDIRIT-MCP-HARDENING-03/ANDIRIT-MCP-PROD-01
export NUGET_PACKAGES="$ROOT/nupackages"
export DOTNET_CLI_HOME="$ROOT/scratch/dotnet-home-wsl"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
cd "$ROOT"
for p in MutationHarness.Tests FreshnessAdversarial.Tests IsolationAdversarial.Tests; do
  echo "=== $p ==="
  dotnet test "tests/Andirit.Mcp.$p/Andirit.Mcp.$p.csproj" -c Release --nologo 2>&1 | tail -3
done