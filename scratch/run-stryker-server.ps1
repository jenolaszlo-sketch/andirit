$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
cd D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\src\Andirit.Mcp.Server
dotnet stryker --configuration Release --diag --test-project "../../tests/Andirit.Mcp.Transport.Tests.Mutation/Andirit.Mcp.Transport.Tests.Mutation.csproj" 2>&1 | Tee-Object -FilePath D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\scratch\stryker-server.log
Write-Output "stryker exit: $LASTEXITCODE"
