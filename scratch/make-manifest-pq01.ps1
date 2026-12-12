$pkg = 'D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-MCP-PRODUCTION-QUALIFICATION-01\package'
$manifest = Join-Path $pkg 'SHA256_MANIFEST.md'
$seal = Join-Path $pkg 'SEAL_RECEIPT.json'
$files = Get-ChildItem -Recurse -File $pkg | Where-Object { $_.FullName -ne $manifest -and $_.FullName -ne $seal } | Sort-Object FullName
$lines = @()
$lines += '# SHA-256 Evidence Manifest — ANDIRIT-MCP-PRODUCTION-QUALIFICATION-01 package'
$lines += ''
$lines += 'Generated: 2026-12-12 (sealing) · Final candidate: commit ``e8b09131171cb937902be9e72e6d7ba358db33b6``'
$lines += 'Branch: ``commission/andirit-mcp-production-qualification-01`` (remote-verified) · Terminal disposition: **B**'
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

$sealObj = [ordered]@{
  commission = 'ANDIRIT-MCP-PRODUCTION-QUALIFICATION-01'
  sealedAt = '2026-12-12'
  disposition = 'B'
  finalCandidate = 'e8b09131171cb937902be9e72e6d7ba358db33b6'
  branch = 'commission/andirit-mcp-production-qualification-01'
  remote = 'https://github.com/jenolaszlo-sketch/andirit.git'
  predecessorCandidateAdmitted = 'e02804aa65340be3803456f0628f102221462f82'
  gates = @{ pass = 25; partial = 3; notExecuted = 1; fail = 0 }
  deliverables = 32
  evidenceFileCount = $files.Count
  manifest = 'SHA256_MANIFEST.md'
  platformResults = @{ windows = '190/190'; wsl2 = '190/190'; probes = 'ALL PASS (both)' }
  withholds = @('no merge to main','no NuGet publish','no tags/releases','no worktrees/clones','predecessor evidence unmodified','no successor execution','no owner acceptance declared')
  note = 'Manifest excludes itself and this seal to avoid self-referential hashing. Predecessor sealed package (ANDIRIT-MCP-HARDENING-03) re-verified 55/55 against its own manifest at sealing.'
}
$sealObj | ConvertTo-Json -Depth 4 | Set-Content $seal -Encoding UTF8
Write-Output "manifest: $($files.Count) files; seal written"