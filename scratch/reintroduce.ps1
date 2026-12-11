# Controlled defect reintroduction (commission §19/§30.7/D-H329).
# For each corrected defect: patch the fix out -> the targeted witness must FAIL
# for the semantic reason -> restore -> the witness must PASS.
$ErrorActionPreference = 'Continue'
$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Set-Location D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01

$cycles = @(
  @{
    Id = 'DEF-H03-A'
    File = 'src/Andirit.Mcp.Tools/Services/SemanticService.cs'
    Old = @'
                    return new Andirit.Mcp.Abstractions.Contracts.SearchResult(
                        info.Id,
                        info.Name,
                        info.QualifiedName,
                        info.Kind,
                        info.Namespace,
                        info.Signature);
'@
    New = @'
                    return new Andirit.Mcp.Abstractions.Contracts.SearchResult(
                        "",
                        "",
                        "",
                        info.Kind,
                        "",
                        null);
'@
    Test = 'FullyQualifiedName~SW_SE_01'
    Project = 'tests/Andirit.Mcp.SemanticAssurance.Tests/Andirit.Mcp.SemanticAssurance.Tests.csproj'
  },
  @{
    Id = 'DEF-H03-B'
    File = 'src/Andirit.Mcp.Tools/Services/SemanticService.cs'
    Old = 'var truncated = members.Length == 0; // an empty surface cannot be claimed complete'
    New = 'var truncated = false; // DEFECT REINTRODUCTION'
    Test = 'FullyQualifiedName~SW_IN_01'
    Project = 'tests/Andirit.Mcp.SemanticAssurance.Tests/Andirit.Mcp.SemanticAssurance.Tests.csproj'
  },
  @{
    Id = 'DEF-H03-C'
    File = 'src/Andirit.Mcp.Tools/Handlers/StatusHandler.cs'
    Old = @'
                if (!_semanticService.IsRegistered(repositoryId))
                {
                    // Consistent with every other tool: an unregistered repository
                    // is a not_registered condition, not an execution error.
                    return CreateErrorResult($"Repository not registered: {repositoryId}", "not_registered");
                }

'@
    New = ''
    Test = 'FullyQualifiedName~SW_ST_02'
    Project = 'tests/Andirit.Mcp.SemanticAssurance.Tests/Andirit.Mcp.SemanticAssurance.Tests.csproj'
  },
  @{
    Id = 'DEF-H03-D'
    File = 'src/Andirit.Mcp.Tools/Services/SemanticService.cs'
    Old = @'
    var direct = await _host.Queries.FindSymbolsByQualifiedNameAsync(repoId, identifier, cancellationToken);
    if (direct.Candidates.Count > 0)
    {
        return direct.Candidates[0];
    }

    var rooted = await _host.Queries.FindSymbolsByQualifiedNameAsync(
        repoId, "/::" + identifier.TrimStart('/'), cancellationToken);
    if (rooted.Candidates.Count > 0)
    {
        return rooted.Candidates[0];
    }

    var simple = identifier.Split('/', '\\')[^1];
'@
    New = @'
    var direct = await _host.Queries.FindSymbolsByQualifiedNameAsync(repoId, identifier, cancellationToken);
    if (direct.Candidates.Count > 0)
    {
        return direct.Candidates[0];
    }

    return null; // DEFECT REINTRODUCTION: direct lookup only
    var simple = identifier.Split('/', '\\')[^1];
'@
    Test = 'FullyQualifiedName~SW_NA_01'
    Project = 'tests/Andirit.Mcp.SemanticAssurance.Tests/Andirit.Mcp.SemanticAssurance.Tests.csproj'
  },
  @{
    Id = 'DEF-H03-F'
    File = 'src/Andirit.Mcp.Tools/Handlers/SearchHandler.cs'
    Old = @'
            // Schema contract: limit is 1..100. Out-of-range caller values are
            // clamped (not propagated) so an oversized request can never surface
            // as an infrastructure exception.
            limit = Math.Clamp(limit, 1, 100);
'@
    New = ''
    Test = 'FullyQualifiedName~IS_11'
    Project = 'tests/Andirit.Mcp.IsolationAdversarial.Tests/Andirit.Mcp.IsolationAdversarial.Tests.csproj'
  }
)

$results = @()
foreach ($c in $cycles) {
  $backup = "$($c.File).reintroduce-backup"
  Copy-Item $c.File $backup -Force
  $content = Get-Content $c.File -Raw
  if (-not $content.Contains($c.Old)) {
    $results += [PSCustomObject]@{ Id = $c.Id; Outcome = 'PATCH-FAILED (old string not found)' }
    Remove-Item $backup -Force
    continue
  }
  $patched = $content.Replace($c.Old, $c.New)
  Set-Content -Path $c.File -Value $patched -NoNewline -Encoding UTF8

  $defectRun = & dotnet test $c.Project -c Release --nologo --filter $c.Test 2>&1 | Out-String
  $defectFailed = ($defectRun -match 'Failed!') -or ($defectRun -match '\[FAIL\]')

  Copy-Item $backup $c.File -Force
  Remove-Item $backup -Force
  Start-Sleep -Seconds 2
  $status = & git status --short
  Write-Output ("{0}: restored; git status: {1}" -f $c.Id, ($status -join ' | '))

  $restoredRun = & dotnet test $c.Project -c Release --nologo --filter $c.Test 2>&1 | Out-String
  $restoredPassed = ($restoredRun -match 'Passed!')
  if (-not $restoredPassed) {
    # one retry: build locks from the immediately preceding session can race
    Start-Sleep -Seconds 3
    $restoredRun = & dotnet test $c.Project -c Release --nologo --filter $c.Test 2>&1 | Out-String
    $restoredPassed = ($restoredRun -match 'Passed!')
  }

  $reason = ''
  if ($defectFailed) {
    $m = [regex]::Match($defectRun, '(?s)Error Message:\s*(.{0,220})')
    if ($m.Success) { $reason = ($m.Groups[1].Value -replace '\s+', ' ').Trim() }
  }
  $results += [PSCustomObject]@{
    Id = $c.Id
    DefectDetected = $defectFailed
    Reason = $reason
    RestoredPass = $restoredPassed
  }
  Write-Output ("{0}: defect-detected={1} restored-pass={2} reason={3}" -f $c.Id, $defectFailed, $restoredPassed, $reason)
}
$results | Export-Csv 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\reintroduction-results.csv' -NoTypeInformation -Encoding UTF8
Write-Output 'REINTRODUCTION DONE'
$allOk = ($results | Where-Object { -not $_.DefectDetected -or -not $_.RestoredPass }).Count -eq 0
Write-Output "ALL CYCLES OK: $allOk"