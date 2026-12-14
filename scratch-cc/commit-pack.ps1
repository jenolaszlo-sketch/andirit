Set-Location D:\projects\Andirit
git add src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj
[IO.File]::WriteAllText('D:\projects\Andirit\scratch-cc\pack-msg.txt', (@'
pack(server): ship Andirit.Mcp.Server as a dotnet tool (andirit-mcp)

PackAsTool + ToolCommandName=andirit-mcp makes the server installable
without a source checkout:

  dotnet tool install --global Andirit.Mcp.Server
  andirit-mcp

Qualified on the candidate commit (2026-12-12/13):
- Windows: package Andirit.Mcp.Server.0.2.0-preview.9.nupkg
  (SHA256 1EDB5C9459F63736347339328506EA41E62490DE09147F534639D5FDB1067BCB),
  DotnetTool package type, command "andirit-mcp" in DotnetToolSettings.xml;
  isolated tool-path install; full clean-room probe (initialize, tools/list
  all seven tools, status, explore, refresh, search, stdout purity, stdin-EOF
  shutdown) ALL PASS against the installed payload; shim handshake returns
  serverInfo.name "andirit-mcp".
- Linux (WSL2 Ubuntu 26.04, SDK 10.0.114): 13/13 checks - install from the
  local feed, shim, initialize, tools/list, status, complete-analysis
  freshness Current, symbol search, clean stderr.
'@).Replace("`r`n", "`n"))
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit -F scratch-cc\pack-msg.txt 2>&1 | Select-Object -Last 1
git log --oneline -5
git status --short