#!/usr/bin/env bash
set -u
ROOT=/mnt/d/temp/ANDIRIT-MCP-HARDENING-02/ANDIRIT-MCP-PROD-01
export NUGET_PACKAGES="$ROOT/nupackages"
export DOTNET_CLI_HOME="$ROOT/scratch/dotnet-home-wsl"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
cd "$ROOT"
dotnet build src/Andirit.Mcp.Server/Andirit.Mcp.Server.csproj -c Release --nologo | tail -3
dotnet build scratch/McpProbe/McpProbe.csproj -c Release --nologo | tail -3
dotnet "$ROOT/scratch/McpProbe/bin/Release/net10.0/McpProbe.dll" \
  "$ROOT/src/Andirit.Mcp.Server/bin/Release/net10.0/Andirit.Mcp.Server.dll"
echo "probe exit: $?"
