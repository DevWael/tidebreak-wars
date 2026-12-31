#!/usr/bin/env python3
"""Makes real glass of the canopies of aircraft, with their crew behind it: game/Dressing.Canopies.cs. See docs/air-sea-guns.md.

    /opt/blender/bin/python tools/canopies.py        all aircraft of the models flight_unions and flight_countries

A canopy becomes a body with at most thirteen flat sides around the painted one, which so is never seen. Its largest one gets glass; whoever sits in it is a
head and shoulders, which glass.gdshader finds by itself in every look. No model has to be made again."""
import itertools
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
        half = (points.max(0) - points.min(0)) / 2
        sides = []
        for part, many in (((0.0, 0.30), 3), ((0.34, 0.66), 4), ((0.70, 1.0), 3)):
            for a in np.linspace(angles[0] + 0.10 * (angles[-1] - angles[0]), angles[-1] - 0.10 * (angles[-1] - angles[0]), many):
                way = np.mean([b.normal(z0 + (z1 - z0) * p, a) for p in np.linspace(*part, 5)], 0)
                sides.append(way / np.linalg.norm(way))
        # An end in front and one behind. On a body that does not get thinner the sides alone would go on for ever.
        sides += [np.array([0, 0.3, end]) / np.hypot(1, 0.3) for end in (-1, 1)]
        # Its foot follows the back of the aircraft, which mostly falls towards the nose. Without that a corner would look out of the hull below.
        foot = np.array([(b.at(z, a)[1], z) for z in zs for a in (angles[0], angles[-1])])
        slope = np.polyfit(foot[:, 1], foot[:, 0], 1)[0]
        under = np.array([0, -1, slope]) / np.hypot(1, slope)
        text = [(*w, (points @ w).max() - middle @ w + OUT) for w in sides] + [(*under, np.quantile(np.array([(0, y, z) for y, z in foot]) @ under, 0.80) - middle @ under)]
        heads = []
        for share in ((0.36, 0.70) if z1 - z0 > 2.5 else (0.44,)):
            z = z0 + (z1 - z0) * share
            top, wide = b.at(z, 90)[1], abs(b.at(z, angles[0])[0] - b.at(z, angles[-1])[0])
            size = min(0.17, 0.30 * wide)
            heads.append((0, top - size * 1.45 - middle[1], z - middle[2], size))
        corners = [v for c in itertools.combinations(text, 3) if abs(np.linalg.det(q := np.array(c)[:, :3])) > 1e-4
                   and all(np.dot(w[:3], v := np.linalg.solve(q, np.array(c)[:, 3])) <= w[3] + 1e-3 for w in text)]
        reach = np.abs(corners).max(0)
        if (reach > half + (0.45, 0.45, 0.45)).any():
            sys.exit(f"{name}: its glass reaches {np.round(reach, 2)}, the painted one only {np.round(half, 2)}")
        f = lambda v: f"{v:.3f}f"
        v4 = lambda q: "new(" + ", ".join(f(x) for x in q) + ")"
        rows.append(f'        ["{name.replace("_", "-")}"] = (new({", ".join(f(x) for x in middle)}), new([{", ".join(map(v4, text))}], new({", ".join(f(x) for x in half)}), Vector3.Right, new(1.5f, 0.75f, 0.65f), new Color(0.10f, 0.42f, 0.44f)) {{ Heads = [{", ".join(map(v4, heads))}] }}),')
        print(name, len(heads), "heads", np.round(middle, 2), np.round(half, 2), "reaches", np.round(reach, 2))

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
