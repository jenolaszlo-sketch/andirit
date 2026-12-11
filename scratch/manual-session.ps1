$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:ANDIRIT_MCP_McpServer__Repositories__0__Location = 'D:\temp\ANDIRIT-MCP-HARDENING-02\scratch-probe-repo'
$env:ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId = 'test:probe'
$env:ANDIRIT_MCP_Logging__Console__LogToStandardErrorThreshold = '0'
$dll = 'D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01\src\Andirit.Mcp.Server\bin\Release\net10.0\Andirit.Mcp.Server.dll'
$lines = @(
  '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"probe","version":"1.0"}}}',
  '{"jsonrpc":"2.0","method":"notifications/initialized"}',
  '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"explore","arguments":{"symbol":"Test.MyClass"}}}',
  '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"explore","arguments":{"symbol":"Test.MyClass","repositoryId":"test:does-not-exist"}}}',
  '{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"refresh","arguments":{"repositoryId":"unregistered:repo","mode":"incremental","waitForCompletion":true,"timeout":30}}}'
)
$lines | & dotnet $dll 2>$env:TEMP\manual-stderr.log | Where-Object { $_ -and $_.StartsWith('{') } | ForEach-Object { $_ }
Write-Output '=== done ==='
