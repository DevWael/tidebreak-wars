#!/bin/sh
# Development only: pictures from under water. See game/UnderLook.cs.
#   tools/under.sh FOLDER "TICK,X,Y,Z,YAW,PITCH,LENS,NAME;..." [WIDTHxHEIGHT] [more options]
# It needs the same programs as tools/look.sh.
[ $# -ge 2 ] || { sed -n '2,4s/^# *//p' "$0"; exit 2; }
folder=$1 views=$2 size=${3:-1280x720}
[ $# -gt 3 ] && shift 3 || shift $#
mkdir -p "$folder"
exec xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-300}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../game" --audio-driver Dummy --fixed-fps "${FPS:-15}" \
    --rendering-method "${METHOD:-forward_plus}" --windowed --resolution "$size" -- "--under=$folder" "--at=$views" ${ROUGH---rough} "$@"
