#!/usr/bin/env python3
"""What the crews do at their posts (crews.py): they look out, scrub the deck, serve a gun, load it, weld, hammer, carry and stand in a hatch.
Written like the movements of the soldiers (moves.py), into game/assets/units/moves/crew.bin. In the game: Posts.cs.

    python3 tools/soldiers/posts.py"""
import numpy as np

import moves
from moves import Style, bump, ease, gait, key, stands, swing, tails, wave
from rig import *  # noqa: F401,F403
from rig import ARM_L, ARM_R, CHEST, FRONT, HEAD, HIPS, ITEM, WEAPON, WHEEL, WHEEL2, Bones, Pose, between, facing, pitch, roll, unit, yaw

TOOL, GLASSES, SHIELD, CRATE, TORCH = WEAPON, ITEM, FRONT, WHEEL, WHEEL2
AWAY_FROM_ALL = np.array([0.0, -40.0, 0.0])    # what he does not use now lies deep below the sea
RIM = 1.02    # so high above his soles is the rim of a hatch
WHERE = {CRATE: (0.0, 1.2, 6.0), SHIELD: (0.0, 1.2, -6.0), TORCH: (0.0, 1.2, 9.0)}


def crew_bones():
    b = Bones()
    for bone, at in WHERE.items():
        b.at[bone] = at
    return b


class Crew(Style):
    bones = crew_bones()
    load = 0.0


def start(s):
    p = Pose(s.bones)
    return p


def done(p, back=0.0, side=0.0, *uses):
    """Hides what he does not use, and lets his cloth hang."""
    hung = p.p[GLASSES].copy(), p.r[GLASSES].copy()
    for bone in (TOOL, SHIELD, CRATE, TORCH):
        if bone not in uses:
            p.hold(bone, AWAY_FROM_ALL, np.eye(3))
    if GLASSES not in uses:    # they hang on his chest, or from nothing when he has none
        c = p.r[CHEST]
        p.hold(GLASSES, p.p[CHEST] + c @ np.array([0.0, 0.045, 0.245]), c @ pitch(1.35))
    else:
        p.hold(GLASSES, *hung)
    front = p.p[SHIELD].copy(), p.r[SHIELD].copy()
    tails(p, back, side)
    p.hold(SHIELD, *front)
    return p


def chest(p, spot):
    """A place given as if he stood straight, moved with his chest."""
    return p.p[CHEST] + p.r[CHEST] @ (np.asarray(spot, float) - p.bones.chest)


def rests(p, side, what, sway=0.0):
    """Where an empty hand goes. 0: it hangs. 1: on the hip. Between: on its way."""
    c, h = p.r[CHEST], p.r[HIPS]
    hang = p.p[ARM_L if side > 0 else ARM_R] + c @ np.array([side * 0.085, -0.540, 0.075 + 0.02 * sway])
    hip = p.p[HIPS] + h @ np.array([side * 0.185, 0.085, 0.040])
    k = ease(what)
    at = hang * (1 - k) + hip * k + c @ np.array([side * 0.09, 0, 0.04]) * np.sin(np.pi * k)
    fingers = unit((1 - k) * (c @ [side * 0.02, -1, 0.14]) + k * (h @ [-side * 0.55, -0.45, 0.70]))
    rod = unit((1 - k) * (c @ [-side * 0.25, 0, 1]) + k * (h @ [-side * 0.5, 0.75, 0.25]))
    p.arm(side, at, fingers, rod, c @ [side * (0.5 + 0.6 * k), 0, -1.0 + 0.25 * k])


def upright(s, u, lean=0.0, gaze=0.0, nod=0.0, weight=1.0, bow=0.0):
    """He stands on one leg and then on the other, breathes, and looks somewhere."""
    p = start(s)
    breath, side = wave(u, 2), np.tanh(2.2 * wave(u)) / np.tanh(2.2) * weight
    p.body([0.040 * side, -0.026 - 0.004 * breath, 0], yaw(0.05 * side) @ roll(-0.080 * side), yaw(0.42 * gaze) @ pitch(0.02 + lean - 0.016 * breath) @ roll(0.045 * side), yaw(gaze) @ pitch(0.03 + nod + 0.3 * lean), (0.005 * breath, 0.005 * breath))
    stands(p, s, ahead=0.06, out=0.34)
    return p, breath, side


def stand(s, u, t):
    """Hands on his hips, then one arm hangs, and he looks over his work."""
    gaze = key(u, (0, 0.1), (0.14, 0.65), (0.32, 0.55), (0.46, -0.15), (0.60, -0.80), (0.78, -0.70), (0.92, 0.1), (1, 0.1))
    p, breath, _ = upright(s, u, gaze=gaze, nod=0.05 * wave(u, 2, 0.1))
    rests(p, 1, key(u, (0, 1), (0.40, 1), (0.50, 0), (0.90, 0), (1, 1)), breath)
    rests(p, -1, key(u, (0, 1), (0.66, 1), (0.74, 0), (0.86, 0), (0.94, 1), (1, 1)), breath)
    return done(p, 0.01 * breath)


def rubs(s, u, t):
    """It is cold or he is bored: he rubs his hands, blows into them, and stamps."""
    blow = key(u, (0, 0), (0.40, 0), (0.50, 1), (0.72, 1), (0.84, 0), (1, 0))
    p, breath, _ = upright(s, u, 0.03 + 0.05 * blow, 0.25 * wave(u) * (1 - blow), 0.10 + 0.20 * blow, 0.5)
    rub = 0.030 * wave(u, 12) * (1 - blow)
    c = p.r[CHEST]
    mid = chest(p, [0, 1.235, 0.265]) * (1 - blow) + (p.p[HEAD] + p.r[HEAD] @ np.array([0, 0.045, 0.185])) * blow
    for side in (1, -1):
        p.arm(side, mid + c @ np.array([side * 0.030, side * rub, 0.0]), c @ unit([-side * 0.35, 0.55 + 0.3 * blow, 0.75 - 0.3 * blow]), c @ unit([side * 0.15, 0.75, -0.55]), c @ [side * 1.0, -0.8, -0.1])
    return done(p)


def at_eyes(p, up, sway=0.0):
    """Both hands at the glasses. up: 0 on the chest, 1 before his eyes."""
    c, h = p.r[CHEST], p.r[HEAD]
    low, high = chest(p, [0.0, 1.245, 0.245]), p.p[HEAD] + h @ np.array([0, 0.147, 0.205])
    k = ease(up)
    r = between(c @ pitch(1.20), h @ pitch(0.02 * sway), k)
    p.hold(GLASSES, low * (1 - k) + high * k + c @ np.array([0, 0, 0.09]) * np.sin(np.pi * k), r)
    for side in (1, -1):
        p.arm(side, p.on(GLASSES, [side * 0.066, -0.006, 0.020]), r @ unit([-side * 0.30, 0.75, 0.60]), r @ unit([-side * 0.2, -0.5, 0.85]), c @ [side * (0.95 - 0.25 * k), -0.9, 0.10])


def watch(s, u, t):
    """He lifts his glasses, looks along the sea, and lets them sink."""
    up = key(u, (0, 0), (0.12, 0), (0.22, 1), (0.74, 1), (0.84, 0), (1, 0))
    gaze = key(u, (0, 0), (0.10, 0.30), (0.26, 0.45), (0.46, -0.10), (0.68, -0.60), (0.84, -0.30), (1, 0))
    p, breath, _ = upright(s, u, 0.02 + 0.05 * up, gaze, 0.01 * wave(u, 3) - 0.02 * up, 1 - 0.6 * up)
    free = key(u, (0, 1), (0.10, 1), (0.16, 0), (0.88, 0), (0.95, 1), (1, 1))
    at_eyes(p, up, breath)
    if free > 0:    # the hands leave them, and go to the belt
        mine = [(p.p.copy(), p.r.copy())]
        for side, bones in ((1, (4, 5, 6)), (-1, (7, 8, 9))):
            held, turned = mine[0][0][bones[2]].copy(), mine[0][1][bones[2]].copy()
            rests(p, side, 1.0, breath)
            to, r = p.p[bones[2]].copy(), p.r[bones[2]].copy()
            k = ease(free)
            hand = between(turned, r, k)
            flip = np.array([side, 1, 1])
            d = hand @ (s.bones.down * flip)
            wrist = held * (1 - k) + to * k + p.r[CHEST] @ np.array([side * 0.06, 0, 0.07]) * np.sin(np.pi * k)
            p.arm(side, wrist + d * np.linalg.norm(s.bones.hand - s.bones.wrist), d, hand @ [0, 0, 1.0], p.r[CHEST] @ [side * 1.0, -0.5 * (1 - k), -0.6 * k])
        return done(p, 0.01 * breath)
    return done(p, 0.01 * breath, 0.0, GLASSES)


def scrub(s, u, t):
    """Long strokes with the brush: he goes with it from the knees."""
    a = wave(u)    # 1: pushed out
    p = start(s)
    p.body([0.02 * a, -0.085 - 0.022 * a, 0.055 * a], yaw(-0.22 + 0.10 * a), yaw(-0.34 + 0.20 * a) @ pitch(0.36 + 0.13 * a), yaw(-0.10 + 0.05 * a) @ pitch(0.46 + 0.10 * a), (0.01, 0.015 * a))
    p.leg(1, [0.135, 0, 0.24], out=0.16)
    p.leg(-1, [-0.150, 0, -0.20], 0.10 * max(a, 0), out=0.55)
    brush = np.array([-0.10 + 0.05 * wave(u, 1, 0.25), 0.055, 0.98 + 0.21 * a])
    grip = np.array([-0.05, 0.60, 0.44 + 0.20 * a])
    way = unit(brush - grip)
    p.hold(TOOL, brush - way * 0.80, facing(way, [0, 1, 0.3]))
    w = p.r[TOOL]
    p.arm(1, p.on(TOOL, [0, 0, 0.12]), w @ [-0.85, -0.30, 0.25], w @ [0, 0, 1.0], [0.9, -0.5, -0.4])
    p.arm(-1, p.on(TOOL, [0, 0, -0.42]), w @ [0.80, -0.45, 0.25], w @ [0, 0, -1.0], [-0.8, 0.1, -0.9])
    return done(p, -0.05, 0.0, TOOL)


def serve(s, u, t):
    """At a gun: one hand on its grip, the other turns a wheel, and his eye follows."""
    winds = key(u, (0, 0), (0.06, 1), (0.52, 1), (0.60, 0), (1, 0))
    breath = wave(u, 2)
    gaze = key(u, (0, 0), (0.55, 0), (0.64, 0.35), (0.80, -0.25), (0.92, 0), (1, 0))
    p = start(s)
    p.body([0, -0.075 - 0.004 * breath, 0.0], yaw(-0.06) @ pitch(0.05), yaw(-0.10 + 0.25 * gaze + 0.03 * winds * wave(u, 5)) @ pitch(0.17 - 0.03 * winds), yaw(gaze) @ pitch(0.10), (0.01, 0.015))
    p.leg(1, [0.155, 0, 0.14], out=0.26)
    p.leg(-1, [-0.165, 0, -0.14], out=0.42)
    c = p.r[CHEST]
    p.arm(-1, np.array([-0.150, 1.215, 0.450]), [0.25, 0.10, 1.0], [-0.1, 1.0, 0.0], [-1.0, -0.8, 0])
    a = 2 * np.pi * 5 * (ease(min(max((u - 0.06) / 0.50, 0), 1)))
    axle = np.array([0.155, 1.120, 0.430])
    p.hold(TORCH, [0, 0, 0.46], np.eye(3)), p.hold(CRATE, axle, pitch(a))    # the post and its wheel: gun_post in crews.py
    p.arm(1, axle + [0.045, 0.100 * np.cos(a), 0.100 * np.sin(a)], [-0.15, 0.20, 1.0], [-1.0, 0.15, 0.1], c @ [1.0, -0.7, -0.1])
    return done(p, 0, 0, TORCH, CRATE)


def load(s, u, t):
    """He takes a round from below on his left, turns with it, pushes it home, and wipes his hands. """
    down = key(u, (0, 0), (0.06, 0), (0.17, 1), (0.22, 1), (0.34, 0), (1, 0))
    turn_ = key(u, (0, 0), (0.05, 0.2), (0.16, 1), (0.24, 1), (0.40, 0), (1, 0))
    push = key(u, (0, 0), (0.46, 0), (0.56, 1), (0.62, 1), (0.72, 0), (1, 0))
    wipe = key(u, (0, 0), (0.72, 0), (0.78, 1), (0.94, 1), (1, 0))
    p = start(s)
    p.body([0.02 * down, -0.05 - 0.30 * down - 0.03 * push, -0.05 * down + 0.10 * push], yaw(0.45 * turn_) @ pitch(0.30 * down + 0.06 * push), yaw(0.95 * turn_ - 0.10 * push) @ pitch(0.08 + 0.72 * down + 0.20 * push), yaw(0.95 * turn_) @ pitch(0.10 + 0.55 * down + 0.16 * wipe), (0.01, 0.03 * push))
    p.leg(1, [0.165, 0, 0.16], out=0.34)
    p.leg(-1, [-0.155, 0, -0.16], 0.20 * max(down, push), out=0.34)
    c = p.r[CHEST]
    has = 0.19 < u < 0.60
    low, hold, home = np.array([0.50, 0.42, 0.40]), chest(p, [0.02, 1.160, 0.330]), np.array([0.0, 1.240, 0.900])
    lift, goes = key(u, (0, 0), (0.20, 0), (0.36, 1), (1, 1)), key(u, (0, 0), (0.46, 0), (0.57, 1), (1, 1))
    spot = (low * (1 - lift) + hold * lift) * (1 - goes) + home * goes
    way = unit((1 - lift) * np.array([0.35, 0.9, 0.25]) + lift * (c @ [0.55 * (1 - goes), 0.25 * (1 - goes), 0.4 + 0.6 * goes]))
    r = facing(way, [0, 1, 0.15])
    grips = [spot + r @ np.array([0.035, -0.045, 0.10]), spot + r @ np.array([-0.030, -0.045, -0.16])]
    if has:
        p.hold(TOOL, spot, r)
    after = ease(np.clip((u - 0.60) / 0.12, 0, 1))
    before = 1 - ease(np.clip(u / 0.16, 0, 1))
    free = max(after, before)
    for n, side in enumerate((1, -1)):
        # Empty hands: together before the belly, where one wipes the other.
        rub = np.array([side * 0.035, 1.120 + side * 0.020 * wave(u, 16) * wipe, 0.285])
        at = grips[n] * (1 - free) + chest(p, rub) * free
        fingers = unit((1 - free) * (r @ [-side * 0.55, 0.55, 0.45]) + free * (c @ [-side * 0.60, 0.35, 0.70]))
        rod = unit((1 - free) * (r @ [side * 0.1, 0.2, 1.0]) + free * (c @ [side * 0.2, 0.8, -0.3]))
        p.arm(side, at, fingers, rod, c @ [side * 1.0, -0.7, -0.35])
    return done(p, 0, 0, *([TOOL] if has else []))


def duck(s, u, t):
    """The gun beside him goes off: hands over his ears, down, and up again."""
    k = key(u, (0, 0), (0.10, 1), (0.45, 1), (1, 0))
    p, breath, _ = upright(s, 0.0, 0)
    p = start(s)
    p.body([0, -0.026 - 0.17 * k, -0.04 * k], yaw(0.10 * k) @ pitch(0.16 * k), yaw(0.28 * k) @ pitch(0.03 + 0.52 * k), yaw(0.45 * k) @ pitch(0.05 + 0.46 * k), (0.06 * k, 0.06 * k))
    stands(p, s, ahead=0.06 + 0.12 * k, out=0.34)
    c, h = p.r[CHEST], p.r[HEAD]
    for side in (1, -1):
        rests(p, side, 1.0)
        bone = 6 if side > 0 else 9
        here, was = p.p[bone].copy(), p.r[bone].copy()
        p.arm(side, p.p[HEAD] + h @ np.array([side * 0.152, 0.150, 0.000]), h @ unit([-side * 0.25, 0.85, -0.30]), h @ unit([-side * 0.05, 0.3, 0.9]), c @ [side * 1.0, -0.1, 0.45])
        to, r = p.p[bone].copy(), p.r[bone].copy()
        hand = between(was, r, ease(k))
        d = hand @ (s.bones.down * [side, 1, 1])
        wrist = here * (1 - k) + to * k + c @ np.array([side * 0.10, 0, 0.12]) * np.sin(np.pi * k)
        p.arm(side, wrist + d * np.linalg.norm(s.bones.hand - s.bones.wrist), d, hand @ [0, 0, 1.0], c @ [side * 1.0, -0.3 * k, -0.6 * (1 - k) + 0.4 * k])
    return done(p)


def walk(s, u, t):
    p, m = gait(s, u, "walk", moves.STRIDES["walk"])
    step_ = m["step"]
    p.body([m["sway"], m["bob"] + 0.012, 0], m["hips"], yaw(0.20 * step_) @ pitch(0.07) @ roll(-0.03 * m["sway"] / 0.036), yaw(0.03 * step_) @ pitch(0.03 + 0.02 * m["beat"]))
    for side, foot, tilt in m["feet"]:
        p.leg(side, foot, tilt, out=0.14)
    swing(s, p, 1, -step_, 0.50)
    swing(s, p, -1, step_, 0.50)
    return done(p, 0.05 * step_)


def run(s, u, t):
    """To an aircraft that has come down, or to where no shots fall."""
    p, m = gait(s, u, "run", moves.STRIDES["run"])
    step_ = m["step"]
    p.body([m["sway"], m["bob"] + 0.02, 0], m["hips"], yaw(0.30 * step_) @ pitch(0.26), yaw(0.04 * step_) @ pitch(0.10 + 0.03 * m["beat"]))
    for side, foot, tilt in m["feet"]:
        p.leg(side, foot, tilt, out=0.10)
    swing(s, p, 1, -step_, 0.80, True)
    swing(s, p, -1, step_, 0.80, True)
    return done(p, 0.06 * step_)


def box_in_arms(p, bob=0.0):
    c = p.r[CHEST]
    p.hold(CRATE, chest(p, [0, 1.085 + 0.008 * bob, 0.365]), c @ pitch(-0.14))
    w = p.r[CRATE]
    for side in (1, -1):
        p.arm(side, p.on(CRATE, [side * 0.225, -0.115, 0.045]), w @ [-side * 0.30, -0.15, 1.0], w @ [side * 0.2, 1.0, 0.1], c @ [side * 0.9, -0.5, -0.9])


def carry(s, u, t):
    """A crate before his belly: he leans back against it, and his steps are short."""
    p, m = gait(s, u, "walk", moves.STRIDES["carry"])
    step_ = m["step"]
    p.body([m["sway"] * 1.2, m["bob"] - 0.012, 0], m["hips"] @ pitch(-0.07), yaw(0.10 * step_) @ pitch(-0.09), yaw(0.02 * step_) @ pitch(0.05))
    for side, foot, tilt in m["feet"]:
        p.leg(side, foot, tilt, out=0.20)
    box_in_arms(p, m["beat"])
    return done(p, 0.05 * step_, 0.0, CRATE)


def bears(s, u, t):
    """The same, standing: he waits for somebody who takes it."""
    p, breath, _ = upright(s, u, -0.10, 0.5 * wave(u, 1, 0.1), 0.04, 0.8)
    box_in_arms(p, breath)
    return done(p, 0, 0, CRATE)


def weld(s, u, t):
    """On one knee, the shield before his face and the flame at the seam. Now and then he lifts the shield and looks at it."""
    look = key(u, (0, 0), (0.70, 0), (0.77, 1), (0.91, 1), (0.98, 0), (1, 0))
    along = key(u, (0, -1), (0.70, 1), (0.97, -1), (1, -1))
    p = start(s)
    p.body([0.0, -0.43, 0.0], yaw(-0.10) @ pitch(0.10), yaw(-0.06 + 0.06 * along) @ pitch(0.26 + 0.05 * look), yaw(0.06 * along) @ pitch(0.16 + 0.12 * look), (0.01, 0.02))
    p.leg(1, [0.165, 0, 0.32], out=0.18, pole=[0.28, 0.4, 1])
    p.leg(-1, None, 1.15, out=0.28, ankle=[-0.17, 0.125, -0.42], pole=[-0.28, -0.8, 1.0])
    c, h = p.r[CHEST], p.r[HEAD]
    tip = np.array([-0.06 + 0.10 * along, 0.80 + 0.012 * wave(u, 9), 0.74])
    way = unit(np.array([0.10, -0.50, 0.85]))
    r = facing(way)
    p.hold(TORCH, tip - way * (0.30 + 0.10 * look), r)
    p.arm(-1, p.on(TORCH, [0, 0, 0.02]), r @ [0.30, 0.55, 0.75], r @ [0, -0.35, 1.0], c @ [-1.0, -0.6, -0.3])
    eye = p.p[HEAD] + h @ np.array([0.0, 0.10, 0.215])
    aside_ = chest(p, [0.24, 1.215, 0.300])
    k = ease(look)
    sr = between(h @ pitch(-0.04), c @ yaw(0.9) @ pitch(0.35), k)
    p.hold(SHIELD, eye * (1 - k) + aside_ * k, sr)
    p.arm(1, p.on(SHIELD, [0, -0.27, -0.004]), sr @ [-0.75, 0.15, 0.55], sr @ [0, 1.0, 0.0], c @ [1.0, -0.9, 0])
    return done(p, -0.12, 0.0, TORCH, SHIELD)


def hammers(s, u, t):
    """He bends over his work and strikes, twice quickly, then looks at it."""
    x = (u * 4) % 1
    hits = u < 0.75
    up = (key(x, (0, 0), (0.10, 0.05), (0.52, 1), (0.66, 1), (0.84, 0), (1, 0)) if hits else 0.35 * np.sin(np.pi * (u - 0.75) * 4))
    look = key(u, (0, 0), (0.75, 0), (0.82, 1), (0.93, 1), (1, 0))
    p = start(s)
    p.body([0, -0.11 - 0.015 * (1 - up), 0.0], yaw(0.05) @ pitch(0.16), yaw(0.16 - 0.34 * up) @ pitch(0.44 - 0.14 * up + 0.10 * look), yaw(0.05) @ pitch(0.48 - 0.06 * up + 0.10 * look), (0, 0.05 * up))
    p.leg(1, [0.165, 0, 0.18], out=0.26)
    p.leg(-1, [-0.165, 0, -0.16], out=0.44)
    c = p.r[CHEST]
    p.arm(1, np.array([0.140, 0.835, 0.560]), [-0.35, -0.55, 0.75], [-0.8, 0.5, 0.0], c @ [1.0, -0.3, -0.5])
    a = -0.15 + 1.75 * up
    grip = np.array([-0.130 - 0.07 * up, 0.945 + 0.42 * up, 0.400 - 0.14 * up])
    way = np.array([0.10, np.sin(a) - 0.10, np.cos(a)])
    r = facing(unit(way), [0, 1, 0.2] if a < 1.2 else [0, 0.2, -1.0])
    p.hold(TOOL, grip, r)
    p.arm(-1, grip, r @ [0.45, 0.80, -0.1], r @ [0, 0, 1.0], c @ [-1.0, -0.35, -0.55])
    return done(p, -0.04, 0.0, TOOL)


def points(s, u, t):
    """He tells somebody where to go: an arm stretched out, then a wave, his other hand at his mouth."""
    k = key(u, (0, 0), (0.08, 0), (0.20, 1), (0.50, 1), (0.60, 0.85), (0.86, 0.85), (0.96, 0), (1, 0))
    calls = key(u, (0, 0), (0.55, 0), (0.64, 1), (0.84, 1), (0.93, 0), (1, 0))
    p, breath, _ = upright(s, u, 0.02, 0.55 * k * (1 - calls) + 0.15 * calls, -0.04 * calls, 0.5)
    c = p.r[CHEST]
    rests(p, 1, 0.0, breath)
    bone = 6
    here, was = p.p[bone].copy(), p.r[bone].copy()
    beck = wave(u, 7) * calls
    out = p.p[ARM_L] + np.array([0.30, 0.10 + 0.05 * beck + 0.10 * calls, 0.42 - 0.10 * calls + 0.10 * beck])
    p.arm(1, out, [0.5, 0.12 + 0.5 * beck, 0.85], [-0.6, 0.75, 0.3], [0.6, -1.0, 0])
    to, r = p.p[bone].copy(), p.r[bone].copy()
    hand = between(was, r, ease(k))
    d = hand @ s.bones.down
    p.arm(1, here * (1 - k) + to * k + np.array([0.05, 0, 0.12]) * np.sin(np.pi * k) + d * np.linalg.norm(s.bones.hand - s.bones.wrist), d, hand @ [0, 0, 1.0], [0.7, -0.9, -0.4 * (1 - k)])
    rests(p, -1, 1.0, breath)
    return done(p)


def stretch(s, u, t):
    """Exercise: both arms up, then down to the toes."""
    a = key(u, (0, 0), (0.22, 1), (0.36, 1), (0.60, -1), (0.76, -1), (1, 0))
    up, down = max(a, 0), max(-a, 0)
    p = start(s)
    p.body([0, -0.022 - 0.05 * down, -0.10 * down], pitch(0.55 * down), pitch(1.25 * down - 0.10 * up), pitch(1.10 * down - 0.20 * up), (0.05 * up, 0.05 * up))
    stands(p, s, out=0.30)
    c = p.r[CHEST]
    for side in (1, -1):
        rest_ = p.p[ARM_L if side > 0 else ARM_R]
        t_ = np.pi * (0.03 + 0.95 * up) + 0.55 * down
        reach_ = np.array([side * (0.07 + 0.22 * np.sin(np.pi * up)), -np.cos(t_), np.sin(t_) * 0.75])
        d = unit(c @ reach_)
        p.arm(side, rest_ + d * 0.585, d, c @ [-side * 0.5, 0.0, 0.9 - 1.6 * up], c @ [side * 1.0, 0, -0.5])
    return done(p)


def on_rim(p, side, grip=1.0):
    """A hand on the edge of the hatch. It stays there, whatever the body does."""
    p.arm(side, np.array([side * 0.315, RIM + 0.055, 0.215]), [side * 0.35, -0.30, 0.90], [-side * 0.9, 0.25, 0.35], [side * 1.0, 0.10, -0.75])


def rim(s, u, t):
    """In a hatch: his hands on the rim, and he looks around over the land."""
    gaze = key(u, (0, 0), (0.12, 0.75), (0.30, 0.85), (0.44, 0.10), (0.56, -0.75), (0.76, -0.85), (0.90, 0), (1, 0))
    breath = wave(u, 2)
    p = start(s)
    p.body([0.02 * gaze, -0.01 - 0.004 * breath, 0], np.eye(3), yaw(0.40 * gaze) @ pitch(0.10 - 0.015 * breath), yaw(gaze) @ pitch(0.03 + 0.03 * wave(u, 3)), (0.015, 0.015))
    stands(p, s)
    for side in (1, -1):
        on_rim(p, side)
    return done(p)


def rim_glasses(s, u, t):
    gaze = key(u, (0, 0.5), (0.40, -0.5), (0.52, -0.55), (0.92, 0.5), (1, 0.5))
    p = start(s)
    p.body([0, -0.01, 0], np.eye(3), yaw(0.6 * gaze) @ pitch(0.10), yaw(gaze) @ pitch(0.02 * wave(u, 3)), (0.02, 0.02))
    stands(p, s)
    at_eyes(p, 1.0, wave(u, 2))
    return done(p, 0, 0, GLASSES)


def sits(s, u, t):
    """On a bench 50 cm high, his elbows on his knees or a hand at what keeps him there."""
    gaze = key(u, (0, 0), (0.20, 0.6), (0.38, 0.5), (0.55, -0.4), (0.78, -0.5), (1, 0))
    breath, bob = wave(u, 2), wave(u, 3, 0.2)
    p = start(s)
    p.body([0, -0.415 + 0.006 * bob, -0.10], pitch(0.02), yaw(0.3 * gaze) @ pitch(0.22 + 0.02 * bob), yaw(gaze) @ pitch(0.10), (0.008 * breath, 0.008 * breath))
    p.leg(1, [0.185, 0, 0.37], out=0.24, pole=[0.30, 1.0, 1])
    p.leg(-1, [-0.185, 0, 0.30], out=0.28, pole=[-0.30, 1.0, 1])
    c = p.r[CHEST]
    for side, bone in ((1, 11), (-1, 14)):
        knee = p.p[bone]
        p.arm(side, knee + np.array([-side * 0.02, 0.105, 0.02]), [-side * 0.25, -0.35, 0.90], [-side * 0.9, 0.2, 0.2], c @ [side * 1.0, -0.2, -0.6])
    return done(p)


POSTS = dict(
    stand=(9.0, 7, True, stand), watch=(8.0, 10, True, watch), rubs=(6.0, 14, True, rubs), scrub=(1.9, 14, True, scrub), serve=(6.0, 14, True, serve), load=(5.0, 14, True, load),
    duck=(1.5, 16, False, duck), walk=(1.0, 20, True, walk), run=(0.8, 20, True, run), carry=(1.0, 18, True, carry), bears=(5.0, 6, True, bears), weld=(6.0, 10, True, weld), hammers=(3.0, 18, True, hammers),
    points=(5.0, 14, True, points), stretch=(3.0, 14, True, stretch), rim=(7.5, 8, True, rim), rim_glasses=(6.0, 7, True, rim_glasses), sits=(7.0, 7, True, sits),
)
moves.STRIDES["carry"] = 1.10
moves.STYLES["crew"] = Crew()
usual = moves.moves_of
moves.moves_of = lambda s: {name: (seconds, rate, loops, lambda u, t, how=how: how(s, u, t)) for name, (seconds, rate, loops, how) in POSTS.items()} if isinstance(s, Crew) else usual(s)

if __name__ == "__main__":
    moves.write("crew")
