#!/usr/bin/env python3
"""Development only: shows soldiers without the game, as they stand while they are made or in the middle of a movement.

    /opt/blender/bin/python tools/soldiers/look.py FOLDER OUT.png NAME[:STYLE/MOVE/PART] ...     PART: 0 to 1
    ... --size=360 --turn=35 --steep=12 --level=0 --far=1 --columns=6 --side=ff3020 --coat=8090a0 --one=1 (which man of the squad)
"""
import json
import struct
import sys
from pathlib import Path

import body  # noqa: F401  brings Blender
import bpy
import numpy as np
from PIL import Image

import kit
import moves
import posts  # noqa: F401  the crews
from rig import BONES, of_quat


def option(name, usual):
    return next((a.split("=", 1)[1] for a in sys.argv if a.startswith(f"--{name}=")), usual)


def read(path, level):
    data = path.read_bytes()
    size = struct.unpack("<I", data[12:16])[0]
    head, blob = json.loads(data[20:20 + size]), data[28 + size:]
    names = {m["name"]: m for m in head["meshes"]}
    mesh = next(names[f"level{n}"] for n in range(level, 4) if f"level{n}" in names)["primitives"][0]

    def get(index):
        a = head["accessors"][index]
        v = head["bufferViews"][a["bufferView"]]
        kind = {5126: "<f4", 5123: "<u2", 5125: "<u4"}[a["componentType"]]
        wide = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[a["type"]]
        return np.frombuffer(blob, kind, a["count"] * wide, v["byteOffset"]).reshape(a["count"], wide)
    a = mesh["attributes"]
    return get(a["POSITION"]), get(a["NORMAL"]), get(a["TEXCOORD_0"]), get(a["TEXCOORD_1"]), get(mesh["indices"]).reshape(-1, 3)


def posed(points, normals, extra, row):
    a, b = extra[:, 0].astype(int) % 32, extra[:, 0].astype(int) // 32
    w = (extra[:, 1] % 1) / 0.9
    r = np.array([of_quat(q[:4]) for q in row])
    move = lambda bone: (np.einsum("nij,nj->ni", r[bone], points) + row[bone, 4:7], np.einsum("nij,nj->ni", r[bone], normals))
    (p, n), (q, m) = move(a), move(b)
    return p * (1 - w)[:, None] + q * w[:, None], n * (1 - w)[:, None] + m * w[:, None]


def main():
    folder, out, *names = [a for a in sys.argv[1:] if not a.startswith("--")]
    size, turn, steep, level = int(option("size", "360")), np.radians(float(option("turn", "35"))), np.radians(float(option("steep", "12"))), int(option("level", "0"))
    colour = lambda text: np.array([(int(text[k:k + 2], 16) / 255) ** 2.2 for k in (0, 2, 4)])
    side, coat, one = colour(option("side", "2f6fe0")), colour(option("coat", "8b98a8")), int(option("one", "1"))
    pictures, shot = [], out + ".part.png"
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine, scene.cycles.device, scene.cycles.samples, scene.cycles.use_denoising = "CYCLES", "CPU", int(option("rays", "12")), False
    scene.render.resolution_x, scene.render.resolution_y, scene.view_settings.view_transform = size, size, "AgX"
    world = scene.world = bpy.data.worlds.new("sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value, world.node_tree.nodes["Background"].inputs[1].default_value = (0.42, 0.50, 0.60, 1), 0.9
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy, sun.data.color, sun.data.angle = 4.2, (1, 0.90, 0.76), 0.03
    from mathutils import Matrix, Vector
    sun.rotation_mode = "QUATERNION"
    sun.rotation_quaternion = Vector((0.45, 0.85, 0.75)).to_track_quat("Z", "Y")
    scene.collection.objects.link(sun)
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    camera.data.type, camera.data.ortho_scale = "ORTHO", float(option("wide", "2.5"))
    scene.collection.objects.link(camera)
    scene.camera = camera
    floor = kit._object("floor", np.array([[[-9, 0, -9], [0, 0, 18], [9, 0, -9]]], float), np.zeros((1, 3, 3)) + [0, 1, 0])
    ground = bpy.data.materials.new("ground")
    ground.use_nodes = True
    ground.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.32, 0.27, 0.20, 1)
    floor.data.materials.append(ground)
    land = int(option("land", "10"))    # the country, for the cap of the second man
    kept, skins = {}, {}
    for name in names:
        name, _, how = name.partition(":")
        name, _, man = name.partition("@")    # NAME@2: the second of the squad
        one = int(man or option("one", "1"))
        file = Path(folder) / name
        if name not in kept:
            kept[name] = read(file.with_suffix(".glb"), level)
            parts = np.asarray(Image.open(f"{file}_colour.webp").convert("RGBA")).astype("f4") / 255
            detail = np.asarray(Image.open(f"{file}_detail.webp").convert("RGBA")).astype("f4") / 255
            looks = []
            for kind in range(4):
                skin = bpy.data.materials.new(f"{name}{kind}")
                skin.use_nodes = True
                nodes, links = skin.node_tree.nodes, skin.node_tree.links
                paint = parts[..., :3] ** 2.2 * {0: np.ones(3), 1: side * 1.25, 2: coat * 1.3, 3: np.array([1.05, 0.62, 0.42])}[kind]
                for what, pixels, to in (("c", np.dstack([paint, parts[..., 3]]), "Base Color"), ("d", detail, None)):
                    image = bpy.data.images.new(name + what, parts.shape[1], parts.shape[0], alpha=True, float_buffer=True)
                    image.colorspace_settings.name = "Non-Color"
                    image.pixels.foreach_set(pixels[::-1].astype("f4").reshape(-1))
                    node = nodes.new("ShaderNodeTexImage")
                    node.image = image
                    shader = nodes["Principled BSDF"]
                    if to:
                        links.new(node.outputs[0], shader.inputs[to])
                        links.new(node.outputs[0], shader.inputs["Emission Color"])
                        links.new(node.outputs[1], shader.inputs["Emission Strength"])
                    else:
                        apart = nodes.new("ShaderNodeSeparateColor")
                        links.new(node.outputs[0], apart.inputs[0])
                        links.new(apart.outputs[2], shader.inputs["Roughness"])
                        links.new(node.outputs[1], shader.inputs["Metallic"])
                        join = nodes.new("ShaderNodeCombineColor")
                        links.new(apart.outputs[0], join.inputs[0])
                        links.new(apart.outputs[1], join.inputs[1])
                        join.inputs[2].default_value = 1
                        bump = nodes.new("ShaderNodeNormalMap")
                        links.new(join.outputs[0], bump.inputs["Color"])
                        links.new(bump.outputs[0], shader.inputs["Normal"])
                looks.append(skin)
            skins[name] = looks
        points, normals, uv, extra, faces = kept[name]
        which = (extra[:, 1] // 8).astype(int)
        shown = (which == 0) | (which == one) | (which == 4) & (one != 1) | (which == 5) & (one != 2) | (which == 6) & (one in (1, 4)) | (which == 7) & (one == 4) | (which >= 8) & (one == 2) & ((which == 8 + land) | (which == 18) & (land > 4) | (which == 19) & ((land < 6) | (land > 9)))
        faces = faces[shown[faces[:, 0]]]
        if how:
            style, move, part = how.split("/")
            points, normals = posed(points, normals, extra, moves.at(style, move, float(part)))
        thing = kit._object("man", points[faces], normals[faces], None, uv[faces] * [1, -1] + [0, 1])
        for skin in skins[name]:
            thing.data.materials.append(skin)
        thing.data.polygons.foreach_set("material_index", (extra[faces[:, 0], 1].astype(int) % 8).astype("i4"))
        middle = Vector((float(option("x", "0")), float(option("y", "0.98")), 0))
        way = Vector((np.sin(turn) * np.cos(steep), np.sin(steep), np.cos(turn) * np.cos(steep)))
        up = Vector((0, 1, 0)) if steep < 1.5 else Vector((0, 0, -1))
        right = up.cross(way).normalized()
        camera.matrix_world = Matrix.Translation(middle + way * 8) @ Matrix((right, way.cross(right), way)).transposed().to_4x4()
        scene.render.filepath = shot
        bpy.ops.render.render(write_still=True)
        pictures.append(Image.open(shot).convert("RGB"))
        bpy.data.objects.remove(thing)
    columns = min(int(option("columns", "6")), len(pictures))
    sheet = Image.new("RGB", (columns * size, -(-len(pictures) // columns) * size))
    for n, picture in enumerate(pictures):
        sheet.paste(picture, (n % columns * size, n // columns * size))
    sheet.save(out)


main()
