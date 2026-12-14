$ErrorActionPreference = 'Stop'
Set-Location D:\projects\Andirit

function Repair-File([string]$path, [switch]$KeepUnicode) {
  $bytes = [IO.File]::ReadAllBytes($path)
  $hadBom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
  $text = [Text.Encoding]::UTF8.GetString($bytes)
  if ($hadBom) { $text = $text.TrimStart([char]0xFEFF) }
  if (-not $KeepUnicode) {
    # mojibake sequences (double-encoded punctuation) first
    $text = $text.Replace("$([char]0xE2)$([char]0x80)$([char]0x94)", '--')
    $text = $text.Replace("$([char]0xE2)$([char]0x80)$([char]0x9C)", '"')
    $text = $text.Replace("$([char]0xE2)$([char]0x80)$([char]0x9D)", '"')
    $text = $text.Replace("$([char]0xE2)$([char]0x80)$([char]0x99)", "'")
    $text = $text.Replace("$([char]0xE2)$([char]0x80)$([char]0x93)", '-')
    $text = $text.Replace("$([char]0xE2)$([char]0x20AC)", '--')
    $text = $text.Replace("$([char]0x201D)", '"')
    $text = $text.Replace("$([char]0x2019)", "'")
    $text = $text.Replace("$([char]0x2014)", '--')
    $text = $text.Replace("$([char]0x2013)", '-')
    $text = $text.Replace("$([char]0x00B7)", '*')
  }
  $text = $text.TrimEnd() + [Environment]::NewLine
  [IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding($false)))
  Write-Output "repaired: $path (bom=$hadBom)"
}

# C# sources flagged or touched by this commission
Repair-File 'src\Andirit\CodeFreshness.cs'
Repair-File 'src\Andirit\CodeIndexingLifecycle.cs'
Repair-File 'tests\Andirit.Mcp.Integration.Tests\HostConfigurationWitnesses.cs'
Repair-File 'tests\Andirit.Refresh.Tests\FreshnessAnalysisCompletenessWitnesses.cs'
Repair-File 'src\Andirit.Mcp.Server\Andirit.Mcp.Server.csproj' -KeepUnicode
# registry JSON: strip the BOM introduced by the editing pipeline
Repair-File 'docs\languages\capability-registry.json' -KeepUnicode
Write-Output 'REPAIR DONE'