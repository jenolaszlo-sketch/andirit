$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
cd D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01
dotnet build src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj -c Release --nologo | Select-Object -Last 3
dotnet build scratch/McpProbe/McpProbe.csproj -c Release --nologo | Select-Object -Last 3
$server = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\src\Andirit.Mcp.Server\bin\Release\net10.0\Andirit.Mcp.Server.dll'
$probe = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\scratch\McpProbe\bin\Release\net10.0\McpProbe.dll'
dotnet $probe $server
Write-Output "probe exit: $LASTEXITCODE"
