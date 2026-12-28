#!/bin/sh
# Development only: how one unit moves, moment by moment. See game/Stage.Weight.cs.
#   tools/weight.sh FOLDER TYPE[,TYPE] [--moments=PART:SECONDS,...] [--far=15] [--turn=DEGREES] [--steep=DEGREES] [--fov=DEGREES] [--map=NAME]
# PART: go, bend, brake, shot, hit, fall. Writes FOLDER/TYPE.png, all moments side by side. SIZE=400x300 is one picture, ACROSS=4 how many lie in a row.
[ $# -ge 2 ] || { sed -n '2,4s/^# *//p' "$0"; exit 2; }
folder=$1 who=$2 here=$(cd "$(dirname "$0")" && pwd); shift 2
parts=$(mktemp -d); trap 'rm -rf "$parts"' EXIT
mkdir -p "$folder"
LIMIT="${LIMIT:-900}" FPS=60 "$here/stage.sh" "$parts" "" "" "${SIZE:-400x300}" --strip=weight "--who=$who" "$@" > "$folder/weight.txt" 2>&1
grep -E "^weight:|ERROR|xception|   at Tide" "$folder/weight.txt"
python3 - "$parts" "$folder" "${ACROSS:-4}" <<'P'
import sys
from pathlib import Path
from PIL import Image
strips = {}
for file in sorted(Path(sys.argv[1]).glob("*.png")): strips.setdefault(file.stem[:-3], []).append(Image.open(file).convert("RGB"))
for name, pictures in strips.items():
    (wide, high), across = pictures[0].size, int(sys.argv[3])
    sheet = Image.new("RGB", (across * wide, -(-len(pictures) // across) * high))
    for n, picture in enumerate(pictures): sheet.paste(picture, (n % across * wide, n // across * high))
    sheet.save(f"{sys.argv[2]}/{name}.png")
    print(f"{sys.argv[2]}/{name}.png")
P
