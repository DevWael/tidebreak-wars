#!/bin/sh
# Development only: puts chosen units on the map, lets them fight and saves pictures. See game/Stage.cs.
#   tools/stage.sh FOLDER "TYPE,PLAYER,X,Z[,COUNT[,HEALTH%[,LEVEL[,FACE]]]];..." "SECONDS,X,Z,ZOOM,NAME[,TURN];..." [WIDTHxHEIGHT] [more options]
# It needs the same programs as tools/look.sh. METHOD=gl_compatibility is quicker and paler.
[ $# -ge 3 ] || { sed -n '2,4s/^# *//p' "$0"; exit 2; }
folder=$1 units=$2 views=$3 size=${4:-960x540}
[ $# -gt 4 ] && shift 4 || shift $#
mkdir -p "$folder"
exec xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-300}" "${GODOT:?set GODOT to the path of the Godot program}" --path "${GAME:-$(dirname "$0")/../game}" --audio-driver Dummy --fixed-fps "${FPS:-15}" \
    --rendering-method "${METHOD:-forward_plus}" --windowed --resolution "$size" -- "--stage=$folder" "--units=$units" "--at=$views" ${ROUGH---rough} "$@"
