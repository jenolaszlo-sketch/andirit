$path = 'D:\projects\Andirit\docs\languages\capability-registry.json'
$content = Get-Content $path -Raw

$repl = [ordered]@{
  '"scope": "Andirit ships no MCP surface in this release; it is a library a host may embed. MCP exposure is a documented future gate, not current functionality.",' =
    '"scope": "Andirit ships an MCP server in canonical source (src/Andirit.Mcp.Server): seven tools over raw JSON-RPC stdio, executably qualified by the in-repository suites. Local framework-dependent distribution is qualified; public NuGet distribution is not established.",'
  '{ "languageId": "csharp", "support": "N", "applicability": "applicable", "coverage": "not-implemented", "evidence": [], "qualification": "not-assessed", "extent": "No MCP surface in this release." },' =
    '{ "languageId": "csharp", "support": "S", "applicability": "applicable", "coverage": "verified", "evidence": ["ev.mcp-qual-01"], "qualification": "fixture-verified", "extent": "Resolved call, reference and type-use relationships over the MCP surface." },'
  '{ "languageId": "typescript", "support": "N", "applicability": "applicable", "coverage": "not-implemented", "evidence": [], "qualification": "not-assessed", "extent": "No MCP surface in this release." },' =
    '{ "languageId": "typescript", "support": "P", "applicability": "applicable", "coverage": "partial", "evidence": ["ev.mcp-qual-01"], "qualification": "fixture-verified", "extent": "Structural nodes and declarations over the MCP surface; no resolved call/reference relationships." },'
  '{ "languageId": "javascript", "support": "N", "applicability": "applicable", "coverage": "not-implemented", "evidence": [], "qualification": "not-assessed", "extent": "No MCP surface in this release." },' =
    '{ "languageId": "javascript", "support": "P", "applicability": "applicable", "coverage": "partial", "evidence": ["ev.mcp-qual-01"], "qualification": "fixture-verified", "extent": "Structural nodes and declarations over the MCP surface; no resolved call/reference relationships." },'
  '{ "languageId": "elixir", "support": "N", "applicability": "applicable", "coverage": "not-implemented", "evidence": [], "qualification": "not-assessed", "extent": "No MCP surface in this release." },' =
    '{ "languageId": "elixir", "support": "P", "applicability": "applicable", "coverage": "partial", "evidence": ["ev.mcp-qual-01"], "qualification": "fixture-verified", "extent": "Structural nodes and declarations over the MCP surface; no resolved call/reference relationships." },'
  '{ "languageId": "verse", "support": "N", "applicability": "applicable", "coverage": "not-implemented", "evidence": [], "qualification": "not-assessed", "extent": "No MCP surface in this release; external MCP transport is not independently qualified." }' =
    '{ "languageId": "verse", "support": "P", "applicability": "applicable", "coverage": "partial", "evidence": ["ev.mcp-qual-01"], "qualification": "fixture-verified", "extent": "Bounded structural frontend over the MCP surface; coverage is provider-reported and experimental." }'
}
foreach ($k in $repl.Keys) {
  if (-not $content.Contains($k)) { Write-Output "MISS: $($k.Substring(0, [Math]::Min(60, $k.Length)))" }
  $content = $content.Replace($k, $repl[$k])
}

# add the evidence record after the last evidence entry
$evidence = @'
{
      "id": "ev.mcp-qual-01",
      "type": "fixture-assertion",
      "capabilityRefs": ["mcp-query"],
      "reference": "tests/Andirit.Mcp.SemanticAssurance.Tests/SemanticAssuranceTests.cs",
      "symbolOrTestId": "MCP surface qualification (protocol, isolation, freshness, semantic assurance suites)",
      "revision": "12900a5",
      "provenance": "Canonical MCP implementation with executably qualified suites; distribution is local-only.",
      "limitations": ["public package distribution is not established", "non-C# languages are structural only over MCP"],
      "lastVerified": "2026-12-12"
    }
'@
$anchor = '"id": "ev.release-recovery"'
$idx = $content.IndexOf($anchor)
if ($idx -ge 0) {
  # insert before the closing of the last evidence entry: find the end of that object
  $end = $content.IndexOf('}', $idx)
  # back up to the closing brace of the record
  $insert = $content.Substring(0, $end + 1)
  $rest = $content.Substring($end + 1)
  $content = $insert + "," + [Environment]::NewLine + $evidence + $rest
} else { Write-Output 'EVIDENCE ANCHOR MISSING' }

Set-Content $path $content -Encoding UTF8 -NoNewline
Write-Output 'registry updated'