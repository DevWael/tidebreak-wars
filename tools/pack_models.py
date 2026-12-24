#!/usr/bin/env python3
"""Turns the game-ready asset pack into the small files the game uses.

    pip install numpy pillow
    python3 tools/pack_models.py /path/to/Tidebreak-GameReady-v3

Models: one .glb per object with its levels of detail as the meshes level0 (finest) to level3. The skeleton is
replaced by a part number in the second UV set, so that hundreds of units can be drawn in one go and still turn
their turrets: UV2.x is the part (0 hull, 1 turret, 2 barrel, 3 fan or radar), UV2.y is 1 on team-coloured paint.

Soldiers have legs that walk (4 and 5 the left thigh and shin, 6 and 7 the right ones), and what has several rotors or
wheels counts them from 8 on. The joints are printed, for the list in game/UnitModels.cs.

Textures: two per object instead of four.
    colour  RGB base colour, A how much it glows
    detail  R and G normal, B roughness, A metal
"""
import json
import struct
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent.parent / "game" / "assets"
UNITS = ["halberd", "skiff-lancer", "lamplighter"]
# Later units: name in the game, folder in the pack, first level of detail to keep, texture size, what is added to it.
# Soldiers are small on the screen and there are many of them, so they start with a coarser level.
MORE_UNITS = [("riflemen", "concord/units/warden", 2, 1024, None), ("missile-team", "concord/units/warden", 2, 1024, "launcher"),
              ("engineers", "meridian/units/tinker", 2, 1024, None),
              ("hacker", "concord/units/warden", 2, 1024, "dish"), ("cracker", "ironward/units/conscript", 2, 1024, "dish"),
              ("gull", "concord/units/gull", 0, 1024, None), ("kestrel", "concord/units/kestrel", 0, 1024, None),
              ("conscripts", "ironward/units/conscript", 2, 1024, None), ("grenadiers", "ironward/units/conscript", 2, 1024, "launcher"),
              ("mule", "ironward/units/mule", 0, 1024, None), ("bulwark", "ironward/units/bulwark", 0, 2048, None),
              ("thunderhead", "ironward/units/thunderhead", 0, 1024, None), ("pike", "ironward/units/pike", 0, 1024, None),
              ("zeppelin", "ironward/units/zeppelin-forge", 0, 1024, None)]
# Buildings are larger and there are fewer of them, but nobody looks at one from as near as at a tank.
BUILDINGS = [("concord-hq", 2048), ("concord-power", 1024), ("concord-extractor", 1024), ("concord-hangar", 1024),
             ("concord-navalyard", 1024), ("concord-radar", 1024), ("concord-sentinel", 1024),
             ("concord-barracks", 1024), ("concord-airfield", 1024), ("concord-skyguard", 1024),
             ("concord-halo", 1024),
             ("ironward-bastion", 2048), ("ironward-furnace", 1024), ("ironward-extractor", 1024), ("ironward-hall", 1024),
             ("ironward-foundry", 1024), ("ironward-drydock", 1024), ("ironward-techworks", 1024), ("ironward-mast", 1024),
             ("ironward-pillbox", 1024), ("ironward-flak", 1024)]
LEGS = {"thigh_L": 4, "shin_L": 5, "thigh_R": 6, "shin_R": 7}
FIRST = {"concord-airfield": 1, "concord-halo": 1}  # these have more small parts than anybody can see
ROTORS = {"rotor_BL": 8, "rotor_BR": 9, "rotor_FL": 10, "rotor_FR": 11}
PART = LEGS | ROTORS | {"turret": 1, "gun": 1, "barrel": 2, "fan": 3, "radar": 3, "dish": 3, "door": 1, "gantry": 1, "rack": 1, "prop": 3}
# Object, first level of detail to keep, texture size.
SCENERY = [
    ("env-vent", 0, 1024), ("env-lighthouse", 0, 1024), ("env-shipwreck", 0, 1024), ("env-tide-station", 1, 1024),
    ("env-fishing-hut", 1, 1024), ("env-pier", 1, 1024), ("env-pontoon", 1, 1024), ("env-buoy", 1, 512),
    ("env-boulder", 1, 1024), ("env-rocks", 1, 1024), ("env-coral", 1, 1024), ("env-crates", 1, 512),
    ("env-drums", 1, 512), ("env-sandbags", 2, 512), ("env-salvage", 2, 1024), ("env-tank-wreck", 2, 1024),
    ("env-palm", 1, 1024), ("env-pine", 2, 512), ("env-pine-scorched", 2, 512), ("env-shrub", 2, 512),
]
PLANTS = ["env-palm", "env-pine", "env-shrub"]
LAYERS = ["sand", "grass", "rock", "wet"]
TYPES = {5120: "i1", 5121: "u1", 5122: "<i2", 5123: "<u2", 5125: "<u4", 5126: "<f4"}
WIDTH = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}


def read_glb(path):
    data = path.read_bytes()
    size = struct.unpack_from("<I", data, 12)[0]
    return json.loads(data[20:20 + size]), data[28 + size:]


def read(gltf, blob, index):
    accessor = gltf["accessors"][index]
    view = gltf["bufferViews"][accessor["bufferView"]]
    kind, width = np.dtype(TYPES[accessor["componentType"]]), WIDTH[accessor["type"]]
    start = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
    assert view.get("byteStride", kind.itemsize * width) == kind.itemsize * width
    return np.frombuffer(blob, kind, accessor["count"] * width, start).reshape(-1, width)


def load_level(path):
    """All parts of a model as one mesh: positions, normals, UVs, part and paint, triangles."""
    gltf, blob = read_glb(path)
    skin = gltf["skins"][0]["joints"] if "skins" in gltf else None
    pieces, start = [], 0
    for primitive in gltf["meshes"][0]["primitives"]:
        material = gltf["materials"][primitive["material"]]["name"]
        if "_FX_" in material:
            continue  # glass domes: too small to see from above
        at = primitive["attributes"]
        place, normal, uv = (read(gltf, blob, at[a]) for a in ("POSITION", "NORMAL", "TEXCOORD_0"))
        extra = np.zeros((len(place), 2), "<f4")
        extra[:, 1] = material.endswith("_Team")
        if skin:
            joints, weights = read(gltf, blob, at["JOINTS_0"]), read(gltf, blob, at["WEIGHTS_0"])
            names = [gltf["nodes"][j]["name"] for j in skin]
            bone = joints[np.arange(len(joints)), weights.argmax(1)]
            assert weights.max(1).min() > 0.999, f"{path}: soft weights"
            extra[:, 0] = np.array([PART.get(n, 0) for n in names])[bone]
        faces = read(gltf, blob, primitive["indices"]).astype("<u4").reshape(-1) + start
        pieces.append((place, normal, uv, extra, faces))
        start += len(place)
    return [np.concatenate(column) for column in zip(*pieces)]


def write_glb(path, levels, with_parts):
    gltf = {"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": list(range(len(levels)))}],
            "nodes": [], "meshes": [], "accessors": [], "bufferViews": [], "buffers": []}
    blob = bytearray()

    def add(array, kind, target):
        while len(blob) % 4:
            blob.append(0)
        gltf["bufferViews"].append({"buffer": 0, "byteOffset": len(blob), "byteLength": array.nbytes, "target": target})
        accessor = {"bufferView": len(gltf["bufferViews"]) - 1, "count": len(array), "type": kind,
                    "componentType": {"<f4": 5126, "<u2": 5123, "<u4": 5125}[array.dtype.str]}
        if kind == "VEC3":
            accessor |= {"min": array.min(0).tolist(), "max": array.max(0).tolist()}
        gltf["accessors"].append(accessor)
        blob.extend(array.tobytes())
        return len(gltf["accessors"]) - 1

    for level, (place, normal, uv, extra, faces) in levels:
        attributes = {"POSITION": add(place, "VEC3", 34962), "NORMAL": add(normal, "VEC3", 34962), "TEXCOORD_0": add(uv, "VEC2", 34962)}
        if with_parts:
            attributes["TEXCOORD_1"] = add(extra, "VEC2", 34962)
        faces = faces.astype("<u2") if len(place) < 65535 else faces
        gltf["meshes"].append({"name": f"level{level}", "primitives": [{"attributes": attributes, "indices": add(faces, "SCALAR", 34963)}]})
        gltf["nodes"].append({"name": f"level{level}", "mesh": len(gltf["meshes"]) - 1})
    gltf["buffers"].append({"byteLength": len(blob)})
    head = json.dumps(gltf, separators=(",", ":")).encode()
    head += b" " * (-len(head) % 4)
    blob.extend(b"\0" * (-len(blob) % 4))
    path.write_bytes(struct.pack("<4sII", b"glTF", 2, 28 + len(head) + len(blob)) + struct.pack("<I4s", len(head), b"JSON") + head +
                     struct.pack("<I4s", len(blob), b"BIN\0") + blob)


def tube(start, end, radius, sides=10, taper=1.0):
    """A closed tube as places, normals and triangles."""
    start, end = np.array(start, "f4"), np.array(end, "f4")
    way = (end - start) / np.linalg.norm(end - start)
    side = np.cross(way, [0, 1, 0] if abs(way[1]) < 0.9 else [1, 0, 0])
    side /= np.linalg.norm(side)
    up = np.cross(side, way)
    angle = np.arange(sides + 1) * 2 * np.pi / sides
    ring = np.cos(angle)[:, None] * side + np.sin(angle)[:, None] * up
    place = np.concatenate([start + ring * radius, end + ring * radius * taper, start + ring * radius, end + ring * radius * taper, [start], [end]])
    normal = np.concatenate([ring, ring, np.tile(-way, (sides + 1, 1)), np.tile(way, (sides + 1, 1)), [-way], [way]])
    n, faces = sides + 1, []
    for k in range(sides):
        faces += [k, k + 1, n + k, k + 1, n + k + 1, n + k, 4 * n, 2 * n + k + 1, 2 * n + k, 4 * n + 1, 3 * n + k, 3 * n + k + 1]
    return place, normal, faces


def box(middle, size, turn=None):
    """A box as places, normals and triangles."""
    place, normal, faces = [], [], []
    for axis in range(3):
        for sign in (-1, 1):
            a, b = (axis + 1) % 3, (axis + 2) % 3
            for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                corner = np.zeros(3)
                corner[axis], corner[a], corner[b] = sign, u, v
                place.append(corner * np.array(size) / 2)
                way = np.zeros(3)
                way[axis] = sign
                normal.append(way)
            first = len(place) - 4
            faces += [first, first + 1, first + 2, first, first + 2, first + 3] if sign > 0 else [first, first + 2, first + 1, first, first + 3, first + 2]
    place, normal = np.array(place, "f4"), np.array(normal, "f4")
    if turn is not None:
        place, normal = place @ turn.T, normal @ turn.T
    return place + np.array(middle, "f4"), normal, faces


def add_piece(mesh, piece, uv, part=0, paint=0):
    """Adds a shape to a mesh. All of it gets the colour that the texture has at one place."""
    place, normal, faces = piece
    # Every triangle looks to the side where its normals point.
    corners = np.array(faces).reshape(-1, 3)
    a, b, c = (place[corners[:, n]] for n in range(3))
    wrong = (np.cross(b - a, c - a) * normal[corners].sum(1)).sum(1) < 0
    corners[wrong] = corners[wrong][:, ::-1]
    faces = corners.reshape(-1)
    old = mesh[0]
    extra = np.tile(np.array([[part, paint]], "<f4"), (len(place), 1))
    spot = np.tile(np.array([uv], "<f4"), (len(place), 1))
    added = (place.astype("<f4"), normal.astype("<f4"), spot, extra, (np.array(faces) + len(old)).astype("<u4"))
    return [np.concatenate(pair) for pair in zip(mesh, added)]


def find_colour(folder, name, wanted):
    """The place in the texture whose surroundings are nearest to a colour, for pieces that are added."""
    small = np.asarray(Image.open(folder / "textures" / f"{name}_BaseColor.jpg").convert("RGB").resize((64, 64), Image.BOX)).astype(float)
    at = np.abs(small - np.array(wanted)).sum(2).argmin()
    return (at % 64 + 0.5) / 64, (at // 64 + 0.5) / 64


def add_launcher(mesh, folder, name):
    """A missile tube on the shoulder of a soldier, with its sight."""
    dark, pale = find_colour(folder, name, (40, 42, 46)), find_colour(folder, name, (225, 230, 235))
    mesh = add_piece(mesh, tube((-0.24, 1.52, -0.62), (-0.24, 1.62, 0.78), 0.085), find_colour(folder, name, (92, 96, 88)))
    mesh = add_piece(mesh, tube((-0.24, 1.585, 0.30), (-0.24, 1.595, 0.44), 0.091), pale, paint=1)
    mesh = add_piece(mesh, tube((-0.24, 1.505, -0.80), (-0.24, 1.525, -0.60), 0.125, taper=0.75), dark)
    mesh = add_piece(mesh, tube((-0.24, 1.61, 0.72), (-0.24, 1.63, 0.95), 0.105), dark)
    return add_piece(mesh, box((-0.36, 1.66, 0.22), (0.12, 0.16, 0.26)), dark)


def add_dish(mesh, folder, name):
    """What a hacker carries: a computer on the back with a dish that looks forward over the shoulder, an aerial, and a screen in the hand."""
    dark, pale = find_colour(folder, name, (40, 42, 46)), find_colour(folder, name, (225, 230, 235))
    mesh = add_piece(mesh, box((0, 1.33, -0.34), (0.46, 0.56, 0.24)), dark)
    mesh = add_piece(mesh, box((0, 1.33, -0.475), (0.34, 0.40, 0.03)), pale, paint=1)
    mesh = add_piece(mesh, tube((-0.17, 1.55, -0.36), (-0.17, 2.02, -0.30), 0.026), dark)
    mesh = add_piece(mesh, tube((-0.17, 2.02, -0.30), (-0.17, 2.10, -0.06), 0.05, taper=6.2), pale)
    mesh = add_piece(mesh, tube((-0.17, 2.04, -0.20), (-0.17, 2.16, 0.10), 0.022), dark)
    mesh = add_piece(mesh, tube((0.19, 1.55, -0.38), (0.19, 2.75, -0.44), 0.018), dark)
    return add_piece(mesh, box((0.02, 1.22, 0.46), (0.42, 0.05, 0.30)), pale, paint=1)


ADD = {"launcher": add_launcher, "dish": add_dish}


def thin_out(mesh, keep, grow):
    """An extra coarse level for plants: drops most leaves and enlarges the rest, so the outline stays full."""
    place, normal, uv, extra, faces = mesh
    triangles = faces.reshape(-1, 3)
    # Points at the same place belong together, even if the file lists them twice.
    _, same = np.unique(np.round(place, 4), axis=0, return_inverse=True)
    group = np.arange(same.max() + 1)
    corners = same.reshape(-1)[triangles]
    while True:
        low = group[corners].min(1)
        before = group.copy()
        for side in range(3):
            np.minimum.at(group, corners[:, side], low)
        group = group[group]
        if (group == before).all():
            break
    part = group[corners[:, 0]]
    names, count = np.unique(part, return_counts=True)
    trunk = names[count > max(60, count.max() * 0.5)]
    order = {name: n for n, name in enumerate(n for n in names if n not in set(trunk))}
    chosen = np.array([name in set(trunk) or (order[name] * 0.618034) % 1 < keep for name in names])
    of_point = np.full(len(place), -1)
    of_point[triangles.reshape(-1)] = np.repeat(part, 3)
    place = place.copy()
    for name in names[chosen]:
        if name in order:
            mine = of_point == name
            middle = place[mine].mean(0)
            place[mine] = middle + (place[mine] - middle) * grow
    left = triangles[np.isin(part, names[chosen])].reshape(-1)
    used, index = np.unique(left, return_inverse=True)
    return [place[used].astype("<f4"), normal[used], uv[used], extra[used], index.astype("<u4").reshape(-1)]


def image(path, size, mode="RGB"):
    picture = Image.open(path).convert(mode)
    return np.asarray(picture if picture.width == size else picture.resize((size, size), Image.LANCZOS))


def save(path, pixels, quality=90):
    Image.fromarray(pixels).save(path, method=4, quality=quality, exact=True, alpha_quality=95)


# Where red paint gives way to dark steel, so that red is the accent and not everything. For each triangle: its middle, the
# way it faces, and its part (1 and 2 turn with the turret). The front, the turret and the edges of the roof stay red.
STEEL = {
    "bulwark": lambda at, way, part: (part == 0) & ((np.abs(way[:, 0]) > 0.6) | (np.abs(at[:, 0]) < 1.5) & (at[:, 2] < 0.4)),
    "mule": lambda at, way, part: (part == 0) & ((np.abs(way[:, 0]) > 0.6) & (at[:, 1] < 2.0) | (way[:, 1] > 0.5) & (at[:, 2] < -0.4) & (np.abs(at[:, 0]) < 0.55)),
}


def bare_steel(colour, mesh, rule):
    """Takes the red paint off some triangles of a model. Everything else on them, such as rust, bolts and numbers, stays."""
    place, normal, uv, extra, faces = mesh
    corners, size = faces.reshape(-1, 3), colour.shape[0]
    chosen = rule(place[corners].mean(1), normal[corners].mean(1), extra[corners[:, 0], 0])
    picture = Image.new("L", (size, size))
    pen = ImageDraw.Draw(picture)
    for triangle in corners[chosen]:
        pen.polygon([tuple(p) for p in uv[triangle] % 1.0001 * size], fill=255, outline=255)
    c = colour.astype(float)
    red = np.clip((c[..., 0] - 1.7 * np.maximum(c[..., 1], c[..., 2])) / 12, 0, 1) * (np.asarray(picture) > 0)
    grey = (c @ np.array([0.45, 0.45, 0.10]))[..., None] * np.array([0.72, 0.75, 0.80])
    return (c + (grey - c) * red[..., None]).round().astype("u1")


def pack_textures(folder, name, out, size, mesh=None):
    part = lambda kind: image(folder / "textures" / f"{name}_{kind}.jpg", size)
    colour, normal, orm = part("BaseColor"), part("Normal"), part("ORM")
    glow = part("Emissive") if (folder / "textures" / f"{name}_Emissive.jpg").exists() else np.zeros_like(colour)
    light = glow.max(2)
    if name in STEEL:
        colour = bare_steel(colour, mesh, STEEL[name])
    # Where something glows, show the colour of the glow.
    colour = np.where(light[..., None] > 40, glow, colour)
    save(out.with_name(out.name + "_colour.webp"), np.dstack([colour, light]))
    save(out.with_name(out.name + "_detail.webp"), np.dstack([normal[..., :2], orm[..., 1:]]), 95)


def pack_object(folder, name, out, first, size, unit, add=None):
    out.parent.mkdir(parents=True, exist_ok=True)
    levels = [(n, load_level(folder / (name + (f"_LOD{n}" if n else "") + ".glb"))) for n in range(first, 4)]
    if add:
        levels = [(n, ADD[add](mesh, folder, name)) for n, mesh in levels]
    if name in PLANTS:
        levels.append((4, thin_out(levels[-1][1], 0.38, 1.55)))
    write_glb(out.with_suffix(".glb"), levels, unit)
    pack_textures(folder, name, out, size, levels[0][1])
    return f"{name}: triangles " + ", ".join(str(len(mesh[4]) // 3) for _, mesh in levels)


def pack_ground(folder, out):
    """Four layers in one picture, two by two: sand, grass, rock, wet sand."""
    out.mkdir(parents=True, exist_ok=True)
    grid = lambda parts: np.vstack([np.hstack(parts[:2]), np.hstack(parts[2:])])
    colour, detail = [], []
    for layer in LAYERS:
        part = lambda kind, end="jpg", mode="RGB": image(folder / "_layers" / f"layer_{layer}_{kind}.{end}", 1024, mode)
        height = np.asarray(Image.open(folder / "_layers" / f"layer_{layer}_Height.png")).astype(float)
        height = height if height.ndim == 2 else height[..., 0]
        height = (height - height.min()) / max(1, np.ptp(height)) * 255
        orm = part("ORM")
        colour.append(np.dstack([part("BaseColor"), height.astype("u1")]))
        detail.append(np.dstack([part("Normal")[..., :2], orm[..., 1], orm[..., 0]]))
    save(out / "ground_colour.webp", grid(colour))
    save(out / "ground_detail.webp", grid(detail), 95)
    return "ground"


def pack_water(folder, out):
    """The eight-second wave loop as 4 x 4 frames: R and G normal, B whitecaps."""
    out.mkdir(parents=True, exist_ok=True)
    textures = folder / "terrain-water" / "textures"
    normal = image(textures / "terrain-water_Normal_Flipbook_4x4.jpg", 2048)
    caps = image(textures / "terrain-water_Whitecaps_Flipbook_4x4.jpg", 2048, "L")
    save(out / "waves.webp", np.dstack([normal[..., :2], caps]), 95)
    save(out / "foam.webp", image(textures / "terrain-water_Foam.png", 1024, "L"))
    return "water"


def write_import_settings():
    """Tells Godot to compress the textures for graphics cards and to leave the meshes as they are."""
    texture = {"compress/mode": 2, "compress/high_quality": "true", "mipmaps/generate": "true"}
    for path in OUT.rglob("*"):
        if path.suffix == ".glb":
            kind, settings = "scene", {"meshes/generate_lods": "false", "meshes/create_shadow_meshes": "false", "meshes/light_baking": 0, "animation/import": "false"}
        elif path.stem in ("ground_colour", "ground_detail", "waves") and path.suffix == ".webp":
            side = 4 if path.stem == "waves" else 2
            kind, settings = "2d_array_texture", texture | {"slices/horizontal": side, "slices/vertical": side}
        elif path.suffix == ".webp":
            kind, settings = "texture", texture | {"process/fix_alpha_border": "false", "detect_3d/compress_to": 0}
        else:
            continue
        note = path.with_name(path.name + ".import")
        if not note.exists():
            note.write_text(f'[remap]\n\nimporter="{kind}"\n\n[params]\n\n' + "".join(f"{key}={value}\n" for key, value in settings.items()))


def main():
    pack = Path(sys.argv[1])
    only = set(sys.argv[2:])
    jobs = [(pack_object, pack / "concord/units" / u, u, OUT / "units" / u, 0, 2048, True) for u in UNITS]
    jobs += [(pack_object, pack / place, place.split("/")[-1], OUT / "units" / n, first, size, True, add) for n, place, first, size, add in MORE_UNITS]
    jobs += [(pack_object, pack / b.split("-")[0] / "structures" / b, b, OUT / "buildings" / b, FIRST.get(b, 0), size, True) for b, size in BUILDINGS]
    jobs += [(pack_object, pack / "environment" / n, n, OUT / "scenery" / n[4:], first, size, False) for n, first, size in SCENERY]
    jobs += [(pack_ground, pack / "terrain", OUT / "terrain"), (pack_water, pack / "terrain", OUT / "terrain")]
    with ThreadPoolExecutor(3) as pool:
        for done in pool.map(lambda job: job[0](*job[1:]), [j for j in jobs if not only or any(o in str(j) for o in only)]):
            print(done)
    write_import_settings()


if __name__ == "__main__":
    main()
