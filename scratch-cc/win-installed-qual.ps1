$ErrorActionPreference = 'Continue'
$env:NUGET_PACKAGES = 'C:\Users\Laszlos\.nuget\packages'
Set-Location D:\projects\Andirit

$feed = 'D:\projects\Andirit\scratch-cc\canonical-feed'
$installDir = 'D:\projects\Andirit\scratch-cc\canonical-tool-install'
$fixture = 'D:\projects\Andirit\scratch-cc\canonical-fixture'
if (Test-Path $installDir) { Remove-Item $installDir -Recurse -Force }
if (Test-Path $fixture) { Remove-Item $fixture -Recurse -Force }
New-Item -ItemType Directory -Path $fixture -Force | Out-Null

# --- fixture-integrity preflight (charter 11.3): byte-exact content, verified before use ---
$fixtureContent = "namespace Demo.Tool;`n`npublic sealed class Greeter`n{`n    public string Greet(string name) => `"hello `" + name;`n}`n"
[IO.File]::WriteAllText("$fixture\Greeter.cs", $fixtureContent, (New-Object Text.UTF8Encoding($false)))
$bytes = [IO.File]::ReadAllBytes("$fixture\Greeter.cs")
$text = [Text.Encoding]::UTF8.GetString($bytes)
$preflightOk = $text.Contains('public sealed class Greeter') -and -not $text.Contains('Greete{') -and $text.Contains('namespace Demo.Tool;')
Write-Output "FIXTURE PREFLIGHT: bytes=$($bytes.Length) contains-greeter=$($text.Contains('class Greeter')) => $preflightOk"
if (-not $preflightOk) { Write-Output 'PREFLIGHT FAILED - ABORT'; exit 1 }

# --- isolated installation ---
$install = dotnet tool install --tool-path $installDir --add-source $feed --version 0.2.0-preview.9 Andirit.Mcp.Server 2>&1 | Out-String
Write-Output ($install -split "`n" | Where-Object { $_ -match 'installed|invoke|error|failed' } | Select-Object -First 3)
Write-Output "shim exe present: $(Test-Path "$installDir\andirit-mcp.exe")"
$toolDll = Get-ChildItem "$installDir\.store" -Recurse -Filter 'Andirit.Mcp.Server.dll' | Select-Object -First 1 -ExpandProperty FullName
Write-Output "installed payload: $toolDll"
$toolDll | Out-File "$env:TEMP\canonical-tool-dll.txt" -Encoding ascii

# --- shim handshake ---
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = "$installDir\andirit-mcp.exe"
$psi.RedirectStandardInput = $true; $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__Location'] = $fixture
$psi.EnvironmentVariables['ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId'] = 'repo:win-canonical'
$p = [System.Diagnostics.Process]::Start($psi)
$p.StandardInput.WriteLine('{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"win-canonical","version":"1.0"}}}')
$p.StandardInput.Flush()
$initLine = $p.StandardOutput.ReadLine()
Write-Output "SHIM INIT: $($initLine.Substring(0, [Math]::Min(160, $initLine.Length)))"
Write-Output "SHIM INIT ok: $($initLine -match 'serverInfo')"
$p.StandardInput.Close()
$null = $p.WaitForExit(20000); if (-not $p.HasExited) { $p.Kill() }

# --- full clean-room probe against the INSTALLED payload ---
Write-Output '=== CleanRoomProbe (installed payload) ==='
& 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01\scratch\CleanRoomProbe\bin\Release\net10.0\CleanRoomProbe.exe' $toolDll $fixture 'repo:win-canonical' 'Demo.Tool.Greeter'
Write-Output "probe exit: $LASTEXITCODE"