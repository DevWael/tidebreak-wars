#!/bin/sh
# Development only: pictures of the armoury. See game/ArmouryLook.cs.
#   tools/armoury.sh FOLDER "STEP;STEP;..." [WIDTHxHEIGHT] [more options]
# Take a picture before the first long wait: the engine can hang for good when nothing was drawn yet (seen on a machine without a graphics card).
# It needs the same programs as tools/look.sh.
[ $# -ge 2 ] || { sed -n '2,5s/^# *//p' "$0"; exit 2; }
folder=$1 views=$2 size=${3:-1600x900}
[ $# -gt 3 ] && shift 3 || shift $#
mkdir -p "$folder"
exec xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-400}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../game" --audio-driver Dummy --fixed-fps "${FPS:-15}" \
    --rendering-method "${METHOD:-forward_plus}" --windowed --resolution "$size" -- "--armoury=$folder" "--at=$views" ${ROUGH---rough} "$@"
