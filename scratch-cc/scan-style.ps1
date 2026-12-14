$files = git diff --name-only 12900a5..HEAD
foreach ($f in $files) {
  if (-not (Test-Path $f)) { continue }
  $bytes = [IO.File]::ReadAllBytes($f)
  $text = [Text.Encoding]::UTF8.GetString($bytes)
  # non-ASCII characters
  $nonAscii = @()
  for ($i = 0; $i -lt $text.Length; $i++) {
    if ([int]$text[$i] -gt 127) { $nonAscii += "U+{0:X4} '{1}'" -f [int]$text[$i], $text[$i] }
  }
  if ($nonAscii.Count -gt 0) {
    Write-Output "$f : NON-ASCII: $($nonAscii | Select-Object -First 5) (total $($nonAscii.Count))"
  }
  # final newline
  if ($bytes.Length -gt 0 -and $bytes[-1] -ne 10) {
    Write-Output "$f : MISSING FINAL NEWLINE"
  }
}
Write-Output 'SCAN DONE'