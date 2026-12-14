Set-Location D:\projects\Andirit
git add src/Andirit/CodeFreshness.cs src/Andirit/CodeIndexingLifecycle.cs src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj tests/Andirit.Refresh.Tests/FreshnessAnalysisCompletenessWitnesses.cs tests/Andirit.Mcp.Integration.Tests/HostConfigurationWitnesses.cs docs/languages/capability-registry.json
[IO.File]::WriteAllText('D:\projects\Andirit\scratch-cc\style-msg.txt', (@'
style: satisfy the hosted style analyzers on the candidate files

FINALNEWLINE on CodeFreshness.cs and the csproj, CHARACTERS (non-ASCII,
including mojibake from an intermediate editing pipeline) on the witnesses
and two touched files, and the BOM the editing pipeline introduced into
capability-registry.json. No behavioral change: registry validate 0 errors,
generate --check 0 drift, Refresh witnesses 10/10, integration witnesses
17/17 after the repair.
'@).Replace("`r`n", "`n"))
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\style-msg.txt 2>&1 | Select-Object -Last 1
git push 2>&1 | Select-Object -Last 2
git ls-remote origin refs/heads/commission/canonical-closure-01-01
git rev-parse HEAD