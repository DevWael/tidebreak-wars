#!/bin/sh
# Everything that has to pass before a branch goes into main: the build, the documents, the rules, all parts of the self-test,
# the sound of a large battle, and the graphics budget. Do not build or take pictures meanwhile.
#   tools/test_all.sh [FOLDER] [--pictures]      FOLDER keeps the full reports, and the pictures of the parts that failed; --pictures keeps all, 4 GB. AT_ONCE=3 runs less side by side
here=$(cd "$(dirname "$0")/.." && pwd)
out=${1:-$(mktemp -d)}
mkdir -p "$out"
failed=0
say() { if [ "$1" = 0 ]; then echo "PASS $2"; else echo "FAIL $2"; failed=1; fi; }
# What goes into the export for each computer. Before the build: both use the same folders for what lies between.
"$here/tools/publish_check.sh" > "$out/publish.txt" 2>&1; say $? publish
[ $failed = 0 ] || { grep FAIL -A5 "$out/publish.txt"; exit 1; }
# As players get it: a quarter less work for the self-test. Without --no-incremental the option changes nothing that is built already.
dotnet build "$here/game/TidebreakWars.csproj" --no-incremental -p:Optimize=true > "$out/build.txt" 2>&1; say $? build
[ $failed = 0 ] || { grep " error " "$out/build.txt" | sort -u | head; exit 1; }
"$here/tools/fresh_shaders.sh"
timeout 900 "${GODOT:?set GODOT to the path of the Godot program}" --headless --path "$here/game" --import > "$out/import.txt" 2>&1; say $? import
python3 "$here/tools/check.py" > "$out/check.txt" 2>&1; say $? documents
# The moments in which everything once stood still for a while. Alone, because it measures milliseconds.
dotnet run -c Release --project "$here/src/SpeedTest" -- peaks > "$out/peaks.txt" 2>&1; result=$?; say $result peaks
[ $result = 0 ] || grep -E "FAIL|error|Exception" "$out/peaks.txt" | head
# The rules, each part of the self-test, the sound of a large battle and the graphics budget, side by side.
"$here/tools/parts.py" "$out" $2 || exit 1
[ $failed = 0 ] || { echo "NOT READY: reports in $out"; exit 1; }
echo "ALL PASS"
