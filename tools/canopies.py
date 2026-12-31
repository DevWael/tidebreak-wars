#!/usr/bin/env python3
"""Makes real glass of the canopies of aircraft, with their crew behind it: game/Dressing.Canopies.cs. See docs/air-sea-guns.md.

    /opt/blender/bin/python tools/canopies.py        all aircraft of the models flight_unions and flight_countries

A canopy becomes a body with at most thirteen flat sides around the painted one, which so is never seen. Its largest one gets glass; whoever sits in it is a
head and shoulders, which glass.gdshader finds by itself in every look. No model has to be made again."""
import sys
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "tools/blender"))
from models import flight_countries, flight_unions  # noqa: E402

OUT = 0.035
rows = []
for module in (flight_unions, flight_countries):
    for name, make in module.MODELS.items():
        model = (make[0] if isinstance(make, tuple) else make)()
        found = getattr(model, "canopies", [])
        if not found:
            continue
        b, z0, z1, a0, a1 = max(found, key=lambda c: (c[2] - c[1]) * np.linalg.norm(c[0].at((c[1] + c[2]) / 2, 20) - c[0].at((c[1] + c[2]) / 2, 160)))
        zs, angles = np.linspace(z0, z1, 15), np.linspace(max(a0, 0), min(a1, 180), 13)
        points = np.array([b.at(z, a) for z in zs for a in angles])
        middle = (points.min(0) + points.max(0)) / 2
        sides = []
        for part in ((0.0, 0.30), (0.34, 0.66), (0.70, 1.0)):
            for a in np.linspace(angles[0] + 0.10 * (angles[-1] - angles[0]), angles[-1] - 0.10 * (angles[-1] - angles[0]), 4):
                way = np.mean([b.normal(z0 + (z1 - z0) * p, a) for p in np.linspace(*part, 5)], 0)
                sides.append(way / np.linalg.norm(way))
        low = points[:, 1].min()
        text = [(*w, (points @ w).max() - middle @ w + OUT) for w in sides] + [(0, -1, 0, middle[1] - low + 0.02)]
        heads = []
        for share in ((0.36, 0.70) if z1 - z0 > 2.5 else (0.44,)):
            z = z0 + (z1 - z0) * share
            top, wide = b.at(z, 90)[1], abs(b.at(z, angles[0])[0] - b.at(z, angles[-1])[0])
            size = min(0.17, 0.30 * wide)
            heads.append((0, top - size * 1.45 - middle[1], z - middle[2], size))
        f = lambda v: f"{v:.3f}f"
        v4 = lambda q: "new(" + ", ".join(f(x) for x in q) + ")"
        half = (points.max(0) - points.min(0)) / 2
        rows.append(f'        ["{name.replace("_", "-")}"] = (new({", ".join(f(x) for x in middle)}), new([{", ".join(map(v4, text))}], new({", ".join(f(x) for x in half)}), Vector3.Right, new(1.5f, 0.75f, 0.65f), new Color(0.10f, 0.42f, 0.44f)) {{ Heads = [{", ".join(map(v4, heads))}] }}),')
        print(name, len(heads), "heads", np.round(middle, 2), np.round(half, 2))

(ROOT / "game/Dressing.Canopies.cs").write_text('''using Godot;

namespace TidebreakWars.Game;

// Written by tools/canopies.py: change nothing here.
public sealed partial class Dressing
{
    private static readonly Dictionary<string, (Vector3 Place, Cut Glass)> Canopies = new()
    {
''' + "\n".join(rows) + '''
    };
}
''')
