param([string]$Json)
$d = Get-Content -Raw $Json | ConvertFrom-Json
foreach ($f in $d.files.PSObject.Properties) {
  foreach ($m in $f.Value.mutants) {
    if ($m.status -ne 'Ignored') {
      $line = "{0,-10} {1,-28} {2}:{3}  {4}" -f $m.status, $m.mutationType, (Split-Path $f.Name -Leaf), $m.location.start.line, ($m.replacement -replace "`r`n"," ")
      Write-Output $line.Substring(0, [Math]::Min(160, $line.Length))
    }
  }
}
