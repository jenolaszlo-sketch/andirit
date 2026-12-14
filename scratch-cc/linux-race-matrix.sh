#!/usr/bin/env bash
set -u
export PATH="$PATH:/usr/lib/dotnet"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
probe() {
  local location="$1" repoid="$2" wait_secs="$3" tag="$4"
  export ANDIRIT_MCP_McpServer__Repositories__0__Location="$location"
  export ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId="$repoid"
  OUT=$({ printf '%s\n%s\n' \
    '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"m","version":"1.0"}}}' \
    '{"jsonrpc":"2.0","method":"notifications/initialized"}'; \
    sleep "$wait_secs"; \
    printf '%s\n' "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/call\",\"params\":{\"name\":\"search\",\"arguments\":{\"query\":\"Greeter\",\"repositoryId\":\"$repoid\"}}}"; \
    sleep 12; } | /root/andirit-tool-qual/andirit-mcp 2>/dev/null)
  local kinds
  kinds=$(echo "$OUT" | grep '"id":2' | head -1 | grep -o 'csharp:symbol' | head -1)
  if [ -n "$kinds" ]; then echo "$tag => SYMBOLS"; else echo "$tag => EMPTY(file-only)"; fi
}
probe /root/andirit-tool-fixture repo:linux-tool 25 "1) orig-dir + repo:linux-tool + wait25"
probe /root/andirit-tool-fixture repo:linux-tool 25 "2) orig-dir + repo:linux-tool + wait25 (retry)"
probe /root/char-crlf          repo:linux-tool 25 "3) char-dir  + repo:linux-tool + wait25"
probe /root/andirit-tool-fixture repo:race-a     25 "4) orig-dir + repo:race-a + wait25"
probe /root/andirit-tool-fixture repo:race-b      6 "5) orig-dir + repo:race-b + wait6"
probe /root/andirit-tool-fixture repo:race-c      6 "6) orig-dir + repo:race-c + wait6"