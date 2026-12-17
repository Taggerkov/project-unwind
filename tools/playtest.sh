#!/bin/sh
# Run PlayMode tests (the whole game, Assets/Scenes/Game.unity) in the Unity editor (batch mode): tools/playtest.sh [name filter]
# Takes a few minutes. One editor at a time (shared lock with tools/check.sh).
root=$(cd "$(dirname "$0")/.." && pwd)
filter=${1:-Unwind.Tests}
tag=$(echo "$filter" | tr -c 'A-Za-z0-9\n' _)
log=/tmp/unwind-check/playtest.$tag.log
xml=/tmp/unwind-check/playtest.$tag.xml
mkdir -p /tmp/unwind-check; rm -f "$xml"
flock "$root/Library/unwind.lock" distrobox-host-exec distrobox enter Ubuntu -- \
  /home/taggerkov/Unity/Hub/Editor/7000.0.0b1/Editor/Unity -batchmode -nographics -logFile "$log" \
  -projectPath "$root" -runTests -testPlatform PlayMode -testFilter "$filter" -testResults "$xml"
if [ ! -f "$xml" ]; then echo "no results; compile errors:"; grep "error CS" "$log" | sort -u | head -40; exit 1; fi
python3 - "$xml" <<'PY'
import sys, xml.etree.ElementTree as ET
root = ET.parse(sys.argv[1]).getroot()
print("total", root.get("total"), "passed", root.get("passed"), "failed", root.get("failed"))
for case in root.iter("test-case"):
    if case.get("result") != "Passed":
        msg = case.find("failure/message")
        print("FAIL", case.get("fullname"), "::", (msg.text or "").strip()[:600] if msg is not None else "")
PY
