#!/bin/sh
# Two windows of the game play one match together on this machine, and each saves pictures of it.
#   tools/together.sh FOLDER [WIDTHxHEIGHT] [more options, see game/TogetherShow.cs]
# AT=400,2000 are the ticks of the pictures. METHOD=gl_compatibility is quicker and plainer.
[ $# -ge 1 ] || { sed -n '2,5s/^# *//p' "$0"; exit 2; }
folder=$1 size=${2:-960x540}
[ $# -gt 2 ] && shift 2 || shift $#
mkdir -p "$folder"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
one() {
    mkdir -p "$work/$1"; who=$1; name=$2; shift 2
    XDG_DATA_HOME="$work/$who" xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-280}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../game" --audio-driver Dummy \
        --rendering-method "${METHOD:-forward_plus}" --windowed --resolution "$size" -- --rough "--together=$name" "--shots=$folder" "--at=${AT:-400}" "$@" > "$folder/log-$who.txt" 2>&1
}
port=${PORT:-47911}
one host "host:$port" --name=Lina "$@" &
one join "join:127.0.0.1:$port" --name=Omar "$@" &
wait
grep -hE "TOGETHER|ERROR|WARN|Exception|   at " "$folder"/log-host.txt "$folder"/log-join.txt | sort | uniq -c | head -40
