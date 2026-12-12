$installDir = 'D:\temp\ANDIRIT-MCP-RELEASE-QUAL-01\cleanroom\install'
$serverDll = Join-Path $installDir 'lib\net10.0\Andirit.Mcp.Server.dll'
$p = Start-Process -FilePath 'dotnet' -ArgumentList $serverDll -NoNewWindow -PassThru -RedirectStandardInput 'server-in.tmp' -RedirectStandardOutput 'server-out.tmp' -RedirectStandardError 'server-err.tmp'
$p.StartInfo.Environment['ANDIRIT_MCP_McpServer__Repositories__0__Location'] = 'D:\projects\Andirit\src\Andirit'
$p.StartInfo.Environment['ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId'] = 'andirit-core'
$p.StartInfo.Environment['DOTNET_CLI_TELEMETRY_OPTOUT'] = '1'
Set-Content server-in.tmp '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"dbg","version":"1.0"}}}'
Add-Content server-in.tmp '{"jsonrpc":"2.0","method":"notifications/initialized"}'
Add-Content server-in.tmp '{"jsonrpc":"2.0","id":2,"method":"tools/list"}'
Start-Sleep -Seconds 2
$p.StandardInput.Close() 2>$null
Start-Sleep -Seconds 8
if (-not $p.HasExited) { $p.Kill() }
Write-Output '=== STDERR ==='
Get-Content server-err.tmp -ErrorAction SilentlyContinue | Select-Object -First 20
Write-Output '=== STDOUT (first 3 lines) ==='
Get-Content server-out.tmp -ErrorAction SilentlyContinue | Select-Object -First 3