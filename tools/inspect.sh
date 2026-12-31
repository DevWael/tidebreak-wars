#!/bin/sh
# Development only: one sheet for each unit and building, always from the same places and with the same light. See game/Inspect.cs and docs/long-run/inspection.md.
#   tools/inspect.sh FOLDER [NAME ...] [--jobs=2] [--missing] [--only=grass,sand,snow]     names as in data/game/units.csv; all of them without a name
# Each program needs up to 4 GB, so two at once fit into 16. FOLDER gets NAME.jpg for each, and the single pictures in FOLDER/pictures. It needs the same programs as tools/look.sh, and Python with Pillow (PYTHON=...).
# QUIET=1 leaves out the build and the import, when nothing has changed.
[ $# -ge 1 ] || { sed -n '2,5s/^# *//p' "$0"; exit 2; }
folder=$1; shift
mkdir -p "$folder/pictures"
folder=$(cd "$folder" && pwd)
here=$(cd "$(dirname "$0")/.." && pwd)
exec 9> "${TMPDIR:-/tmp}/tidebreak-pictures.lock"
flock 9
if [ -z "$QUIET" ]; then
    dotnet build "$here/game/TidebreakWars.csproj" > "$folder/build.txt" 2>&1 9>&- || { grep " error " "$folder/build.txt" | sort -u | head; exit 1; }
    timeout 600 "${GODOT:?set GODOT to the path of the Godot program}" --headless --path "$here/game" --import > "$folder/import.txt" 2>&1 9>&- || tail -5 "$folder/import.txt"
fi
exec "${PYTHON:-python3}" "$here/tools/inspect_sheets.py" "$folder" "$@"
