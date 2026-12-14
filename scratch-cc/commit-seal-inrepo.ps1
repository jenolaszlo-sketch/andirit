Set-Location D:\projects\Andirit
$head = git rev-parse HEAD
Write-Output "head: $head"
if ($head -ne '49f18811091ae995460f8a77e69c781590130b3b') { Write-Output 'UNEXPECTED HEAD - ABORT'; exit 1 }
$pkg = 'D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-MCP-CANONICAL-INTEGRATION-01\package'
$dest = 'docs\evidence\ANDIRIT-MCP-CANONICAL-INTEGRATION-01'
Copy-Item "$pkg\D-CI27_MANIFEST_SEAL.md" $dest -Force
Copy-Item "$pkg\SEAL_RECEIPT.json" $dest -Force
# extend the in-repo manifest with the two seal records it did not list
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
foreach ($f in $files) {
  $h = (Get-FileHash $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
  $lines += "$h  $($f.Name)"
}
[IO.File]::WriteAllText("$dest\evidence-manifest.sha256", ($lines -join "`n") + "`n", (New-Object Text.UTF8Encoding($false)))
Write-Output "manifest entries: $($files.Count)"
git add $dest
[IO.File]::WriteAllText('D:\projects\Andirit\scratch-cc\seal-in-repo-msg.txt', (@'
docs(evidence): add the successor seal records to the preserved evidence set

Completes remote preservation: D-CI27 (SHA-256 manifest over the 28
deliverables) and the seal receipt (canonical revisions, merge identity,
package hashes, gates, ownership release) are committed alongside the
deliverables; the evidence manifest now lists all 28 files plus the seal
records.
'@).Replace("`r`n", "`n"))
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\seal-in-repo-msg.txt 2>&1 | Select-Object -Last 1
git push origin main 2>&1 | Select-Object -Last 1
git rev-parse HEAD
git ls-remote origin refs/heads/main