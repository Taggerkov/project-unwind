#!/bin/sh
# Compile one assembly outside the editor: tools/check.sh Sim | Content | Audio | Tests/Sim | ...
# Prints the compiler's errors and warnings. One build at a time (shared lock with tools/test.sh).
set -e
root=$(cd "$(dirname "$0")/.." && pwd)
dir=$1
proj=$(ls "$root/Assets/Unwind/$dir"/*.gen.csproj 2>/dev/null | head -1)
[ -n "$proj" ] || { echo "no generated project in Assets/Unwind/$dir"; exit 2; }
dotnet=/home/taggerkov/Unity/Hub/Editor/7000.0.0b1/Editor/Data/DotNetSdk/dotnet
out=/tmp/unwind-check/$(echo "$dir" | tr / _)
exec flock "$root/Library/unwind.lock" distrobox-host-exec distrobox enter Ubuntu -- sh -c \
  "cd '$root' && DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 '$dotnet' build '$proj' -o '$out' --no-restore -v q 2>&1 | grep -E 'error|warning CS|Build succeeded|Error\(s\)' | sort -u | head -80"
