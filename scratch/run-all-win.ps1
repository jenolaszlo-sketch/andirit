$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
cd D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01
$projects = @(
  'tests/Andirit.Mcp.Protocol.Tests/Andirit.Mcp.Protocol.Tests.csproj',
  'tests/Andirit.Mcp.Security.Tests/Andirit.Mcp.Security.Tests.csproj',
  'tests/Andirit.Mcp.Integration.Tests/Andirit.Mcp.Integration.Tests.csproj',
  'tests/Andirit.Mcp.Telemetry.Tests/Andirit.Mcp.Telemetry.Tests.csproj',
  'tests/Andirit.Mcp.NegativeControls/Andirit.Mcp.NegativeControls.csproj',
  'tests/Andirit.Mcp.Transport.Tests/Andirit.Mcp.Transport.Tests.csproj',
  'tests/Andirit.Mcp.SemanticWitness.Tests/Andirit.Mcp.SemanticWitness.Tests.csproj'
)
foreach ($p in $projects) {
  $name = Split-Path $p -Parent
  Write-Output "=== $name ==="
  dotnet test $p -c Release --nologo 2>&1 | Select-String 'Passed!|Failed!|error CS' | Select-Object -Last 3
}
