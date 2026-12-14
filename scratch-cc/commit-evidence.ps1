Set-Location D:\projects\Andirit
$head = git rev-parse HEAD
Write-Output "head: $head"
if ($head -ne '82584947b85033e130e1719d76d2c944dfaa082e') { Write-Output 'UNEXPECTED HEAD - ABORT'; exit 1 }
$pkg = 'D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-MCP-CANONICAL-INTEGRATION-01\package'
$dest = 'docs\evidence\ANDIRIT-MCP-CANONICAL-INTEGRATION-01'
New-Item -ItemType Directory -Path $dest -Force | Out-Null
Get-ChildItem $pkg -File | Where-Object { $_.Name -match '^D-CI\d\d_' } | ForEach-Object {
  Copy-Item $_.FullName (Join-Path $dest $_.Name) -Force
}
Write-Output "copied: $((Get-ChildItem $dest -File).Count) evidence files"

# in-repo manifest over the committed evidence files (self-excluded), LF endings, ASCII
$files = Get-ChildItem $dest -File | Where-Object { $_.Name -ne 'evidence-manifest.sha256' } | Sort-Object Name
$lines = @(
  '# Evidence manifest - ANDIRIT-MCP-CANONICAL-INTEGRATION-01',
  '# Algorithm: SHA-256 over the committed blob content. The manifest does not list itself.',
  '# A mismatch means an evidence file was altered after this receipt was sealed.',
  ''
)
foreach ($f in $files) {
  $h = (git hash-object $f.FullName)  # git hash-object is not sha256; compute properly below
}
# use sha256 over raw bytes via .NET (read bytes directly; no pipeline mangling)
foreach ($f in $files) {
  $bytes = [IO.File]::ReadAllBytes($f.FullName)
  $stream = New-Object System.IO.MemoryStream($bytes, $false)
  $hash = (Get-FileHash $stream.FullName -ErrorAction SilentlyContinue)
}
# simple correct path: compute with .NET crypto
foreach ($f in $files) {
  $h = [BitConverter]::ToString([System.Security.Cryptography.SHA256]::HashData([IO.File]::ReadAllBytes($f.FullName))).Replace('-','').ToLowerInvariant()
  $lines += "$h  $($f.Name)"
}
[IO.File]::WriteAllText((Join-Path $dest 'evidence-manifest.sha256'), ($lines -join "`n") + "`n", (New-Object Text.UTF8Encoding($false)))
Write-Output 'in-repo manifest written'

git add $dest
[IO.File]::WriteAllText('D:\projects\Andirit\scratch-cc\evidence-msg.txt', (@'
docs(evidence): seal ANDIRIT-MCP-CANONICAL-INTEGRATION-01 successor evidence

Durable remote preservation of the integration commission's successor evidence
(D-CI01..D-CI28): admission and ownership, repository state register, worktree
inventory and retirement register, predecessor evidence integrity, requirements
recovery, consolidated decision register, PR containment, defect reconciliation,
candidate and canonical qualification, DEV-01 reconciliation, merge receipt, PR #15
disposition, package manifest, Windows and Linux installed-tool qualification,
transport and schema qualification, genuine agent interactions, limitations and
documentation reconciliation, single-workstream governance, roadmap, residual
register, remote preservation register, gate matrix, terminal report and ownership
release. Sealed with a SHA-256 evidence manifest.

Raw interaction transcripts remain in the workstation receipt package
(referenced by identity). No credentials or private machine configuration are
committed.
'@).Replace("`r`n", "`n"))
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\evidence-msg.txt 2>&1 | Select-Object -Last 1
git push origin main 2>&1 | Select-Object -Last 1
git rev-parse HEAD
git ls-remote origin refs/heads/main