#!/bin/sh
# Development only: many kinds of soldiers beside each other, from the usual height of 205 m as on the screen, and each from near. See game/Stage.Lineup.cs.
#   tools/lineup.sh FOLDER [--who=TYPE,TYPE] [--near=15] [--turn=DEGREES] [--moves] [--on=snow|sand] [--side=0|1]
# Writes FOLDER/above.png (the whole screen), FOLDER/above-true.png and above-large.png: each kind cut out, true to size and three times larger, with a number and no name (names: FOLDER/key.txt).
[ $# -ge 1 ] || { sed -n '2,4s/^# *//p' "$0"; exit 2; }
folder=$1 here=$(cd "$(dirname "$0")" && pwd); shift
all=riflemen,missile-team,engineers,hacker,longshot,sky-trooper,illusionist,exo-ranger,blade-dancer,shield-bearer,summit-guard,wind-rider,understudy,conscripts,grenadiers,sappers,codebreaker,volt-trooper,stoker,mesmer,frost-walker,thunder-drummer,sand-conjurer,mole,falconer,rusalka
mkdir -p "$folder"; rm -f "$folder"/*.png
"$here/stage.sh" "$folder" "" "" "${SIZE:-1600x900}" --strip=lineup $(case "$*" in *--who=*) ;; *) echo "--who=$all";; esac) "$@" > "$folder/lineup.txt" 2>&1
grep -E "ERROR|xception|   at Tide" "$folder/lineup.txt" | head
python3 - "$folder" <<'P'
import sys
from pathlib import Path
from PIL import Image, ImageDraw
folder = Path(sys.argv[1])
places = [line.split()[1:] for line in (folder / "lineup.txt").read_text().splitlines() if line.startswith("PLACE ")]
picture = Image.open(folder / "above-00.png").convert("RGB")
picture.save(folder / "above.png")
half, across = 34, 7
for times, name in ((1, "true"), (3, "large")):
    side = 2 * half * times
    sheet = Image.new("RGB", (across * side, -(-len(places) // across) * (side + 14)), "black")
    draw = ImageDraw.Draw(sheet)
    for n, (_, x, y) in enumerate(places):
        x, y = int(x), int(y)
        at = (n % across * side, n // across * (side + 14))
        sheet.paste(picture.crop((x - half, y - half, x + half, y + half)).resize((side, side), Image.LANCZOS if times > 1 else Image.NEAREST), (at[0], at[1] + 14))
        draw.text((at[0] + 3, at[1] + 1), str(n + 1), "white")
    sheet.save(folder / f"above-{name}.png")
(folder / "key.txt").write_text("\n".join(f"{n + 1} {who}" for n, (who, *_) in enumerate(places)))
P
