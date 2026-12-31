#!/bin/sh
# Takes the pictures for the unit card from the 3D models and puts them into game/assets/portraits.
# MODELS=NAME,NAME takes only these.
# POST=1 MODELS=gold-runner takes the gold truck as the post truck of the missions.
# PARADE=FOLDER also saves two pictures of all units in rows, in the colours of both sides.
# It needs xvfb, a Vulkan driver, GODOT with the path of the program, and Python with Pillow (PYTHON=...). Build the game first.
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
here=$(dirname "$0")/..
xvfb-run -a -s "-screen 0 640x360x24" timeout -k 5 "${LIMIT:-2400}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$here/game" --audio-driver Dummy --fixed-fps 15 \
    --rendering-method forward_plus --windowed --resolution 640x360 -- "--portraits=$work" --quality=High ${MODELS:+--models=$MODELS} ${POST:+--post} > "$work/log.txt" 2>&1 || tail -5 "$work/log.txt"
mkdir -p "$here/game/assets/portraits"
[ -n "$PARADE" ] && cp "$work"/parade*.png "$PARADE"
"${PYTHON:-python3}" - "$work" "$here/game/assets/portraits" "$here/game/PortraitFrames.cs" <<'P'
import glob, os, re, sys
from PIL import Image
for file in sorted(f for f in glob.glob(sys.argv[1] + "/*.png") if "parade" not in f):
    name = os.path.basename(file)[:-4] + ".webp"
    Image.open(file).convert("RGB").resize((720, 360), Image.LANCZOS).save(os.path.join(sys.argv[2], name), quality=88, method=6)
    print(name)
# Where each piece stands in its picture. What was not taken now keeps its numbers.
places, listed = {}, sys.argv[1] + "/frames.txt"
if os.path.exists(sys.argv[3]):
    places = dict(re.findall(r'\["([^"]+)"\] = new\((.*?)\)', open(sys.argv[3]).read()))
for line in open(listed) if os.path.exists(listed) else []:
    name, *numbers = line.split()
    places[name] = ", ".join(n + "f" for n in numbers)
with open(sys.argv[3], "w") as out:
    out.write("""using Godot;

namespace TidebreakWars.Game;

/// <summary>Where each piece stands in its picture for the menus, as shares of the picture. Written by tools/portraits.sh: do not edit.</summary>
public static class PortraitFrames
{
    private static readonly Dictionary<string, Rect2> All = new()
    {
""" + "".join(f'        ["{n}"] = new({p}),\n' for n, p in sorted(places.items())) + """    };

    public static Rect2? Of(string model) => All.TryGetValue(model, out Rect2 place) ? place : null;
}
""")
P
