#!/bin/sh
# Development only: pictures of the living map of a match (game/StoryLook.cs), from a tape of "SpeedTest -- film ... out=FILE" or a replay.
#   tools/story.sh FOLDER --tape=FILE [--story-at=3,8,turn,20] [--alone] [--eyes=0]
# SIZE=1600x900 for the size, LIMIT=SECONDS. It needs the same as tools/look.sh, and only a few seconds: there is no battle in it.
[ $# -ge 2 ] || { sed -n '2,4s/^# *//p' "$0"; exit 2; }
folder=$1 size=${SIZE:-1600x900}; shift
mkdir -p "$folder"; folder=$(cd "$folder" && pwd)
xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-120}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../game" --audio-driver Dummy --fixed-fps 60 \
    --rendering-method "${METHOD:-gl_compatibility}" --windowed --resolution "$size" -- "--saga=$folder" "$@" 2>&1 | grep --line-buffered -v -e '^Godot Engine' -e '^$' -e 'godot-cpu-note' -e 'BUG: Unref' -e '^ *\[' -e string_name
