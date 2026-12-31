#!/bin/bash
# Development only: the great moments of a match, ten pictures of each, from the usual height (docs/great-moments.md, game/GreatRow.cs).
#   tools/great.sh FOLDER [NAME,NAME] [more options]     the moments of tools/great.txt, and FOLDER/NAME.jpg for each. SIDE=N draw at once, SIZE=640x360, ACROSS=5
set -e
cd "$(dirname "$0")/.."
[ $# -ge 1 ] || { sed -n '2,3s/^# *//p' "$0"; exit 2; }
mkdir -p "$1"; folder=$(realpath "$1"); export folder; shift
which=; case "$1" in --*|'') ;; *) which=$1; shift ;; esac
more="$*"; size=${SIZE:-640x360}; export more size
one() {
    name=$1; words=$(grep "^$name " tools/great.txt | cut -d' ' -f2-); to=$folder/$name; rm -rf "$to"; mkdir -p "$to"
    eval "xvfb-run -a -s '-screen 0 ${size}x24' timeout -k 5 ${LIMIT:-900} '$GODOT' --path '${GAME:-game}' --audio-driver Dummy --fixed-fps 15 --rendering-method forward_plus --windowed --resolution $size -- '--great=$to' --rough $words $more" > "$to/log.txt" 2>&1
    grep -E "seconds|done in|get there|did not|too long|Exception|SHADER ERROR|   at Tide" "$to/log.txt" | sed "s/^/$name /"
    python3 - "$to" "$folder/$name.jpg" "${ACROSS:-5}" <<'P'
import sys
from pathlib import Path
from PIL import Image
pictures = [Image.open(f).convert("RGB") for f in sorted(Path(sys.argv[1]).glob("*.png"))]
if pictures:
    across, (wide, high) = int(sys.argv[3]), pictures[0].size
    wide, high = 640, 640 * high // wide
    sheet = Image.new("RGB", (across * wide, -(-len(pictures) // across) * high))
    for n, p in enumerate(pictures): sheet.paste(p.resize((wide, high), Image.LANCZOS), (n % across * wide, n // across * high))
    sheet.save(sys.argv[2], quality=85)
P
}
export -f one
grep -v -e '^#' -e '^$' tools/great.txt | while read -r name _; do case ",$which," in ,,|*,$name,*) echo "$name" ;; esac; done | xargs -P"${SIDE:-3}" -I{} bash -c 'one {}'
