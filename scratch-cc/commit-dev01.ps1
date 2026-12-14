Set-Location D:\projects\Andirit
git add docs/languages/capability-registry.json
[IO.File]::WriteAllText('D:\projects\Andirit\scratch-cc\dev01-msg.txt', (@'
docs(registry): DEV-01 wording reconciled to the measured distribution state

The owner-authorized narrow correction: the mcp-query scope now states the
qualified local distribution as an unpublished .NET tool package (command
andirit-mcp, installed-payload qualification on Windows and Linux) and adds
the explicit non-claims - public NuGet distribution is not established and
production qualification is not established. Implementation availability,
operational demonstration, canonical integration, package qualification,
public distribution and production readiness are now each accurately
represented. Registry validate 0 errors, generate --check 0 drift,
controls 29/29.
'@).Replace("`r`n", "`n"))
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\dev01-msg.txt 2>&1 | Select-Object -Last 1
git push 2>&1 | Select-Object -Last 1
git rev-parse HEAD
git ls-remote origin refs/heads/commission/canonical-closure-01-01