$ErrorActionPreference = 'Continue'
$root = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01'
$env:NUGET_PACKAGES = "$root\nupackages"
$env:DOTNET_CLI_HOME = "$root\scratch\dotnet-home"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Set-Location $root

# Framework-dependent publish = the runnable distribution folder for this server.
$publishDir = 'D:\temp\ANDIRIT-MCP-RELEASE-QUAL-01\cleanroom\publish'
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
& dotnet publish src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj -c Release --nologo -o $publishDir 2>&1 | Select-Object -Last 1
$serverDll = Join-Path $publishDir 'Andirit.Mcp.Server.dll'
Write-Output "published dll exists: $(Test-Path $serverDll)"
$dllCount = (Get-ChildItem $publishDir -Filter '*.dll' -File).Count
Write-Output "published dll count: $dllCount (dependency closure expected)"

# Package-content inspection of the nupkg (for D-RQ23)
$packDir = "$root\scratch\cleanroom-pack"
$nupkg = Get-ChildItem $packDir -Filter 'Andirit.Mcp.Server.*.nupkg' | Select-Object -First 1
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead($nupkg.FullName)
Write-Output '=== nupkg entries ==='
$zip.Entries | ForEach-Object { "  $($_.FullName) ($($_.Length) B)" }
$nuspec = $zip.Entries | Where-Object { $_.FullName -like '*.nuspec' } | Select-Object -First 1
if ($nuspec) {
  $reader = New-Object System.IO.StreamReader($nuspec.Open())
  $text = $reader.ReadToEnd(); $reader.Close()
  $depLines = ($text -split "`n") | Where-Object { $_ -match 'dependency' } | Select-Object -First 12
  Write-Output '=== nuspec dependencies (first 12) ==='
  $depLines | ForEach-Object { "  $($_.Trim())" }
}
$zip.Dispose()
Write-Output "nupkg sha256: $((Get-FileHash $nupkg.FullName -Algorithm SHA256).Hash)"

# Qualify the PUBLISHED artifact (this is the installable distribution).
$probeDll = "$root\scratch\CleanRoomProbe\bin\Release\net10.0\CleanRoomProbe.dll"
& dotnet $probeDll $serverDll 'D:\projects\Andirit\src\Andirit' 'andirit-core' 'AndiritHost' 2>&1 | Out-File "$root\scratch\cleanroom-publish.log" -Encoding utf8
Get-Content "$root\scratch\cleanroom-publish.log"
Write-Output "probe exit: $LASTEXITCODE"