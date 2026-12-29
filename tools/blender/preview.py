#!/usr/bin/env python3
"""A quick look at finished models, ten seconds for each, without the game. The paint is only like that of the game: tools/model_views.sh shows the real one.

    /opt/blender/bin/python tools/blender/preview.py OUT.png MODEL.glb ... [--level=2] [--red] [--night] [--large]

For each: from the front, from behind, from above, and small, as on the field (level 2, or the one that is named)."""
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector
from PIL import Image

words = [a for a in sys.argv[1:] if not a.startswith("--")]
flags = {a.split("=")[0]: a.split("=")[-1] for a in sys.argv[1:] if a.startswith("--")}
far, night, wide = int(flags.get("--level", 2)), "--night" in flags, 760 if "--large" in flags else 560
TEAM = (0.62, 0.035, 0.03) if "--red" in flags else (0.06, 0.20, 0.72)


def paint(file):
    made = bpy.data.materials.new("paint")
    made.use_nodes = True
    nodes, links = made.node_tree.nodes, made.node_tree.links
    shader = nodes["Principled BSDF"]
    colour = nodes.new("ShaderNodeTexImage")
    picture = np.asarray(Image.open(file.with_name(file.stem + "_colour.webp")).convert("RGBA"), float) / 255
    image = bpy.data.images.new(file.stem, *picture.shape[1::-1], alpha=True)
    image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(picture[::-1].astype("f4").reshape(-1))
    colour.image = image
    part = nodes.new("ShaderNodeUVMap")
    part.uv_map = "UVMap.001"
    split, mix, times = nodes.new("ShaderNodeSeparateXYZ"), nodes.new("ShaderNodeMix"), nodes.new("ShaderNodeMix")
    mix.data_type = times.data_type = "RGBA"
    times.blend_type, times.inputs["Factor"].default_value = "MULTIPLY", 1
    times.inputs["B"].default_value = (*[c * 1.25 for c in TEAM], 1)
    links.new(part.outputs[0], split.inputs[0])
    links.new(colour.outputs[0], times.inputs["A"])
    turned = nodes.new("ShaderNodeMath")    # glTF turns the second picture upside down
    turned.operation, turned.inputs[0].default_value = "SUBTRACT", 1
    links.new(split.outputs[1], turned.inputs[1])
    links.new(turned.outputs[0], mix.inputs["Factor"])
    links.new(colour.outputs[0], mix.inputs["A"])
    links.new(times.outputs["Result"], mix.inputs["B"])
    links.new(mix.outputs["Result"], shader.inputs["Base Color"])
    shader.inputs["Roughness"].default_value = 0.6
    links.new(colour.outputs[0], shader.inputs["Emission Color"])
    strong = nodes.new("ShaderNodeMath")
    strong.operation, strong.inputs[1].default_value = "MULTIPLY", 2.2
    links.new(colour.outputs[1], strong.inputs[0])
    links.new(strong.outputs[0], shader.inputs["Emission Strength"])
    return made


def show(file):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine, scene.cycles.samples, scene.cycles.use_denoising, scene.render.film_transparent = "CYCLES", 10, True, False
    bpy.ops.import_scene.gltf(filepath=str(file))
    stuff = paint(file)
    levels = {}
    for thing in [o for o in scene.objects if o.type == "MESH"]:
        levels[int(thing.name.split(".")[0][-1])] = thing
        thing.data.materials.clear()
        thing.data.materials.append(stuff)
    shown = lambda level: min((n for n in levels if n >= level), default=max(levels))    # a level that is missing looks like the next coarser one
    corners = [levels[shown(0)].matrix_world @ Vector(c) for c in levels[shown(0)].bound_box]
    low, high = (Vector([f(c[k] for c in corners) for k in range(3)]) for f in (min, max))
    middle, long = (low + high) / 2, max(high - low)
    world = scene.world = bpy.data.worlds.new("sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.02, 0.035, 0.07, 1) if night else (0.42, 0.52, 0.62, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.6 if night else 0.8
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy, sun.rotation_euler, sun.data.angle = 0.1 if night else 3.4, (0.75, 0.15, 0.9), 0.05
    scene.collection.objects.link(sun)
    eye = bpy.data.objects.new("eye", bpy.data.cameras.new("eye"))
    scene.collection.objects.link(eye)
    scene.camera, eye.data.sensor_width, eye.data.lens, eye.data.clip_end = eye, 36, 70, 2000
    bpy.ops.mesh.primitive_plane_add(size=600, location=(middle.x, middle.y, 1.2 if low.z > -0.4 and long > 6 and low.z < 0.9 else low.z - 2))
    water = bpy.data.materials.new("water")
    water.use_nodes = True
    water.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.02, 0.10, 0.12, 1)
    water.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.4
    bpy.context.object.data.materials.append(water)
    scene.render.resolution_x, scene.render.resolution_y, scene.view_settings.view_transform = wide, wide * 3 // 4, "Standard"
    out = []
    # Blender's z is up, and the bow looks along -y.
    for way, distance, level in (((0.62, -0.72, 0.42), 1.95, 0), ((-0.66, 0.70, 0.50), 1.95, 0), ((0.03, -0.34, 1.0), 2.7, 0), ((0.45, -0.70, 1.15), 3.6, far)):
        for number, thing in levels.items():
            thing.hide_render = number != shown(level)
        eye.location = middle + Vector(way).normalized() * long * distance
        eye.rotation_euler = (middle - eye.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = f"/tmp/preview-{file.stem}.png"
        bpy.ops.render.render(write_still=True)
        out.append(Image.open(scene.render.filepath).convert("RGB"))
    row = Image.new("RGB", (wide * 4, wide * 3 // 4))
    for k, picture in enumerate(out):
        row.paste(picture, (k * wide, 0))
    return row


rows = [show(Path(f)) for f in words[1:]]
# Two and two, so that the picture is not a long strip.
high = rows[0].height
sheet = Image.new("RGB", (wide * 2, high * 2 * len(rows)))
for k, row in enumerate(rows):
    sheet.paste(row.crop((0, 0, wide * 2, high)), (0, k * 2 * high))
    sheet.paste(row.crop((wide * 2, 0, wide * 4, high)), (0, (k * 2 + 1) * high))
sheet.save(words[0])
