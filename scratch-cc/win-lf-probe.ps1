$ErrorActionPreference = 'Continue'
$env:PATH = "D:\projects\Andirit\scratch-cc\tool-install;$env:PATH"
$fixture = 'D:\projects\Andirit\scratch-cc\tool-fixture-lf'
if (Test-Path $fixture) { Remove-Item $fixture -Recurse -Force }
New-Item -ItemType Directory -Path $fixture -Force | Out-Null
# LF-only line endings (same content as the CRLF Windows fixture)
$content = "namespace Demo.Tool;`n`npublic sealed class Greeter`n{`n    public string Greet(string name) => `"hello `" + name;`n}`n"
[IO.File]::WriteAllText("$fixture\Greeter.cs", $content)
$env:ANDIRIT_MCP_McpServer__Repositories__0__Location = $fixture
$env:ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId = 'repo:win-lf'
$out = @'
{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"winlf","version":"1.0"}}}
{"jsonrpc":"2.0","method":"notifications/initialized"}
'@
$serverDll = 'D:\projects\Andirit\scratch-cc\tool-install\.store\andirit.mcp.server\0.2.0-preview.9\andirit.mcp.server\0.2.0-preview.9\tools\net10.0\any\Andirit.Mcp.Server.dll'
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = 'C:\Program Files\dotnet\dotnet.exe'
$psi.Arguments = $serverDll
$psi.RedirectStandardInput = $true; $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__Location'] = $fixture
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId'] = 'repo:win-lf'
$p = [System.Diagnostics.Process]::Start($psi)
$p.StandardInput.WriteLine('{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"winlf","version":"1.0"}}}')
$p.StandardInput.Flush()
$null = $p.StandardOutput.ReadLine()
$p.StandardInput.WriteLine('{"jsonrpc":"2.0","method":"notifications/initialized"}'); $p.StandardInput.Flush()
Start-Sleep -Seconds 6
$p.StandardInput.WriteLine('{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"search","arguments":{"query":"Greeter","repositoryId":"repo:win-lf"}}}'); $p.StandardInput.Flush()
$resp = $p.StandardOutput.ReadLine()
Write-Output ($resp.Substring(0, [Math]::Min(600, $resp.Length)))
$p.StandardInput.Close(); $null = $p.WaitForExit(15000); if (-not $p.HasExited) { $p.Kill() }
