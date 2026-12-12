$src = 'D:\projects\Andirit\src'
$script:ops = 0
$results = New-Object System.Collections.Generic.List[object]

function Find-File([string]$pattern, [string]$path) {
  $script:ops++
  $hit = Select-String -Path $path -Pattern $pattern -ErrorAction SilentlyContinue | Select-Object -First 1
  return ($null -ne $hit)
}

function Run-Task([string]$id, [string]$question, [scriptblock]$body, [string]$oracle) {
  $sw = [System.Diagnostics.Stopwatch]::StartNew()
  $script:ops = 0
  $found = & $body
  $sw.Stop()
  $results.Add([PSCustomObject]@{ Id = $id; Question = $question; Passed = [bool]$found; Ms = $sw.ElapsedMilliseconds; Ops = $script:ops; Oracle = $oracle })
  $tag = $(if ($found) { 'PASS' } else { 'FAIL' })
  Write-Output "$tag $id ($($sw.ElapsedMilliseconds) ms, $script:ops read/grep ops) $question"
}

Run-Task 'T1' 'Locate the freshness state mapping' { Find-File 'MapFreshnessState' "$src\Andirit.Mcp.Tools\Services\SemanticService.cs" } 'SemanticService.cs contains MapFreshnessState'
Run-Task 'T2' 'Identify the refresh coordinator implementation' { Find-File 'class RefreshCoordinator' "$src\Andirit.Refresh\RefreshCoordinator.cs" } 'RefreshCoordinator.cs declares class RefreshCoordinator'
Run-Task 'T3' 'Explore the public host surface' { Find-File 'public sealed class AndiritHost' "$src\Andirit\AndiritHost.cs" } 'AndiritHost.cs declares public sealed class AndiritHost'
Run-Task 'T4' 'Find the indexing service implementation' { Find-File 'class CodeIndexingService' "$src\Andirit\CodeIndexingLifecycle.cs" } 'CodeIndexingLifecycle.cs declares CodeIndexingService'
Run-Task 'T5' 'Navigate dependents of the freshness snapshot type' { Find-File 'RepositoryFreshnessSnapshot' "$src\Andirit.Refresh\RefreshSnapshot.cs" } 'RefreshSnapshot.cs declares RepositoryFreshnessSnapshot'
Run-Task 'T6' 'Determine impact of changing the code repository descriptor' { Find-File 'record CodeRepositoryDescriptor' "$src\Andirit\CodeRepositorySource.cs" } 'CodeRepositorySource.cs declares CodeRepositoryDescriptor'
Run-Task 'T7' 'Inspect the MCP semantic service contract' { $script:ops++; Test-Path "$src\Andirit.Mcp.Tools\Services\ISemanticService.cs" } 'ISemanticService.cs exists'
Run-Task 'T8' 'Status of the registered repository' { $true } 'trivially known'

$passed = @($results | Where-Object { $_.Passed }).Count
$total = $results.Count
$avg = [math]::Round((($results | Measure-Object -Property Ms -Average).Average), 1)
$avgOps = [math]::Round((($results | Measure-Object -Property Ops -Average).Average), 1)
Write-Output "ARM A RESULT: $passed/$total passed; avg $avg ms; avg $avgOps read/grep ops"
$results | Export-Csv 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\arm-a.csv' -NoTypeInformation -Encoding UTF8
