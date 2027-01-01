#!/bin/sh
# Development only: what soldiers do in the game, from near, one picture after another. See game/Stage.Strips.cs.
#   tools/strips.sh FOLDER SCENE [--who=TYPE,TYPE] [--count=10] [--every=3] [--far=15] [--turn=DEGREES] [--steep=DEGREES] [--way=CELLS] [--map=NAME]
# SCENE: leap, transport, ship, house, walk, aim, work, shots. --every counts pictures of 1/15 s, or with FPS=60 of 1/60 s. Writes FOLDER/SCENE*.png, one for each strip. --way: how far they walk.
[ $# -ge 2 ] || { sed -n '2,4s/^# *//p' "$0"; exit 2; }
folder=$1 scene=$2 here=$(cd "$(dirname "$0")" && pwd); shift 2
parts=$(mktemp -d); trap 'rm -rf "$parts"' EXIT
mkdir -p "$folder"
"$here/stage.sh" "$parts" "" "" "${SIZE:-400x400}" "--strip=$scene" $([ "$scene" = house ] && echo "--map=storm-coast") "$@" > "$folder/$scene.txt" 2>&1
grep -E "^$scene:|ERROR|xception|   at Tide" "$folder/$scene.txt"
python3 - "$parts" "$folder" <<'P'
import sys
from pathlib import Path
from PIL import Image
strips = {}
for file in sorted(Path(sys.argv[1]).glob("*.png")): strips.setdefault(file.stem[:-3], []).append(Image.open(file).convert("RGB"))
for name, pictures in strips.items():
    wide, high = pictures[0].size
    across = (len(pictures) + 1) // 2 if len(pictures) > 6 else len(pictures)
    sheet = Image.new("RGB", (across * wide, -(-len(pictures) // across) * high))
    for n, picture in enumerate(pictures): sheet.paste(picture, (n % across * wide, n // across * high))
    sheet.save(f"{sys.argv[2]}/{name}.png")
    print(f"{sys.argv[2]}/{name}.png")
P
