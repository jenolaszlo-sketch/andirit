$ErrorActionPreference = 'Stop'
$pkg = 'D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-MCP-CANONICAL-CLOSURE-01\package'
$stamp = '2026-12-13T06:40:00Z'

# SHA-256 manifest over every evidence file (excluding the manifest + seal themselves)
$files = Get-ChildItem $pkg -File | Where-Object { $_.Name -notin @('SHA256_MANIFEST.md', 'SEAL_RECEIPT.json') } | Sort-Object Name
$lines = @('# SHA-256 Manifest — ANDIRIT-MCP-CANONICAL-CLOSURE-01 evidence package', '',
           "Generated: $stamp", '',
           '| File | SHA-256 |', '|---|---|')
foreach ($f in $files) {
  $h = (Get-FileHash $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
  $lines += "| $($f.Name) | $h |"
}
[IO.File]::WriteAllText("$pkg\SHA256_MANIFEST.md", ($lines -join "`n") + "`n", (New-Object Text.UTF8Encoding($false)))

# Seal receipt
$seal = [ordered]@{
  commission      = 'ANDIRIT-MCP-CANONICAL-CLOSURE-01'
  amendment       = '01'
  sealedAt        = $stamp
  outcome         = 'EXECUTED_TO_OWNER_REVIEW_BOUNDARY'
  candidateBranch = 'commission/canonical-closure-01-01'
  candidateHead   = '1ce271d50721d065bf3f639d40ced696c1d507b5'
  candidateRemote = 'https://github.com/jenolaszlo-sketch/andirit (refs/heads/commission/canonical-closure-01-01, ls-remote-verified)'
  pullRequest     = 'https://github.com/jenolaszlo-sketch/andirit/pull/16 (OPEN, MERGEABLE, all required checks SUCCESS; not merged)'
  mainHead        = '403fed9'
  coreFixCommits  = @('d4066eb', '4cabcb7', '1ce271d')
  package         = 'Andirit.Mcp.Server 0.2.0-preview.9 (andirit-mcp), SHA256 1EDB5C9459F63736347339328506EA41E62490DE09147F534639D5FDB1067BCB, unpublished'
  hostedCI        = 'test windows/ubuntu/macos SUCCESS; registry-assurance windows/ubuntu SUCCESS; pack SUCCESS (head 1ce271d)'
  ownership       = 'RELEASED with D-CC20 section 5'
  manifest        = 'SHA256_MANIFEST.md'
}
[IO.File]::WriteAllText("$pkg\SEAL_RECEIPT.json", ($seal | ConvertTo-Json -Depth 4) + "`n", (New-Object Text.UTF8Encoding($false)))
Write-Output 'manifest files:'
Get-ChildItem $pkg -File | Select-Object Name, Length | Format-Table -AutoSize | Out-String -Width 60
Write-Output "manifest sha256: $((Get-FileHash "$pkg\SHA256_MANIFEST.md" -Algorithm SHA256).Hash.ToLowerInvariant())"
Write-Output "seal sha256: $((Get-FileHash "$pkg\SEAL_RECEIPT.json" -Algorithm SHA256).Hash.ToLowerInvariant())"