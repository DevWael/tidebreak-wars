#!/bin/sh
# Takes the pictures for the unit card from the 3D models and puts them into game/assets/portraits.
# It needs xvfb, a Vulkan driver, GODOT with the path of the program, and Python with Pillow (PYTHON=...). Build the game first.
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
here=$(dirname "$0")/..
xvfb-run -a -s "-screen 0 640x360x24" timeout -k 5 "${LIMIT:-200}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$here/game" --audio-driver Dummy --fixed-fps 15 \
    --rendering-method forward_plus --windowed --resolution 640x360 -- "--portraits=$work" --quality=High > "$work/log.txt" 2>&1 || tail -5 "$work/log.txt"
mkdir -p "$here/game/assets/portraits"
"${PYTHON:-python3}" - "$work" "$here/game/assets/portraits" <<'P'
import glob, os, sys
from PIL import Image
for file in sorted(glob.glob(sys.argv[1] + "/*.png")):
    name = os.path.basename(file)[:-4] + ".webp"
    Image.open(file).convert("RGB").save(os.path.join(sys.argv[2], name), quality=88, method=6)
    print(name)
P
