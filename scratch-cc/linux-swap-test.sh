#!/usr/bin/env bash
set -u
export PATH="$PATH:/usr/lib/dotnet"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
run_search() {
  local location="$1" repoid="$2" query="$3"
  export ANDIRIT_MCP_McpServer__Repositories__0__Location="$location"
  export ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId="$repoid"
  OUT=$({ printf '%s\n%s\n' \
    '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"swp","version":"1.0"}}}' \
    '{"jsonrpc":"2.0","method":"notifications/initialized"}'; \
    sleep 6; \
    printf '%s\n' "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/call\",\"params\":{\"name\":\"search\",\"arguments\":{\"query\":\"$query\",\"repositoryId\":\"$repoid\"}}}"; \
    sleep 14; } | /root/andirit-tool-qual/andirit-mcp 2>/dev/null)
  echo "$OUT" | grep '"id":2' | head -1 | grep -o 'csharp:[a-z]*:[a-f0-9]\{8\}\|csharp:file' | sort -u | tr '\n' ' '
  echo
}
# 1. LF content in the directory that previously yielded symbols with CRLF (same repo id shape)
printf 'namespace Demo.Tool;\n\npublic sealed class Greeter\n{\n    public string Greet(string name) => "hello " + name;\n}\n' > /root/char-crlf/Greeter.cs
echo "A2 (LF in char-crlf dir):"
run_search /root/char-crlf repo:char-crlf2 Greeter
# 2. CRLF content back
cp /root/crlf-backup.cs /root/char-crlf/Greeter.cs
echo "A3 (CRLF again, fresh repo id):"
run_search /root/char-crlf repo:char-crlf3 Greeter
# 3. CRLF content in the ORIGINAL failing directory (new repo id)
cp /root/crlf-backup.cs /root/andirit-tool-fixture/Greeter.cs
echo "A4 (CRLF in original dir, fresh repo id):"
run_search /root/andirit-tool-fixture repo:orig-crlf Greeter