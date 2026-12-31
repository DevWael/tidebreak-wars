#!/bin/sh
# Development only: pictures of the sea, always the same places and moments, to lay two versions side by side. See game/SeaLook.cs.
#   tools/sea.sh FOLDER "SECOND,X,Z,ZOOM,NAME[,TURN[,storm|held|eye8]];..." [WIDTHxHEIGHT] [more options]
# More options: --map="Coral Isles", --night, --dusk, --ships="TYPE,X,Z,TO X,TO Z;...", --quality=High, --set=Water:0, --serve (stays, and shows a changed shader within seconds).
# Second 0 is low water, 150 to 240 rising, 240 to 390 high, 390 to 480 falling; after 480 the light of the morning is gone. It needs the same programs as tools/look.sh.
[ $# -ge 2 ] || { sed -n '2,5s/^# *//p' "$0"; exit 2; }
folder=$1 views=$2 size=${3:-960x540}
[ $# -gt 3 ] && shift 3 || shift $#
mkdir -p "$folder"
[ -n "$SMOOTH" ] || set -- --rough "$@"
exec xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-300}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../game" --audio-driver Dummy --fixed-fps 20 \
    --rendering-method "${METHOD:-forward_plus}" --windowed --resolution "$size" -- "--sea-look=$folder" "--at=$views" "$@"
