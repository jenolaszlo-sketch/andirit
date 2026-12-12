$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Set-Location D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01
dotnet test tests/Andirit.Mcp.QueryComposition.Tests/Andirit.Mcp.QueryComposition.Tests.csproj -c Release --nologo --logger 'console;verbosity=detailed' 2>&1 | Out-File 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\qc-run.log' -Encoding utf8
Select-String -Path 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\qc-run.log' -Pattern '\[FAIL\]|Passed!|Failed!|error CS|Error Message' | Select-Object -First 20
Get-Content 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\qc-run.log' | Select-Object -Last 5