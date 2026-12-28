#!/bin/sh
# Development only: somebody at the screen, from outside: see game/Visitor.cs. It runs until the line "end" is in FOLDER/orders.txt.
#   tools/visit.sh FOLDER [WIDTHxHEIGHT] [more options]
# The user folder is FOLDER/user: a new, empty one is a new player. METHOD=forward_plus for the picture of a Mac.
[ $# -ge 1 ] || { sed -n '2,4s/^# *//p' "$0"; exit 2; }
mkdir -p "$1/user"
folder=$(cd "$1" && pwd) size=${2:-1600x900}
[ $# -gt 2 ] && shift 2 || shift $#
touch "$folder/orders.txt"
XDG_DATA_HOME="$folder/user" exec xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-7000}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../game" --audio-driver Dummy --fixed-fps 20 \
    --rendering-method "${METHOD:-gl_compatibility}" --windowed --resolution "$size" -- "--visit=$folder" "$@" > "$folder/program.txt" 2>&1
