$projects = @(
  'tests/Andirit.Mcp.Protocol.Tests/Andirit.Mcp.Protocol.Tests.csproj',
  'tests/Andirit.Mcp.Security.Tests/Andirit.Mcp.Security.Tests.csproj',
  'tests/Andirit.Mcp.Integration.Tests/Andirit.Mcp.Integration.Tests.csproj',
  'tests/Andirit.Mcp.Telemetry.Tests/Andirit.Mcp.Telemetry.Tests.csproj',
  'tests/Andirit.Mcp.NegativeControls/Andirit.Mcp.NegativeControls.csproj',
  'tests/Andirit.Mcp.Transport.Tests/Andirit.Mcp.Transport.Tests.csproj',
  'tests/Andirit.Mcp.SemanticWitness.Tests/Andirit.Mcp.SemanticWitness.Tests.csproj',
  'tests/Andirit.Mcp.MutationHarness.Tests/Andirit.Mcp.MutationHarness.Tests.csproj',
  'tests/Andirit.Mcp.SemanticAssurance.Tests/Andirit.Mcp.SemanticAssurance.Tests.csproj',
  'tests/Andirit.Mcp.FreshnessAdversarial.Tests/Andirit.Mcp.FreshnessAdversarial.Tests.csproj',
  'tests/Andirit.Mcp.IsolationAdversarial.Tests/Andirit.Mcp.IsolationAdversarial.Tests.csproj',
  'tests/Andirit.Mcp.FreshnessRecovery.Tests/Andirit.Mcp.FreshnessRecovery.Tests.csproj'
)
$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Set-Location D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01
foreach ($p in $projects) {
  Write-Output "=== $p ==="
  dotnet test $p -c Release --nologo 2>&1 | Select-String -Pattern 'Passed!|Failed!|error CS' | Select-Object -Last 1
}