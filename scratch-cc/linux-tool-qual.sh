#!/usr/bin/env bash
# CC Phase F: Linux (WSL2) tool-distribution qualification.
# Installs the tool from the local feed into a disposable path and exercises
# the installed command as a conforming MCP client would.
set -u
export PATH="$PATH:/usr/lib/dotnet"
FEED=/mnt/d/projects/Andirit/scratch-cc/tool-feed
TOOLPATH=/root/andirit-tool-qual
FIXTURE=/root/andirit-tool-fixture
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export NUGET_PACKAGES=/root/andirit-tool-nupackages
export DOTNET_CLI_HOME=/root

pass=0; fail=0
check() { # name result detail
  if [ "$2" = "ok" ]; then echo "PASS $1 ${3:-}"; pass=$((pass+1)); else echo "FAIL $1 ${3:-}"; fail=$((fail+1)); fi
}

rm -rf "$TOOLPATH" "$FIXTURE" /tmp/andirit-tool-nupackages
mkdir -p "$FIXTURE"
# printf (not heredoc): the earlier heredoc+sed pipeline corrupted the class
# name to "Greete", which sent the first qualification run chasing a phantom
# extraction defect. Content is written byte-exactly here.
printf 'namespace Demo.Tool;\n\npublic sealed class Greeter\n{\n    public string Greet(string name) => "hello " + name;\n}\n' > "$FIXTURE/Greeter.cs"
grep -q "class Greeter" "$FIXTURE/Greeter.cs" || { echo "FIXTURE CORRUPT"; exit 1; }

# 1. install from the local feed (no source checkout)
install_out=$("$HOME/.dotnet/dotnet" tool install --tool-path "$TOOLPATH" --add-source "$FEED" --version 0.2.0-preview.9 Andirit.Mcp.Server 2>&1) \
  || install_out=$(/usr/lib/dotnet/dotnet tool install --tool-path "$TOOLPATH" --add-source "$FEED" --version 0.2.0-preview.9 Andirit.Mcp.Server 2>&1)
echo "$install_out" | tail -2
[ -x "$TOOLPATH/andirit-mcp" ]; check "command shim installed" "$([ -x "$TOOLPATH/andirit-mcp" ] && echo ok || echo no)"

# 2..5 protocol exercise through the shim
export ANDIRIT_MCP_McpServer__Repositories__0__Location="$FIXTURE"
export ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId=repo:linux-tool
# Keep stdin open while the host initializes and answers; the server exits on EOF.
OUT=$({ printf '%s\n%s\n%s\n%s\n' \
  '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"linux-qual","version":"1.0"}}}' \
  '{"jsonrpc":"2.0","method":"notifications/initialized"}' \
  '{"jsonrpc":"2.0","id":2,"method":"tools/list"}' \
  '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"status","arguments":{"repositoryId":"repo:linux-tool"}}}'; \
  sleep 20; } | "$TOOLPATH/andirit-mcp" 2>/tmp/andirit-tool-stderr.log)

echo "$OUT" | grep -q '"serverInfo"'; check "initialize ok (serverInfo present)" "$([ $? -eq 0 ] && echo ok || echo no)"
for t in explore impact navigate search inspect status refresh; do
  echo "$OUT" | grep -q "\"name\":\"$t\""; check "tools/list exposes $t" "$([ $? -eq 0 ] && echo ok || echo no)"
done
echo "$OUT" | grep -q 'repo:linux-tool'; check "status lists repository" "$([ $? -eq 0 ] && echo ok || echo no)"
echo "$OUT" | grep -q 'Current'; check "complete analysis certified Current" "$([ $? -eq 0 ] && echo ok || echo no)"

# 6. search finds the symbol (fresh process; block on refresh first so the
# startup re-index has completed)
OUT2=$({ printf '%s\n%s\n%s\n%s\n' \
  '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"linux-qual","version":"1.0"}}}' \
  '{"jsonrpc":"2.0","method":"notifications/initialized"}' \
  '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"refresh","arguments":{"repositoryId":"repo:linux-tool","mode":"incremental","waitForCompletion":true,"timeout":300}}}' \
  '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"search","arguments":{"query":"Greeter","repositoryId":"repo:linux-tool"}}}'; \
  sleep 25; } | "$TOOLPATH/andirit-mcp" 2>>/tmp/andirit-tool-stderr.log)
echo "$OUT2" | grep -q 'Demo.Tool.Greeter'; check "search finds Demo.Tool.Greeter" "$([ $? -eq 0 ] && echo ok || echo no)"

# stderr sanity
if grep -qiE 'unhandled|exception' /tmp/andirit-tool-stderr.log 2>/dev/null; then
  check "stderr free of unhandled exceptions" no "$(grep -iE 'unhandled|exception' /tmp/andirit-tool-stderr.log | head -2)"
else
  check "stderr free of unhandled exceptions" ok
fi

echo "LINUX TOOL QUAL: pass=$pass fail=$fail"
[ "$fail" -eq 0 ]