$ErrorActionPreference = 'Continue'
# D-CI19/D-CI20: genuine coding-agent operational requalification against the INSTALLED
# canonical payload. Two explicitly identified repositories; repositoryId in every query.
$installDir = 'D:\projects\Andirit\scratch-cc\canonical-tool-install'
$outDir = 'D:\projects\Andirit\scratch-cc\agent-evidence'
if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
New-Item -ItemType Directory -Path $outDir -Force | Out-Null

$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = "$installDir\andirit-mcp.exe"
$psi.RedirectStandardInput = $true; $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
# repo 0: canonical source (real); repo 1: isolated fixture (real, minimal)
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__Location'] = 'D:\projects\Andirit\src'
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId'] = 'andirit-src'
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__1__Location'] = 'D:\projects\Andirit\scratch-cc\canonical-fixture'
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__1__RepositoryId'] = 'tool-fixture'
$p = [System.Diagnostics.Process]::Start($psi)
$errTask = $p.StandardError.ReadToEndAsync()

$id = 0
function Send-Rpc($method, $parameters) {
  $script:id++
  $o = @{ jsonrpc = '2.0'; id = $script:id; method = $method; params = $parameters }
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
  $replies | ForEach-Object { if ($_.Length -gt 260) { $_.Substring(0, 260) + 'â€¦' } else { $_ } }
}

# initialize
Send-Rpc 'initialize' @{ protocolVersion='2024-11-05'; capabilities=@{}; clientInfo=@{ name='integration-agent'; version='1.0' } }
Read-Replies 1 'initialize' | Out-Null
Send-Rpc 'notifications/initialized' $null

Start-Sleep -Seconds 3
# schema discovery: tools/list (charter 12.3 check 1 - repositoryId advertisement)
Send-Rpc 'tools/list' $null
$tools = Read-Replies 1 'tools-list'
$repoIdInSchemas = ($tools | Where-Object { $_ -match 'repositoryId' }).Count
Write-Output "TOOLS/SLIST repositoryId occurrences in advertised schemas: $repoIdInSchemas (split across relevant tools)"

# wait for src registration/index to settle
Start-Sleep -Seconds 75

# Q4: production host composition
Send-Rpc 'tools/call' @{ name='explore'; arguments=@{ symbol='Andirit.Mcp.Server.Host.AndiritHostFactory'; repositoryId='andirit-src' } }
Read-Replies 1 'q4-hostfactory' | Out-Null
# Q1: where Current is refused on incomplete analysis
Send-Rpc 'tools/call' @{ name='explore'; arguments=@{ symbol='Andirit.CodeAnalysisCompleteness'; repositoryId='andirit-src' } }
Read-Replies 1 'q1-completeness' | Out-Null
# Q2: impact of the completeness convention
Send-Rpc 'tools/call' @{ name='impact'; arguments=@{ symbol='Andirit.CodeAnalysisCompleteness.LimitsAnalysis'; repositoryId='andirit-src' } }
Read-Replies 1 'q2-impact' | Out-Null
# Q3: verse unsupported-syntax warning source
Send-Rpc 'tools/call' @{ name='search'; arguments=@{ query='unsupported'; repositoryId='andirit-src' } }
Read-Replies 1 'q3-unsupported' | Out-Null
# Q5: repositoryId advertisement site
Send-Rpc 'tools/call' @{ name='search'; arguments=@{ query='repositoryId'; repositoryId='andirit-src' } }
Read-Replies 1 'q5-repoid' | Out-Null
# Q6: two-repository selection
Send-Rpc 'tools/call' @{ name='search'; arguments=@{ query='Greeter'; repositoryId='tool-fixture' } }
Read-Replies 1 'q6-fixture' | Out-Null
Send-Rpc 'tools/call' @{ name='search'; arguments=@{ query='CodeAnalysisCompleteness'; repositoryId='andirit-src' } }
Read-Replies 1 'q6-src' | Out-Null
# Q7/Q8: freshness honesty on both repositories (incomplete analysis + telemetry null)
Send-Rpc 'tools/call' @{ name='status'; arguments=@{} }
Read-Replies 1 'q8-status-both' | Out-Null
# Q9: genuine empty vs diagnosed failure on the fixture repo
Send-Rpc 'tools/call' @{ name='search'; arguments=@{ query='NoSuchSymbolAnywhere'; repositoryId='tool-fixture' } }
Read-Replies 1 'q9-empty' | Out-Null

$errText = $errTask.Result
$errText | Out-File "$outDir\stderr.log" -Encoding utf8
Write-Output "stderr captured: $($errText.Length) chars; transport-noise lines: $((($errText -split "`n" | Where-Object { $_ -match 'error|unhandled|exception' }).Count))"
$p.StandardInput.Close()
$null = $p.WaitForExit(20000); if (-not $p.HasExited) { $p.Kill() }
Write-Output 'AGENT REQUAL DONE'
