Set-Location D:\projects\Andirit
git add docs/languages/capability-registry.json docs/languages/README.md docs/languages/csharp.md docs/languages/typescript.md docs/languages/javascript.md docs/languages/elixir.md docs/languages/verse.md README.md
$msg = @'
docs(registry): Andirit ships an MCP surface in canonical source

The registry asserted "Andirit ships no MCP surface in this release" while
main carries src/Andirit.Mcp.*. Corrected to state the measured position:
implemented and canonically integrated, executably qualified (fixture-verified
over the in-repository suites), locally distributable, not publicly published.
Derived documentation regenerated with the canonical tooling (validate 0
errors, generate --check 0 drift, controls 29/29).
'@
$msg | Out-File scratch-cc\reg-msg.txt -Encoding utf8
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\reg-msg.txt 2>&1 | Select-Object -Last 1
git rev-parse HEAD