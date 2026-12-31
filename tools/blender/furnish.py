"""Finds places for the things of yard.py by itself: free ground beside a wall, and free wall. docs/building-skins.md

    furnish(m, "nato" or "soviet", seed, ground=None, things=8, walls=6)

It keeps away from gates and whatever moves, from landing pads, from the drive in front of a gate, and from the places where the game has cranes and
people (BuildingWork.cs, LifeView.Decks.cs). The same seed gives the same yard."""
import re
from pathlib import Path

import numpy as np
import bpy  # noqa: F401  (first: it brings mathutils with it)
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from scipy import ndimage

import weathered  # noqa: F401
import yard as y_
from kit import MADE, NEAR
from make_models import unit

GAME = Path(__file__).resolve().parents[2] / "game"
STEP = 0.1    # m
SEA = {"concord-navalyard", "ironward-drydock", "harpoon-pier", "submarine-pen", "oil-rig", "deep-cradle"}    # their feet stand in the water
YARD = {"apron", "granite", "quay", "concrete", "rawcast", "slabs", "roofing", "deck", "pavement", "ashfloor", "sandstone", "fortstone", "cornice", "limestone", "meadow"}


def _busy(name):
    """Where the game puts something of its own: x and z."""
    spots = []
    for file in ("BuildingWork.cs", "LifeView.Decks.cs"):
        for line in (GAME / file).read_text().splitlines():
            if f'["{name}"]' in line:
                at = [(float(a.rstrip("f")), float(b.rstrip("f"))) for a, b in re.findall(r"new\((-?[\d.]+f?), -?[\d.]+f?, (-?[\d.]+f?)\)", line)]
                spots += at
                if "Decks" in file: spots += [tuple(np.array(a) + (np.array(b) - np.array(a)) * t) for a, b in zip(at[::2], at[1::2]) for t in (0.25, 0.5, 0.75)]
    return spots


def _faces(m):
    out = []
    for shape in m.shapes:
        if shape.baked or shape.levels[0] > 0: continue
        source = shape.mirror or shape
        for points, material, *_ in source.make(NEAR):
            points = np.asarray(points, float)
            if shape.mirror: points = points[::-1] * [-1, 1, 1]
            out.append((points, material, shape.part))
    return out


# name: side, seed, how many things on the ground, how many on the walls. Harbour Command, Command Bastion, the power plants, the extractors, Skyguard and Flak Tower were furnished by hand.
PLAN = {"concord-hangar": ("nato", 1, 9, 7), "concord-navalyard": ("nato", 2, 9, 6), "concord-airfield": ("nato", 3, 9, 6), "concord-radar": ("nato", 4, 6, 5), "concord-goldworks": ("nato", 5, 5, 6), "concord-oilworks": ("nato", 6, 7, 5),
        "concord-barracks": ("nato", 7, 8, 6), "concord-sentinel": ("nato", 8, 3, 2), "concord-halo": ("nato", 9, 5, 4),
        "ironward-foundry": ("soviet", 11, 9, 7), "ironward-drydock": ("soviet", 12, 9, 6), "ironward-hall": ("soviet", 13, 8, 7), "ironward-techworks": ("soviet", 14, 7, 6), "ironward-goldworks": ("soviet", 15, 8, 6), "ironward-oilworks": ("soviet", 16, 7, 5),
        "ironward-pillbox": ("soviet", 17, 3, 2), "missile-silo": ("soviet", 20, 6, 4),
        "lens-tower": ("nato", 31, 3, 2), "shield-dome": ("nato", 32, 3, 2), "harpoon-pier": ("nato", 33, 3, 2), "pulse-array": ("nato", 34, 3, 2), "vanishing-gun": ("nato", 35, 3, 1), "iron-watch": ("nato", 36, 2, 2), "field-turret": ("nato", 37, 2, 0),
        "crystal-spire": ("nato", 38, 3, 2), "windmill-coil": ("nato", 39, 3, 2), "storm-coil": ("soviet", 41, 3, 2), "siege-mortar": ("soviet", 42, 3, 1), "fire-gate": ("soviet", 43, 3, 2), "winter-tower": ("soviet", 44, 3, 2),
        "firework-battery": ("soviet", 45, 3, 1), "pharos": ("soviet", 46, 3, 3), "tunnel-gun": ("soviet", 47, 3, 2), "falcon-loft": ("soviet", 48, 3, 3), "orbital-uplink": ("nato", 51, 6, 4), "submarine-pen": ("nato", 52, 6, 4),
        "thunder-gun": ("nato", 53, 5, 3), "monsoon-tower": ("nato", 54, 5, 3), "high-dam": ("soviet", 55, 5, 4), "bomber-base": ("soviet", 56, 6, 4), "dragon-battery": ("soviet", 57, 5, 3), "ash-mast": ("soviet", 58, 5, 3), "drone-hive": ("soviet", 59, 5, 3),
        "lighthouse": ("nato", 61, 4, 3), "field-hospital": ("nato", 62, 4, 2), "radio-mast": ("nato", 63, 3, 2), "fort-gun": ("nato", 64, 2, 0), "oil-rig": ("nato", 65, 3, 1), "deep-cradle": ("soviet", 66, 5, 3), "casting-pit": ("soviet", 67, 5, 3)}


def furnish(m, side, seed, name="", things=8, walls=6, ground=None):
    m.recast = side == "nato"
    rng, faces = np.random.default_rng(seed), _faces(m)
    normal = lambda p: unit(sum(np.cross(p[k] - p[0], p[k + 1] - p[0]) for k in range(1, len(p) - 1)))
    area = lambda p: 0.5 * np.linalg.norm(sum(np.cross(p[k] - p[0], p[k + 1] - p[0]) for k in range(1, len(p) - 1)))
    if ground is None:
        flat = {}
        for p, material, part in faces:
            if material in (YARD | {"landing"} if name in ("concord-goldworks", "concord-oilworks") else YARD) and part == 0 and p[:, 1].max() < 3.6 and np.ptp(p[:, 1]) < 0.01 and normal(p)[1] > 0.99: flat[round(p[0, 1], 2)] = flat.get(round(p[0, 1], 2), 0) + area(p)
        if not flat:    # no yard to put something on: the walls get their part all the same
            for p, material, part in faces:
                if part == 0 and p[:, 1].max() < 3 and np.ptp(p[:, 1]) < 0.01 and normal(p)[1] > 0.99: flat[round(p[0, 1], 2)] = flat.get(round(p[0, 1], 2), 0) + area(p)
            flat = flat or {0.0: 1}
        ground = max(flat, key=flat.get)
    m.foot = ground
    yard = YARD | {"landing"} if name in ("concord-goldworks", "concord-oilworks") else YARD    # their trucks stop there, and not beside the walls
    half = max(np.abs(p[:, [0, 2]]).max() for p, *_ in faces) + 0.5
    size = int(2 * half / STEP)
    cell = lambda v: ((np.asarray(v) + half) / STEP).astype(int).clip(0, size - 1)
    floor, taken = np.zeros((size, size), bool), np.zeros((size, size), bool)
    centres = (np.arange(size) + 0.5) * STEP - half
    for p, material, part in faces:
        low, high = p[:, 1].min(), p[:, 1].max()
        if high < ground - 0.03 or low > ground + 2.4: continue
        n = normal(p)
        level = n[1] > 0.99 and abs(high - ground) < 0.02
        x0, z0 = cell(p[:, [0, 2]].min(0)); x1, z1 = cell(p[:, [0, 2]].max(0))
        if level or n[1] > 0.3 or n[1] < -0.3:
            gx, gz = np.meshgrid(centres[x0:x1 + 1], centres[z0:z1 + 1], indexing="ij")
            inside, q = np.zeros(gx.shape, bool), p[:, [0, 2]]
            for a, b in zip(q, np.roll(q, -1, 0)):
                with np.errstate(divide="ignore", invalid="ignore"):
                    inside ^= ((a[1] > gz) != (b[1] > gz)) & (gx < (b[0] - a[0]) * (gz - a[1]) / (b[1] - a[1]) + a[0])
            target = floor if level and material in yard else taken
            target[x0:x1 + 1, z0:z1 + 1] |= inside
        if not level and high > ground + 0.03:
            for a, b in zip(p, np.roll(p, -1, 0)):
                for t in np.linspace(0, 1, max(2, int(np.linalg.norm(b - a) / STEP * 1.5))):
                    q = a + (b - a) * t
                    if q[1] < ground + 2.4: taken[tuple(cell(q[[0, 2]]))] = True
    solid = taken.copy()
    # Gates and what moves: they need the way to the edge. Pads and paint on the ground lie on the floor already.
    for part in {f[2] for f in faces} - {0}:
        p = np.concatenate([f[0] for f in faces if f[2] == part])
        if p[:, 1].min() > ground + 2.4: continue
        x0, x1, z1 = p[:, 0].min() - 0.4, p[:, 0].max() + 0.4, p[:, 2].max()
        a, b = cell(x0), cell(x1)
        taken[a:b + 1, (cell(p[:, 2].min() - 0.4) if part != 1 else cell(p[:, 2].min())):] = True
    for p, material, part in faces:
        if material in ("workshop", "black", "blackwork", "hazard", "stripes", "caution", "beam") and abs(normal(p)[1]) < 0.3 and normal(p)[2] > 0.7 and p[:, 1].min() < ground + 0.7 and np.ptp(p[:, 0]) > 1.6:    # a gate that never moves
            a, b = cell(p[:, 0].min() - 0.2), cell(p[:, 0].max() + 0.2)
            taken[a:b + 1, cell(p[:, 2].max()):] = True
    for x, z in _busy(name):
        gx, gz = np.meshgrid(centres, centres, indexing="ij")
        taken |= np.hypot(gx - x, gz - z) < 1.1
    away, nearest = ndimage.distance_transform_edt(~solid, return_indices=True)
    red = side == "soviet"
    paints_ = ("drum_green", "drum_ochre") if red else ("drum_blue", "drum_ochre")
    # name, wide, deep, how many at most, what to do. Its back stands to the wall.
    choice = [("barrels", 1.5, 1.5, 2, lambda x, z, t, k: y_.barrels(m, x, ground, z, paints_[k % 2], t, 4)),
              ("crates", 1.2, 0.95, 2, lambda x, z, t, k: (y_.crate(m, x, ground, z, (1.1, 0.75, 0.8), t), y_.crate(m, x, ground + 0.75, z, (0.7, 0.5, 0.55), t + 0.3))),
              ("drum", 1.2, 0.8, 1, lambda x, z, t, k: y_.drum(m, x, ground, z, 0.55, 0.55, t + np.pi / 2)),
              ("seat", 1.7, 0.65, 1, lambda x, z, t, k: y_.seat(m, x, ground, z, t, 1.6)),
              ("bicycle", 1.8, 0.6, 1, lambda x, z, t, k: y_.bicycle(m, x - np.sin(t) * 0.05, ground, z - np.cos(t) * 0.05, t)),
              ("pots", 1.3, 0.45, 2, lambda x, z, t, k: y_.pots(m, x - np.cos(t) * 0.42, ground, z + np.sin(t) * 0.42, (np.cos(t), 0, -np.sin(t)), 3)),
              ("crate", 0.8, 0.7, 3, lambda x, z, t, k: y_.crate(m, x, ground, z, (0.75, 0.55, 0.6), t + 0.1)),
              ("barrel", 0.7, 0.65, 3, lambda x, z, t, k: y_.barrel(m, x, ground, z, "rusty" if k % 2 else paints_[0])),
              ("kennel", 1.7, 1.7, 1, lambda x, z, t, k: y_.kennel(m, x, ground, z, t)),
              ("coil", 0.7, 0.7, 1, lambda x, z, t, k: y_.gear.coil(m, x, ground, z, 0.26, 3))]
    if not red: choice.insert(3, ("trough", 2.3, 0.75, 1, lambda x, z, t, k: y_.trough(m, x, ground, z, 2.2, 0.62, t)))
    made, names = 0, []
    for turn in range(3):
        for what, wide, deep, most, put in choice:
            if made >= things or names.count(what) > turn or names.count(what) >= most: continue
            ok = np.argwhere(floor & ~taken & (np.abs(away * STEP - deep / 2 - 0.12) < 0.09))
            for i, j in ok[rng.permutation(len(ok))[:160]]:
                wi, wj = nearest[0][i, j], nearest[1][i, j]
                turned = np.arctan2(i - wi, j - wj)
                turned = round(turned / (np.pi / 8)) * np.pi / 8
                c, s = np.cos(turned), np.sin(turned)
                a, b = np.meshgrid(np.arange(-wide / 2, wide / 2 + 0.05, STEP), np.arange(-deep / 2, deep / 2 + 0.05, STEP))
                spots = cell(np.stack([centres[i] + a * c + b * s, centres[j] - a * s + b * c], -1))
                at = (spots[..., 0], spots[..., 1])
                if not floor[at].all() or taken[at].any(): continue
                put(centres[i], centres[j], turned, names.count(what))
                taken[at] = True
                made += 1
                names.append(what)
                break
    # Walls: a ray says whether the place is free.
    corners, polygons = [], []
    for p, *_ in faces:
        polygons.append(list(range(len(corners), len(corners) + len(p))))
        corners += p.tolist()
    tree = BVHTree.FromPolygons(corners, polygons)
    wide_walls = [(p, normal(p)) for p, material, part in faces if part == 0 and MADE.get(material, 0) in (0, 1, 8, 9, 10, 12) and abs(normal(p)[1]) < 0.2 and area(p) > 3 and p[:, 1].min() < ground + 1.6 and p[:, 1].max() > ground + 2.6 and np.ptp(p[:, 1]) > 1.8]
    used, hung = [], []

    def free(at, n, across, wide, high, out=0.45):
        """at: the middle of the thing, high above and below."""
        for a in np.linspace(-wide / 2, wide / 2, 4):
            for b in np.linspace(-high / 2, high / 2, 5):
                start = at + across * a + np.array([0, b, 0]) + n * out
                hit, face_way, which, far = tree.ray_cast(Vector(start), Vector(-n), 3)
                if hit is None or abs(far - out) > 0.10 or face_way @ Vector(n) < 0.96 or MADE.get(faces[which][1], 0) in (5, 7): return False    # nothing hangs over a window or a dark opening
        return all(np.linalg.norm(at - u) > (wide + w) / 2 + 0.15 or abs(at[1] - u[1]) > (high + h) / 2 + 0.1 for u, w, h in used)
    tops = lambda p: p[:, 1].max()
    metal = "blackwork" if red else "iron_sheet"
    kinds = ["downpipe", "cooler", "downpipe", "fuse", "habit", "ladder", "vent", "downpipe", "number", "cooler", "vent"]
    for what in kinds[:walls + 3]:
        if len(hung) >= walls or not wide_walls: break
        for _ in range(90):
            p, n = wide_walls[rng.integers(len(wide_walls))]
            if what in ("habit", "number") and n[2] < 0.5: continue
            if what in ("cooler", "fuse", "ladder", "vent") and n[2] > 0.5: continue
            n = unit([n[0], 0, n[2]])
            across = np.cross([0, 1, 0], n)
            reach, top = (p @ across).min(), tops(p)
            span = np.ptp(p @ across)
            t = reach + span * (rng.choice([0.07, 0.93]) if what == "downpipe" else rng.uniform(0.12, 0.88))
            wide, high, y = dict(downpipe=(0.3, top - ground - 0.7, (top + ground) / 2), cooler=(1.0, 0.8, min(top - 0.8, ground + 2.7)), fuse=(0.7, 1.2, ground + 1.6), habit=(1.0, 1.0, ground + 2.0), number=(0.8, 0.8, ground + 2.2),
                                 ladder=(0.6, top - ground - 0.5, (top + ground) / 2), vent=(0.8, 0.7, ground + 2.3))[what]
            if high <= 0.5 or y + high / 2 > top: continue
            # The wall may lean: a ray from outside tells where it is.
            start = across * t + n * (half + 2) + np.array([0, y, 0])
            hit, *_ = tree.ray_cast(Vector(start), Vector(-n), 3 * half)
            if hit is None: continue
            at = np.array(hit)
            if abs((at - p[0]) @ n) > 1.2 or not free(at, n, across, wide, high): continue
            if what == "downpipe": y_.downpipe(m, (at[0], at[2]), (n[0], n[2]), ground, top - 0.1, 0.08, metal)
            elif what == "cooler": y_.cooler(m, at, n)
            elif what == "fuse": y_.fuse_box(m, at, n, 0.55, 0.75, max(0.3, min(1.6, top - y - 0.6)))
            elif what == "habit": y_.poster(m, "habit", at, n, 0.9)
            elif what == "number": y_.poster(m, "number", at, n, 0.7, False)
            elif what == "ladder": y_.ladder(m, (at[0], at[2]), n, ground, top + 0.1, 0.46, top - ground > 4.5)
            else: y_.vent_box(m, at, n, 0.7, 0.5, metal)
            used.append((at, wide, high)), hung.append(what)
            break
    # Years of it: tyres before the gate, oil where something drips, rain down from the edges of its walls.
    for p, n in wide_walls:
        across = unit(np.cross([0, 1, 0], n))
        for t in np.arange(0.8, np.ptp(p @ across), 2.3):
            foot = p[np.argmin(p @ across)]
            at = foot + across * (t + rng.uniform(-0.4, 0.4))
            m.stain("water", [at[0], tops(p) - 0.05, at[2]], (tops(p) - ground) * rng.uniform(0.5, 1.0), rng.uniform(0.5, 1.1))
    for part, p in ((f[2], f[0]) for f in faces if f[1] in ("workshop", "black") and normal(f[0])[2] > 0.7 and np.ptp(f[0][:, 0]) > 2.2 and f[0][:, 1].min() < ground + 0.8):
        x = p[:, 0].mean()
        m.stain("tyres", [x + 0.4, ground, half], [x, ground, p[:, 2].max()], min(1.9, np.ptp(p[:, 0]) * 0.5)), m.stain("oil", [x - 0.6, ground, p[:, 2].max() + 1.6], 0.8)
    spots = np.argwhere(floor & ~solid)
    for i, j in spots[rng.permutation(len(spots))[:5]]: m.stain(rng.choice(["oil", "wet", "earth", "bare"]), [centres[i], ground, centres[j]], rng.uniform(0.5, 1.1))
    m.foot = ground if names or ground < 1.2 else 0.0
    m.sea = name in SEA
    print(f"  {name}: ground {ground}, " + ", ".join(names) + "; on its walls " + ", ".join(hung))
