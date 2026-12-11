param([string]$Filter)
$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
cd D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01
dotnet test tests/Andirit.Mcp.NegativeControls/Andirit.Mcp.NegativeControls.csproj -c Release --nologo --filter "FullyQualifiedName~$Filter" 2>&1 | Select-Object -Last 12
