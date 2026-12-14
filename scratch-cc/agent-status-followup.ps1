$ErrorActionPreference = 'Continue'
# D-CI19/D-CI20 follow-up: two-repository status, genuine-empty distinction, null telemetry.
$installDir = 'D:\projects\Andirit\scratch-cc\canonical-tool-install'
$outDir = 'D:\projects\Andirit\scratch-cc\agent-evidence2'
if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = "$installDir\andirit-mcp.exe"
$psi.RedirectStandardInput = $true; $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__Location'] = 'D:\projects\Andirit\src'
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId'] = 'andirit-src'
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__1__Location'] = 'D:\projects\Andirit\scratch-cc\canonical-fixture'
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__1__RepositoryId'] = 'tool-fixture'
$p = [System.Diagnostics.Process]::Start($psi)
$errTask = $p.StandardError.ReadToEndAsync()
$script:id = 0
function Send-Rpc($method, $parameters, [switch]$Notification) {
  if ($Notification) { $o = @{ jsonrpc = '2.0'; method = $method; params = $parameters } }
  else { $script:id++; $o = @{ jsonrpc = '2.0'; id = $script:id; method = $method; params = $parameters } }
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
Send-Rpc 'initialize' @{ protocolVersion='2024-11-05'; capabilities=@{}; clientInfo=@{ name='integration-agent-2'; version='1.0' } }
Read-Replies 1 'initialize'
Send-Rpc 'notifications/initialized' $null -Notification
Start-Sleep -Seconds 70
# A: two-repository status (charter 12.3 #2 and #4, #5)
Send-Rpc 'tools/call' @{ name='status'; arguments=@{} }
Read-Replies 1 'status-both'
# B: genuine empty on the fixture repo (charter 12.3 #6)
Send-Rpc 'tools/call' @{ name='search'; arguments=@{ query='NoSuchSymbolAnywhere'; repositoryId='tool-fixture' } }
Read-Replies 1 'empty-fixture'
# C: search on src by explicit repositoryId (12.3 #2 real source)
Send-Rpc 'tools/call' @{ name='search'; arguments=@{ query='CodeRepositoryIndexState'; repositoryId='andirit-src' } }
Read-Replies 1 'search-src-by-id'
$errText = $errTask.Result
$errText | Out-File "$outDir\stderr.log" -Encoding utf8
Write-Output "stderr exceptions/errors: $((($errText -split "`n" | Where-Object { $_ -match 'unhandled|exception|fail' }).Count))"
$p.StandardInput.Close()
$null = $p.WaitForExit(20000); if (-not $p.HasExited) { $p.Kill() }
Write-Output 'FOLLOWUP DONE'
