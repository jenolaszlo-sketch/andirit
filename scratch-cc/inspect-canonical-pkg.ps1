$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$nupkg = 'D:\projects\Andirit\scratch-cc\canonical-feed\Andirit.Mcp.Server.0.2.0-preview.9.nupkg'
$zip = [System.IO.Compression.ZipFile]::OpenRead($nupkg)

Write-Output '=== nuspec ==='
$nuspec = $zip.Entries | Where-Object { $_.FullName -like '*.nuspec' } | Select-Object -First 1
$reader = New-Object System.IO.StreamReader($nuspec.Open())
$text = $reader.ReadToEnd(); $reader.Close()
Write-Output $text

Write-Output '=== DotnetToolSettings ==='
$ts = $zip.Entries | Where-Object { $_.FullName -eq 'tools/net10.0/any/DotnetToolSettings.xml' } | Select-Object -First 1
$reader = New-Object System.IO.StreamReader($ts.Open())
Write-Output $reader.ReadToEnd(); $reader.Close()

Write-Output '=== contents summary ==='
$entries = $zip.Entries | ForEach-Object { $_.FullName }
Write-Output "total entries: $($entries.Count)"
Write-Output "native runtimes: $(($entries | Where-Object { $_ -match 'runtimes/' } | ForEach-Object { ($_ -split '/')[2] } | Sort-Object -Unique) -join ', ')"
Write-Output "top-level assemblies: $(($entries | Where-Object { $_ -match '^tools/net10.0/any/Andirit' } | ForEach-Object { ($_ -split '/')[-1] } | Sort-Object) -join ', ')"
$bad = $entries | Where-Object { $_ -match 'Test|Stryker|scratch|evidence' }
Write-Output "suspect entries: $(if ($bad) { $bad -join ', ' } else { 'none' })"
$deps = $zip.Entries | Where-Object { $_.FullName -eq 'tools/net10.0/any/Andirit.Mcp.Server.deps.json' } | Select-Object -First 1
$reader = New-Object System.IO.StreamReader($deps.Open())
$depsText = $reader.ReadToEnd(); $reader.Close()
$zip.Dispose()
$d = $depsText | ConvertFrom-Json
Write-Output "=== dependency graph (targets net10.0) ==="
$d.targets.'net10.0'.PSObject.Properties.Name | Sort-Object | ForEach-Object { Write-Output "  $_" }