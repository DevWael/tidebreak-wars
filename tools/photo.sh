#!/bin/sh
# Development only: photos out of a replay, taken with the photo mode of the game: tools/photo.sh REPLAY SHOTS FOLDER [WIDTHxHEIGHT] [options]
# SHOTS is a file with a line for each picture: see game/PhotoStrip.cs. A replay comes from src/SpeedTest: see docs/film.md.
set -e
cd "$(dirname "$0")/.."
replay=$(realpath "$1"); shots=$(realpath "$2"); mkdir -p "$3"; folder=$(realpath "$3"); size=${4:-1600x900}
shift 3; [ $# -gt 0 ] && shift
exec xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-900}" "${GODOT:?set GODOT to the path of the Godot program}" --path game --resolution "$size" --windowed --audio-driver Dummy --fixed-fps 15 \
    --rendering-method "${METHOD:-forward_plus}" -- "--photos=$folder" "--replay=$replay" "--shots=$shots" "$@"
