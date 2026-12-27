#!/bin/sh
# Development only: shows models from the front, from behind, from above and as on the field, for those who build them.
#   tools/model_views.sh FOLDER [NAME,NAME... [more options]]     --wear=COUNTRY paints them, --side=1 is the enemy's, --burnt a wreck, --large twice the size
# It imports what tools/make_models.py has made, and waits when somebody else takes pictures. It needs the same programs as tools/look.sh.
[ $# -ge 1 ] || { sed -n '2,4s/^# *//p' "$0"; exit 2; }
folder=$1 models=$2
[ $# -gt 2 ] && shift 2 || shift $#
mkdir -p "$folder"
folder=$(cd "$folder" && pwd)
exec 9> "${TMPDIR:-/tmp}/tidebreak-pictures.lock"
flock 9
game="$(dirname "$0")/../game"
dotnet build "$game/TidebreakWars.csproj" > "$folder/build.txt" 2>&1 9>&- || { grep " error " "$folder/build.txt" | sort -u | head; exit 1; }
timeout 600 "${GODOT:?set GODOT to the path of the Godot program}" --headless --path "$game" --import > "$folder/import.txt" 2>&1 || tail -5 "$folder/import.txt"
exec xvfb-run -a -s "-screen 0 640x360x24" timeout -k 5 "${LIMIT:-400}" "$GODOT" --path "$game" --audio-driver Dummy --fixed-fps 15 \
    --rendering-method forward_plus --windowed --resolution 640x360 -- "--portraits=$folder" --views --quality=High ${models:+--models=$models} "$@" > "$folder/log.txt" 2>&1
