#!/bin/bash
# A copy of the project whose fortresses and houses are painted with four times as many points along each side. Only the film of the first screen is
# drawn with it: see tools/home_film.sh. Needs GODOT, dotnet, python3 with numpy, pillow, scipy and numba, and 3 GB. Run it again after a change.
#   tools/film_copy.sh FOLDER [NAME ...]     delta- fort- : what is painted anew. Without a name nothing, only the changes are taken over
set -e
cd "$(dirname "$0")/.."
mkdir -p "$1"; copy=$(realpath "$1"); shift
mkdir -p "$copy/painted"
rsync -a --checksum --exclude='/game/.godot/' --exclude='bin/' --exclude='obj/' game src data tools "$copy/"
# What one only sees from near: small waves, finer spray, stones with a surface. It hangs on the switch close_look, but even switched off it would cost a match something.
(cd "$copy" && patch -s -p1 < tools/film_look.patch)
[ -d "$copy/game/.godot" ] || cp -a game/.godot "$copy/game/"
if [ $# -gt 0 ]; then (cd "$copy" && python3 tools/film_paint.py 4 "$@") || exit 1; (cd "$copy/game/assets/scenery" && for name; do cp $name*.glb $name*.webp "$copy/painted/"; done); fi
cp "$copy"/painted/* "$copy/game/assets/scenery/" 2>/dev/null || true # the painted ones win
dotnet build "$copy/game/TidebreakWars.csproj" 2>&1 | grep -E " error |rror\(s\)"
"$GODOT" --headless --path "$copy/game" --import > "$copy/import.txt" 2>&1 || { tail -5 "$copy/import.txt"; exit 1; }
echo "The copy is in $copy"
