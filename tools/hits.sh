#!/bin/bash
# Development only: how units look when they are hit and lost, in a fixed row of scenes (docs/hits-units.md, game/HitsRow.cs).
#   tools/hits.sh FOLDER [SCENE,SCENE] [more options]     eight pictures of each, and FOLDER/SCENE.jpg with all of them. SIDE=N draw at once, SIZE=1280x720, CROP=0.6 of the middle
set -e
cd "$(dirname "$0")/.."
[ $# -ge 1 ] || { sed -n '2,3s/^# *//p' "$0"; exit 2; }
mkdir -p "$1"; folder=$(realpath "$1"); export folder; shift
which=state,state-near,hit,hit-near,lost,lost-near,lost-night,ships,ships-near,air,air-near,men,giant,battle,battle-night
case "$1" in --*|'') ;; *) which=$1; shift ;; esac
more="$*"; size=${SIZE:-1600x900}; export more size
one() {
    scene=$1; to=$folder/$scene; rm -rf "$to"; mkdir -p "$to"
    eval "xvfb-run -a -s '-screen 0 ${size}x24' timeout -k 5 ${LIMIT:-600} '$GODOT' --path game --audio-driver Dummy --fixed-fps 15 --rendering-method forward_plus --windowed --resolution $size -- '--hits=$to' --scene=$scene --rough $more" > "$to/log.txt" 2>&1 || true
    grep -E "done,|xception|SHADER ERROR|no open|   at Tide" "$to/log.txt" | head -5
    python3 tools/hits_sheet.py "$folder/$scene.jpg" "$to" "${CROP:-0.62}"
}
export -f one
echo "$which" | tr , '\n' | xargs -P"${SIDE:-2}" -I{} bash -c 'one {}'
