#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
case "${1:-}" in
  import) target=Linux64; method=Import;;
  linux) target=Linux64; method=Build;;
  windows) target=Win64; method=Build;;
  macos) target=OSXUniversal; method=Build;;
  *) echo 'Usage: tools/demo.sh import|linux|windows|macos'; exit 2;;
esac
mkdir -p Library
flock Library/unwind.lock distrobox-host-exec distrobox enter Ubuntu -- /home/taggerkov/Unity/Hub/Editor/7000.0.0b1/Editor/Unity -batchmode -nographics -quit -projectPath "$PWD" -buildTarget "$target" -executeMethod Unwind.Editor.VespersBuild.$method -logFile "/tmp/unwind-$1.log"
