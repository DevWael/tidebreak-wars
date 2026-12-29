"""The studio: from forms to a picture. Materials, eyes, light and the camera, all in Blender with Cycles."""
import math
import os

import bpy
import numpy as np
from sculpt import step


def linear(colour):
    """"#rrggbb" as Blender counts light."""
    c = np.array([int(colour[i:i + 2], 16) / 255 for i in (1, 3, 5)])
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def begin(wide, high, samples, seed=1):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    c = s.cycles
    c.device, c.samples, c.use_adaptive_sampling, c.adaptive_threshold, c.use_denoising, c.seed = "CPU", samples, True, 0.02, True, seed
    c.max_bounces, c.diffuse_bounces, c.glossy_bounces, c.transmission_bounces, c.transparent_max_bounces = 6, 2, 3, 4, 8
    s.render.resolution_x, s.render.resolution_y = wide, high
    if "THREADS" in os.environ:       # leave the rest of the machine to somebody else
        s.render.threads_mode, s.render.threads = "FIXED", int(os.environ["THREADS"])
    s.render.film_transparent = True
    s.view_settings.view_transform, s.view_settings.look = "AgX", "AgX - Medium High Contrast"
    s.cycles_curves.shape = "RIBBONS"
    w = s.world = bpy.data.worlds.new("w")
    w.use_nodes = True
    return s


def world(colour, strength):
    b = bpy.context.scene.world.node_tree.nodes["Background"]
    b.inputs[0].default_value, b.inputs[1].default_value = (*linear(colour), 1), strength


def there(p):
    """From (x, front, up) to Blender, where the camera looks along +y."""
    p = np.asarray(p, np.float32)
    return np.stack([p[..., 0], -p[..., 1], p[..., 2]], -1)


def solid(name, points, faces, normals=None, material=None, **colours):
    m = bpy.data.meshes.new(name)
    m.vertices.add(len(points))
    m.vertices.foreach_set("co", there(points).astype(np.float32).ravel())
    faces = np.asarray(faces)[:, ::-1]
    m.loops.add(faces.size)
    m.loops.foreach_set("vertex_index", faces.astype(np.int32).ravel())
    m.polygons.add(len(faces))
    m.polygons.foreach_set("loop_start", np.arange(0, faces.size, faces.shape[1], dtype=np.int32))
    m.update(calc_edges=True)
    m.validate()
    m.polygons.foreach_set("use_smooth", np.ones(len(m.polygons), bool))
    if normals is not None:
        m.normals_split_custom_set_from_vertices(there(normals).tolist())
    for key, v in colours.items():
        v = np.asarray(v, np.float32)
        if v.ndim == 1:
            m.attributes.new(key, "FLOAT", "POINT").data.foreach_set("value", v)
        else:
            m.attributes.new(key, "FLOAT_COLOR", "POINT").data.foreach_set("color", np.concatenate([v, np.ones((len(v), 1), np.float32)], 1).ravel())
    o = bpy.data.objects.new(name, m)
    bpy.context.scene.collection.objects.link(o)
    if material:
        m.materials.append(material)
    return o


def material(name, colour="#808080", attribute=None, rough=0.5, metal=0.0, sss=0.0, radius=(1.0, 0.35, 0.18), scale=0.35, coat=0.0, sheen=0.0, bump=None, glow=0.0, spec=0.5, alpha=None, roughattr=None):
    """bump: a list of (kind, size, strength): grain of skin or cloth."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    n = t.nodes
    b = n["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*linear(colour), 1)
    b.inputs["Roughness"].default_value, b.inputs["Metallic"].default_value = rough, metal
    b.inputs["Specular IOR Level"].default_value = spec
    b.inputs["Coat Weight"].default_value, b.inputs["Coat Roughness"].default_value = coat, 0.08
    b.inputs["Sheen Weight"].default_value, b.inputs["Sheen Roughness"].default_value = sheen, 0.4
    if sss:
        b.inputs["Subsurface Weight"].default_value, b.inputs["Subsurface Radius"].default_value, b.inputs["Subsurface Scale"].default_value = sss, radius, scale
    if attribute:
        a = n.new("ShaderNodeAttribute")
        a.attribute_name = attribute
        t.links.new(a.outputs["Color"], b.inputs["Base Color"])
    if roughattr:
        a = n.new("ShaderNodeAttribute")
        a.attribute_name = roughattr
        t.links.new(a.outputs["Fac"], b.inputs["Roughness"])
    if glow:
        b.inputs["Emission Color"].default_value, b.inputs["Emission Strength"].default_value = (*linear(colour), 1), glow
    last = None
    for kind, size, strength in bump or []:
        at = n.new("ShaderNodeTexCoord")
        tex = n.new({"noise": "ShaderNodeTexNoise", "cell": "ShaderNodeTexVoronoi", "weave": "ShaderNodeTexWave", "weave2": "ShaderNodeTexWave"}[kind])
        tex.inputs["Scale"].default_value = size
        if kind == "noise":
            tex.inputs["Detail"].default_value = 4
        if kind == "weave2":
            tex.bands_direction = "Z"
        t.links.new(at.outputs["Object"], tex.inputs["Vector"])
        u = n.new("ShaderNodeBump")
        u.inputs["Strength"].default_value, u.inputs["Distance"].default_value = 1, strength
        t.links.new(tex.outputs["Distance" if kind == "cell" else "Fac" if kind != "noise" else 0], u.inputs["Height"])
        if last:
            t.links.new(last.outputs[0], u.inputs["Normal"])
        last = u
    if last:
        t.links.new(last.outputs[0], b.inputs["Normal"])
    return m


def hairs(name, points, counts, radius, colour, melanin=None, red=0.3, rough=0.35, tip=0.25, vary=0.25, seed=0):
    """points: all points of all hairs in one row; counts: how many each has. colour: one, or one for each hair."""
    c = bpy.data.hair_curves.new(name)
    counts = np.asarray(counts, np.int32)
    c.add_curves(counts.tolist())
    c.points.foreach_set("position", there(points).astype(np.float32).ravel())
    first = np.repeat(np.cumsum(counts) - counts, counts)
    along = (np.arange(len(points)) - first) / np.maximum(np.repeat(counts, counts) - 1, 1)
    rad = np.broadcast_to(radius, len(counts))
    c.points.foreach_set("radius", (np.repeat(rad, counts) * (1 - (1 - tip) * along ** 1.5)).astype(np.float32))
    rng = np.random.default_rng(seed)
    col = np.asarray(colour, np.float32)
    col = np.broadcast_to(col, (len(counts), 3)) * (1 + vary * rng.normal(size=(len(counts), 1)))
    c.attributes.new("tone", "FLOAT_COLOR", "CURVE").data.foreach_set("color", np.concatenate([np.clip(col, 0.002, 1), np.ones((len(counts), 1))], 1).astype(np.float32).ravel())
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    t.nodes.remove(t.nodes["Principled BSDF"])
    h = t.nodes.new("ShaderNodeBsdfHairPrincipled")
    h.parametrization = "COLOR"
    h.inputs["Roughness"].default_value, h.inputs["Radial Roughness"].default_value, h.inputs["Random Roughness"].default_value = rough, 0.4, 0.2
    a = t.nodes.new("ShaderNodeAttribute")
    a.attribute_name = "tone"
    t.links.new(a.outputs["Color"], h.inputs["Color"])
    t.links.new(h.outputs[0], t.nodes["Material Output"].inputs[0])
    c.materials.append(m)
    o = bpy.data.objects.new(name, c)
    bpy.context.scene.collection.objects.link(o)
    return o


def lamp(at, to, size, power, colour, spread=180):
    l = bpy.data.lights.new("lamp", "AREA")
    l.shape, l.size, l.size_y = "RECTANGLE", size[0], size[1]
    l.energy, l.color, l.spread = power, linear(colour), math.radians(spread)
    o = bpy.data.objects.new("lamp", l)
    bpy.context.scene.collection.objects.link(o)
    aim(o, there(np.array(at)), there(np.array(to)))
    return o


def aim(o, at, to):
    from mathutils import Vector
    o.location = at.tolist()
    o.rotation_euler = (Vector(to.tolist()) - o.location).to_track_quat("-Z", "Y").to_euler()


def camera(at, to, lens=85, blur=None):
    c = bpy.data.cameras.new("camera")
    c.lens, c.sensor_width, c.sensor_fit = lens, 36, "HORIZONTAL"
    c.clip_end = 5000
    o = bpy.data.objects.new("camera", c)
    bpy.context.scene.collection.objects.link(o)
    aim(o, there(np.array(at)), there(np.array(to)))
    bpy.context.scene.camera = o
    return o


def ballmesh(n=64):
    u, v = np.meshgrid(np.linspace(0, 2 * np.pi, n, endpoint=False), np.linspace(0, np.pi, n // 2 + 1), indexing="ij")
    p = np.stack([np.sin(v) * np.cos(u), np.cos(v), np.sin(v) * np.sin(u)], -1).reshape(-1, 3)     # the pole looks to the front
    m = n // 2 + 1
    i, j = np.meshgrid(np.arange(n), np.arange(m - 1), indexing="ij")
    a, b, c, d = i * m + j, ((i + 1) % n) * m + j, ((i + 1) % n) * m + j + 1, i * m + j + 1
    return p, np.stack([a, b, c, d], -1).reshape(-1, 4)


def eyes(head, iris, move, pupil=0.40, dark=0.0):
    """Two eyeballs with a hollow iris behind a clear front. move: from the pose of the head to that of the body."""
    from head import EYE
    p, f = ballmesh(160)
    ang = np.arccos(np.clip(p[:, 1], -1, 1))
    turnby = np.arctan2(p[:, 2], p[:, 0])
    ri = 0.405        # the size of the iris as an angle
    rng = np.random.default_rng(3)
    c = np.ones((len(p), 3)) * linear("#f1ebe4")
    c *= (1 - 0.25 * step(0.9, 1.5, ang))[:, None]
    c = c * (1 - step(0.8, 1.6, ang)[:, None] * np.array([0.05, 0.25, 0.25]))
    fibre = sum(np.sin(turnby * n + rng.uniform(0, 6)) for n in (23, 37, 51, 71)) / 4
    col = linear(iris)
    t = ang / ri
    ir = col[None] * (0.75 + 0.35 * fibre[:, None]) * (0.55 + 1.1 * step(1.0, 0.45, t))[:, None]
    ir = ir * (1 - 0.86 * step(0.80, 1.0, t))[:, None]
    ir = np.where((t < pupil)[:, None], 0.002, ir)
    m = step(1.06, 0.97, t)[:, None]
    c = c * (1 - m) + ir * m
    r = np.where(t < 1, EYE * np.cos(ri) / np.maximum(np.cos(ang), 0.1), EYE)     # flat iris
    r = r - 0.06 * step(1.0, 0.3, t)
    white = material("eye", attribute="tone", rough=0.35, sss=0.0, spec=0.3)
    clear = bpy.data.materials.new("clear")
    clear.use_nodes = True
    n = clear.node_tree.nodes
    g = n["Principled BSDF"]
    g.inputs["Roughness"].default_value, g.inputs["Transmission Weight"].default_value, g.inputs["IOR"].default_value = 0.02, 0.0, 1.38
    mix, tr = n.new("ShaderNodeMixShader"), n.new("ShaderNodeBsdfTransparent")
    gl = n.new("ShaderNodeBsdfGlossy")
    gl.inputs["Roughness"].default_value = 0.03
    fr = n.new("ShaderNodeFresnel")
    fr.inputs[0].default_value = 1.45
    l = clear.node_tree.links
    l.new(fr.outputs[0], mix.inputs[0]); l.new(tr.outputs[0], mix.inputs[1]); l.new(gl.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], n["Material Output"].inputs[0])
    lx, lz = head.k["look"]
    from sculpt import ball, mesh
    flesh = material("flesh", "#a85a4e", rough=0.35, sss=0.3)
    for side in (-1, 1):        # behind the ball, or the sky shines through in the corners
        at = np.array([side * head.eye[0], head.eye[1] - 0.35, 0.0])
        v, f_, n_ = mesh(lambda q: ball(q, at, (1.66, 1.2, 0.95)), at - 2.6, at + 2.6, 0.12)
        solid("flesh", move(v * np.array([head.k["wide"], 1, 1])), f_, None, flesh)
    for side in (-1, 1):
        a, b = math.radians(lx - side * 1.0), math.radians(lz)
        q = p * r[:, None]
        big = p * (EYE + 0.015 + 0.16 * step(0.62, 0.0, ang) ** 1.0)[:, None]
        for name, pts, mat in (("eye", q, white), ("clear", big, clear)):
            y, z = pts[:, 1] * math.cos(b) - pts[:, 2] * math.sin(b), pts[:, 1] * math.sin(b) + pts[:, 2] * math.cos(b)
            pts = np.stack([pts[:, 0] * math.cos(a) + y * math.sin(a), -pts[:, 0] * math.sin(a) + y * math.cos(a), z], -1)
            w = head.k["wide"]
            shade = c
            if name == "eye":       # the upper lid throws a shadow
                up, _ = head.lids(np.abs(pts[:, 0]) * 0 + side * pts[:, 0], side)
                shade = c * (1 - 0.72 * step(0.42, -0.02, up - pts[:, 2]))[:, None]
            o = solid(name, move(pts + np.array([side * head.eye[0] * w, head.eye[1], head.eye[2]])), f[:, ::-1], None, mat, tone=shade)
            if name == "clear":
                o.visible_shadow = False


def finish(path):
    bpy.context.scene.render.filepath = str(path)
    bpy.context.scene.render.image_settings.file_format = "PNG"
    bpy.context.scene.render.image_settings.color_mode = "RGBA"
    bpy.ops.render.render(write_still=True)
