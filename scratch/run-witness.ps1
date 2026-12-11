param([string]$Filter = "")
$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
cd D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01
if ($Filter -ne "") {
  dotnet test tests/Andirit.Mcp.SemanticWitness.Tests/Andirit.Mcp.SemanticWitness.Tests.csproj -c Release --nologo --filter "FullyQualifiedName~$Filter" 2>&1 | Select-Object -Last 14
} else {
  dotnet test tests/Andirit.Mcp.SemanticWitness.Tests/Andirit.Mcp.SemanticWitness.Tests.csproj -c Release --nologo 2>&1 | Select-Object -Last 14
}
