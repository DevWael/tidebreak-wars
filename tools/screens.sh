#!/bin/sh
# Development only: saves a picture of every menu and of the battle screen in its important moments, to compare two looks.
#   tools/screens.sh FOLDER [WIDTHxHEIGHT]
# Its parts run side by side. PARTS="start,help army" runs only these. It needs the same as tools/look.sh.
[ $# -ge 1 ] || { sed -n '2,4s/^# *//p' "$0"; exit 2; }
folder=$1 size=${2:-1920x1080}
mkdir -p "$folder"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
n=0
for part in ${PARTS:-home,start,help,keys,credits,record,record-empty,record-delete,graphics,video,sound,controls,loading,strike,place base,structures,unit,army fleet,pause,options,victory,defeat,victory-best}; do
    n=$((n + 1)); mkdir -p "$work/$n"
    XDG_DATA_HOME="$work/$n" xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-280}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../game" --audio-driver Dummy --fixed-fps 15 \
        --rendering-method "${METHOD:-forward_plus}" --windowed --resolution "$size" -- --rough "--screens=$folder" "--only=$part" > "$folder/log-$n.txt" 2>&1 &
done
wait
grep -hE "ERROR|Exception|   at " "$folder"/log-*.txt | sort | uniq -c | head -20
grep -h " s " "$folder"/log-*.txt
