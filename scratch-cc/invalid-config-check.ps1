$ErrorActionPreference = 'Continue'
$installDir = 'D:\projects\Andirit\scratch-cc\canonical-tool-install'
function Invoke-Server([string]$desc, [hashtable]$envVars, [int]$waitSec) {
  $psi = New-Object System.Diagnostics.ProcessStartInfo
  $psi.FileName = "$installDir\andirit-mcp.exe"
  $psi.RedirectStandardInput = $true; $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true
  $psi.UseShellExecute = $false
  foreach ($k in $envVars.Keys) { $psi.EnvironmentVariables[$k] = $envVars[$k] }
  $p = [System.Diagnostics.Process]::Start($psi)
  $errTask = $p.StandardError.ReadToEndAsync()
  $p.StandardInput.WriteLine('{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"diag","version":"1.0"}}}')
  $p.StandardInput.Flush()
  $null = $p.StandardOutput.ReadLine()
  $p.StandardInput.WriteLine('{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"status","arguments":{}}}')
  $p.StandardInput.Flush()
  Start-Sleep -Seconds $waitSec
  $resp = $p.StandardOutput.ReadLine()
  $p.StandardInput.Close()
  $null = $p.WaitForExit(15000); if (-not $p.HasExited) { $p.Kill() }
  $err = $errTask.Result
  Write-Output "=== $desc ==="
  Write-Output "status-response: $(if ($resp) { $resp.Substring(0, [Math]::Min(220, $resp.Length)) } else { '<none>' })"
  $diag = ($err -split "`n" | Where-Object { $_ -match 'warn|error|No repositories|not configured|invalid|fail' } | Select-Object -First 3)
  Write-Output "stderr-diagnostics: $(if ($diag) { ($diag | ForEach-Object { $_.Trim() }) -join ' | ' } else { '<none>' })"
}
# 1. no configuration at all
Invoke-Server 'invalid-config: none' @{} 8
# 2. location that does not exist
Invoke-Server 'invalid-config: nonexistent location' @{ ANDIRIT_MCP_McpServer__Repositories__0__Location = 'D:\does\not\exist\anywhere'; ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId = 'repo:bogus' } 8