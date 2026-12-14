$ErrorActionPreference = 'Continue'
# D-CI20: the two substantive questions that need the corrected parameter names.
$installDir = 'D:\projects\Andirit\scratch-cc\canonical-tool-install'
$outDir = 'D:\projects\Andirit\scratch-cc\agent-evidence3'
if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = "$installDir\andirit-mcp.exe"
$psi.RedirectStandardInput = $true; $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__Location'] = 'D:\projects\Andirit\src'
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId'] = 'andirit-src'
$p = [System.Diagnostics.Process]::Start($psi)
$errTask = $p.StandardError.ReadToEndAsync()
$id = 0
function Send-Rpc($method, $parameters, [switch]$Notification) {
  if ($Notification) { $o = @{ jsonrpc = '2.0'; method = $method; params = $parameters } }
  else { $id++; $o = @{ jsonrpc = '2.0'; id = $id; method = $method; params = $parameters } }
  $p.StandardInput.WriteLine(($o | ConvertTo-Json -Compress -Depth 10)); $p.StandardInput.Flush()
}
function Read-Replies($count, $label) {
  $replies = @()
  while ($replies.Count -lt $count) {
    $line = $p.StandardOutput.ReadLine()
    if ($null -eq $line) { break }
    if ($line.Length -gt 0 -and $line.StartsWith('{')) { $replies += $line }
  }
  $replies | Out-File "$outDir\$label.txt" -Encoding utf8
}
Send-Rpc 'initialize' @{ protocolVersion='2024-11-05'; capabilities=@{}; clientInfo=@{ name='integration-agent-3'; version='1.0' } }
Read-Replies 1 'initialize' | Out-Null
Send-Rpc 'notifications/initialized' $null -Notification
Start-Sleep -Seconds 70
# impact (correct schema param 'target') on the completeness convention
Send-Rpc 'tools/call' @{ name='impact'; arguments=@{ target='Andirit.CodeAnalysisCompleteness'; repositoryId='andirit-src' } }
Read-Replies 1 'impact-completeness'
# navigate from the qualified type name (per agent-guidance: navigate from a type returns no edges; from a member joins edges) - from the LimitsAnalysis callable
Send-Rpc 'tools/call' @{ name='navigate'; arguments=@{ from='CodeAnalysisCompleteness.LimitsAnalysis'; repositoryId='andirit-src'; direction='inbound'; depth=1 } }
Read-Replies 1 'navigate-limits'
# inspect the host factory (correct param 'target')
Send-Rpc 'tools/call' @{ name='inspect'; arguments=@{ target='Andirit.Mcp.Server.Host.AndiritHostFactory'; repositoryId='andirit-src' } }
Read-Replies 1 'inspect-hostfactory'
$errText = $errTask.Result
$errText | Out-File "$outDir\stderr.log" -Encoding utf8
Write-Output "stderr exceptions: $((($errText -split "`n" | Where-Object { $_ -match 'unhandled|exception' }).Count))"
$p.StandardInput.Close()
$null = $p.WaitForExit(20000); if (-not $p.HasExited) { $p.Kill() }
Write-Output 'IMPACT/NAV/INSPECT DONE'