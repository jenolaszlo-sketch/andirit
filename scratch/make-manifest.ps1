$pkg = 'D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-MCP-HARDENING-02\package'
$out = Join-Path $pkg 'SHA256_MANIFEST.md'
$files = Get-ChildItem -Recurse -File $pkg | Where-Object { $_.FullName -ne $out } | Sort-Object FullName
$lines = @()
$lines += '# SHA-256 Evidence Manifest — ANDIRIT-MCP-HARDENING-02 package'
$lines += ''
$lines += "Generated: 2026-12-11 · Candidate: commit ``9f64fe7`` on ``feat/andirit-mcp-prod-01`` (workspace ``D:\temp\ANDIRIT-MCP-HARDENING-02\ANDIRIT-MCP-PROD-01``)"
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
$lines | Set-Content $out -Encoding UTF8
Write-Output "manifest written: $out ($($files.Count) files)"
