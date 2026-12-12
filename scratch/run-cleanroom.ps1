$ErrorActionPreference = 'Continue'
$root = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01'
$env:NUGET_PACKAGES = "$root\nupackages"
$env:DOTNET_CLI_HOME = "$root\scratch\dotnet-home"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Set-Location $root

# 1. Build the release-candidate artifact from the qualified candidate.
$packDir = "$root\scratch\cleanroom-pack"
if (Test-Path $packDir) { Remove-Item $packDir -Recurse -Force }
& dotnet pack src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj -c Release --nologo -o $packDir 2>&1 | Select-Object -Last 1
$nupkg = Get-ChildItem $packDir -Filter 'Andirit.Mcp.Server.*.nupkg' | Select-Object -First 1
if (-not $nupkg) { Write-Output 'NO PACKAGE'; exit 1 }
Write-Output "artifact: $($nupkg.Name) sha256=$((Get-FileHash $nupkg.FullName -Algorithm SHA256).Hash)"

# 2. Clean-environment install: extract the package only.
$installDir = 'D:\temp\ANDIRIT-MCP-RELEASE-QUAL-01\cleanroom\install'
if (Test-Path $installDir) { Remove-Item $installDir -Recurse -Force }
New-Item -ItemType Directory -Path $installDir -Force | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::ExtractToDirectory($nupkg.FullName, $installDir)
$serverDll = Join-Path $installDir 'lib\net10.0\Andirit.Mcp.Server.dll'
Write-Output "installed server dll exists: $(Test-Path $serverDll)"

# 3. Build the probe and qualify the installed artifact against a real repository.
& dotnet build scratch/CleanRoomProbe/CleanRoomProbe.csproj -c Release --nologo 2>&1 | Select-Object -Last 1
$probeDll = "$root\scratch\CleanRoomProbe\bin\Release\net10.0\CleanRoomProbe.dll"
$repoDir = 'D:\projects\Andirit\src\Andirit'
$repoId = 'andirit-core'
$symbol = 'AndiritHost'
& dotnet $probeDll $serverDll $repoDir $repoId $symbol 2>&1 | Out-File "$root\scratch\cleanroom-win.log" -Encoding utf8
Get-Content "$root\scratch\cleanroom-win.log"
Write-Output "probe exit: $LASTEXITCODE"