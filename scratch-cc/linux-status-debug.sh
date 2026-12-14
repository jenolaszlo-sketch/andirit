#!/usr/bin/env bash
set -u
export PATH="$PATH:/usr/lib/dotnet"
export ANDIRIT_MCP_McpServer__Repositories__0__Location=/root/andirit-tool-fixture
export ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId=repo:linux-tool
export DOTNET_CLI_TELEMETRY_OPTOUT=1
ls -la /root/andirit-tool-fixture/
{ printf '%s\n%s\n%s\n' \
  '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"dbg","version":"1.0"}}}' \
  '{"jsonrpc":"2.0","method":"notifications/initialized"}' \
  '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"status","arguments":{}}}'; \
  sleep 15; } | /root/andirit-tool-qual/andirit-mcp 2>/tmp/dbg-stderr.log | tail -1