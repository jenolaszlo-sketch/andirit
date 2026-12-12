$pkg = 'D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-MCP-RELEASE-QUAL-01\package'
$manifest = Join-Path $pkg 'SHA256_MANIFEST.md'
$seal = Join-Path $pkg 'SEAL_RECEIPT.json'
$files = Get-ChildItem -Recurse -File $pkg | Where-Object { $_.FullName -ne $manifest -and $_.FullName -ne $seal } | Sort-Object FullName
$lines = @()
$lines += '# SHA-256 Evidence Manifest — ANDIRIT-MCP-RELEASE-QUAL-01 package'
$lines += ''
$lines += 'Generated: 2026-12-12 (sealing) · Work preserved on: ``commission/andirit-mcp-production-qualification-01`` @ ``81812f9`` (remote-verified)'
$lines += 'Canonical main at sealing: ``403fed9`` · Terminal owner-review report: D-RQ35..D-RQ38'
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
  commission = 'ANDIRIT-MCP-RELEASE-QUAL-01'
  sealedAt = '2026-12-12'
  preservedOn = 'commission/andirit-mcp-production-qualification-01 @ 81812f910163885b5d7393481e61f6cc8508605c'
  workPreserved = 'PASS (ls-remote-verified)'
  canonicalMain = '403fed9'
  terminalReport = 'D-RQ35_J_PROMOTION_CLOSURE_AND_TERMINAL_REPORT.md'
  dispositions = @{
    repositoryPreservation = 'A'; canonicalIntegration = 'C-blocked'; coreFreshnessArchitecture = 'C-blocked-designed'
    documentationRegistryIntegrity = 'C-blocked-prepared'; hostedQualification = 'B'; distributionQualification = 'A'
    crossPlatformOperational = 'B'; internalDogfooding = 'A'; comparativeUsefulness = 'B'
    controlledAdoption = 'B'; residualAssurance = 'B'; publicationReadiness = 'C-withheld'
    productionReadiness = 'B-with-limitations'
  }
  evidenceFileCount = $files.Count
  manifest = 'SHA256_MANIFEST.md'
  withholds = @('no public NuGet publication','no release/tag creation','no branch protection bypass','no credential expansion','no canonical promotion','no successor execution','no owner acceptance declared')
  note = 'Manifest excludes itself and this seal to avoid self-referential hashing.'
}
$sealObj | ConvertTo-Json -Depth 5 | Set-Content $seal -Encoding UTF8
Write-Output "manifest: $($files.Count) files; seal written"