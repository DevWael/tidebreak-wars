"""Works out the light around things, which the game only reads: docs/ground-light.md.
  /opt/blender/bin/python tools/blender/light.py things            around each building, house, tower and wreck: game/maps/things.light
  /opt/blender/bin/python tools/blender/light.py land [NAME ...]   on the land of each map: game/maps/NAME.light
Two things are baked. How much of the sky a place sees, under a white sky. And what light walls, cliffs and rocks throw back when the sun shines on them,
as a part of what flat ground gets from the sun. A thing can fall, so its light is in a stamp of its own and is taken away with it."""
import gzip
import io
import json
import math
import struct
import subprocess
import sys
import tempfile
import time
from pathlib import Path

import bpy
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
CELLS, REACH = 48, 9.0          # points of a stamp along a side, and how many m it goes beyond the thing
APART = 260.0                   # m between two things while they are baked together
PITCH = math.radians(44)        # how high the sun stands for the stamps
MOST = 0.5                      # the brightest light that comes back, in parts of the sun
FINE = 2                        # m for each point of a land
ROCKS = ("boulder", "rocks")    # they never fall: they belong to the land


# ---- Shapes ----

def shape_of(path, level="level2"):
    """Points in m (east, up, south), triangles, places in the picture."""
    data = path.read_bytes()
    long = struct.unpack("<I", data[12:16])[0]
    told, rest = json.loads(data[20:20 + long]), data[28 + long:]
    meshes = {m["name"]: m for m in told["meshes"]}
    part = meshes.get(level, told["meshes"][-1])["primitives"][0]

    def read(number):
        a = told["accessors"][number]
        view = told["bufferViews"][a["bufferView"]]
        kind = {5120: "i1", 5121: "u1", 5122: "<i2", 5123: "<u2", 5125: "<u4", 5126: "<f4"}[a["componentType"]]
        many = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
        size, begin = np.dtype(kind).itemsize * many, view.get("byteOffset", 0) + a.get("byteOffset", 0)
        step = view.get("byteStride", size)
        raw = np.frombuffer(rest, "u1", count=step * (a["count"] - 1) + size, offset=begin)
        rows = np.lib.stride_tricks.as_strided(raw, (a["count"], size), (step, 1)).copy().view(kind).reshape(a["count"], many)
        return rows / float(np.iinfo(kind).max) if a.get("normalized") else rows

    at = part["attributes"]
    points = read(at["POSITION"]).astype("f4")
    uv = read(at["TEXCOORD_0"]).astype("f4") if "TEXCOORD_0" in at else np.zeros((len(points), 2), "f4")
    return points, read(part["indices"]).reshape(-1, 3).astype("i4"), uv


def put(name, points, triangles, colours):
    """An object of single triangles, each with one colour."""
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(np.stack([points[:, 0], -points[:, 2], points[:, 1]], 1), [], triangles)
    paint = mesh.color_attributes.new("paint", "FLOAT_COLOR", "CORNER")
    paint.data.foreach_set("color", np.repeat(np.concatenate([colours, np.ones((len(colours), 1))], 1), 3, 0).astype("f4").ravel())
    mesh.materials.append(painted())
    thing = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(thing)
    return thing


def painted():
    if "painted" in bpy.data.materials:
        return bpy.data.materials["painted"]
    made = bpy.data.materials.new("painted")
    made.use_nodes = True
    tree = made.node_tree
    tree.nodes.clear()
    colour, skin, out = tree.nodes.new("ShaderNodeVertexColor"), tree.nodes.new("ShaderNodeBsdfDiffuse"), tree.nodes.new("ShaderNodeOutputMaterial")
    colour.layer_name = "paint"
    tree.links.new(colour.outputs["Color"], skin.inputs["Color"])
    tree.links.new(skin.outputs[0], out.inputs[0])
    return made


def linear(picture):
    return np.where(picture <= 0.04045, picture / 12.92, ((picture + 0.055) / 1.055) ** 2.4)


def colours_of(path, uv, triangles):
    picture = linear(np.asarray(Image.open(path).convert("RGB").resize((256, 256), Image.BOX)) / 255.0)
    middle = uv[triangles].mean(1) % 1.0
    return picture[np.minimum((middle[:, 1] * 256).astype(int), 255), np.minimum((middle[:, 0] * 256).astype(int), 255)]


# ---- Baking ----

def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.use_denoising = False
    scene.cycles.max_bounces = 4
    scene.world = bpy.data.worlds.new("sky")
    scene.world.use_nodes = True
    return scene


def bake(sheet, wide, high, samples, sun=None):
    """What the sheet gets, one number for each colour. sun: (yaw, pitch) as in the game, or None for a white sky."""
    scene = bpy.context.scene
    sky = scene.world.node_tree.nodes["Background"].inputs
    sky["Color"].default_value, sky["Strength"].default_value = (1, 1, 1, 1), 0.0 if sun else 1.0
    for old in [o for o in scene.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(old)
    if sun:
        lamp = bpy.data.lights.new("sun", "SUN")
        lamp.energy, lamp.angle = math.pi, 0.01
        lit = bpy.data.objects.new("sun", lamp)
        yaw, pitch = sun
        # The game: to the sun is (sin yaw cos pitch, sin pitch, cos yaw cos pitch). Blender has south as -y and up as z, and a lamp shines along its -z.
        from mathutils import Vector
        lit.rotation_mode = "QUATERNION"
        lit.rotation_quaternion = Vector((math.sin(yaw) * math.cos(pitch), -math.cos(yaw) * math.cos(pitch), math.sin(pitch))).to_track_quat("Z", "Y")
        bpy.context.collection.objects.link(lit)
    picture = bpy.data.images.new("baked", wide, high, float_buffer=True, is_data=True)
    paint = sheet.data.materials[0].node_tree.nodes
    paint["baked"].image = picture
    paint.active = paint["baked"]
    bpy.ops.object.select_all(action="DESELECT")
    sheet.select_set(True)
    bpy.context.view_layer.objects.active = sheet
    scene.cycles.samples = samples
    bpy.ops.object.bake(type="DIFFUSE", pass_filter={"INDIRECT"} if sun else {"DIRECT", "INDIRECT"}, margin=0, use_clear=True)
    out = np.empty(wide * high * 4, "f4")
    picture.pixels.foreach_get(out)
    bpy.data.images.remove(picture)
    out = out.reshape(high, wide, 4)[::-1, :, :3]     # the first row lies in the north
    return out / math.sin(sun[1]) if sun else out


def sheet_paint(colour_layer=False):
    made = bpy.data.materials.new("sheet")
    made.use_nodes = True
    tree = made.node_tree
    tree.nodes.clear()
    skin, out, picture = tree.nodes.new("ShaderNodeBsdfDiffuse"), tree.nodes.new("ShaderNodeOutputMaterial"), tree.nodes.new("ShaderNodeTexImage")
    skin.inputs["Color"].default_value = (0.22, 0.20, 0.14, 1)
    if colour_layer:
        colour = tree.nodes.new("ShaderNodeVertexColor")
        colour.layer_name = "paint"
        tree.links.new(colour.outputs["Color"], skin.inputs["Color"])
    tree.links.new(skin.outputs[0], out.inputs[0])
    picture.name = "baked"
    return made


def soft(picture, times=1):
    for _ in range(times):
        for axis in (0, 1):
            wide = np.pad(picture, [(1, 1) if a == axis else (0, 0) for a in range(picture.ndim)], "edge")
            take = lambda a, b: wide[tuple(slice(a, b) if n == axis else slice(None) for n in range(picture.ndim))]
            picture = 0.25 * take(0, -2) + 0.5 * take(1, -1) + 0.25 * take(2, None)
    return picture


# ---- Things ----

def things():
    began, names = time.time(), []
    for folder in ("buildings", "scenery"):
        for path in sorted((ROOT / "game/assets" / folder).glob("*.glb")):
            if path.stem not in ROCKS and path.stem not in ("isle", "sheep", "salvage", "bridge-broken", "bridge-end", "bridge-pier", "bridge-span"):
                names.append((folder, path))
    fresh()
    across = math.ceil(math.sqrt(len(names)))
    corners, faces, places, told = [], [], [], []
    for n, (folder, path) in enumerate(names):
        points, triangles, uv = shape_of(path)
        half = float(max(abs(points[:, 0]).max(), abs(points[:, 2]).max())) + REACH
        middle = np.array([n % across * APART, 0, n // across * APART], "f4")
        put(path.stem, points + middle, triangles, colours_of(path.with_name(path.stem + "_colour.webp"), uv, triangles))
        x, z = middle[0], middle[2]
        corners += [(x - half, -(z - half), 0.0), (x + half, -(z - half), 0.0), (x + half, -(z + half), 0.0), (x - half, -(z + half), 0.0)]
        faces.append(tuple(range(4 * n + 3, 4 * n - 1, -1)))
        u, v, s = n % across / across, 1 - n // across / across, 1 / across
        places += [(u, v - s), (u + s, v - s), (u + s, v), (u, v)]     # as the corners of the face: from the last to the first
        told.append((folder, path.stem, half))
    mesh = bpy.data.meshes.new("sheet")
    mesh.from_pydata(corners, [], faces)
    mesh.uv_layers.new().data.foreach_set("uv", np.array(places, "f4").ravel())
    mesh.materials.append(sheet_paint())
    sheet = bpy.data.objects.new("sheet", mesh)
    bpy.context.collection.objects.link(sheet)
    side = across * CELLS
    sky = bake(sheet, side, side, 512)
    suns = [bake(sheet, side, side, 512, (yaw, PITCH)) for yaw in (math.pi / 2, 0.0, -math.pi / 2, math.pi)]     # from the east, south, west, north
    out = io.BytesIO()
    out.write(struct.pack("<4sHH", b"LITE", len(told), CELLS))
    for n, (folder, name, half) in enumerate(told):
        cut = lambda p: p[n // across * CELLS:(n // across + 1) * CELLS, n % across * CELLS:(n % across + 1) * CELLS]
        open_, back = cut(sky).mean(2), [cut(s) for s in suns]
        hidden = open_ < 0.03     # under its walls. Nobody sees that, but the light beside it must not fade into the black.
        while hidden.any() and not hidden.all():
            known = (~hidden).astype("f4")
            near = lambda p: sum(np.roll(p * known, (a, b), (0, 1)) for a in (-1, 0, 1) for b in (-1, 0, 1))
            many = near(np.ones_like(known))
            now = hidden & (many > 0)
            for p in (open_, *(b[..., c] for b in back for c in range(3))):
                p[now] = (near(p) / np.maximum(many, 1))[now]
            hidden &= ~now
        # Towards the rim nothing is left, so that a stamp has no edge.
        far = np.abs((np.arange(CELLS) + 0.5) / CELLS * 2 - 1)
        ends = np.clip((1 - np.maximum(far[:, None], far[None])) * 6, 0, 1)
        open_ = 1 - (1 - np.minimum(soft(open_), 1)) * ends
        back = [soft(b) * ends[..., None] for b in back]
        whole = np.maximum(sum(back).sum((0, 1)), 1e-6)
        tint = whole / whole.max()
        raw = name.encode()
        out.write(struct.pack("<B", len(raw)) + raw + struct.pack("<f3B", half, *np.rint(tint * 255).astype(int)))
        for plane in (open_, *(np.sqrt(np.clip(b.max(2) / MOST, 0, 1)) for b in back)):
            out.write((np.rint(plane * 63) * 255 / 63).astype("u1").tobytes())     # few steps pack well
        if "--told" in sys.argv:
            print(f"{name:24} {2 * half:5.1f} m, sky at least {open_.min():.2f}, light back at most {max(b.max() for b in back):.2f}")
    path = ROOT / "game/maps/things.light"
    path.write_bytes(gzip.compress(out.getvalue(), 9, mtime=0))
    print(f"{len(told)} things in {time.time() - began:.0f} s, {path.stat().st_size / 1024:.0f} KB")


# ---- Land ----

def view_of(name):
    """Size, heights in m, colours, look and things of a map: see write_view in tools/maps/pack.py. MapPress gives the form that Python can read."""
    with tempfile.TemporaryDirectory() as folder:
        subprocess.run(["dotnet", "run", "-c", "Release", "--project", str(ROOT / "src/MapPress"), "--", "plain", str(ROOT / f"game/maps/{name}.view"), folder], check=True)
        data = (Path(folder) / f"{name}.view").read_bytes()
    wide, high = struct.unpack("<HH", data[4:8])
    chunks, at = [], 16
    while at < len(data):
        long = struct.unpack("<I", data[at:at + 4])[0]
        chunks.append(data[at + 4:at + 4 + long])
        at += 4 + long
    height = np.cumsum(np.frombuffer(gzip.decompress(chunks[0]), "<i2").reshape(high, wide), axis=1, dtype="<i2") / 100.0
    colour = np.asarray(Image.open(io.BytesIO(chunks[1])).convert("RGB")) / 255.0
    raw, names, at = gzip.decompress(chunks[4]), [], 1
    for _ in range(raw[0]):
        names.append(raw[at + 1:at + 1 + raw[at]].decode())
        at += 1 + raw[at]
    many = struct.unpack("<i", raw[at:at + 4])[0]
    rows = [struct.unpack("<B5f", raw[at + 4 + 21 * n:at + 25 + 21 * n]) for n in range(many)]
    return wide, high, height, colour, json.loads(chunks[5] or b"{}"), [(names[r[0]], *r[1:]) for r in rows]


def land(name):
    began = time.time()
    wide, high, height, colour, look, standing = view_of(name)
    pitch, yaw = (look.get("sun") or [-44, -92])[:2]
    fresh()
    w, h = wide // FINE, high // FINE
    small = height[:h * FINE, :w * FINE].reshape(h, FINE, w, FINE).mean((1, 3))
    small = np.maximum(small, -1.0)     # light does not come up from the deep sea
    tone = linear(np.asarray(Image.fromarray(np.rint(colour * 255).astype("u1")).resize((w, h), Image.BOX)) / 255.0)
    x, z = np.meshgrid((np.arange(w) + 0.5) * FINE, (np.arange(h) + 0.5) * FINE)
    points = np.stack([x, -z, small], -1).reshape(-1, 3)
    n = np.arange(w * h).reshape(h, w)
    faces = np.stack([n[1:, :-1], n[1:, 1:], n[:-1, 1:], n[:-1, :-1]], -1).reshape(-1, 4)
    mesh = bpy.data.meshes.new("land")
    mesh.vertices.add(len(points))
    mesh.vertices.foreach_set("co", points.astype("f4").ravel())
    mesh.loops.add(faces.size)
    mesh.loops.foreach_set("vertex_index", faces.astype("i4").ravel())
    mesh.polygons.add(len(faces))
    mesh.polygons.foreach_set("loop_start", np.arange(0, faces.size, 4, "i4"))
    uv = mesh.uv_layers.new()
    flat = points[faces.ravel()]
    uv.data.foreach_set("uv", np.stack([flat[:, 0] / (w * FINE), 1 + flat[:, 1] / (h * FINE)], 1).astype("f4").ravel())
    paint = mesh.color_attributes.new("paint", "FLOAT_COLOR", "POINT")
    paint.data.foreach_set("color", np.concatenate([tone.reshape(-1, 3), np.ones((w * h, 1))], 1).astype("f4").ravel())
    mesh.materials.append(sheet_paint(True))
    mesh.polygons.foreach_set("use_smooth", np.ones(len(faces), bool))
    mesh.update(calc_edges=True)
    sheet = bpy.data.objects.new("land", mesh)
    bpy.context.collection.objects.link(sheet)
    kept, count = {}, 0
    for kind, east, south, size, turn, sink in standing:
        if kind not in ROCKS or size < 0.8:
            continue
        if kind not in kept:
            path = ROOT / f"game/assets/scenery/{kind}.glb"
            p, t, places = shape_of(path, "level3")
            kept[kind] = put(kind, p, t, colours_of(path.with_name(kind + "_colour.webp"), places, t)).data
        rock = bpy.data.objects.new("rock", kept[kind])
        column, row = min(max(int((east + 320) / FINE), 0), w - 1), min(max(int((south + 320) / FINE), 0), h - 1)
        rock.location, rock.scale, rock.rotation_euler = (east + 320, -(south + 320), small[row, column] - sink), (size,) * 3, (0, 0, turn)
        bpy.context.collection.objects.link(rock)
        count += 1
    for kind in kept:     # the first of each stands in the corner of the world
        bpy.data.objects.remove(bpy.data.objects[kind])
    samples = 96
    sky = np.minimum(bake(sheet, w, h, samples).mean(2), 1.0)
    back = bake(sheet, w, h, samples, (math.radians(yaw), math.radians(-pitch)))
    # A place under a rock is black, and nobody sees it.
    sky, back = soft(np.maximum(sky, 0.25), 2), soft(back, 2)
    out = np.dstack([np.rint(np.sqrt(np.clip(back / MOST, 0, 1)) * 255), np.rint(sky * 63) * 255 / 63]).astype("u1")
    packed = io.BytesIO()
    Image.fromarray(out, "RGBA").save(packed, "WEBP", quality=82, alpha_quality=80, method=6, exact=True)
    path = ROOT / f"game/maps/{name}.light"
    path.write_bytes(packed.getvalue())
    print(f"{name}: {w} x {h}, {count} rocks, sky {sky.min():.2f} to {sky.max():.2f}, light back up to {back.max():.2f}, {time.time() - began:.0f} s, {path.stat().st_size / 1024:.0f} KB", flush=True)


if __name__ == "__main__":
    words = [a for a in sys.argv[1:] if not a.startswith("--")]
    if words[:1] == ["things"]:
        things()
    elif words[:1] == ["land"]:
        for name in words[1:] or sorted(p.stem for p in (ROOT / "game/maps").glob("*.view") if p.stem not in ("armoury", "conquest")):
            land(name)
    else:
        sys.exit(__doc__)
