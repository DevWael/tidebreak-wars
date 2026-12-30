#!/usr/bin/env python3
"""Takes the pictures of the ten armies for the choice of a country from the game itself: game/assets/menu/army-*.webp. docs/ten-countries.md
  tools/country_art.py FOLDER [COUNTRY...]     --draft: small and quick, and nothing is kept
FOLDER gets the raw pictures. It needs the same programs as tools/look.sh, and python3 with opencv.
Units stand as the camera sees them: metres to the right, metres away, and how far they turn from looking at the player (degrees, positive to the right)."""
import math
import os
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
WIDE, HIGH = 1488, 528  # 1.2 times the hall, for large screens

DAY = "34,-35,fff0d8,3.0,2c5f92,cfe0e6"
WARM = "19,-35,ffd2a0,3.6,1d4a74,e9b98c"
COLD = "24,-60,c3cfe6,2.6,2b4f77,b3c3d0"
DUSK = "13,-60,ffb890,3.4,26407a,f0a488"
GOLD = "26,-30,ffe0b0,3.8,3a78a8,f0dcb8"

# id: units, camera (at, far, turn, steep, fov, aim), sea level, second of the tide, sun, more
SCENES = {
    "usa": ([("sky-carrier", 9, 34, 24), ("ghost", -13, 6, 30), ("ghost", -24, 20, 30), ("arrow", 17, 0, -30), ("beeline", 2, 60, 60)], ((200, 238), 44, 1.1, -4, 46, 21), 3, 285, DAY, []),
    "france": ([("gun-truck", -4, 0, 38), ("gun-truck", 4, 8, 38), ("gun-truck", 12, 16, 38), ("cuirassier", -12, 9, 30), ("ricochet", -22, 44, 50)], ((250, 238), 19, 1.1, 5, 40, 3), 0.1, 100, WARM, []),
    "germany": ([("panther", -3, 0, 28), ("panther", 5, 6, 28), ("panther", 13, 12, 28), ("workshop-walker", -11, 9, 20), ("shield-bearer", 3, -3, 10)], ((250, 238), 17, 1.1, 5, 40, 2.6), 0, 40, DAY, []),
    "pakistan": ([("markhor", -3, 0, 35), ("markhor", 6, 7, 35), ("indus", -12, 9, 30), ("summit-guard", 2, -3, 10), ("lammergeier", 10, 26, 30)], ((250, 238), 18, 1.1, 3, 44, 5), 0, 40, GOLD, []),
    "ukraine": ([("steppe-raider", -3, 0, 45), ("steppe-raider", 4, 6, 45), ("steppe-raider", 11, 12, 45), ("wind-rider", -9, 3, 45), ("wagon-fort", -13, 16, 45)], ((250, 238), 14, 1.1, 5, 42, 2.2), 0, 40, GOLD, []),
    "russia": ([("furnace", -3, 0, 30), ("furnace", 6, 7, 30), ("icebreaker", 15, 15, 30), ("frost-walker", -9, 2, 10), ("bulwark", -13, 13, 30)], ((250, 238), 18, 1.1, 5, 42, 3), 0, 40, COLD, ["--weather=Snow:60"]),
    "china": ([("clay-guard", -3, 0, 20), ("clay-guard", 6, 5, 20), ("thunder-drummer", 2, -4, 10)] + [("conscripts", -14 + 6 * n, 12, 15) for n in range(6)] + [("conscripts", -16 + 7 * n, 20, 15) for n in range(6)], ((250, 238), 16, 1.1, 8, 44, 2.4), 0, 40, GOLD, []),
    "egypt": ([("crossing-rig", 0, 0, 35), ("bulwark", 9, 6, 35), ("bulwark", 17, 12, 35), ("sun-chariot", -9, 2, 30), ("noonday", -22, 40, 50)], ((232, 232), 19, 1.1, 6, 42, 3), 0.9, 155, WARM, []),
    "north-korea": ([("sea-tigers", -4, 0, 38), ("sea-tigers", 5, 7, 38), ("night-net", 14, 18, 45), ("turtle", -13, 10, 30), ("night-crane", 6, 26, 30)], ((200, 238), 18, 1.1, 5, 44, 5.5), 3, 285, DUSK, []),
    "iran": ([("drone-truck", -4, 0, 35), ("drone-truck", 5, 7, 35), ("mirror-tank", -13, 10, 30), ("simurgh", 6, 26, 25), ("falconer", 1, -3, 10)], ((250, 238), 20, 1.1, 2, 50, 7), 0, 40, DUSK, []),
}


def shoot(folder, country, draft):
    units, ((x, z), far, turn, steep, fov, aim), level, tide, sun, more = SCENES[country]
    right, away = (math.cos(turn), -math.sin(turn)), (-math.sin(turn), -math.cos(turn))
    to_player = math.degrees(math.atan2(math.cos(turn), math.sin(turn)))
    placed = ";".join(f"{kind},0,{x + r * right[0] + a * away[0]:.1f},{z + r * right[1] + a * away[1]:.1f},1,100,0,{to_player + face:.0f}" for kind, r, a, face in units)
    other = "russia" if country in ("usa", "france", "germany", "pakistan", "ukraine") else "usa"
    wide, high = (WIDE // 2, HIGH // 2) if draft else (WIDE, HIGH)
    view = f"0.5,{x},{z},{far},army-{country},{turn},{steep},{fov}"
    env = dict(os.environ, LIMIT="280", ROUGH="--rough" if draft else "")
    log = folder / f"{country}.txt"
    with log.open("w") as out:
        subprocess.run([HERE / "stage.sh", folder, placed, view, f"{wide}x{high}", "--calm", f"--countries={country},{other}", f"--tide={tide}", f"--level={level}", f"--aim={aim}", f"--sun={sun}", *([] if draft else ["--quality=Ultra"]), *more], env=env, stdout=out, stderr=out)
    print(country, "taken" if (folder / f"army-{country}.png").exists() else f"FAILED, see {log}", flush=True)


def main():
    words = [w for w in sys.argv[1:] if w != "--draft"]
    if not words:
        sys.exit(__doc__)
    folder, draft = Path(words[0]).resolve(), "--draft" in sys.argv
    folder.mkdir(parents=True, exist_ok=True)
    for country in words[1:] or SCENES:
        shoot(folder, country, draft)
        if not draft:
            import cv2
            picture = cv2.imread(str(folder / f"army-{country}.png"))
            cv2.imwrite(str(HERE.parent / f"game/assets/menu/army-{country}.webp"), picture, [cv2.IMWRITE_WEBP_QUALITY, 86])


if __name__ == "__main__":
    main()
