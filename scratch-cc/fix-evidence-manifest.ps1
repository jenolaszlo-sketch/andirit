$dest = 'D:\projects\Andirit\docs\evidence\ANDIRIT-MCP-CANONICAL-INTEGRATION-01'
$files = Get-ChildItem $dest -File | Where-Object { $_.Name -ne 'evidence-manifest.sha256' -and $_.Name -like 'D-CI*' } | Sort-Object Name
$lines = @(
  '# Evidence manifest - ANDIRIT-MCP-CANONICAL-INTEGRATION-01',
  '# Algorithm: SHA-256 over the working-copy file content (line endings as committed).',
  '# The manifest does not list itself. A mismatch means an evidence file was altered',
  '# after this receipt was sealed.',
  '# Sealed by ANDIRIT-MCP-CANONICAL-INTEGRATION-01 (D-CI27); corrected 2026-12-13: the',
  '# first generation emitted a constant hash value for every entry (scripting fault)',
  '# and is replaced by this regeneration over the identical evidence content.',
  ''
)
$distinct = @{}
foreach ($f in $files) {
  $h = (Get-FileHash $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
  $distinct[$h] = $true
  $lines += "$h  $($f.Name)"
}
$content = (($lines -join "`n") + "`n")
[IO.File]::WriteAllText("$dest\evidence-manifest.sha256", $content, (New-Object Text.UTF8Encoding($false)))
Write-Output "files: $($files.Count), distinct hashes: $($distinct.Count)"
Get-Content "$dest\evidence-manifest.sha256" | Select-Object -First 6