$ErrorActionPreference = 'Continue'
$env:NUGET_PACKAGES = 'C:\Users\Laszlos\.nuget\packages'
Set-Location D:\projects\Andirit

$feed = 'D:\projects\Andirit\scratch-cc\tool-feed'
$installDir = 'D:\projects\Andirit\scratch-cc\tool-install'
if (Test-Path $feed) { Remove-Item $feed -Recurse -Force }
if (Test-Path $installDir) { Remove-Item $installDir -Recurse -Force }
New-Item -ItemType Directory -Path $feed -Force | Out-Null

# 1. Create the actual NuGet tool package.
& dotnet pack src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj -c Release --nologo -o $feed 2>&1 | Select-Object -Last 2
$nupkg = Get-ChildItem $feed -Filter 'Andirit.Mcp.Server.*.nupkg' | Select-Object -First 1
if (-not $nupkg) { Write-Output 'NO TOOL PACKAGE'; exit 1 }
Write-Output "PACKAGE: $($nupkg.Name)"
Write-Output "PACKAGE SHA256: $((Get-FileHash $nupkg.FullName -Algorithm SHA256).Hash)"

# 2. Package-content inspection.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead($nupkg.FullName)
$entries = $zip.Entries | ForEach-Object { $_.FullName }
Write-Output '=== package entries ==='
$entries | ForEach-Object { Write-Output "  $_" }
$bad = $entries | Where-Object { $_ -match 'Test|Mutation|Stryker|evidence|\.pdb$|scratch' }
Write-Output "SUSPECT entries: $(if ($bad) { $bad -join ', ' } else { 'none' })"
$nuspec = $zip.Entries | Where-Object { $_.FullName -like '*.nuspec' } | Select-Object -First 1
$reader = New-Object System.IO.StreamReader($nuspec.Open())
$text = $reader.ReadToEnd(); $reader.Close()
$zip.Dispose()
Write-Output '=== nuspec tool metadata ==='
($text -split "`n") | Where-Object { $_ -match 'toolCommandName|packageTypes|DotNetTool' } | ForEach-Object { Write-Output "  $($_.Trim())" }
$depCount = ([regex]::Matches($text, '<dependency ')).Count
Write-Output "nuspec dependency count: $depCount"

# 3. Isolated installation (no source checkout, disposable tool path).
& dotnet tool install --tool-path $installDir --add-source $feed --version $nupkg.Version Andirit.Mcp.Server 2>&1 | Select-Object -Last 3
$cmd = Join-Path $installDir 'andirit-mcp.exe'
$cmdShim = Join-Path $installDir 'andirit-mcp'
Write-Output "command discovered (exe): $(Test-Path $cmd)"
Write-Output "command discovered (shim): $(Test-Path $cmdShim)"
Write-Output "TOOL DIST DONE"