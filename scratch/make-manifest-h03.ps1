$pkg = 'D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-MCP-HARDENING-03\package'
$manifest = Join-Path $pkg 'SHA256_MANIFEST.md'
$seal = Join-Path $pkg 'SEAL_RECEIPT.json'
$files = Get-ChildItem -Recurse -File $pkg | Where-Object { $_.FullName -ne $manifest -and $_.FullName -ne $seal } | Sort-Object FullName
$lines = @()
$lines += '# SHA-256 Evidence Manifest — ANDIRIT-MCP-HARDENING-03 package'
$lines += ''
$lines += 'Generated: 2026-12-11 (sealing) · Final candidate: commit ``e02804aa65340be3803456f0628f102221462f82`` on ``feat/andirit-mcp-hardening-03``'
$lines += 'Workspace: ``D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01`` · Terminal disposition: **B**'
$lines += ''
$lines += '| SHA-256 | File |'
$lines += '|---------|------|'
foreach ($f in $files) {
  $h = (Get-FileHash $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
  $rel = $f.FullName.Substring($pkg.Length + 1)
  $lines += "| ``$h`` | ``$rel`` |"
}
$lines += ''
$lines += "Total files: $($files.Count)"
$lines | Set-Content $manifest -Encoding UTF8

# Detached seal receipt (self-describing, no self-hash)
$sealObj = [ordered]@{
  commission = 'ANDIRIT-MCP-HARDENING-03'
  sealedAt = '2026-12-11'
  disposition = 'B'
  finalCandidate = 'e02804aa65340be3803456f0628f102221462f82'
  branch = 'feat/andirit-mcp-hardening-03'
  gates = @{ pass = 22; partial = 1; fail = 0 }
  deliverables = 48
  evidenceFileCount = $files.Count
  manifest = 'SHA256_MANIFEST.md'
  withholds = @('no merge to main','no NuGet publish','no tags','no remote push','no successor execution','no destructive cleanup','predecessor evidence unmodified')
  platformResults = @{ windows = '156/156'; wsl2 = '156/156'; probes = 'ALL PASS (both)' }
  note = 'Manifest excludes itself and this seal to avoid self-referential hashing.'
}
$sealObj | ConvertTo-Json -Depth 4 | Set-Content $seal -Encoding UTF8
Write-Output "manifest: $($files.Count) files; seal written"