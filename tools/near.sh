#!/bin/sh
# Development only: everything from near, as the photo mode sees it: from the front, from the side, and from behind and above (aircraft from below).
#   tools/near.sh FOLDER [NAME,NAME... [more options]]     models and upgrades; all of them without a name. --wear=COUNTRY paints them
# Three programs do it side by side. FOLDER gets a picture of each one and sheets of six: sheet-01.jpg and so on. It needs the same programs as tools/look.sh, and Python with Pillow (PYTHON=...).
[ $# -ge 1 ] || { sed -n '2,4s/^# *//p' "$0"; exit 2; }
folder=$1 models=$2
[ $# -gt 2 ] && shift 2 || shift $#
mkdir -p "$folder"
folder=$(cd "$folder" && pwd)
here=$(cd "$(dirname "$0")/.." && pwd)
exec 9> "${TMPDIR:-/tmp}/tidebreak-pictures.lock"
flock 9
dotnet build "$here/game/TidebreakWars.csproj" > "$folder/build.txt" 2>&1 9>&- || { grep " error " "$folder/build.txt" | sort -u | head; exit 1; }
timeout 600 "${GODOT:?set GODOT to the path of the Godot program}" --headless --path "$here/game" --import > "$folder/import.txt" 2>&1 || tail -5 "$folder/import.txt"
for n in 0 1 2; do
    xvfb-run -a -s "-screen 0 640x360x24" timeout -k 5 "${LIMIT:-1800}" "$GODOT" --path "$here/game" --audio-driver Dummy --fixed-fps 15 \
        --rendering-method forward_plus --windowed --resolution 64x36 -- "--portraits=$folder" --near --share=$n/3 --quality=High ${models:+--models=$models} "$@" > "$folder/log$n.txt" 2>&1 9>&- &
done
wait
"${PYTHON:-python3}" "$here/tools/near_sheets.py" "$folder"
