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

# The sun: how high, how far to the side of the player's back, its colour and strength, the sky above and at the horizon.
DAY = (34, -48, "fff0d8", 3.2, "2c5f92", "cfe0e6")
WARM = (24, -52, "ffdcb0", 3.8, "2a6296", "f0cfa8")
COLD = (26, -45, "e3ecff", 3.0, "3a628c", "c3d3e0")
DUSK = (17, -50, "ffc8a0", 4.2, "2c4a8c", "f4b494")

# id: units, camera (map, at, far, turn, steep, fov, aim; on other land than Wadden Sea above the ground), sea level, second of the tide, sun, more
WADDEN = "Wadden Sea"
SCENES = {
    "usa": ([("sky-carrier", 4, 10, 30), ("ghost", -22, 14, 40), ("ghost", -40, 44, 40), ("arrow", 27, 14, 60), ("beeline", 0, 70, 60)], (WADDEN, (200, 238), 42, 1.1, -14, 46, 23), 3, 285, DAY, []),
    "france": ([("gun-truck", -3, 0, 38), ("gun-truck", 5, 6, 38), ("cuirassier", -12, 7, 34), ("ricochet", 16, 34, 50), ("blade-dancer", 7, -2, 0)], ("Storm Coast", (1169, 343), 16, 1.05, 4, 40, 1), 0.1, 100, WARM, []),
    "germany": ([("panther", -3, 0, 28), ("panther", 6, 5, 28), ("workshop-walker", -12, 8, 20), ("shield-bearer", 5, -3, 10)], ("Northern Fjords", (409, 447), 15, 5.25, 4, 40, 0.8), 0, 40, DAY, []),
    "pakistan": ([("markhor", -3, 0, 35), ("markhor", 6, 6, 35), ("indus", -13, 8, 30), ("summit-guard", 4, -5, 10), ("lammergeier", 10, 34, 30)], ("Great Delta", (479, 447), 17, 0, 1, 44, 2.6), 0, 40, WARM, []),
    "ukraine": ([("steppe-raider", -2, 0, 45), ("steppe-raider", 6, 5, 45), ("wind-rider", 10, -1, 45), ("wind-rider", -7, 1, 45), ("wagon-fort", -13, 12, 45)], ("Storm Coast", (1169, 371), 13, 2.1, 4, 42, 0.8), 0, 40, DAY, []),
    "russia": ([("furnace", -3, 0, 30), ("furnace", 7, 7, 30), ("icebreaker", 16, 16, 30), ("frost-walker", -8, 0, 5), ("bulwark", -13, 11, 30)], ("White Sea", (262, 205), 16, 4.2, 4, 42, 1), 0, 40, COLD, ["--weather=Snow:60"]),
    "china": ([("clay-guard", -5, 0, 15), ("clay-guard", 5, 2, 15), ("thunder-drummer", 0, -4, 5)] + [("conscripts", -15 + 6 * n, 9, 12) for n in range(6)] + [("conscripts", -18 + 7 * n, 16, 12) for n in range(6)], ("Strait of Malacca", (208, 325), 15, 5.25, 7, 44, 0.8), 0, 40, WARM, []),
    "egypt": ([("crossing-rig", 1, 0, 40), ("sun-chariot", -10, 1, 30), ("sand-conjurer", -5, -3, 10), ("bulwark", 14, 10, 40)], ("Nile Delta", (204, 345), 16, 0, 5, 42, 1), 0.6, 100, WARM, []),
    "north-korea": ([("sea-tigers", -4, 0, 38), ("sea-tigers", 6, 7, 38), ("night-net", 16, 14, 45), ("turtle", -13, 9, 30), ("night-crane", -10, 22, 30)], (WADDEN, (200, 238), 17, 1.1, 5, 44, 3.6), 3, 285, DUSK, []),
    "iran": ([("drone-truck", -4, 0, 35), ("drone-truck", 5, 5, 35), ("mirror-tank", -13, 8, 30), ("simurgh", 7, 20, 25), ("falconer", 1, -3, 10)], ("Salt Coast", (455, 487), 17, 2.1, 0, 50, 5), 0, 40, DUSK, []),
}


def shoot(folder, country, draft):
    units, (land, (x, z), far, turn, steep, fov, aim), level, tide, sun, more = SCENES[country]
    right, away = (math.cos(turn), -math.sin(turn)), (-math.sin(turn), -math.cos(turn))
    to_player = math.degrees(math.atan2(math.cos(turn), math.sin(turn)))
    placed = ";".join(f"{kind},0,{x + r * right[0] + a * away[0]:.1f},{z + r * right[1] + a * away[1]:.1f},1,100,0,{to_player + face:.0f}" for kind, r, a, face in units)
    other = "russia" if country in ("usa", "france", "germany", "pakistan", "ukraine") else "usa"
    wide, high = (WIDE // 2, HIGH // 2) if draft else (WIDE, HIGH)
    view = f"0.5,{x},{z},{far},army-{country},{turn},{steep},{fov}"
    env = dict(os.environ, LIMIT="280", ROUGH="--rough" if draft else "")
    log = folder / f"{country}.txt"
    with log.open("w") as out:
        subprocess.run([HERE / "stage.sh", folder, placed, view, f"{wide}x{high}", "--calm", f"--countries={country},{other}", f"--tide={tide}", f"--level={level}", f"--aim={'' if land == WADDEN else '+'}{aim}", f"--map={land}", "--sun=" + ",".join(str(v) for v in (sun[0], round(math.degrees(turn) + sun[1]), *sun[2:])), *([] if draft else ["--quality=Ultra"]), *more], env=env, stdout=out, stderr=out)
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
