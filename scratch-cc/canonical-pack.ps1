$ErrorActionPreference = 'Stop'
$env:NUGET_PACKAGES = 'C:\Users\Laszlos\.nuget\packages'
Set-Location D:\projects\Andirit

$rev = git rev-parse HEAD
Write-Output "canonical revision: $rev"
$status = git status --short | Where-Object { $_ -notmatch '^\?\?' }
if ($status) { Write-Output "TRACKED DIRTY - ABORT"; exit 1 }

$feed = 'D:\projects\Andirit\scratch-cc\canonical-feed'
if (Test-Path $feed) { Remove-Item $feed -Recurse -Force }
New-Item -ItemType Directory -Path $feed -Force | Out-Null

& dotnet pack src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj -c Release --nologo -o $feed 2>&1 | Select-Object -Last 2
$nupkg = Get-ChildItem $feed -Filter 'Andirit.Mcp.Server.*.nupkg' | Select-Object -First 1
$snupkg = Get-ChildItem $feed -Filter 'Andirit.Mcp.Server.*.snupkg' | Select-Object -First 1
Write-Output "nupkg: $($nupkg.Name)"
foreach ($f in @($nupkg, $snupkg)) {
  if ($f) {
    Write-Output "$($f.Name):"
    Write-Output "  SHA-256: $((Get-FileHash $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant())"
    Write-Output "  SHA-512: $((Get-FileHash $f.FullName -Algorithm SHA512).Hash.ToLowerInvariant())"
  }
}
# record the source revision inside the feed for provenance
[IO.File]::WriteAllText("$feed\source-revision.txt", "$rev`n")
Write-Output 'PACK DONE'