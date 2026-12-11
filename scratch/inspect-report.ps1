param([string]$Json)
$d = Get-Content -Raw $Json | ConvertFrom-Json
Write-Output ("schemaVersion: " + $d.schemaVersion)
foreach ($f in $d.files.PSObject.Properties) {
  $m = $f.Value.mutants
  $counts = $m | Group-Object status | ForEach-Object { "$($_.Name)=$($_.Count)" }
  Write-Output ("FILE " + $f.Name + " :: " + ($counts -join ","))
  $m | Select-Object -First 6 | ForEach-Object { Write-Output ("   [" + $_.status + "] " + $_.mutationType + " line " + $_.location.start.line + " :: " + (($_.replacement) -replace "`r`n"," ")) }
}
