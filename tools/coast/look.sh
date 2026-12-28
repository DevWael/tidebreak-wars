#!/bin/sh
# Development only: pictures of the coast of the conquest.
#   tools/coast/look.sh FOLDER ["NAME,HOUR[,REGION[,SEED]];..."] [WIDTHxHEIGHT] [more options]      HOUR is 0 by day to 1 at night
folder=$1 at=${2:-"day,0;dusk,0.42;night,1"} size=${3:-1600x900}
[ $# -gt 3 ] && shift 3 || shift $#
mkdir -p "$folder"
exec xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-200}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../../game" --audio-driver Dummy --fixed-fps 15 \
    --rendering-method "${METHOD:-forward_plus}" --windowed --resolution "$size" -- --rough "--coast=$folder" "--coast-at=$at" "$@"
