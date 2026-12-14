$ErrorActionPreference = 'Continue'
$installDir = 'D:\projects\Andirit\scratch-cc\tool-install'
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = "$installDir\andirit-mcp.exe"
$psi.RedirectStandardInput = $true; $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__Location'] = 'D:\projects\Andirit\src'
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId'] = 'repo:src-detail'
$p = [System.Diagnostics.Process]::Start($psi)
$errTask = $p.StandardError.ReadToEndAsync()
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
Send @{ jsonrpc='2.0'; id=1; method='initialize'; params=@{ protocolVersion='2024-11-05'; capabilities=@{}; clientInfo=@{ name='cc-detail'; version='1.0' } } }
$null = Recv 1
Send @{ jsonrpc='2.0'; method='notifications/initialized' }
Start-Sleep -Seconds 10
Send @{ jsonrpc='2.0'; id=2; method='tools/call'; params=@{ name='status'; arguments=@{ repositoryId='repo:src-detail' } } }
$r = Recv 2
Write-Output '=== STATUS ==='
Write-Output $r.result.content[0].text
Send @{ jsonrpc='2.0'; id=3; method='tools/call'; params=@{ name='refresh'; arguments=@{ repositoryId='repo:src-detail'; mode='full'; waitForCompletion=$true; timeout=600 } } }
$r3 = Recv 3
Write-Output '=== REFRESH (full) ==='
Write-Output $r3.result.content[0].text
$p.StandardInput.Close()
$null = $p.WaitForExit(20000); if (-not $p.HasExited) { $p.Kill() }
Start-Sleep -Seconds 2
Write-Output '=== STDERR (cycle/detail lines) ==='
$errText = $errTask.Result
($errText -split "`n" | Where-Object { $_ -match 'Cycle|cycle|detail|stale|Stale|incomplete|warn' } | Select-Object -First 25) -join "`n"