#!/usr/bin/env python3
"""Writes down where the doors and flues of all houses of the land are: game/LandDoors.cs. Call it after a change of the houses. It bakes nothing.
    /opt/blender/bin/python tools/blender/doors.py"""
import sys
from pathlib import Path

here = Path(__file__).resolve().parent
sys.path[:0] = [str(here), str(here.parent), str(here / "models")]
from models import land_afar, land_amber, land_homes, land_nile, land_west  # noqa: E402

KINDS = {"wood": 0, "blue": 1, "green": 2, "red": 3}    # of LifeView.Village.cs: the colour of its leaf
doors, flues = {}, {}
for module in (land_west, land_afar, land_nile, land_homes, land_amber):
    for name, (make, *_) in module.MODELS.items():
        if name in ("land-few",):
            continue
        for shape, what, x, y, z, turn, *more in getattr(make(), "noted", []):
            if what == "door" and y > -0.1:
                doors.setdefault(shape, []).append(f"new({x:.2f}f, {y:.2f}f, {z:.2f}f, {turn:.2f}f, {more[0]:.2f}f, {more[1]:.2f}f, {KINDS.get(more[2][5:], 0)})")
            elif what == "flue":
                flues.setdefault(shape, []).append(f"new({x:.2f}f, {y:.2f}f, {z:.2f}f)")
lines = ["using Godot;", "", "namespace TidebreakWars.Game;", "",
         "/// <summary>Where the doors and flues of the houses of the land are, at size 1. Written by tools/blender/doors.py.</summary>", "public static class LandDoors", "{",
         "    /// <param name=\"Turn\">Where it looks: 0 is ahead, as the house does.</param>", "    public readonly record struct Door(float X, float Y, float Z, float Turn, float Wide, float High, int Colour);", "",
         "    public static readonly Dictionary<string, Door[]> Doors = new()", "    {", *[f"        [\"{k}\"] = [{', '.join(v)}]," for k, v in doors.items()], "    };", "",
         "    public static readonly Dictionary<string, Vector3[]> Flues = new()", "    {", *[f"        [\"{k}\"] = [{', '.join(v)}]," for k, v in flues.items()], "    };", "}", ""]
(here.parents[1] / "game/LandDoors.cs").write_text("\n".join(lines))
print(len(doors), "houses with doors,", len(flues), "with flues")
