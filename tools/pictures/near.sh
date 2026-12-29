#!/bin/sh
# Development only: proves that nobody sees what src/Pictures does. Every model from 3.2 m, as near as the wheel goes in the photo mode, with the pictures of two folders.
#   tools/pictures/near.sh FOLDER OTHER_GAME_FOLDER [PART_OF_A_NAME]
# OTHER_GAME_FOLDER is a copy of game/ whose .godot was imported and not touched by src/Pictures. FOLDER gets the pictures, near.csv and a sheet of the worst.
# NOW=FOLDER takes the new pictures from there and not from game/.
# NEAR=1.6 goes nearer, as the armoury does with a small unit.
# It needs the same programs as tools/look.sh, and Python with numpy, scipy and Pillow (PYTHON=...).
[ $# -ge 2 ] || { sed -n '2,7s/^# *//p' "$0"; exit 2; }
mkdir -p "$1"
folder=$(realpath "$1") other=$(realpath "$2") here=$(realpath "$(dirname "$0")/../..")
for n in 0 1; do
    xvfb-run -a -s "-screen 0 960x540x24" timeout -k 5 "${LIMIT:-900}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$here/game" --audio-driver Dummy --disable-vsync --windowed --resolution 960x540 \
        -s "$here/tools/pictures/near.gd" -- "$folder" "$other" $n/2 $3 > "$folder/log$n.txt" 2>&1 &
done
wait
"${PYTHON:-python3}" "$here/tools/pictures/near.py" "$folder"
