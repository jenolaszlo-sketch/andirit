$ErrorActionPreference = 'Stop'
$pkg = 'D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-MCP-CANONICAL-INTEGRATION-01\package'
$stamp = '2026-12-13T19:30:00Z'

# D-CI27 manifest: SHA-256 over every deliverable (manifest + seal self-excluded)
$files = Get-ChildItem $pkg -File | Where-Object { $_.Name -notin @('SHA256_MANIFEST.md','SEAL_RECEIPT.json','D-CI27_MANIFEST_SEAL.md') } | Sort-Object Name
$lines = @(
  '# D-CI27 - SHA-256 evidence manifest - ANDIRIT-MCP-CANONICAL-INTEGRATION-01',
  '',
  "Sealed: $stamp",
  '',
  '| File | SHA-256 |', '|---|---|'
)
foreach ($f in $files) {
  $h = (Get-FileHash $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
  $lines += "| $($f.Name) | $h |"
}
[IO.File]::WriteAllText("$pkg\D-CI27_MANIFEST_SEAL.md", ($lines -join "`n") + "`n", (New-Object Text.UTF8Encoding($false)))
Write-Output "D-CI27 manifest: $($files.Count) files"

# Seal receipt
$seal = [ordered]@{
  commission        = 'ANDIRIT-MCP-CANONICAL-INTEGRATION-01'
  sealedAt          = $stamp
  outcome           = 'CANONICAL_INTEGRATION_COMPLETE_OWNER_REVIEW_BOUNDARY'
  canonicalMain     = '49f18811091ae995460f8a77e69c781590130b3b (publication of successor evidence + manifest correction); integration commit fbd9e0676ae3b08fbed6c2b43d513c0d84b38614; docs follow-up 82584947b85033e130e1719d76d2c944dfaa082e'
  merge             = 'PR #16 merged as fbd9e06 (merge commit, tree-identical to qualified candidate d1ee95b)'
  pr15Disposition   = 'MERGED via reachable-head detection through the verified candidate; closure comment; no independent merge'
  mergeable         = 'not applicable - merged by this commission within charter authorization'
  gates             = 'G-CI01..G-CI24: 24 PASS; qualifications recorded for G-CI05 (unrecoverable verbatim requirements)'
  package           = 'Andirit.Mcp.Server 0.2.0-preview.9, andirit-mcp, UNPUBLISHED, SHA-256 c3098952d19556dfe577c5ee1455e2b631af4fde8968280767f1947bedac75df'
  qualification     = 'candidate d1ee95b: 1338/0 + hosted 6/6; canonical fbd9e06 fresh 1338/0 + hosted green; docs heads registry+ci green'
  windowsTool       = 'PASS (isolated install, preflight, clean-room ALL PASS, invalid-config diagnostics)'
  linuxTool         = 'PASS (WSL2 Ubuntu 26.04 x64, 14/14 incl. fixture preflight)'
  agentRequal       = 'PASS (13 genuine integration-driven questions; 2 unsuccessful/boundary outcomes retained; no effectiveness claims)'
  worktrees         = '12 historical inventoried; 0 created; 0 removed (retirement register: owner decisions)'
  remoteEvidence    = 'docs/evidence/ANDIRIT-MCP-CANONICAL-INTEGRATION-01/ on canonical main (27 deliverables + evidence manifest)'
  ownership         = 'RELEASED in D-CI28 section release record'
  terminalQuestions = '40/40 answered in D-CI28'
}
[IO.File]::WriteAllText("$pkg\SEAL_RECEIPT.json", ($seal | ConvertTo-Json -Depth 4) + "`n", (New-Object Text.UTF8Encoding($false)))
Write-Output 'SEAL written'
Get-ChildItem $pkg -File | Select-Object Name, Length | Format-Table -AutoSize | Out-String -Width 60
Write-Output "manifest sha256: $((Get-FileHash "$pkg\D-CI27_MANIFEST_SEAL.md" -Algorithm SHA256).Hash.ToLowerInvariant())"
Write-Output "seal sha256: $((Get-FileHash "$pkg\SEAL_RECEIPT.json" -Algorithm SHA256).Hash.ToLowerInvariant())"