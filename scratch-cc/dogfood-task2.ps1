$ErrorActionPreference = 'Continue'
# Phase H (D-CC15): real Andirit-assisted task via the QUALIFIED INSTALLED TOOL.
# Scoped per docs/agent-guidance.md: register src and tests (never the repo root).
$installDir = 'D:\projects\Andirit\scratch-cc\tool-install'

function Invoke-Andirit($location, $repoId, $calls) {
  $psi = New-Object System.Diagnostics.ProcessStartInfo
  $psi.FileName = "$installDir\andirit-mcp.exe"
  $psi.RedirectStandardInput = $true; $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true
  $psi.UseShellExecute = $false
  $psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__Location'] = $location
  $psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId'] = $repoId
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
  $null = Recv 1
  Send @{ jsonrpc='2.0'; method='notifications/initialized' }
  Start-Sleep -Seconds 6
  Send @{ jsonrpc='2.0'; id=9; method='tools/call'; params=@{ name='refresh'; arguments=@{ repositoryId=$repoId; mode='incremental'; waitForCompletion=$true; timeout=600 } } }
  $r9 = Recv 9
  $t9 = $r9.result.content[0].text | ConvertFrom-Json
  Write-Output "REFRESH $repoId : state=$($t9.freshness.state) durationMs=$($t9.durationMs)"
  $results = @()
  $i = 1
  foreach ($c in $calls) {
    $i++
    Send @{ jsonrpc='2.0'; id=$i; method='tools/call'; params=@{ name=$c.tool; arguments=$c.args + @{ repositoryId=$repoId } } }
    $r = Recv $i
    Write-Output "=== $($c.tool) $($c.args | ConvertTo-Json -Compress) ==="
    Write-Output $r.result.content[0].text
  }
  $p.StandardInput.Close()
  $null = $p.WaitForExit(20000); if (-not $p.HasExited) { $p.Kill() }
}

Write-Output '### Task 1: src — explore the corrected core completeness type'
Invoke-Andirit 'D:\projects\Andirit\src' 'repo:dogfood-src' @(
  @{ tool='explore'; args=@{ symbol='Andirit.CodeAnalysisCompleteness' } }
)
Write-Output ''
Write-Output '### Task 2: src — find the MCP compensating coverage gate'
Invoke-Andirit 'D:\projects\Andirit\src' 'repo:dogfood-src2' @(
  @{ tool='search'; args=@{ query='ReconciliationCoverage' } }
)