$ErrorActionPreference = 'Continue'
$env:NUGET_PACKAGES = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\nupackages'
$env:DOTNET_CLI_HOME = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Set-Location D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01

$cycles = @(
  @{
    Id = 'MC-11 StartStdioAsync removal (mutant #11)'
    File = 'src/Andirit.Mcp.Server/Host/McpServerHost.cs'
    Old = '                await StartStdioAsync(cancellationToken);'
    New = '                // DEFECT REINTRODUCTION: transport never starts'
  },
  @{
    Id = 'MC-85 null-server guard inversion (mutant #85)'
    File = 'src/Andirit.Mcp.Server/Host/McpServerHost.cs'
    Old = '        if (_mcpServer == null)'
    New = '        if (_mcpServer != null) // DEFECT REINTRODUCTION'
  },
  @{
    Id = 'MC-92 StopApplication removal (mutant #92)'
    File = 'src/Andirit.Mcp.Server/Host/McpServerHost.cs'
    Old = '        _lifetime?.StopApplication();'
    New = '        // DEFECT REINTRODUCTION: no shutdown trigger'
  },
  @{
    Id = 'MC-146 hosted-service registration removal (mutant #146)'
    File = 'src/Andirit.Mcp.Server/Program.cs'
    Old = 'builder.Services.AddHostedService<McpServerHost>();'
    New = '// DEFECT REINTRODUCTION: hosted service never registered'
  }
)

foreach ($c in $cycles) {
  $backup = "$($c.File).mc-backup"
  Copy-Item $c.File $backup -Force
  $content = Get-Content $c.File -Raw
  if (-not $content.Contains($c.Old)) {
    Write-Output "$($c.Id): PATCH FAILED"
    Remove-Item $backup -Force
    continue
  }
  Set-Content -Path $c.File -Value $content.Replace($c.Old, $c.New) -NoNewline -Encoding UTF8

  $run = & dotnet test tests/Andirit.Mcp.Transport.Tests/Andirit.Mcp.Transport.Tests.csproj -c Release --nologo 2>&1 | Out-String
  $failed = ($run -match 'Failed!')
  $names = [regex]::Matches($run, 'Failed Andirit\.Mcp\.Transport\.Tests\.(\w+)') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique
  $msg = [regex]::Match($run, '(?s)(no response to \w+ within 60s|Assert\.\w+\(\) Failure[^\r\n]{0,120})')
  Write-Output "$($c.Id): suiteFailed=$failed failingTests=[$($names -join ', ')] evidence=$(if ($msg.Success) { ($msg.Value -replace '\s+',' ').Trim() } else { 'see log' })"

  Copy-Item $backup $c.File -Force
  Remove-Item $backup -Force
  (Get-Item $c.File).LastWriteTime = Get-Date
  Start-Sleep -Seconds 2
  $verify = & dotnet test tests/Andirit.Mcp.Transport.Tests/Andirit.Mcp.Transport.Tests.csproj -c Release --nologo 2>&1 | Out-String
  Write-Output "$($c.Id): restored passes=$(($verify -match 'Passed!'))"
}
Write-Output 'TIMEOUT ADJUDICATION DONE'