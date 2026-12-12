#!/usr/bin/env bash
set -u
ROOT=/mnt/d/temp/ANDIRIT-MCP-HARDENING-03/ANDIRIT-MCP-PROD-01
export NUGET_PACKAGES="$ROOT/nupackages"
export DOTNET_CLI_HOME="$ROOT/scratch/dotnet-home-wsl"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
cd "$ROOT"
total=0
fail=0
for p in Protocol.Tests Security.Tests Integration.Tests Telemetry.Tests Transport.Tests SemanticWitness.Tests MutationHarness.Tests SemanticAssurance.Tests FreshnessAdversarial.Tests IsolationAdversarial.Tests FreshnessRecovery.Tests FreshnessPolicy.Tests QueryComposition.Tests; do
  echo "=== $p ==="
  out=$(dotnet test "tests/Andirit.Mcp.$p/Andirit.Mcp.$p.csproj" -c Release --nologo 2>&1 | grep -E 'Passed!|Failed!' | tail -1)
  echo "$out"
  case "$out" in
    *"Failed:     0"*) n=$(echo "$out" | sed -n 's/.*Passed: *\([0-9]*\).*/\1/p'); total=$((total+n)) ;;
    *) fail=$((fail+1)) ;;
  esac
done
out=$(dotnet test tests/Andirit.Mcp.NegativeControls/Andirit.Mcp.NegativeControls.csproj -c Release --nologo 2>&1 | grep -E 'Passed!|Failed!' | tail -1)
echo "=== NegativeControls === $out"
case "$out" in
  *"Failed:     0"*) n=$(echo "$out" | sed -n 's/.*Passed: *\([0-9]*\).*/\1/p'); total=$((total+n)) ;;
  *) fail=$((fail+1)) ;;
esac
echo "WSL TOTAL PASSED: $total  SUITES WITH FAILURES: $fail"