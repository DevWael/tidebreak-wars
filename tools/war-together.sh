#!/bin/sh
# Two windows of the game play rounds of a war for the coast together on this machine, and each saves pictures.
#   tools/war-together.sh FOLDER [WIDTHxHEIGHT] [more options, see game/WarShow.cs]      PEOPLE=4 for more of them
[ $# -ge 1 ] || { sed -n '2,3s/^# *//p' "$0"; exit 2; }
folder=$1 size=${2:-1600x900}
[ $# -gt 2 ] && shift 2 || shift $#
mkdir -p "$folder"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
one() {
    who=$1; name=$2; country=$3; shift 3; mkdir -p "$work/$who"
    XDG_DATA_HOME="$work/$who" xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-280}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../game" --audio-driver Dummy \
        --rendering-method "${METHOD:-forward_plus}" --windowed --resolution "$size" -- --rough --unrehearsed "--war-show=$name" "--shots=$folder" "--name=$who" "--country=$country" "--people=${PEOPLE:-2}" "$@" > "$folder/log-$who.txt" 2>&1
}
port=${PORT:-47931}
one Nour "host:$port" egypt "$@" &
one Sami "join:127.0.0.1:$port" france "$@" &
[ "${PEOPLE:-2}" -gt 2 ] && one Lena "join:127.0.0.1:$port" germany "$@" &
[ "${PEOPLE:-2}" -gt 3 ] && one Mei "join:127.0.0.1:$port" china "$@" &
wait
grep -hE "WAR SHOW|ERROR|WARN|Exception|   at " "$folder"/log-*.txt | sort | uniq -c | head -60
