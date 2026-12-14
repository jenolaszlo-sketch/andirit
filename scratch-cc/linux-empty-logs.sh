#!/usr/bin/env bash
set -u
export PATH="$PATH:/usr/lib/dotnet"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export ANDIRIT_MCP_McpServer__Repositories__0__Location=/root/andirit-tool-fixture
export ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId=repo:logs-1
OUT=$({ printf '%s\n%s\n' \
  '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"lg","version":"1.0"}}}' \
  '{"jsonrpc":"2.0","method":"notifications/initialized"}'; \
  sleep 20; \
  printf '%s\n' '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"search","arguments":{"query":"Greeter","repositoryId":"repo:logs-1"}}}'; \
  sleep 12; } | /root/andirit-tool-qual/andirit-mcp 2>/root/empty-run-stderr.log)
echo "$OUT" | grep '"id":2' | head -1 | head -c 400; echo
echo "=== stderr (indexing-related lines) ==="
grep -iE 'index|plugin|extract|refresh|publication|register|Greeter|csharp' /root/empty-run-stderr.log | head -40