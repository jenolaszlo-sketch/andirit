$ErrorActionPreference = 'Continue'
$root = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01'
$env:NUGET_PACKAGES = "$root\nupackages"
$env:DOTNET_CLI_HOME = "$root\scratch\dotnet-home"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Set-Location $root

$serverDll = "$root\src\Andirit.Mcp.Server\bin\Release\net10.0\Andirit.Mcp.Server.dll"
$probeDll = "$root\scratch\AdjudicationProbe\bin\Release\net10.0\AdjudicationProbe.dll"

function Build-AndProbe {
  $b = & dotnet build src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj -c Release --nologo 2>&1 | Out-String
  if ($b -notmatch 'Build succeeded|error' -or $b -match 'error CS') { Write-Output "BUILD FAILED"; return $null }
  $p = & dotnet $probeDll $serverDll 2>&1 | Out-String
  return $p
}

& dotnet build scratch/AdjudicationProbe/AdjudicationProbe.csproj -c Release --nologo 2>&1 | Out-Null
$baseline = Build-AndProbe
Write-Output "BASELINE: $(($baseline -replace "`r`n", ' | '))"

$cycles = @(
  @{ Id = 'MC-11 StartStdioAsync removal (mutant #11)'; File = 'src/Andirit.Mcp.Server/Host/McpServerHost.cs'; Old = '                await StartStdioAsync(cancellationToken);'; New = '                // DEFECT: transport never starts' },
  @{ Id = 'MC-85 null-server guard inversion (mutant #85)'; File = 'src/Andirit.Mcp.Server/Host/McpServerHost.cs'; Old = '        if (_mcpServer == null)'; New = '        if (_mcpServer != null) // DEFECT' },
  @{ Id = 'MC-92 StopApplication removal (mutant #92)'; File = 'src/Andirit.Mcp.Server/Host/McpServerHost.cs'; Old = '        _lifetime?.StopApplication();'; New = '        // DEFECT: no shutdown trigger' },
  @{ Id = 'MC-146 hosted-service registration removal (mutant #146)'; File = 'src/Andirit.Mcp.Server/Program.cs'; Old = 'builder.Services.AddHostedService<McpServerHost>();'; New = '// DEFECT: hosted service never registered' }
)

foreach ($c in $cycles) {
  $backup = "$($c.File).mc2-backup"
  Copy-Item $c.File $backup -Force
  $content = Get-Content $c.File -Raw
  if (-not $content.Contains($c.Old)) { Write-Output "$($c.Id): PATCH FAILED"; Remove-Item $backup -Force; continue }
  Set-Content -Path $c.File -Value $content.Replace($c.Old, $c.New) -NoNewline -Encoding UTF8

  $defect = Build-AndProbe
  Write-Output "$($c.Id) DEFECT: $(if ($defect) { ($defect -replace "`r`n", ' | ') } else { 'build failed' })"

  Copy-Item $backup $c.File -Force
  Remove-Item $backup -Force
  (Get-Item $c.File).LastWriteTime = Get-Date

  $restored = Build-AndProbe
  Write-Output "$($c.Id) RESTORED: $(if ($restored) { ($restored -replace "`r`n", ' | ') } else { 'build failed' })"
}
Write-Output 'ADJUDICATION2 DONE'