#!/usr/bin/env bash
set -u
export PATH="$PATH:/usr/lib/dotnet"
export ANDIRIT_MCP_McpServer__Repositories__0__Location=/root/andirit-tool-fixture
export ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId=repo:linux-tool
export DOTNET_CLI_TELEMETRY_OPTOUT=1
OUT=$({ printf '%s\n%s\n' \
  '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"dbg","version":"1.0"}}}' \
  '{"jsonrpc":"2.0","method":"notifications/initialized"}'; \
  sleep 6; \
  printf '%s\n' '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"refresh","arguments":{"repositoryId":"repo:linux-tool","mode":"incremental","waitForCompletion":true,"timeout":300}}}'; \
  sleep 15; \
  printf '%s\n' '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"navigate","arguments":{"qualifiedName":"Demo.Tool.Greeter","repositoryId":"repo:linux-tool","direction":"outbound","depth":2}}}'; \
  sleep 10; } | /root/andirit-tool-qual/andirit-mcp 2>/tmp/nav-stderr.log)
echo "=== refresh (id 2) ==="
echo "$OUT" | grep '"id":2' | head -1
echo "=== navigate (id 3) ==="
echo "$OUT" | grep '"id":3' | head -1
echo "=== stderr warnings ==="
grep -iE 'warn|fail' /tmp/nav-stderr.log | head -6