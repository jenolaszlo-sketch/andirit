#!/usr/bin/env bash
set -u
export PATH="$PATH:/usr/lib/dotnet"
export DOTNET_CLI_TELEMETRY_OPTOUT=1

mkdir -p /root/char-crlf /root/char-ts
printf 'namespace Demo.Tool;\r\n\r\npublic sealed class Greeter\r\n{\r\n    public string Greet(string name) => "hello " + name;\r\n}\r\n' > /root/char-crlf/Greeter.cs
printf 'export function greet(name: string): string { return `hello ${name}`; }\n' > /root/char-ts/greet.ts

run_probe() {
  local location="$1" repoid="$2" query="$3"
  export ANDIRIT_MCP_McpServer__Repositories__0__Location="$location"
  export ANDIRIT_MCP_McpServer__Repositories__0__RepositoryId="$repoid"
  OUT=$({ printf '%s\n%s\n' \
    '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"char","version":"1.0"}}}' \
    '{"jsonrpc":"2.0","method":"notifications/initialized"}'; \
    sleep 6; \
    printf '%s\n' "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/call\",\"params\":{\"name\":\"search\",\"arguments\":{\"query\":\"$query\",\"repositoryId\":\"$repoid\"}}}"; \
    sleep 14; } | /root/andirit-tool-qual/andirit-mcp 2>/dev/null)
  echo "$OUT" | grep '"id":2' | head -1
}

echo "=== A: CRLF C# fixture, search Greeter ==="
run_probe /root/char-crlf repo:char-crlf Greeter | head -c 800; echo
echo "=== B: TS fixture, search greet ==="
run_probe /root/char-ts repo:char-ts greet | head -c 800; echo