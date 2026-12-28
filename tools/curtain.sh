#!/bin/sh
# Development only: pictures of the first and the last minute of a match (game/Curtain.cs), put on one sheet.
#   tools/curtain.sh FOLDER --start-at=0.6,2.4,4.2,6.4,8.6,end --teams=1v1 --map="Storm Coast" --countries=france,russia [--day=Dusk] [--brief]
# SIZE=1600x900 for larger ones, LIMIT=SECONDS. It needs the same as tools/look.sh.
[ $# -ge 2 ] || { sed -n '2,5s/^# *//p' "$0"; exit 2; }
folder=$1 size=${SIZE:-960x540}; shift
mkdir -p "$folder"; folder=$(cd "$folder" && pwd)
xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-280}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../game" --audio-driver Dummy --fixed-fps 20 \
    --rendering-method "${METHOD:-forward_plus}" --windowed --resolution "$size" -- "--curtain=$folder" "$@" 2>&1 | grep --line-buffered -v -e '^Godot Engine' -e '^Vulkan' -e '^$' -e 'godot-cpu-note' -e 'BUG: Unref' -e '^ *\[' -e string_name | head -60
