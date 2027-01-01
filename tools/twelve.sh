#!/bin/bash
# The twelve moments by which the look of the battle is judged, always the same ones: docs/battle-look.md.
#   tools/twelve.sh FOLDER [NAME,NAME] [options of game/Graphics.cs, for example --quality=Low]
# The first time it plays the matches of tools/twelve.txt (three minutes) and keeps their tapes in TAPES, build/tapes without a word. A change of the rules
# makes other matches: then delete the tapes, and take the pictures from before anew too. At the end sheet.jpg has all of them. ROUGH=1 leaves out the smooth edges.
# GAME=FOLDER draws another copy of the game, LIST=tools/clear.txt other moments. FPS=60 is for pictures in motion: --frames in game/Twelve.cs. SIDE=N programs draw at once, 2 without a word.
set -e
cd "$(dirname "$0")/.."
[ $# -ge 1 ] || { sed -n '2,7s/^# *//p' "$0"; exit 2; }
mkdir -p "$1" "${TAPES:=build/tapes}"; folder=$(realpath "$1"); export folder TAPES=$(realpath "$TAPES"); shift
which=; case "$1" in --*|'') ;; *) which=$1; shift ;; esac
list=$(realpath "${LIST:-tools/twelve.txt}"); export list
grep '^match ' "$list" | while read -r _ name _; do [ -e "$TAPES/$name.tape" ] || echo "$name"; done > "$TAPES/missing"
if [ -s "$TAPES/missing" ]; then
    dotnet build -c Release src/SpeedTest 2>&1 | grep -E ' error ' && exit 1
    xargs -P3 -I{} sh -c 'words=$(grep "^match {} " "$list" | cut -d" " -f3-); eval "dotnet src/SpeedTest/bin/Release/net10.0/TidebreakWars.SpeedTest.dll film $words out=$TAPES/{}.tape moments" > "$TAPES/{}.txt"' < "$TAPES/missing"
fi
rm -f "$TAPES/missing"
[ -n "$ROUGH" ] && set -- --rough "$@"
more="$*"; export more
# One program for each moment: with a second match in it one takes more than 6 GB without a graphics card.
grep -v -e '^#' -e '^match' -e '^$' "$list" | while read -r name _; do case ",$which," in ,,|*,$name,*) echo "$name" ;; esac; done |
    xargs -P"${SIDE:-2}" -I{} sh -c 'xvfb-run -a -s "-screen 0 1600x900x24" timeout -k 5 "${LIMIT:-1200}" "$GODOT" --path "${GAME:-game}" --audio-driver Dummy --fixed-fps "${FPS:-15}" --rendering-method "${METHOD:-forward_plus}" --windowed --resolution 1600x900 -- "--twelve=$folder" "--moments=$list" "--tapes=$TAPES" "--which={}" $more 2>&1 | grep -E "triangles|small picture|Exception: |SHADER ERROR|error CS"'
python3 tools/twelve_sheet.py "$folder"
