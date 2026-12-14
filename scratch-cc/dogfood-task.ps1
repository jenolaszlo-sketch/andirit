$ErrorActionPreference = 'Continue'
# Phase H (D-CC15): one real Andirit-assisted task using the QUALIFIED INSTALLED TOOL
# (not a source build) against the canonical repository.
# Task: verify that the MCP compensating coverage gate is retained as defense-in-depth
# after the core DEF-H03-E correction - a structural question this commission must answer.
$installDir = 'D:\projects\Andirit\scratch-cc\tool-install'
$repo = 'D:\projects\Andirit'
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = "$installDir\andirit-mcp.exe"
$psi.RedirectStandardInput = $true; $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__Location'] = $repo
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId'] = 'repo:canonical'
$p = [System.Diagnostics.Process]::Start($psi)
function Send($obj) { $p.StandardInput.WriteLine(($obj | ConvertTo-Json -Compress -Depth 8)); $p.StandardInput.Flush() }
function Recv($id) {
  while ($true) {
    $line = $p.StandardOutput.ReadLine()
    if ($null -eq $line) { return $null }
    if ($line.Length -gt 0 -and $line.StartsWith('{')) {
      $j = $line | ConvertFrom-Json
      if ($j.id -eq $id) { return $j }
    }
  }
}
Send @{ jsonrpc='2.0'; id=1; method='initialize'; params=@{ protocolVersion='2024-11-05'; capabilities=@{}; clientInfo=@{ name='cc-dogfood'; version='1.0' } } }
$init = Recv 1
Write-Output "INIT: serverInfo=$($init.result.serverInfo.name) v$($init.result.serverInfo.version)"
Send @{ jsonrpc='2.0'; method='notifications/initialized' }
Start-Sleep -Seconds 8
# Block until the initial index of the canonical checkout completes.
Send @{ jsonrpc='2.0'; id=9; method='tools/call'; params=@{ name='refresh'; arguments=@{ repositoryId='repo:canonical'; mode='incremental'; waitForCompletion=$true; timeout=300 } } }
$r9 = Recv 9
Write-Output "REFRESH: $($r9.result.content[0].text.Substring(0, [Math]::Min(220, $r9.result.content[0].text.Length)))"
Start-Sleep -Seconds 5
# Real question 1: search for the compensating gate entry point in the canonical repo
Send @{ jsonrpc='2.0'; id=2; method='tools/call'; params=@{ name='search'; arguments=@{ query='VerifyReconciliationCoverage'; repositoryId='repo:canonical' } } }
$r2 = Recv 2
Write-Output "SEARCH VerifyReconciliationCoverage:"
Write-Output $r2.result.content[0].text
# Real question 2: explore the corrected core type
Send @{ jsonrpc='2.0'; id=3; method='tools/call'; params=@{ name='explore'; arguments=@{ symbol='Andirit.CodeAnalysisCompleteness'; repositoryId='repo:canonical' } } }
$r3 = Recv 3
Write-Output "EXPLORE CodeAnalysisCompleteness:"
Write-Output $r3.result.content[0].text
$p.StandardInput.Close()
$null = $p.WaitForExit(20000); if (-not $p.HasExited) { $p.Kill() }