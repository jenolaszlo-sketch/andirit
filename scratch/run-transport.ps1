$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
cd D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01
dotnet test tests/Andirit.Mcp.Transport.Tests/Andirit.Mcp.Transport.Tests.csproj -c Release --nologo 2>&1 | Select-Object -Last 12
