$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Set-Location D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01
dotnet test tests/Andirit.Mcp.SemanticAssurance.Tests/Andirit.Mcp.SemanticAssurance.Tests.csproj -c Release --nologo --filter 'FullyQualifiedName~TempDiag' --logger 'console;verbosity=detailed' 2>&1 | Out-File 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\diag2.log' -Encoding utf8
Select-String -Path 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\diag2.log' -Pattern 'initial:|after-|refresh|coordinator-direct' | ForEach-Object { $_.Line.Trim() }