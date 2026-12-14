Set-Location D:\projects\Andirit
git add docs/evidence/ANDIRIT-MCP-CANONICAL-INTEGRATION-01/evidence-manifest.sha256
[IO.File]::WriteAllText('D:\projects\Andirit\scratch-cc\manifest-fix-msg.txt', (@'
docs(evidence): correct the integration manifest generation

The first generation of evidence-manifest.sha256 emitted one identical hash for
all 27 entries (a scripting fault in the generator, not a content change): the
hash expression evaluated once outside the per-file computation. The evidence
files were never modified. This commit replaces the manifest with a correct
regeneration over the identical content (27 files, 27 distinct hashes) and
records the correction in the manifest header rather than rewriting history.
'@).Replace("`r`n", "`n"))
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\manifest-fix-msg.txt 2>&1 | Select-Object -Last 1
git push origin main 2>&1 | Select-Object -Last 1
git rev-parse HEAD
git ls-remote origin refs/heads/main
git status --short