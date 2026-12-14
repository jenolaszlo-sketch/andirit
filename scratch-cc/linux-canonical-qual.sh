#!/usr/bin/env bash
# Phase G: Linux (WSL2 Ubuntu) installed-tool qualification of the canonical package.
# Charter 11.3: fixture-integrity preflight; isolated install; persistent paths.
set -u
export PATH="$PATH:/usr/lib/dotnet"
FEED=/mnt/d/projects/Andirit/scratch-cc/canonical-feed
TOOLPATH=/root/canonical-tool-qual
FIXTURE=/root/canonical-fixture
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export NUGET_PACKAGES=/root/canonical-nupackages
export DOTNET_CLI_HOME=/root

pass=0; fail=0
check() { if [ "$2" = "ok" ]; then echo "PASS $1 ${3:-}"; pass=$((pass+1)); else echo "FAIL $1 ${3:-}"; fail=$((fail+1)); fi; }

rm -rf "$TOOLPATH" "$FIXTURE" /root/canonical-nupackages
mkdir -p "$FIXTURE"
# byte-exact fixture + preflight (the predecessor's corrupted-fixture lesson)
printf 'namespace Demo.Tool;\n\npublic sealed class Greeter\n{\n    public string Greet(string name) => "hello " + name;\n}\n' > "$FIXTURE/Greeter.cs"
grep -q 'public sealed class Greeter' "$FIXTURE/Greeter.cs" && [ "$(wc -c < "$FIXTURE/Greeter.cs")" -eq 111 ]; check "fixture-integrity preflight" "$([ $? -eq 0 ] && echo ok || echo no)"

install_out=$(/usr/lib/dotnet/dotnet tool install --tool-path "$TOOLPATH" --add-source "$FEED" --version 0.2.0-preview.9 Andirit.Mcp.Server 2>&1)
echo "$install_out" | tail -1
[ -x "$TOOLPATH/andirit-mcp" ]; check "command shim installed" "$([ -x "$TOOLPATH/andirit-mcp" ] && echo ok || echo no)"

export ANDIRIT_MCP_McpServer__Repositories__0__Location="$FIXTURE"
export ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId=repo:linux-canonical
OUT=$({ printf '%s\n%s\n%s\n%s\n' \
  '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"linux-canonical","version":"1.0"}}}' \
  '{"jsonrpc":"2.0","method":"notifications/initialized"}' \
  '{"jsonrpc":"2.0","id":2,"method":"tools/list"}' \
  '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"status","arguments":{"repositoryId":"repo:linux-canonical"}}}'; \
  sleep 20; } | "$TOOLPATH/andirit-mcp" 2>/root/canonical-linux-stderr.log)
echo "$OUT" | grep -q 'serverInfo'; check "initialize ok" "$([ $? -eq 0 ] && echo ok || echo no)"
for t in explore impact navigate search inspect status refresh; do
  echo "$OUT" | grep -q "\"name\":\"$t\""; check "tools/list exposes $t" "$([ $? -eq 0 ] && echo ok || echo no)"
done
echo "$OUT" | grep -q 'repo:linux-canonical'; check "status lists repository" "$([ $? -eq 0 ] && echo ok || echo no)"
echo "$OUT" | grep -q 'Current'; check "complete analysis certified Current" "$([ $? -eq 0 ] && echo ok || echo no)"

OUT2=$({ printf '%s\n%s\n%s\n%s\n' \
  '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"linux-canonical","version":"1.0"}}}' \
  '{"jsonrpc":"2.0","method":"notifications/initialized"}' \
  '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"refresh","arguments":{"repositoryId":"repo:linux-canonical","mode":"incremental","waitForCompletion":true,"timeout":300}}}' \
  '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"search","arguments":{"query":"Greeter","repositoryId":"repo:linux-canonical"}}}'; \
  sleep 25; } | "$TOOLPATH/andirit-mcp" 2>>/root/canonical-linux-stderr.log)
echo "$OUT2" | grep -q 'Demo.Tool.Greeter'; check "search finds Demo.Tool.Greeter" "$([ $? -eq 0 ] && echo ok || echo no)"

if grep -qiE 'unhandled|exception' /root/canonical-linux-stderr.log 2>/dev/null; then
  check "stderr free of unhandled exceptions" no
else
  check "stderr free of unhandled exceptions" ok
fi
echo "LINUX CANONICAL QUAL: pass=$pass fail=$fail"
[ "$fail" -eq 0 ]