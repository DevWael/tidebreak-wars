#!/bin/bash
# The twelve moments by which the look of the battle is judged, always the same ones: docs/battle-look.md.
#   tools/twelve.sh FOLDER [NAME,NAME] [options of game/Graphics.cs, for example --quality=Low]
# The first time it plays the matches of tools/twelve.txt (three minutes) and keeps their tapes in TAPES, build/tapes without a word. A change of the rules
# makes other matches: then delete the tapes, and take the pictures from before anew too. At the end sheet.jpg has all of them. ROUGH=1 leaves out the smooth edges.
# SIDE=N programs draw at once, 2 without a word.
set -e
cd "$(dirname "$0")/.."
[ $# -ge 1 ] || { sed -n '2,7s/^# *//p' "$0"; exit 2; }
mkdir -p "$1" "${TAPES:=build/tapes}"; folder=$(realpath "$1"); export folder TAPES=$(realpath "$TAPES"); shift
which=; case "$1" in --*|'') ;; *) which=$1; shift ;; esac
list=$PWD/tools/twelve.txt; export list
grep '^match ' "$list" | while read -r _ name _; do [ -e "$TAPES/$name.tape" ] || echo "$name"; done > "$TAPES/missing"
if [ -s "$TAPES/missing" ]; then
    dotnet build -c Release src/SpeedTest 2>&1 | grep -E ' error ' && exit 1
    xargs -P3 -I{} sh -c 'words=$(grep "^match {} " "$list" | cut -d" " -f3-); eval "dotnet src/SpeedTest/bin/Release/net10.0/TidebreakWars.SpeedTest.dll film $words out=$TAPES/{}.tape moments" > "$TAPES/{}.txt"' < "$TAPES/missing"
fi
rm -f "$TAPES/missing"
[ -n "$ROUGH" ] && set -- --rough "$@"
more="$*"; export more
# One program for each match, so its moments follow each other.
grep -v -e '^#' -e '^match' -e '^$' "$list" | while read -r name of _; do case ",$which," in ,,|*,$name,*) echo "$of $name" ;; esac; done |
    awk '{ all[$1] = all[$1] (all[$1] == "" ? "" : ",") $2 } END { for (one in all) print all[one] }' | sort |
    xargs -P"${SIDE:-2}" -I{} sh -c 'xvfb-run -a -s "-screen 0 1600x900x24" timeout -k 5 "${LIMIT:-1200}" "$GODOT" --path game --audio-driver Dummy --fixed-fps 15 --rendering-method "${METHOD:-forward_plus}" --windowed --resolution 1600x900 -- "--twelve=$folder" "--moments=$list" "--tapes=$TAPES" "--which={}" $more 2>&1 | grep -E "triangles|ERROR|Exception|   at " | head -20'
python3 tools/twelve_sheet.py "$folder"
