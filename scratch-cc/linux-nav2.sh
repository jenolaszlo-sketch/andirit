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
  printf '%s\n' '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"navigate","arguments":{"from":"csharp:file:63a9d7473983eba25dab26457ccfc2fa2b5aaf2adcd3b1de03ceb4de9b3c675e","repositoryId":"repo:linux-tool","direction":"outbound","depth":3}}}'; \
  sleep 10; \
  printf '%s\n' '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"inspect","arguments":{"query":"Greeter","repositoryId":"repo:linux-tool"}}}'; \
  sleep 10; } | /root/andirit-tool-qual/andirit-mcp 2>/tmp/nav2-stderr.log)
echo "=== navigate from file node ==="
echo "$OUT" | grep '"id":2' | head -1 | head -c 1200; echo
echo "=== inspect ==="
echo "$OUT" | grep '"id":3' | head -1 | head -c 1200; echo