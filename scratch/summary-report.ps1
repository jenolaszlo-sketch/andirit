param([string]$Json)
$d = Get-Content -Raw $Json | ConvertFrom-Json
$all = @()
foreach ($f in $d.files.PSObject.Properties) {
  foreach ($m in $f.Value.mutants) {
    $all += [PSCustomObject]@{
      Status = $m.status; Type = $m.mutationType
      File = Split-Path $f.Name -Leaf
      Line = $m.location.start.line
      Replacement = ($m.replacement -replace "`r`n", " ")
    }
  }
}
Write-Output "== by status =="
$all | Group-Object Status | ForEach-Object { Write-Output ("{0}: {1}" -f $_.Name, $_.Count) }
Write-Output "== survivors by type =="
$all | Where-Object Status -eq "Survived" | Group-Object Type | Sort-Object Count -Descending | ForEach-Object { Write-Output ("{0}: {1}" -f $_.Name, $_.Count) }
Write-Output "== survivors by file =="
$all | Where-Object Status -eq "Survived" | Group-Object File | ForEach-Object { Write-Output ("{0}: {1}" -f $_.Name, $_.Count) }
Write-Output "== killed list =="
$all | Where-Object Status -in @("Killed","Timeout") | ForEach-Object { Write-Output ("{0} {1} {2}:{3} :: {4}" -f $_.Status, $_.Type, $_.File, $_.Line, $_.Replacement.Substring(0, [Math]::Min(80, $_.Replacement.Length))) }
