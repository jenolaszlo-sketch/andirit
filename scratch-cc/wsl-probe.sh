#!/usr/bin/env bash
set -u
for d in /usr/share/dotnet /usr/lib/dotnet /opt/dotnet /root/.dotnet /mnt/d/tools/dotnet /mnt/d/dotnet; do
  if [ -x "$d/dotnet" ]; then
    echo "FOUND: $d"
    "$d/dotnet" --list-sdks 2>/dev/null | tail -3
  fi
done
echo "--- look for net10 runtimes anywhere obvious ---"
ls -d /root/.dotnet*/ 2>/dev/null
ls /mnt/d/temp 2>/dev/null | head -10