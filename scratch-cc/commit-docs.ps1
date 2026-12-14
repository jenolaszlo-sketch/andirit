Set-Location D:\projects\Andirit
$head = git rev-parse HEAD
Write-Output "committing on top of canonical head: $head"
if ($head -ne 'fbd9e0676ae3b08fbed6c2b43d513c0d84b38614') { Write-Output 'UNEXPECTED HEAD - ABORT'; exit 1 }
git add AGENTS.md docs/mcp-operational-guide.md
[IO.File]::WriteAllText('D:\projects\Andirit\scratch-cc\docs-msg.txt', (@'
docs(mcp): document the qualified unpublished tool-package route

Phase I narrow documentation reconciliation: the operational guide and the
repository agent guidance now present the canonical dotnet-tool route
(Andirit.Mcp.Server -> andirit-mcp, qualified on Windows x64 and Linux WSL2,
unpublished) alongside the repository-local build-output route, and state
plainly that public distribution, releases and tagging are not established.
LIMITATIONS unchanged: incomplete analysis stays Stale (P-CC01 Option A),
repositoryId must be supplied explicitly, indexedFiles stays null.

Commission: ANDIRIT-MCP-CANONICAL-INTEGRATION-01 (D-CI21).
'@).Replace("`r`n", "`n"))
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\docs-msg.txt 2>&1 | Select-Object -Last 1
git push origin main 2>&1 | Select-Object -Last 1
git rev-parse HEAD
git ls-remote origin refs/heads/main