#!/bin/sh
# Development only: saves a picture of every menu and of the battle screen in its important moments, to compare two looks.
#   tools/screens.sh FOLDER [WIDTHxHEIGHT] [more options]
# Its parts run side by side. PARTS="start,help army" runs only these. It needs the same as tools/look.sh.
# In front of the command: ROUGH= for smooth edges (slower). Options: --mac (the names of the keys on a Mac), --set=InterfaceSize:4 (the largest text).
# Not in the usual list, because it takes 5 minutes: LIMIT=600 PARTS=victory-medals, results with 1 to 24 new medals.
[ $# -ge 1 ] || { sed -n '2,6s/^# *//p' "$0"; exit 2; }
folder=$1 size=${2:-1920x1080}
[ $# -gt 2 ] && shift 2 || shift $#
mkdir -p "$folder"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
n=0
for part in ${PARTS:-home,start,help,keys,credits,record,record-empty,record-delete,medals,medals-empty,medals-all,medal-art,graphics,video,sound,controls,loading,loading-teams,loading-eight,strike,place,rebuild saves,saves-other,saves-damaged,saves-delete,saves-empty,home-continue,match-keys base,structures,unit,commander,army fleet,pause,saves-name,options,victory,defeat,victory-best}; do
    n=$((n + 1)); mkdir -p "$work/$n"
    XDG_DATA_HOME="$work/$n" xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-280}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../game" --audio-driver Dummy --fixed-fps 15 \
        --rendering-method "${METHOD:-forward_plus}" --windowed --resolution "$size" -- ${ROUGH---rough} "--screens=$folder" "--only=$part" "$@" > "$folder/log-$n.txt" 2>&1 &
done
wait
grep -hE "ERROR|Exception|   at " "$folder"/log-*.txt | sort | uniq -c | head -20
grep -h " s " "$folder"/log-*.txt
