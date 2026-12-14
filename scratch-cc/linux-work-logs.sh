#!/usr/bin/env bash
set -u
export PATH="$PATH:/usr/lib/dotnet"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export ANDIRIT_MCP_McpServer__Repositories__0__Location=/root/char-crlf
export ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId=repo:logs-2
OUT=$({ printf '%s\n%s\n' \
  '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"lg","version":"1.0"}}}' \
  '{"jsonrpc":"2.0","method":"notifications/initialized"}'; \
  sleep 20; \
  printf '%s\n' '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"search","arguments":{"query":"Greeter","repositoryId":"repo:logs-2"}}}'; \
  sleep 12; } | /root/andirit-tool-qual/andirit-mcp 2>/root/work-run-stderr.log)
echo "$OUT" | grep '"id":2' | head -1 | grep -o 'csharp:symbol' | head -1
echo "=== stderr: registration/index lines ==="
grep -iE 'register|index|plugin|extract|publication|freshness' /root/work-run-stderr.log | head -30