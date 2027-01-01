#!/usr/bin/env python3
"""How soldiers move. Every movement is a row of poses (rig.py), worked out here and written into game/assets/units/moves/STYLE.bin, one file
for each way to hold something. The shader of the soldiers reads two neighbouring rows for each point, so hundreds of men cost one
drawing for a whole kind, and no bone is ever moved by the processor.

    python3 tools/soldiers/moves.py [STYLE ...]      a second for each

A style says what the hands do. Feet, knees, hips and falls are the same for all: nobody slides, because a foot on the ground goes back
exactly as fast as the man goes ahead (STRIDES), and the game counts his way in m, not in seconds."""
import json
import struct
import sys
from pathlib import Path

import numpy as np

import rest
from rig import *  # noqa: F401,F403
from rig import ARM_L, ARM_R, BONES, CAPE, CHEST, FRONT, HEAD, HIPS, ITEM, PACK, TAIL, UP, WEAPON, WHEEL, WHEEL2, Bones, Pose, between, facing, pitch, roll, turn, unit, yaw

RATE = 16    # rows for a second of a quick movement
TAU = 2 * np.pi
OUT = Path(__file__).resolve().parents[2] / "game/assets/units/moves"


def ease(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def key(u, *stops):
    """What is true at u, between stops (when, what)."""
    if u <= stops[0][0]:
        return np.asarray(stops[0][1], float)
    for (a, p), (b, q) in zip(stops[:-1], stops[1:]):
        if u <= b:
            t = ease((u - a) / max(b - a, 1e-9))
            return np.asarray(p, float) * (1 - t) + np.asarray(q, float) * t
    return np.asarray(stops[-1][1], float)


def wave(u, turns=1, start=0.0):
    return np.sin(TAU * (u * turns + start))


def bump(u, at, wide):
    """1 at one moment, 0 before and after."""
    return float(np.exp(-((u - at) / wide) ** 2))


# ---- What the hands do ----

class Style:
    """Someone with a rifle. Others change what is different."""
    grip2 = (0.0, 0.030, 0.33)       # where the left hand holds it, from the grip
    stock = (0.045, 0.012, 0.300)    # from the right shoulder to the grip, when he aims
    crawls, kneels, runs, beats = False, True, True, False
    kick, bursts = 0.055, 3
    bones = Bones()
    wide = 0.0                       # how much farther apart his feet are
    pace = 1.0                       # slow and heavy below 1
    muzzle = (0, 0.07, 0.80)         # from the grip
    muzzle_on = WEAPON
    high = 0.55                      # how far up he aims at aircraft
    load = 0.30                      # what he carries: 0 nothing, 1 as much as a man can. It bends him, and every step sinks deeper under it

    def place(self, p, spot):
        """A place on the chest, given as if he stood straight."""
        return p.p[CHEST] + p.r[CHEST] @ (np.asarray(spot, float) + [0, self.bones.stilts, 0] - self.bones.chest)

    def right(self, p, pole=(-0.75, -0.65, -0.35)):
        w = p.r[WEAPON]
        p.arm(-1, p.p[WEAPON], w @ [0.10, -0.25, 1.0], w @ [0, 1, 0.22], pole)

    def left(self, p, pole=(0.55, -0.85, 0.05)):
        w = p.r[WEAPON]
        p.arm(1, p.on(WEAPON, self.grip2), w @ [-0.62, 0.66, 0.30], w @ [0, 0, 1], pole)

    def both(self, p, right=(-0.75, -0.65, -0.35), left=(0.55, -0.85, 0.05)):
        self.right(p, right)
        self.left(p, left)

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        """At rest: the barrel looks down to his left."""
        c = p.r[CHEST]
        way = c @ unit([0.62, -0.52 - 0.05 * sway - tired, 0.60])
        p.hold(WEAPON, self.place(p, [-0.135, 1.120 - 0.03 * tired + 0.004 * sway, 0.235]), facing(way, c @ unit([0.25, 1, 0.1])))
        self.both(p, (-0.80, -0.45, -0.45))

    def port(self, p, sway=0.0, bob=0.0):
        """On the run: across the chest, the barrel up."""
        c = p.r[CHEST]
        # It swings against the legs, and comes down a little after him.
        way = c @ unit([0.78 + 0.16 * sway, 0.40 + 0.20 * bob - 0.10 * sway, 0.48 - 0.14 * sway])
        p.hold(WEAPON, self.place(p, [-0.170 + 0.045 * sway, 1.125 + 0.030 * bob, 0.225 - 0.025 * sway]), facing(way, c @ [-0.2, 1, 0.35]))
        self.both(p, (-0.85, -0.35, -0.55), (0.80, -0.65, 0.1))

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        """At the shoulder, straight ahead whatever the body does. up: how steep."""
        r = pitch(-up - 0.05 * kick) @ yaw(0.012 * sway)
        p.hold(WEAPON, p.p[ARM_R] + r @ (np.asarray(self.stock) + [0, 0.004 * sway, -self.kick * kick]), r)
        self.both(p, (-0.85, -0.55, 0.0), (0.45, -0.9, 0.1))

    def aim_body(self, p):
        """How he bends his head to the sight."""
        return dict(chest=yaw(-0.42) @ pitch(0.10), head=yaw(-0.04) @ pitch(0.16) @ roll(0.17), shrug=(0.01, 0.035))

    def work(self, p, u):
        self.low(p)

    def special(self, u, t):
        """What only he can do, a loop of two seconds."""
        return idle(self, u, t, 0)

    def slung(self, p):
        """On his back, when he needs both hands."""
        c = p.r[CHEST]
        p.hold(WEAPON, self.place(p, [-0.10, 1.20, -0.36]), c @ facing([0.62, 0.78, 0.0], [0, 0, -1.0]))

    def extra(self, p, u, t):
        """Whatever else moves, after everything."""

    def dropped(self, p, u, at=(0.55, 0.05, 0.35), turned=0.9):
        """It leaves his hands and lies on the ground beside him."""
        here, way = p.p[WEAPON].copy(), p.r[WEAPON].copy()
        t = np.clip((u - 0.10) / 0.42, 0, 1)
        spot = here * (1 - t) + np.asarray(at, float) * t + np.array([0, 0.35 * 4 * t * (1 - t) * 0.6, 0])
        spot[1] = max(spot[1], at[1])
        lies = yaw(turned) @ roll(np.pi / 2 * 0.97)
        from rig import between
        p.hold(WEAPON, spot, between(way, lies, ease(t)))


# ---- What all do ----

def tails(p, back=0.0, side=0.0, spread=0.0, front=0.0):
    """The skirts of a coat and a cape: back is how far they fly behind him."""
    h = p.r[HIPS]
    p.r[TAIL] = h @ pitch(back) @ roll(side)
    p.r[CAPE] = p.r[CHEST] @ pitch(back * 0.75 + 0.02) @ roll(side * 0.7)
    p.r[FRONT] = h @ pitch(-front)
    return p


def sinks(s, much=1.0):
    """How much lower the hips of this build are, because its knees are bent."""
    return getattr(s, "bent", 0.0) * much


def stands(p, s, crouch=0.0, ahead=0.0, out=0.30, shift=0.0, back=0.0):
    """Two feet on the ground. ahead: how far the left one is before the right one."""
    w = 0.125 + s.wide
    p.leg(1, [w + shift, 0, ahead], out=out)
    p.leg(-1, [-w - 0.01 + shift, 0, -ahead * 0.9 - back], out=out + 0.25 * min(1, ahead * 4))
    return p


def idle(s, u, t, kind):
    """0: he breathes and shifts his weight. 1: he looks around. 2: he puts his helmet right, and looks at what he holds."""
    p = Pose(s.bones)
    breath, shift = np.sin(TAU * round(t / 3.4) * u), np.tanh(2.4 * wave(u)) / np.tanh(2.4)    # he rests on one leg, then goes over to the other
    gaze, nod, bow = key(u, (0, 0.10), (0.16, 0.42), (0.40, 0.38), (0.52, -0.30), (0.78, -0.36), (0.92, 0.10), (1, 0.10)), 0.05 * wave(u, 2), 0.0
    if kind == 1:
        gaze = key(u, (0, 0), (0.10, 0.75), (0.30, 0.85), (0.44, -0.55), (0.52, -0.80), (0.72, -0.70), (0.86, 0), (1, 0))
        nod = key(u, (0, 0), (0.2, -0.06), (0.5, 0.05), (0.65, -0.12), (0.86, 0), (1, 0))
    if kind == 2:
        bow = key(u, (0, 0), (0.10, 1), (0.42, 1), (0.54, 0), (1, 0))
        gaze, nod = 0.15 * bow, 0.42 * bow + 0.08 * bump(u, 0.75, 0.07)
    lift = ease(1 - abs(u - 0.75) / 0.17) if kind == 2 else 0.0
    p.body([0.036 * shift, -0.024 - 0.004 * breath - sinks(s) * (1 + 0.16 * breath), -0.3 * sinks(s)], hips=yaw(-0.12 + 0.05 * shift) @ roll(-0.070 * shift), chest=yaw(-0.10 + 0.32 * gaze) @ pitch(0.035 - 0.018 * breath + 0.05 * bow) @ roll(0.03 * shift),
           head=yaw(gaze) @ pitch(0.05 + nod), shrug=(0.006 * breath + 0.03 * lift, 0.006 * breath))
    stands(p, s, ahead=0.045)
    s.low(p, t, breath, 0)
    if kind == 2:
        s.fiddle(p, bow, lift) if hasattr(s, "fiddle") else fiddle(s, p, bow, lift)
    tails(p, 0.015 * breath, -0.02 * shift)
    s.extra(p, u, t)
    return p


def fiddle(s, p, bow, lift):
    """The left hand goes to the rim of the helmet."""
    if lift <= 0:
        return
    held, turned = p.p.copy(), p.r.copy()
    h = p.r[HEAD]
    rim = p.p[HEAD] + h @ np.array([0.165, 0.185, 0.045])
    q = Pose(s.bones)
    q.p, q.r = p.p.copy(), p.r.copy()
    q.arm(1, rim, h @ [-0.35, 0.90, -0.05], h @ [-0.25, -0.1, 1], (0.95, -0.35, 0.1))
    from rig import FORE_L, HAND_L, between
    shoulder, far = held[ARM_L], ease(lift * 1.3)
    # Between the two poses the hand goes its own way, and the elbow follows.
    from_, to = held[HAND_L], q.p[HAND_L]
    hand = between(turned[HAND_L], q.r[HAND_L], far)
    d = hand @ s.bones.down
    wrist = from_ * (1 - far) + to * far + np.array([0.10, 0, 0.10]) * np.sin(np.pi * far)
    p.arm(1, wrist + d * np.linalg.norm(s.bones.hand - s.bones.wrist), d, hand @ [0, 0, 1.0], (0.75 + 0.2 * far, -0.7 + 0.3 * far, 0.05))


# How far he comes with one left and one right step, in m of his own size.
STRIDES = dict(walk=1.42, run=2.30, press=1.50, dash=2.30, run_b=2.10, run_c=2.45, dash_b=1.95, off=1.75)
HALTS = 0.42    # how far he still comes in "halt", in m of his own size, and when he has come so far, as a part of it
HALTED = 0.42


def gait(s, u, kind, long):
    """The legs: where the feet are at this part of a double step, and how the hips go with them."""
    p = Pose(s.bones)
    run = kind == "run"
    stance = 0.36 if run else 0.60
    w = (0.055 if run else 0.080) + s.wide * 0.8
    reach_, rear = long * stance * (0.46 if run else 0.50), long * stance * (0.54 if run else 0.50)
    feet = []
    for side, start in ((1, 0.0), (-1, 0.5)):
        x = (u + start) % 1
        if x < stance:    # on the ground: it goes back as fast as he goes ahead
            t = x / stance
            z = reach_ - (reach_ + rear) * t
            y = 0.0
            tilt = key(t, (0, -0.16 if run else -0.34), (0.16, 0), (0.55, 0), (1.0, 0.95 if run else 0.62))
        else:    # through the air
            t = (x - stance) / (1 - stance)
            z = -rear + (reach_ + rear) * (t - 0.10 * np.sin(TAU * t))
            y = (0.30 if run else 0.085) * np.sin(np.pi * t ** 0.80) ** 1.2 + (0.10 * bump(t, 0.28, 0.20) if run else 0)
            tilt = key(t, (0, 0.95 if run else 0.62), (0.30, 1.15 if run else 0.55), (0.72, -0.05), (1, -0.16 if run else -0.34))
        feet.append((side, [w * side, y, z], tilt))
    # Highest in the middle of the flight when he runs, over the standing leg when he walks.
    low, up = (-0.112 - 0.030 * s.load, 0.068) if run else (-0.066 - 0.050 * s.load, 0.036 + 0.008 * s.load)
    phase = u - stance / 2
    bob = low + up * (-np.cos(2 * TAU * phase) if run else np.cos(2 * TAU * phase))
    sway = (0.018 if run else 0.036) * np.cos(TAU * phase)
    step_ = np.cos(TAU * u)    # 1: the left foot is ahead
    lean = 0.42 + 0.14 * s.load if run else 0.13 + 0.26 * s.load
    motion = dict(bob=bob, sway=sway, step=step_, lean=lean, hips=yaw((-0.20 if run else -0.22) * step_) @ pitch(lean * 0.55) @ roll((0.085 if run else 0.110) * np.cos(TAU * phase)), feet=feet)
    motion["beat"] = np.cos(2 * TAU * (phase + 0.05))
    return p, motion


def goes(s, u, t, kind):
    """Walk, run, and press: ahead with the weapon at the shoulder."""
    p, m = gait(s, u, "walk" if kind == "press" else kind, STRIDES[kind] * s.pace)
    twist, run = m["step"], kind == "run"
    head = yaw(0.04 * twist) @ pitch(0.10 if run else 0.05 + 0.08 * s.load)
    if kind == "press":
        a = s.aim_body(p)
        p.body([m["sway"] * 0.6, m["bob"] - 0.055, 0], yaw(-0.22) @ m["hips"], a["chest"] @ pitch(0.05), a["head"], a.get("shrug", (0, 0)))
    else:
        p.body([m["sway"], m["bob"] * (1 + 4 * sinks(s)) - sinks(s, 1.25), 0.0], m["hips"], yaw((0.27 if run else 0.22) * twist) @ pitch(m["lean"] + 0.05 * m["beat"]) @ roll(-0.05 * twist), head, (0.012 * m["beat"],) * 2)
    for side, foot, tilt in m["feet"]:
        p.leg(side, foot, tilt, out=0.06)
    if kind == "press":
        s.aim(p, 0, 0.6 * m["beat"])
    elif run:
        s.port(p, twist, m["beat"])
    else:
        s.stroll(p, twist, m["beat"], u) if hasattr(s, "stroll") else s.low(p, t, m["beat"])
    bounces(p, s, u, run)
    tails(p, (0.23 if run else 0.13) + (0.12 if run else 0.09) * np.cos(2 * TAU * (u + 0.13)), (0.12 if run else 0.09) * np.sin(TAU * (u + 0.1)))
    s.extra(p, u, t)
    return p


def bounces(p, s, u, run=True):
    """What he has on his back comes up and down a little later than he does, and swings from side to side."""
    if s.muzzle_on == PACK:    # his gun stands on it
        return
    much = 1.0 if run else 0.7
    later = np.cos(2 * TAU * (u - 0.13))
    p.p[PACK] = p.p[PACK] + [0, 0.026 * much * later, 0]
    p.r[PACK] = p.r[CHEST] @ pitch(0.055 * much * np.cos(2 * TAU * (u - 0.20))) @ roll(0.060 * much * np.sin(TAU * (u - 0.08)))


def sets_off(s, u, t):
    """The first steps: he throws himself ahead, his back foot pushes, and what he carries stays behind a little."""
    p, m = gait(s, u, "run", STRIDES["off"] * s.pace)
    twist, beat = m["step"], m["beat"]
    p.body([m["sway"] * 1.6, m["bob"] + 0.035 - sinks(s), 0.090], m["hips"] @ pitch(0.10), yaw(0.36 * twist) @ pitch(0.52 + 0.10 * s.load + 0.05 * beat) @ roll(-0.06 * twist), yaw(0.05 * twist) @ pitch(0.16), (0.02, 0.02))
    for side, foot, tilt in m["feet"]:
        p.leg(side, np.array(foot) * [1, 1.15, 1] + [side * 0.02, 0, -0.16], tilt, out=0.14)
    s.port(p, 1.25 * twist, beat)
    bounces(p, s, u)
    tails(p, 0.27 + 0.10 * np.cos(2 * TAU * (u + 0.13)), 0.12 * np.sin(TAU * (u + 0.1)))
    s.extra(p, u, t)
    return p


def halts(s, u, t):
    """The last step: one heel digs in far ahead, he sits back against his own weight, what he carries runs on and pulls him over, and the other foot comes up beside the first.
    The game moves him on by HALTS until HALTED, and the feet on the ground go back as fast."""
    p = Pose(s.bones)
    part = np.clip(u / HALTED, 0, 1)
    went = HALTS * s.pace * (1 - (1 - part) ** 2)
    w = 0.105 + s.wide
    heavy = 0.6 + 0.7 * s.load
    sink = key(u, (0, -0.07), (0.16, -0.24 - 0.06 * heavy), (0.42, -0.22 - 0.06 * heavy), (0.66, -0.085), (0.76, -0.040), (1, -0.024))
    sits = key(u, (0, 0.02), (0.16, -0.22), (0.38, -0.14), (0.62, 0.02), (1, 0))
    bends = key(u, (0, 0.24), (0.14, -0.30 - 0.05 * heavy), (0.28, -0.22), (0.52, 0.44 + 0.18 * heavy), (0.74, -0.03), (0.88, 0.08), (1, 0.035))
    turns = key(u, (0, 0.05), (0.20, -0.32), (0.50, -0.16), (1, -0.10))
    p.body([0.02 * (1 - u), sink - sinks(s, key(u, (0, 1), (0.16, 0.3), (0.42, 0.3), (0.76, 1), (1, 1))), sits], yaw(-0.22 * (1 - u) - 0.10 * u) @ pitch(bends * 0.35), yaw(turns) @ pitch(bends), yaw(-0.05) @ pitch(0.05 + 0.25 * bends), (0.02 * (1 - u),) * 2)
    # Left: in front, planted. It stays where it is in the world until he stands over it.
    front = HALTS * s.pace + 0.045 + 0.10 * (1 - ease((u - 0.62) / 0.25))
    p.leg(1, [w + 0.02, 0, front - went], key(u, (0, -0.42), (0.12, -0.28), (0.22, 0), (1, 0)), out=0.30 - 0.15 * (1 - u))
    # Right: it drags behind on its toes and comes up at last.
    comes = ease((u - 0.44) / 0.34)
    rear = -0.10 - went
    z = rear * (1 - comes) + -0.040 * comes
    p.leg(-1, [-w - 0.01, 0.070 * np.sin(np.pi * comes), z], key(u, (0, 0.30), (0.24, 0.75), (0.48, 0.80), (0.72, 0.05), (1, 0)), out=0.30)
    over = key(u, (0, 1), (0.34, 1), (0.66, 0), (1, 0))
    jolt = key(u, (0, 0), (0.14, 0.9), (0.34, -1.2), (0.56, 0.7), (0.78, -0.25), (1, 0))
    carried(s, p, over, jolt, t)
    if s.muzzle_on != PACK:
        p.r[PACK] = p.r[CHEST] @ pitch(0.11 * jolt)
        p.p[PACK] = p.p[PACK] + [0, -0.030 * jolt, 0]
    tails(p, key(u, (0, 0.34), (0.16, 0.05), (0.34, -0.42), (0.56, 0.22), (0.78, -0.08), (1, 0)), key(u, (0, 0), (0.3, 0.10), (0.6, -0.06), (1, 0)))
    s.extra(p, u, t)
    return p


def carried(s, p, over, jolt, t):
    """What he holds goes from how he ran with it to how he stands with it."""
    if over >= 0.999:
        return s.port(p, 0.3 * jolt, jolt)
    if over <= 0.001:
        return s.low(p, t, 1.5 * jolt, 0)
    s.port(p, 0.3 * jolt, jolt)
    held, turned = p.p.copy(), p.r.copy()
    s.low(p, t, 1.5 * jolt, 0)
    for bone in range(BONES):
        if not np.allclose(held[bone], p.p[bone]) or not np.allclose(turned[bone], p.r[bone]):
            p.p[bone], p.r[bone] = held[bone] * over + p.p[bone] * (1 - over), between(turned[bone], p.r[bone], 1 - over)


def shoots(s, u, t, how, fires, up=0.0):
    """stand, kneel or lie; fires: it kicks, or he only aims."""
    p = Pose(s.bones)
    breath, kick = 0.0 if fires else wave(u), 0.0
    if fires:
        for n in range(s.bursts):
            since = u * t - n * 0.10
            kick = max(kick, float(np.exp(-since / 0.055) * min(1, since / 0.012 + 0.35)) if since >= 0 else 0)
    a = s.aim_body(p)
    chest, head, shrug = a["chest"], a["head"], a.get("shrug", (0, 0))
    chest = pitch(-0.55 * up - 0.045 * kick * s.kick / 0.055) @ chest @ pitch(0.012 * breath)
    head = pitch(-0.85 * up) @ head
    if how == "stand":
        p.body([-0.02, -0.075 + 0.003 * breath, 0.02 - 0.02 * kick], yaw(-0.50) @ pitch(0.02), chest, head, shrug)
        if isinstance(s, Sword):
            p.p[:] = p.p + [0, -0.05 * (1 + kick), 0.06 * kick]
            p.leg(-1, [-0.02, 0, 0.26 + 0.16 * kick], out=0.05, pole=[0, 0.4, 1])
            p.leg(1, [0.10, 0, -0.26], out=1.1, pole=[0.8, 0.3, 0.6])
        else:
            stands(p, s, ahead=0.17, out=0.12)
    elif how == "kneel":
        p.body([-0.01, -0.445, -0.02 - 0.012 * kick], yaw(-0.38) @ pitch(0.05), chest @ pitch(0.04), head, shrug)
        p.leg(1, [0.135 + s.wide, 0, 0.33], out=0.10, pole=[0.22, 0.4, 1])
        p.leg(-1, None, 1.15, out=0.35, ankle=[-0.20, 0.125, -0.42], pole=[-0.35, -0.8, 1.0])
    else:
        flat = pitch(1.36)
        p.body([0, -0.80, -0.50 - 0.02 * kick], yaw(0.14) @ pitch(1.50), yaw(0.05) @ pitch(1.12), pitch(0.10) @ roll(0.10), (0.03, 0.03))
        for side in (1, -1):
            p.leg(side, None, 1.45, out=0.5, ankle=[side * 0.30 + 0.12, 0.085, -1.33], pole=[side * 0.9, -0.25, 0.2])
    s.aim(p, kick, breath, up)
    if how == "lie":
        p.leg(1, None, 1.45, out=0.6, ankle=[0.40, 0.085, -1.22], pole=[1, -0.2, 0.3])
    tails(p, -0.10 if how == "kneel" else 0.02)
    s.extra(p, u, t)
    return p


def works(s, u, t):
    """On one knee, both hands on what he repairs."""
    p = Pose(s.bones)
    look = key(u, (0, 0), (0.62, 0), (0.70, 1), (0.90, 1), (1, 0))    # now and then he looks up at his work
    reach = s.reach(u) * (1 - look)
    p.body([0.0, -0.45, 0.02 + 0.03 * wave(u, 2)], yaw(-0.10) @ pitch(0.14), yaw(-0.08 + 0.22 * reach) @ pitch(0.44 - 0.24 * look + 0.07 * wave(u, 2)), pitch(0.42 - 0.50 * look) @ yaw(0.16 * reach), (0.01, 0.02))
    p.leg(1, [0.155 + s.wide, 0, 0.33], out=0.16, pole=[0.25, 0.4, 1])
    p.leg(-1, None, 1.15, out=0.25, ankle=[-0.16, 0.125, -0.42], pole=[-0.25, -0.8, 1.0])
    s.work(p, u)
    tails(p, -0.15)
    s.extra(p, u, t)
    return p


def swims(s, u, t):
    """Arm over arm. The water is at 1.15 m over the place where he is."""
    p = Pose(s.bones)
    rock = wave(u)
    p.body([0, 0.10 + 0.02 * wave(u, 2), -0.35], roll(0.18 * rock) @ pitch(1.10), roll(0.36 * rock) @ pitch(0.98), yaw(0.10 * rock) @ pitch(0.10), (0.03, 0.03))
    for side, start in ((1, 0.0), (-1, 0.5)):
        kick = wave(u, 3, start)
        hip = p.p[10 if side > 0 else 13]
        p.leg(side, None, 1.55, out=0.05, ankle=hip + [side * 0.03, -0.36 + 0.13 * kick, -0.70], pole=[0.1 * side, -1, 0.4])
        a = TAU * (u + start)
        shoulder = p.p[ARM_L if side > 0 else ARM_R]
        hand = shoulder + [side * 0.08, 0.42 * np.sin(a) + 0.02, 0.10 + 0.40 * np.cos(a)]
        p.arm(side, hand, [0, -0.5 - 0.3 * np.sin(a), 0.9], [side * -0.8, 0.3, 0.2], [side * 0.9, 0.55, -0.35])
    s.slung(p)
    tails(p, -0.10 + 0.08 * wave(u, 2))
    s.extra(p, u, t)
    return p


def drops(s, u, t):
    """Down from a vehicle: he jumps, lands low and gets up."""
    p = Pose(s.bones)
    fly = np.clip(u / 0.36, 0, 1)
    y, z = 1.05 * (1 - fly * fly), -1.05 * (1 - fly)
    sink = key(u, (0, -0.10), (0.30, -0.02), (0.36, -0.10), (0.50, -0.38), (0.62, -0.34), (1, -0.02))
    bow = key(u, (0, 0.35), (0.30, 0.10), (0.50, 0.62), (0.65, 0.45), (1, 0.04))
    p.body([0, y + sink, z - 0.10 * bow], pitch(bow * 0.6) @ yaw(-0.1), pitch(bow) @ yaw(-0.1), pitch(0.10 + bow * 0.25), (0.02, 0.02))
    tuck = key(u, (0, 0.20), (0.22, 0.10), (0.34, 0.0))
    p.leg(1, [0.15, y + tuck, z + 0.12], 0.35 * (1 - fly), out=0.15)
    p.leg(-1, [-0.15, y + tuck * 0.6, z - 0.10], 0.35 * (1 - fly), out=0.2)
    s.port(p, 0, wave(u) * 0.5) if u < 0.8 else s.low(p, t, 0)
    tails(p, key(u, (0, 0.5), (0.3, -0.7), (0.5, 0.1), (1, 0)))
    s.extra(p, u, t)
    return p


def flies(s, u, t):
    """Carried by the engines on his back."""
    p = Pose(s.bones)
    p.body([0, 0.05 + 0.02 * wave(u), 0], pitch(0.42 + 0.03 * wave(u)), pitch(0.30), pitch(0.02), (0.03, 0.03))
    for side in (1, -1):
        hip = p.p[10 if side > 0 else 13]
        p.leg(side, None, 1.0, out=0.10, ankle=hip + [side * (0.03 + 0.02 * wave(u)), -0.68 + 0.05 * side, -0.34 - 0.10 * side + 0.03 * wave(u, 1, 0.25 * side)])
    s.port(p, 0.3 * wave(u), 0)
    tails(p, 0.65 + 0.08 * wave(u, 2))
    s.extra(p, u, t)
    return p


def ropes(s, u, t):
    """Down a rope from a helicopter: it runs through both hands and between his boots."""
    p = Pose(s.bones)
    sway = wave(u)
    p.body([0, 0.10, -0.12], roll(0.05 * sway) @ pitch(-0.06), roll(-0.04 * sway) @ pitch(0.10), pitch(0.30), (0.05, 0.05))
    for side in (1, -1):
        p.leg(side, None, 0.75, out=0.05, ankle=[side * 0.065, 0.40 + 0.06 * side + 0.02 * sway, 0.10], pole=[0.45 * side, 0.2, 1])
    s.slung(p)
    p.arm(1, [0.0, 1.88 + 0.02 * sway, 0.27], [-0.75, 0.25, 0.45], [0, 1, 0], [1, -0.55, 0.2])
    p.arm(-1, [0.0, 1.62 - 0.02 * sway, 0.27], [0.75, 0.25, 0.45], [0, 1, 0], [-1, -0.65, 0.2])
    tails(p, 0.25 + 0.10 * wave(u, 2))
    s.extra(p, u, t)
    return p


def cheers(s, u, t):
    """It is won: he holds up what he has."""
    p = Pose(s.bones)
    hop = abs(wave(u, 1))
    p.body([0, -0.03 + 0.07 * hop, 0], yaw(0.12 * wave(u)), pitch(-0.12) @ roll(0.06 * wave(u)), pitch(-0.28), (0.05, 0.05))
    for side in (1, -1):
        p.leg(side, [side * 0.14, max(0, 0.10 * hop - 0.03), 0.02], 0.5 * hop, out=0.25)
    c = p.r[CHEST]
    if s.kneels or s.runs:
        up = 0.10 * hop
        p.hold(WEAPON, self_high(s, p, up), c @ facing([0.55, 0.80, 0.15], [0, 0.1, 1]))
        s.right(p, (-0.95, -0.1, 0.1))
        p.arm(1, p.p[ARM_L] + [0.20, 0.38 + 0.12 * hop, 0.05], [-0.1, 1, 0], [0, 0, 1], (1, -0.2, 0.1))
    s.cheer(p, hop) if hasattr(s, "cheer") else None
    tails(p, 0.10 * hop)
    s.extra(p, u, t)
    return p


def salutes(s, u, t):
    """Before the flag: straight, the flat right hand at the rim of the helmet, what he carries on his back."""
    p = Pose(s.bones)
    breath = np.sin(TAU * u)
    p.body([0, 0.004 * breath, 0], hips=np.eye(3), chest=pitch(-0.055 - 0.010 * breath), head=pitch(-0.07), shrug=(0.0, 0.012))
    stands(p, s, out=0.38)
    s.slung(p)
    h = p.r[HEAD]
    p.arm(-1, p.p[HEAD] + h @ np.array([-0.135, 0.150, 0.110]), h @ [0.80, 0.50, 0.12], h @ [0.10, -0.25, 1.0], (-1, -0.12, 0.30))
    p.arm(1, p.p[ARM_L] + [0.075, -0.60, 0.02], [0.02, -1, 0.04], [0, 0, 1], (0.5, -0.1, -1))
    tails(p, 0.01 * breath)
    s.extra(p, u, t)
    return p


def self_high(s, p, up):
    return p.p[ARM_R] + np.array([-0.17, 0.36 + up, 0.10])


# ---- How they fall ----

def limp(p, s, u, spread=1.0, arms=((0.9, 0.35, 0.1), (-0.9, 0.35, 0.1))):
    """Arms that nobody holds any more."""
    for side, way in zip((1, -1), arms):
        w = np.asarray(way, float)
        shoulder = p.p[ARM_L if side > 0 else ARM_R]
        p.arm(side, shoulder + unit(w) * (0.46 + 0.10 * spread), unit(w) + [0, -0.15, 0], [0, 0, 1.0] if abs(unit(w)[2]) < 0.8 else [0, 1.0, 0], [side * 0.3, -0.8, -0.4])


def falls(s, u, t, how):
    p = Pose(s.bones)
    st = s.bones.stilts
    if how == "back":    # hit from the front: the head goes back, the knees give way
        a = -1.52 * ease(u / 0.62) ** 1.5
        a += 0.05 * bump(u, 0.70, 0.05)
        sink = key(u, (0, 0), (0.30, -0.20), (0.62, -0.02), (1, 0))
        p.body([0, sink, 0], pitch(-0.10), pitch(key(u, (0, 0.0), (0.10, -0.35), (0.35, 0.25), (0.66, 0.0), (1, 0.0))), pitch(key(u, (0, 0), (0.08, -0.45), (0.4, 0.3), (0.66, -0.25), (1, -0.05))) @ yaw(key(u, (0.6, 0), (1, 0.5))))
        knee = key(u, (0, 0), (0.30, 0.16), (0.62, 0.10), (1, 0.0))
        p.leg(1, [0.17, 0, 0.06 + knee], 0, out=0.35)
        p.leg(-1, [-0.15, 0.10 * ease(u), 0.02], 0.2, out=0.55)
        up = key(u, (0, 0.2), (0.25, 0.9), (0.62, 0.35), (1, 0.05))
        limp(p, s, u, 1, ((0.85, up - 0.25, 0.35 - 0.3 * u), (-0.75, up, 0.30 - 0.3 * u)))
        p.all(pitch(a), [0, 0.115 * ease(u / 0.6), 0], [0, 0, -0.08])
        s.dropped_from(p, u, (0.62, 0.06, 0.10), 0.7)
    elif how == "front":    # to his knees first, then on his face
        down = key(u, (0, 0), (0.34, 1), (1, 1))
        over = ease((u - 0.32) / 0.34) ** 1.3
        p.body([0, -0.46 * down, 0.06 * down], pitch(0.05 + 0.10 * down), pitch(0.10 + 0.45 * down * (1 - over)), pitch(0.55 * down * (1 - over) - 0.20 * over) @ yaw(0.7 * over), (0, 0))
        for side in (1, -1):
            start, end = np.array([side * 0.14, 0.095, 0.0]), np.array([side * 0.17, 0.11, -0.42])
            end = end * (1 - over) + np.array([side * 0.19, -0.31 + 0.03 * side, 0.02]) * over    # the shins sink to the ground after him
            p.leg(side, None, 1.25 * down * (1 - over) + 0.9 * over, out=0.2, ankle=start * (1 - down) + end * down, pole=[side * 0.25, -0.6 * down * (1 - over), 1])
        limp(p, s, u, 1, ((0.45 + 0.3 * over, -0.75 + 1.1 * over, 0.35), (-0.50 - 0.3 * over, -0.75 + 1.45 * over, 0.25)))
        p.all(pitch(1.45 * over + 0.03 * bump(u, 0.72, 0.04)), [0, 0.02 * over, 0.0], [0, 0.10, 0.02])
        s.dropped_from(p, u, (-0.55, 0.06, 0.75), -0.5)
    elif how == "side":    # turned by the hit, down on his side
        spin = 1.9 * ease(u / 0.50)
        over = ease((u - 0.10) / 0.52) ** 1.4
        sink = key(u, (0, 0), (0.32, -0.26), (0.62, -0.08), (1, -0.08))
        p.body([0, sink, 0], yaw(0.25 * (1 - over)), yaw(0.6 * bump(u, 0.15, 0.12)) @ pitch(0.22), pitch(0.25) @ roll(-0.25 * over))
        p.leg(1, [0.12, 0.02, 0.18 * over + 0.05], 0.2, out=0.1)
        p.leg(-1, [-0.10, 0.03, -0.20 * over], 0.4, out=0.2)
        limp(p, s, u, 1, ((0.55 - 0.3 * over, 0.45 - 0.5 * over, 0.75), (-0.75 + 0.95 * over, 0.35 - 0.45 * over, 0.65)))
        p.all(yaw(spin) @ roll(-1.48 * over), [0, 0.13 * over, 0], [0, 0, 0])
        s.dropped_from(p, u, (0.15, 0.06, 0.85), 1.5)
    elif how == "blast":    # thrown back through the air, over and over
        fly = np.clip(u / 0.60, 0, 1)
        y = 1.35 * 4 * fly * (1 - fly) * (1 - 0.25 * fly)
        z = -2.6 * (1 - (1 - np.clip(u / 0.86, 0, 1)) ** 1.7)
        a = -1.50 * ease(fly * 1.35) - (TAU * 1.0 if s.tumbles else 0) * ease(fly)
        flail = np.sin(u * 17) * (1 - ease((u - 0.5) / 0.2))
        p.body([0, 0, 0], pitch(0.25 * (1 - fly)), pitch(0.45 * np.sin(np.pi * fly)), pitch(0.3 * np.sin(np.pi * fly) - 0.1))
        p.leg(1, None, 0.7, out=0.3, ankle=np.array([0.26, 0.12 + 0.22 * np.sin(np.pi * fly) + 0.05 * flail + st * 0.0, 0.30 * np.sin(np.pi * fly)]))
        p.leg(-1, None, 0.5, out=0.3, ankle=np.array([-0.24, 0.10 + 0.12 * np.sin(np.pi * fly) - 0.06 * flail, -0.05]))
        limp(p, s, u, 1, ((0.85, 0.5 + 0.4 * flail, 0.3), (-0.85, 0.6 - 0.4 * flail, 0.15)))
        slide = 0.115 * ease(fly)
        p.all(pitch(a), [0, y + slide - 0.9 * np.sin(np.pi * fly) * 0.0, z], [0, 0.9 * (1 - ease(fly)), 0])
        s.dropped_from(p, u, (0.9, 0.06, -1.3), 2.2, high=1.6)
    elif how == "drown":    # he throws up his arms and goes under
        p.body([0, 0.05, -0.05], pitch(0.15), pitch(0.05 + 0.1 * wave(u, 2)), pitch(-0.45), (0.05, 0.05))
        for side, start in ((1, 0), (-1, 0.4)):
            hip = p.p[10 if side > 0 else 13]
            p.leg(side, None, 1.1, ankle=hip + [side * 0.05, -0.70, 0.12 * wave(u, 3, start)])
        limp(p, s, u, 1, ((0.35 + 0.3 * wave(u, 3), 0.95, 0.15), (-0.35 + 0.3 * wave(u, 3, 0.3), 0.95, 0.15)))
        s.slung(p)
    tails(p, 0.1 if how != "blast" else 0.5 * (1 - ease(u)))
    s.extra(p, u, t)
    return p


def dropped_from(self, p, u, at, turned, high=0.5):
    """What he held flies out of the hand and comes to lie beside him."""
    from rig import between
    q = Pose(self.bones)
    q.body([0, -0.05, 0], yaw(-0.1), yaw(-0.1), np.eye(3))
    self.low(q)
    here, way = q.p[WEAPON], q.r[WEAPON]
    t = np.clip((u - 0.04) / 0.52, 0, 1)
    spot = here * (1 - t) + np.asarray(at, float) * t + np.array([0, high * 4 * t * (1 - t), 0])
    lies = yaw(turned) @ roll(np.pi / 2 * 0.97)
    p.hold(WEAPON, spot, between(way, lies, ease(t)))
    if ITEM in self.lets_go:
        spot = q.p[ITEM] * (1 - t) + (np.asarray(at, float) * [-1, 1, 1] + [0, 0, 0.2]) * t + np.array([0, high * 3 * t * (1 - t), 0])
        p.hold(ITEM, spot, between(q.r[ITEM], yaw(-turned) @ self.item_lies, ease(t)))


Style.dropped_from, Style.tumbles, Style.lets_go, Style.item_lies = dropped_from, False, (), roll(np.pi / 2)


# ---- Styles ----

class Old(Style):
    grip2, stock, muzzle, kick, bursts, crawls = (0.0, 0.030, 0.36), (0.045, 0.010, 0.335), (0, 0.066, 0.92), 0.075, 1, True


class Rifle(Style):
    crawls = True


class Long(Style):
    """A rifle longer than he is tall: carried upright, and fired from the ground."""
    grip2, stock, muzzle, kick, bursts, crawls = (0.0, 0.030, 0.36), (0.045, 0.010, 0.335), (0, 0.066, 1.46), 0.11, 1, True

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        c = p.r[CHEST]
        p.hold(WEAPON, self.place(p, [-0.20, 1.10 + 0.004 * sway, 0.225]), facing(c @ unit([0.42, 0.88, 0.22]), c @ [0.1, -0.2, 1.0]))
        self.right(p, (-0.80, -0.45, -0.45))
        self.left(p, (0.8, -0.6, 0.1))

    def port(self, p, sway=0.0, bob=0.0):
        self.low(p, 0, bob)


class Launcher(Style):
    """A tube on the right shoulder. On the way he holds it with one hand, and the other arm swings."""
    grip2, stock, muzzle, kick, bursts, high, runs = (0, 0.045, 0.27), (-0.010, 0.075, 0.170), (0, 0.150, 0.78), 0.09, 1, 0.75, True
    tube = 0.150
    load = 0.75

    def left(self, p, pole=(0.55, -0.85, 0.05)):
        w = p.r[WEAPON]
        p.arm(1, p.on(WEAPON, self.grip2), w @ [-0.25, 0.1, 1.0], w @ [0, 1, 0.1], pole)

    def carry(self, p, tilt, sway=0.0, swing_=0.0):
        """The long tube nods after each step and swings a little to both sides."""
        c = p.r[CHEST]
        r = steady(c) @ pitch(-tilt + 0.022 * sway) @ yaw(-0.10 + 0.045 * swing_)
        spot = self.place(p, [-0.222, 1.640 + 0.006 * sway, 0.10])
        p.hold(WEAPON, spot - r @ np.array([0, self.tube, 0]), r)
        self.right(p, (-0.80, -0.75, 0.15))

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        self.carry(p, 0.42, sway)
        c = p.r[CHEST]
        p.arm(1, self.place(p, [0.275, 0.985, 0.10]), c @ [0.05, -1, 0.15], c @ [-0.2, 0, 1], (0.65, -0.1, -0.7))

    def stroll(self, p, twist, beat, u):
        self.carry(p, 0.30, beat, twist)
        swing(self, p, 1, -twist, 0.48)

    def port(self, p, sway=0.0, bob=0.0):
        self.carry(p, 0.26, bob, sway)
        swing(self, p, 1, -sway, 0.80, bent=True)

    def aim_body(self, p):
        return dict(chest=yaw(-0.12) @ pitch(0.02), head=yaw(-0.02) @ pitch(0.04) @ roll(-0.16), shrug=(0.02, 0.02))

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        r = pitch(-up - 0.12 * kick) @ yaw(0.010 * sway)
        p.hold(WEAPON, p.p[ARM_R] + r @ (np.asarray(self.stock) + [0, 0.004 * sway - 0.02, 0.05 - self.kick * kick]), r)
        self.both(p, (-0.85, -0.65, 0.1), (0.50, -0.9, 0.2))


class Rocket(Launcher):
    grip2, muzzle, tube = (0, 0.020, 0.215), (0, 0.125, 1.02), 0.125
    load = 0.90
    stock = (-0.010, 0.075, 0.150)


def swing(s, p, side, much, far, bent=False):
    """An arm that hangs and swings against the legs."""
    c, shoulder = p.r[CHEST], p.p[ARM_L if side > 0 else ARM_R]
    a = far * much
    if bent:    # as one runs: the elbow is at a right angle
        elbow = np.array([side * 0.10, -0.23 * np.cos(a), 0.26 * np.sin(a)])
        hand = elbow + np.array([-side * 0.06, 0.09 + 0.12 * np.sin(a), 0.27])
        p.arm(side, shoulder + c @ hand, c @ [-side * 0.2, 0.25 + 0.3 * np.sin(a), 1], c @ [-side * 0.4, 1, 0], c @ [side * 0.4, -0.5, -1.0])
    else:
        hand = np.array([side * 0.10, -0.545 * np.cos(a), 0.05 + 0.50 * np.sin(a)])
        p.arm(side, shoulder + c @ hand, c @ [side * 0.02, -1, 0.10 + 0.8 * np.sin(a)], c @ [-side * 0.25, 0, 1], c @ [side * 0.4, 0, -1.0])


class Tool(Style):
    """An engineer: a burner in the right hand, a case in the left one, and work on his knees."""
    muzzle, kneels, bursts = (0, 0.07, 0.32), False, 1
    lets_go = (ITEM,)
    load = 0.55

    def hang(self, p, much=0.0, far=0.0, bent=False):
        swing(self, p, -1, much, far, bent)
        w = p.r[9]
        p.hold(WEAPON, p.p[9] + w @ (self.bones.down * [-1, 1, 1]) * 0.085, w @ pitch(0.25))
        # The case hangs from the hand, whatever the arm does.
        shoulder = p.p[ARM_L]
        c = p.r[CHEST]
        a = -0.5 * far * much
        grip = shoulder + c @ np.array([0.10, -0.535 * np.cos(a), 0.52 * np.sin(a) + 0.02])
        p.arm(1, grip, [0.03, -1, 0.05], c @ [0, 0, 1], c @ [0.4, 0, -1])
        p.hold(ITEM, grip, between_level(c, 0.25 * a))

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        self.hang(p, 0.05 * sway, 1.0)

    def stroll(self, p, twist, beat, u):
        self.hang(p, twist, 0.55)

    def port(self, p, sway=0.0, bob=0.0):
        self.hang(p, sway, 0.82, True)

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        self.hang(p)

    def aim_body(self, p):
        return dict(chest=yaw(-0.05), head=np.eye(3))

    def reach(self, u):
        """How far to one side he works now."""
        return wave(u, 1)

    def work(self, p, u):
        # The flame goes along a seam; twice he moves the piece with the other hand.
        x, z = 0.17 * self.reach(u), 0.05 * wave(u, 2, 0.2)
        spot = np.array([-0.05 + x, 0.36 + 0.05 * wave(u, 4), 0.50 + z])
        r = facing([0.18, -0.62, 0.75])
        p.hold(WEAPON, spot, r)
        self.right(p, (-0.85, -0.2, -0.2))
        p.arm(1, [0.20 + 0.10 * wave(u, 1, 0.1), 0.30 + 0.05 * max(0, wave(u, 2)), 0.52 + 0.05 * wave(u, 2, 0.3)], [-0.2, -0.75, 0.6], [-1, 0.1, 0.2], (0.9, -0.1, -0.1))
        p.hold(ITEM, [0.42, 0.335, 0.10], yaw(0.5))

    def cheer(self, p, hop):
        p.arm(1, p.p[ARM_L] + [0.20, 0.38 + 0.12 * hop, 0.05], [-0.1, 1, 0], [0, 0, 1], (1, -0.2, 0.1))
        p.hold(ITEM, [0.45, 0.335, 0.25], yaw(0.4))

    def slung(self, p):
        super().slung(p)
        c = p.r[CHEST]
        p.hold(ITEM, self.place(p, [0.0, 1.42, -0.36]), c @ pitch(-1.3))


def steady(c):
    """What is heavy does not nod as far as the chest that carries it: half of it."""
    return c @ pitch(-0.5 * np.arcsin(np.clip(-c[1, 2], -1, 1)))


def between_level(r, a):
    """The turn of something that hangs: only the way it looks is taken from the body."""
    return yaw(np.arctan2(r[0, 2], r[2, 2])) @ pitch(a)


class Pad(Style):
    """Both hands on a device that hangs before the chest. In a hurry he lays one arm over it."""
    muzzle, muzzle_on, kneels, bursts = (0, 0.05, 0.10), ITEM, True, 1
    lets_go = (ITEM,)
    tilt = 0.45
    load = 0.50

    def board(self, p, bob=0.0, high=0.0):
        c = p.r[CHEST]
        p.hold(ITEM, self.place(p, [0, 1.085 + high + 0.012 * bob, 0.325]), c @ pitch(0.05))
        p.hold(WEAPON, self.place(p, [-0.10, 1.20, -0.36]), c @ facing([0.62, 0.78, 0.0], [0, 0, -1.0]))

    def types(self, p, u, speed=3):
        tap = lambda start, k: 0.020 * max(0, wave(u, k, start))
        p.arm(-1, p.on(ITEM, [-0.085 + 0.03 * wave(u, 2), 0.075 + tap(0, speed * 2 + 1), 0.0]), p.r[ITEM] @ [0.15, -0.28, 1], p.r[ITEM] @ [1, 0.15, 0], (-0.9, -0.5, -0.4))
        p.arm(1, p.on(ITEM, [0.085 - 0.03 * wave(u, 2, 0.3), 0.075 + tap(0.4, speed * 2 - 1), 0.0]), p.r[ITEM] @ [-0.15, -0.28, 1], p.r[ITEM] @ [-1, 0.15, 0], (0.9, -0.5, -0.4))

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        self.board(p, sway * 0.3)
        c = p.r[CHEST]
        for side in (1, -1):
            p.arm(side, p.on(ITEM, [side * 0.205, 0.0, 0.02]), c @ [side * 0.05, 0.1, 1], c @ [-side * 0.3, 1, 0], (side * 0.7, -0.7, -0.5))

    def stroll(self, p, twist, beat, u):
        """One hand keeps hold of it, the other arm swings."""
        self.board(p, 1.6 * beat)
        c = p.r[CHEST]
        p.arm(1, p.on(ITEM, [0.205, 0.0, 0.02]), c @ [0.05, 0.1, 1], c @ [-0.3, 1, 0], (0.7, -0.7, -0.5))
        swing(self, p, -1, twist, 0.50)

    def port(self, p, sway=0.0, bob=0.0):
        self.board(p, 2.0 * bob, 0.02)
        c = p.r[CHEST]
        p.arm(1, p.on(ITEM, [0.15, 0.10, 0.10]), c @ [-0.85, 0.05, 0.5], c @ [0.1, 1, 0.2], (0.9, -0.5, 0))
        swing(self, p, -1, sway, 0.82, True)

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        self.board(p, 0)
        self.types(p, 0.1 * sway)

    def aim_body(self, p):
        return dict(chest=yaw(-0.05) @ pitch(0.10), head=pitch(0.28))

    def more(self):
        def hack(u, t):
            p = Pose(self.bones)
            p.body([0, -0.44, -0.02], pitch(0.05), pitch(0.14 + 0.02 * wave(u)), pitch(0.40 - 0.35 * bump(u, 0.75, 0.08)) @ yaw(0.5 * bump(u, 0.75, 0.08)))
            p.leg(1, [0.14, 0, 0.33], out=0.10, pole=[0.22, 0.4, 1])
            p.leg(-1, None, 1.15, out=0.3, ankle=[-0.18, 0.125, -0.42], pole=[-0.3, -0.8, 1.0])
            self.board(p)
            self.types(p, u, 4)
            return tails(p, -0.1)
        return dict(special=(3.0, 14, True, hack))

    def cheer(self, p, hop):
        p.hold(ITEM, self.place(p, [0, 1.085, 0.325]), p.r[CHEST])
        p.hold(WEAPON, self.place(p, [-0.10, 1.20, -0.36]), p.r[CHEST])


# What turns by itself turns once in each movement. The game mixes two rows number by number, and the place around which a bone turns lies more than
# 1 m from it: with 80 degrees between two rows a drill flew half a metre beside its handle.

class Staff(Style):
    """A staff that is planted beside him, and a free hand that speaks. spin: what turns at its top."""
    kneels, runs, bursts = False, True, 1
    muzzle = (0, 1.05, 0.06)
    spin = None    # the place on the staff around which it turns
    load = 0.05

    def __init__(self):
        if self.spin:
            self.bones = Bones()
            self.bones.at[WHEEL] = self.bones.at[WEAPON] + self.spin

    def right(self, p, pole=(-0.8, -0.5, -0.35)):
        w = p.r[WEAPON]
        p.arm(-1, p.p[WEAPON], w @ [0.35, -0.1, 1.0], w @ [0, 1, 0.0], pole)

    def plant(self, p, lean=0.0, high=0.0, ahead=0.0):
        r = between_level(p.r[CHEST], lean) @ roll(0.05)
        p.hold(WEAPON, self.place(p, [-0.345, 1.150, 0.215 + ahead]) * [1, 0, 1] + [0, 1.115 + high + self.bones.stilts, 0], r)
        self.right(p)

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        self.plant(p)
        c = p.r[CHEST]
        p.arm(1, self.place(p, [0.13, 1.045, 0.255 + 0.004 * sway]), c @ [-0.75, 0.15, 0.55], c @ [0.1, 1, 0.1], (0.8, -0.6, -0.3))

    def stroll(self, p, twist, beat, u):
        # The staff comes ahead with the left leg.
        self.plant(p, 0.12 * twist, 0.05 * max(0, wave(u, 1, 0.55)), 0.06 * twist)
        swing(self, p, 1, -twist, 0.55)

    def port(self, p, sway=0.0, bob=0.0):
        c = p.r[CHEST]
        p.hold(WEAPON, self.place(p, [-0.300, 1.08 + 0.02 * bob, 0.14 + 0.10 * sway]), between_level(c, 0.50 + 0.10 * bob) @ roll(0.12))
        self.right(p)
        swing(self, p, 1, -sway, 0.62, True)

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        r = pitch(0.30 + 0.35 * kick)
        p.hold(WEAPON, p.p[ARM_R] + [-0.06, 0.02 + 0.02 * sway, 0.36 + 0.06 * kick], r)
        self.right(p, (-0.9, -0.5, 0))
        p.arm(1, p.p[ARM_L] + [0.12, 0.06 + 0.02 * sway, 0.42 + 0.08 * kick], [-0.05, 0.25, 1], [-0.5, 0.9, 0], (0.8, -0.6, 0))

    def aim_body(self, p):
        return dict(chest=yaw(-0.10) @ pitch(-0.02), head=pitch(0.02))

    def more(self):
        def cast(u, t):
            p = Pose(self.bones)
            rise = 0.5 + 0.5 * wave(u)
            p.body([0, -0.04 + 0.03 * rise, 0], yaw(0.10 * wave(u)), pitch(-0.10 - 0.06 * rise) @ yaw(0.12 * wave(u)), pitch(-0.22 * rise))
            stands(p, self, ahead=0.10)
            p.hold(WEAPON, p.p[ARM_R] + [-0.16, 0.20 + 0.10 * rise, 0.22], pitch(0.10 * wave(u, 1, 0.25)) @ roll(0.20 + 0.10 * wave(u, 1, 0.25)))
            self.right(p, (-0.95, -0.3, 0))
            a = TAU * u
            p.arm(1, p.p[ARM_L] + [0.30 + 0.12 * np.cos(a), 0.22 + 0.12 * np.sin(a), 0.22], [0.25, 0.75, 0.45], [-0.8, 0.2, 0.5], (0.8, -0.7, -0.1))
            tails(p, 0.10 + 0.05 * wave(u, 2))
            self.extra(p, u, t)
            return p
        return dict(special=(2.2, 14, True, cast))

    def extra(self, p, u, t):
        if self.spin:
            p.hold(WHEEL, p.on(WEAPON, self.spin), p.r[WEAPON] @ roll(TAU * u))

    def cheer(self, p, hop):
        p.hold(WEAPON, p.p[ARM_R] + [-0.18, 0.30 + 0.10 * hop, 0.12], roll(0.15))
        self.right(p, (-0.95, -0.2, 0))
        p.arm(1, p.p[ARM_L] + [0.20, 0.38 + 0.12 * hop, 0.05], [-0.1, 1, 0], [0, 0, 1], (1, -0.2, 0.1))


class Disc(Staff):
    """The great disc that turns before his face."""
    spin, muzzle = (0, 0.86, 0.075), (0, 0.86, 0.10)


class Fan(Staff):
    spin, muzzle = (0, 1.24, 0.05), (0, 1.24, 0.12)


class Gloves(Style):
    """Nothing in his hands but lightning."""
    kneels, bursts, pace, wide, muzzle_on = False, 1, 0.95, 0.045, 9
    bones = Bones(1.16)

    def __init__(self):
        self.muzzle = tuple(self.bones.wrist * [-1, 1, 1] + self.bones.down * [-1, 1, 1] * 0.30)

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        c = p.r[CHEST]
        for side in (1, -1):
            p.arm(side, p.p[ARM_L if side > 0 else ARM_R] + c @ [side * 0.20, -0.42 + 0.008 * sway, 0.20], c @ [side * 0.10, -0.75, 0.65], c @ [-side * 0.8, 0.3, 0.5], (side * 0.9, -0.1, -0.6))

    def stroll(self, p, twist, beat, u):
        c = p.r[CHEST]
        for side in (1, -1):
            a = -side * twist * 0.35
            p.arm(side, p.p[ARM_L if side > 0 else ARM_R] + c @ [side * 0.20, -0.45, 0.10 + 0.32 * np.sin(a)], c @ [side * 0.10, -0.9, 0.3 + np.sin(a)], c @ [-side * 0.6, 0.2, 0.7], (side * 0.9, -0.1, -0.6))

    def port(self, p, sway=0.0, bob=0.0):
        for side in (1, -1):
            swing(self, p, side, -side * sway, 0.80, True)

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        r = pitch(-up)
        for side in (1, -1):
            p.arm(side, p.p[ARM_L if side > 0 else ARM_R] + r @ [-side * 0.06, -0.04 + 0.008 * sway * side, 0.44 + 0.10 * kick], r @ [-side * 0.10, 0.02, 1], [-side * 0.75, 0.65, 0], (side * 1.0, -0.4, 0))

    def aim_body(self, p):
        return dict(chest=yaw(-0.05) @ pitch(0.10), head=pitch(0.06))

    def slung(self, p):
        pass

    def cheer(self, p, hop):
        for side in (1, -1):
            p.arm(side, p.p[ARM_L if side > 0 else ARM_R] + [side * 0.22, 0.36 + 0.10 * hop, 0.05], [-side * 0.1, 1, 0], [0, 0, 1], (side, -0.2, 0.1))


class Sneak(Tool):
    """A spy: bent, on his toes, one hand on his collar and a case in the other. He looks over his shoulder, looks into his case, and opens locks."""
    muzzle, pace, load = (0, 0.0, 0.20), 0.92, 0.10

    def on_hip(self, p, bone, spot, r):
        h = p.r[HIPS]
        p.hold(bone, p.p[HIPS] + h @ (np.asarray(spot, float) - self.bones.hips), h @ r)

    def picks(self, p):
        """The small tool waits at his belt."""
        self.on_hip(p, WEAPON, [-0.165, 1.00, 0.115], pitch(1.45))

    def case(self, p, much=0.0, far=0.0):
        c, a = p.r[CHEST], far * much
        grip = p.p[ARM_L] + c @ np.array([0.155, -0.525 * np.cos(a), 0]) + yaw(np.arctan2(c[0, 2], c[2, 2])) @ [0, 0, 0.02 + 0.52 * np.sin(a)]
        p.arm(1, grip, [0.06, -1, 0.05 + 0.5 * np.sin(a)], c @ [0, 0, 1], c @ [0.5, 0, -1])
        p.hold(ITEM, grip, between_level(c, -0.3 * a))

    def shut(self, p, sway=0.0):
        """The right hand holds the coat together."""
        c = p.r[CHEST]
        p.arm(-1, self.place(p, [0.010, 1.265 + 0.005 * sway, 0.215]), c @ [0.88, 0.34, 0.12], c @ [-0.2, 0.9, 0.35], (-0.85, -0.75, 0.05))

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        self.picks(p)
        self.case(p, 0.05 * sway, 1.0)
        self.shut(p, sway)

    def stroll(self, p, twist, beat, u):
        self.picks(p)
        self.case(p, -twist, 0.34)
        swing(self, p, -1, twist, 0.52)

    def port(self, p, sway=0.0, bob=0.0):
        self.picks(p)
        self.case(p, -sway, 0.62)
        swing(self, p, -1, sway, 0.85, True)

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        self.case(p)
        p.hold(WEAPON, p.p[ARM_R] + [-0.02, -0.12 + 0.004 * sway, 0.42 + 0.06 * kick], pitch(-up))
        self.right(p, (-0.9, -0.5, 0))

    def slung(self, p):
        self.picks(p)
        self.on_hip(p, ITEM, [0.275, 1.06, 0.0], np.eye(3))

    def cheer(self, p, hop):
        self.low(p)

    def more(self):
        def waits(kind):
            def how(u, t):
                p = Pose(self.bones)
                breath, shift, back, bow = np.sin(TAU * round(t / 3.0) * u), wave(u), 0.0, 0.0
                gaze = 0.28 * wave(u, 2, 0.1)
                if kind == 1:    # over one shoulder, and over the other one
                    back = gaze = key(u, (0, 0), (0.08, 1.45), (0.30, 1.50), (0.40, 0.15), (0.50, 0.10), (0.58, -1.40), (0.80, -1.50), (0.90, 0), (1, 0))
                if kind == 2:    # into the mirror, or into the bag
                    bow = key(u, (0, 0), (0.16, 1), (0.80, 1), (0.94, 0), (1, 0))
                    gaze = gaze * (1 - bow) + 0.22 * bow
                p.body([0.020 * shift, -0.055 - 0.005 * breath, 0], yaw(-0.20 + 0.10 * back) @ roll(-0.03 * shift), yaw(-0.12 + 0.42 * back) @ pitch(0.17 - 0.015 * breath - 0.10 * bow), yaw(gaze) @ pitch(0.02 + 0.22 * bow) @ roll(0.16 * bow * wave(u, 2)), (0.02 + 0.006 * breath,) * 2)
                stands(p, self, ahead=0.10, out=0.34)
                self.low(p, t, breath)
                if bow > 0:
                    c = p.r[CHEST]
                    grip = p.p[ITEM] * (1 - bow) + self.place(p, [0.10, 1.445, 0.400]) * bow
                    lifted = between(p.r[ITEM], c @ yaw(np.pi / 2 - 0.12) @ roll(0.22), bow)
                    p.hold(ITEM, grip, lifted)
                    p.arm(1, grip, c @ unit([-0.9 * bow + 0.05, -1 + 1.1 * bow, 0.35 * bow + 0.03]), lifted @ [0, 0, 1], (0.9, -0.75, -0.5 + 0.5 * bow))
                    h, near = p.r[HEAD], ease((bow - 0.5) * 2)
                    lip = p.p[HEAD] + h @ np.array([-0.075 - 0.012 * wave(u, 6), 0.070 + 0.010 * wave(u, 6, 0.25), 0.150])
                    chest = self.place(p, [0.010, 1.265, 0.215])
                    p.arm(-1, chest * (1 - near) + lip * near, c @ unit([0.88 - 0.35 * near, 0.34 + 0.5 * near, 0.12]), c @ [-0.2, 0.9 - 0.7 * near, 0.35 + 0.5 * near], (-0.85, -0.75, 0.05))
                tails(p, 0.02 + 0.015 * breath, -0.02 * shift)
                return p
            return how

        def creeps(u, t):
            """On his toes, the knees high."""
            p, m = gait(self, u, "walk", STRIDES["walk"] * self.pace)
            twist = m["step"]
            p.body([m["sway"], m["bob"] - 0.075, -0.03], yaw(-0.13 * twist) @ pitch(0.10), yaw(0.16 * twist) @ pitch(0.33 + 0.04 * m["beat"]), yaw(0.20 * wave(u)) @ pitch(0.02), (0.035 + 0.008 * m["beat"],) * 2)
            for side, foot, tilt in m["feet"]:
                p.leg(side, np.array(foot) * [1, 2.3, 1], tilt + (0.10 if foot[1] > 0 else 0), out=0.10)
            self.stroll(p, twist, m["beat"], u)
            p.p[PACK] = p.p[PACK] + [0, -0.012 * m["beat"], 0]
            tails(p, 0.26 + 0.08 * np.cos(2 * TAU * (u + 0.13)), 0.06 * np.sin(TAU * (u + 0.1)))
            return p

        def opens(u, t):
            """On one knee before a lock: he feels with the tool, listens, looks behind him, and then it gives way."""
            p = Pose(self.bones)
            back = key(u, (0, 0), (0.44, 0), (0.50, 1), (0.62, 1), (0.68, 0), (1, 0))
            hears = key(u, (0, 0), (0.12, 0), (0.20, 1), (0.40, 1), (0.46, 0), (0.70, 0), (0.76, 0.7), (0.86, 0.7), (0.94, 0), (1, 0))
            gives = bump(u, 0.90, 0.035)
            p.body([0, -0.44, 0.02 + 0.02 * hears], yaw(-0.10) @ pitch(0.08), yaw(-0.10 + 0.34 * back) @ pitch(0.26 + 0.08 * hears - 0.12 * back), yaw(1.45 * back + 0.50 * hears) @ pitch(0.22 - 0.16 * back) @ roll(0.22 * hears), (0.03, 0.03))
            p.leg(1, [0.165, 0, 0.30], out=0.22, pole=[0.40, 0.4, 1])
            p.leg(-1, None, 1.15, out=0.25, ankle=[-0.16, 0.125, -0.42], pole=[-0.25, -0.8, 1.0])
            feels = (1 - back) * (wave(u, 9) + 0.6 * wave(u, 14, 0.2))
            p.hold(WEAPON, [-0.045 + 0.004 * feels, 0.965 + 0.007 * feels, 0.375 + 0.012 * wave(u, 5)], facing([0.16, 0.12 + 0.05 * feels, 1]) @ roll(0.18 * feels + 0.9 * gives))
            self.right(p, (-0.9, -0.55, -0.1))
            p.arm(1, [0.085, 0.985 + 0.004 * wave(u, 5), 0.440], [-0.45, 0.35, 0.85], [-0.4, 0.9, 0], (0.9, -0.55, 0))
            p.hold(ITEM, [0.42, 0.325, 0.02], yaw(0.5))
            tails(p, 0.72)
            p.r[CAPE] = p.r[CHEST] @ pitch(0.05)
            return p

        def bows(u, t):
            """The end of the play: a deep bow with open arms."""
            p = Pose(self.bones)
            b = key(u, (0, 0), (0.30, 1), (0.52, 1), (0.85, 0), (1, 0))
            p.body([0, -0.02 - 0.05 * b, -0.13 * b], pitch(0.35 * b), pitch(-0.06 + 1.02 * b), pitch(-0.12 + 0.95 * b), (0.02, 0.02))
            p.leg(1, [0.13, 0, 0.05 + 0.20 * b], out=0.30)
            p.leg(-1, [-0.13, 0, -0.04 - 0.08 * b], out=0.5)
            c = p.r[CHEST]
            for side in (1, -1):
                p.arm(side, p.p[ARM_L if side > 0 else ARM_R] + [side * 0.46, -0.10 + 0.34 * (1 - b), 0.12], [side, 0.10, 0.25], [0, 0.3, 1.0], (side * 0.4, -0.9, -0.5))
            self.picks(p)
            p.hold(ITEM, [0.50, 0.335, 0.10], yaw(0.4))
            tails(p, 0.10 * b)
            return p
        return dict(idle=(6.0, 8, True, waits(0)), look=(5.6, 11, True, waits(1)), fiddle=(4.6, 14, True, waits(2)), walk=(1.0, 20, True, creeps), work=(3.6, 22, True, opens), special=(3.6, 22, True, opens), cheer=(2.6, 14, True, bows))


class Lance(Style):
    """Something heavy, held with both hands at the hip."""
    grip2, muzzle, bursts, kick, kneels = (0, -0.035, 0.380), (0, 0.062, 1.12), 1, 0.03, False
    hip = (-0.235, 1.030, 0.120)
    drop = 0.50
    load = 0.85

    def left(self, p, pole=(0.55, -0.85, 0.05)):
        w = p.r[WEAPON]
        p.arm(1, p.on(WEAPON, self.grip2), w @ [-0.30, 0.05, 1.0], w @ [0, 1, 0.1], pole)

    def held(self, p, down, across, bob=0.0):
        c = steady(p.r[CHEST])
        p.hold(WEAPON, self.place(p, np.asarray(self.hip) + [0, 0.022 * bob, 0]), facing(c @ unit([across, -down - 0.05 * bob, 1.0]), c @ UP))
        self.both(p, (-0.75, -0.2, -0.75), (0.8, -0.65, 0.1))

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        self.held(p, self.drop + 0.03 * sway, 0.34)

    def stroll(self, p, twist, beat, u):
        self.held(p, self.drop * 0.7, 0.34 + 0.08 * twist, beat)

    def port(self, p, sway=0.0, bob=0.0):
        self.held(p, self.drop * 0.3 - 0.05 * bob, 0.42 + 0.12 * sway, bob)

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        r = pitch(-up * 0.8 + 0.01 * sway) @ yaw(0.03 * sway)
        p.hold(WEAPON, self.place(p, np.asarray(self.hip) + [0.02, 0.06, 0.03 - self.kick * kick]), r)
        self.both(p, (-0.75, -0.2, -0.75), (0.8, -0.65, 0.1))

    def aim_body(self, p):
        return dict(chest=yaw(-0.34) @ pitch(0.10), head=pitch(0.04))


class Drill(Lance):
    grip2, muzzle, drop, hip = (0, -0.035, 0.300), (0, 0.075, 1.05), 0.25, (-0.215, 1.060, 0.115)
    axis = (0, 0.075, 0.45)

    def __init__(self):
        self.bones = Bones()
        self.bones.at[WHEEL] = self.bones.at[WEAPON] + self.axis

    def extra(self, p, u, t):
        p.hold(WHEEL, p.on(WEAPON, self.axis), p.r[WEAPON] @ roll(TAU * u))


class Exo(Style):
    """He stands in a frame with long legs of steel. The gun sits on his shoulder, and his hands hold its handles."""
    kneels, bursts, pace, wide, kick = False, 1, 1.45, 0.05, 0.10
    bones = Bones(1.0, 0.62)
    bent = 0.16    # the frame never stands straight: it waits on springs, and goes lower with every step
    muzzle_on = PACK
    muzzle = (-0.31, 2.40, 1.02)
    level = 1.0
    load = 0.35

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        c = p.r[CHEST]
        for side in (1, -1):
            p.arm(side, self.place(p, [side * 0.27, 1.085, 0.265]), c @ [side * 0.05, 0.05, 1], c @ [0, 1, 0.3], (side * 0.7, -0.6, -0.6))
        p.hold(WEAPON, self.place(p, [0, 1.2, 0]), c)

    def stroll(self, p, twist, beat, u):
        self.low(p)

    def port(self, p, sway=0.0, bob=0.0):
        self.low(p)

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        self.low(p)
        from rig import between
        p.r[PACK] = pitch(-up - 0.06 * kick) @ yaw(0.01 * sway)
        p.p[PACK] = p.p[CHEST] - p.r[PACK] @ np.array([0, 0, self.kick * kick])

    def aim_body(self, p):
        return dict(chest=pitch(0.03), head=pitch(0.06) @ roll(0.10))

    def cheer(self, p, hop):
        for side in (1, -1):
            p.arm(side, p.p[ARM_L if side > 0 else ARM_R] + [side * 0.22, 0.36 + 0.10 * hop, 0.05], [-side * 0.1, 1, 0], [0, 0, 1], (side, -0.2, 0.1))

    def slung(self, p):
        self.hold_ = p.hold(WEAPON, self.place(p, [0, 1.2, 0]), p.r[CHEST])


class Sword(Style):
    """A fencer: the blade far ahead, the other arm raised behind."""
    kneels, bursts, load = False, 1, 0.0
    muzzle = (0, 0.05, 1.25)

    def grip_it(self, p, spot, way, up=UP, pole=(-0.8, -0.6, -0.2)):
        r = facing(way, up)
        p.hold(WEAPON, spot, r)
        p.arm(-1, spot, r @ [0.05, -0.55, 1.0], r @ [0.15, 1, 0.55], pole)

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        c = p.r[CHEST]
        self.grip_it(p, p.p[ARM_R] + c @ [-0.13, -0.47, 0.17], c @ unit([-0.10, -0.62 + 0.03 * sway, 0.75]), c @ UP)
        p.arm(1, self.place(p, [0.215, 1.02, -0.09]), c @ [-0.6, -0.35, -0.6], c @ [0.3, 0.6, -0.2], (0.9, 0.1, -0.6))    # one hand on the hip, behind the cape

    def stroll(self, p, twist, beat, u):
        c = p.r[CHEST]
        self.grip_it(p, p.p[ARM_R] + c @ [-0.13, -0.47, 0.14 + 0.12 * twist], c @ unit([-0.12, -0.45, 0.80]), c @ UP)
        swing(self, p, 1, -twist, 0.45)

    def port(self, p, sway=0.0, bob=0.0):
        c = p.r[CHEST]
        self.grip_it(p, p.p[ARM_R] + c @ [-0.17, -0.38, -0.06 + 0.10 * sway], c @ unit([-0.30, 0.10, -0.95]), c @ UP, (-0.7, 0, -0.9))
        swing(self, p, 1, -sway, 0.75, True)

    def aim_body(self, p):
        return dict(chest=yaw(0.95) @ pitch(0.02), head=yaw(0.12), shrug=(0.0, 0.0))

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        spot = p.p[ARM_R] + [0.02, -0.10 + 0.01 * sway, 0.40 + 0.12 * kick]
        self.grip_it(p, spot, unit([0.02, 0.10 - 0.10 * kick + 0.02 * sway, 1]), pole=(-0.5, -1, 0))
        p.arm(1, p.p[ARM_L] + [0.10, 0.27, -0.30], [-0.1, 0.8, 0.5], [0.6, 0, 0.6], (0.4, 0.2, -1))

    def more(self):
        def cut(u, t):
            """A lunge with a turn: a stab, a cut from the left, a cut from above."""
            p = Pose(self.bones)
            sweep = key(u, (0, -0.2), (0.12, 0.0), (0.22, 0.0), (0.42, 1.5), (0.55, 1.3), (0.72, -1.2), (0.86, -1.0), (1, -0.2))
            deep = key(u, (0, 0.05), (0.12, 0.24), (0.22, 0.22), (0.45, 0.10), (0.70, 0.18), (1, 0.05))
            p.body([0, -deep, 0.10 * deep], yaw(0.5 + 0.3 * sweep), yaw(0.7 + 0.45 * sweep) @ pitch(0.10 + 0.4 * deep), yaw(0.15), (0, 0))
            p.leg(-1, [-0.02, 0, 0.18 + 1.5 * deep], out=0.05, pole=[0, 0.4, 1])
            p.leg(1, [0.10, 0, -0.22 - 1.3 * deep], 0.25, out=0.9, pole=[0.6, 0.3, 0.8])
            d = yaw(sweep) @ np.array([0, 0, 1.0])
            lift = 0.5 * bump(u, 0.55, 0.12)
            self.grip_it(p, p.p[ARM_R] + d * 0.42 + [0, -0.08 + 0.5 * lift, 0], unit(d + [0, 0.05 + 1.2 * lift, 0]), pole=(-0.5, -1, 0))
            p.arm(1, p.p[ARM_L] + yaw(sweep * 0.5) @ [0.12, 0.25, -0.32], [-0.1, 0.8, 0.5], [0.6, 0, 0.6], (0.4, 0.2, -1))
            tails(p, 0.35, 0.3 * wave(u))
            return p
        return dict(special=(1.0, 24, True, cut), fire=(0.8, 24, False, cut))

    def aim_feet(self):
        return True


class Shield(Style):
    """The shield stands before him, and the gun looks past its edge."""
    kneels, bursts, pace, muzzle, kick, wide = False, 1, 0.92, (0, 0.07, 0.62), 0.09, 0.03
    lets_go, item_lies = (ITEM,), pitch(np.pi / 2 * 0.97)
    load = 0.70

    def guard(self, p, spot, r):
        p.hold(ITEM, spot, r)
        p.arm(1, p.on(ITEM, [0.06, 0.0, 0.0]), r @ [-0.75, 0.1, 0.65], r @ [0.1, 1, 0], (0.8, -0.75, 0))

    def gun(self, p, spot, r):
        p.hold(WEAPON, spot, r)
        Style.right(self, p, (-0.6, -0.8, -0.6))

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        self.guard(p, np.array([0.13, 0.985 + p.p[HIPS][1] * 0.0, 0.44]) + (p.p[CHEST] - self.bones.chest) * [1, 0, 1], between_level(p.r[CHEST], -0.03))
        c = p.r[CHEST]
        self.gun(p, self.place(p, [-0.285, 1.03, 0.16]), c @ facing([0.05, -0.55, 0.85]))

    def stroll(self, p, twist, beat, u):
        c = p.r[CHEST]
        # He leans against it, and it swings with each step.
        spot = self.place(p, [0.10 + 0.02 * twist, 1.01, 0.40])
        self.guard(p, [spot[0], 0.985 + 0.030 * beat, spot[2]], between_level(c, 0.10 + 0.05 * beat) @ yaw(0.10 * twist) @ roll(0.07 * twist))
        self.gun(p, self.place(p, [-0.285, 1.06, 0.14 + 0.03 * twist]), c @ facing([0.05, -0.40, 0.9]))

    def port(self, p, sway=0.0, bob=0.0):
        self.stroll(p, sway, bob, 0)

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        self.guard(p, p.p[CHEST] + [0.115, -0.20, 0.45 - 0.02 * kick], pitch(-0.06 - 0.3 * up))
        self.gun(p, p.p[ARM_R] + [-0.165, -0.10, 0.32 - self.kick * kick], pitch(-up - 0.08 * kick) @ yaw(0.01 * sway))

    def aim_body(self, p):
        return dict(chest=yaw(-0.12) @ pitch(0.10), head=pitch(0.08))

    def cheer(self, p, hop):
        self.guard(p, [0.30, 0.99, 0.40], yaw(0.4))

    def slung(self, p):
        super().slung(p)
        p.hold(ITEM, self.place(p, [0, 1.15, -0.42]), p.r[CHEST] @ yaw(np.pi))


class Rider(Style):
    """On two wheels: he takes no steps. A charge is ready in his right hand."""
    kneels, bursts = False, 1
    muzzle = (0, 0.06, 0)
    radius, rear, front = 0.37, (0, 0.37, -0.74), (0, 0.37, 0.86)

    def __init__(self):
        self.bones = Bones()
        self.bones.at[WHEEL], self.bones.at[WHEEL2] = self.rear, self.front

    def seat(self, p, bend, lean=0.0, bob=0.0, foot_down=0.0, head=0.0, rolls=0.0, chest=np.eye(3)):
        whole = roll(lean)
        p.body([0, -0.03, -0.18], whole @ pitch(bend * 0.6), whole @ pitch(bend) @ chest, whole @ pitch(0.10 + head), (0.02, 0.02))
        p.p[:] = p.p @ whole.T
        p.leg(-1, None, 0.10, out=0.1, ankle=whole @ [-0.205, 0.33, 0.04], pole=[-0.35, 0.3, 1])
        on, down = whole @ np.array([0.205, 0.33, 0.04]), np.array([0.50, 0.095, 0.02])
        p.leg(1, None, 0.10 * (1 - foot_down), out=0.1 + 0.4 * foot_down, ankle=on * (1 - foot_down) + down * foot_down, pole=[0.40, 0.3, 1])
        # The machine moves with the bone of the front of a coat, which he does not have.
        p.r[FRONT], p.p[FRONT] = whole, whole @ (self.bones.at[FRONT] + [0, 0.012 * bob, 0])
        for bone, spot in ((WHEEL, self.rear), (WHEEL2, self.front)):
            p.hold(bone, whole @ np.asarray(spot), whole @ pitch(rolls))
        p.arm(1, whole @ [0.33, 1.055 + 0.012 * bob, 0.40], whole @ [-0.05, -0.12, 1], whole @ [-1, 0.05, 0.15], (0.8, -0.3, -0.5))
        self.whole = whole

    def bar(self, p):
        w = self.whole
        p.arm(-1, w @ [-0.33, 1.055, 0.40], w @ [0.05, -0.12, 1], w @ [1, 0.05, 0.15], (-0.8, -0.3, -0.5))
        p.hold(WEAPON, self.place(p, [-0.24, 1.02, -0.10]), p.r[CHEST])

    def raised(self, p, u, throw=0.0):
        shoulder, c = p.p[ARM_R], p.r[CHEST]
        hand = shoulder + c @ key(throw, (0, [-0.16, 0.34, -0.10]), (0.25, [-0.14, 0.33, -0.22]), (0.55, [-0.05, 0.30, 0.42]), (0.8, [0.05, -0.15, 0.50]), (1, [-0.10, 0.10, 0.25]))
        p.arm(-1, hand, unit(hand - shoulder) + [0, 0.3, 0], [0.9, 0, 0.3], (-1, -0.2, -0.3))
        p.hold(WEAPON, hand + [0, 0.05, 0], c)

    def more(self):
        def rides(u, t, fast):
            p = Pose(self.bones)
            self.seat(p, 0.52 if fast else 0.34, 0, wave(u, 2), rolls=TAU * u, head=-0.05)
            self.bar(p)
            return tails(p, 0.5 + 0.1 * wave(u, 2), 0.08 * wave(u))

        def curves(u, t, way):
            """The game lays the whole bike into the curve. He stays more upright than it, looks where he goes, and the front wheel turns in."""
            p = Pose(self.bones)
            self.seat(p, 0.40, 0, wave(u, 2), rolls=TAU * u, head=-0.08, chest=roll(0.26 * way) @ yaw(0.12 * way))
            p.r[HEAD] = p.r[HEAD] @ roll(0.20 * way) @ yaw(0.30 * way)
            p.r[WHEEL2] = yaw(0.14 * way) @ p.r[WHEEL2]
            self.bar(p)
            return tails(p, 0.5 + 0.1 * wave(u, 2), 0.08 * wave(u))

        def waits(u, t, kind):
            p = Pose(self.bones)
            # One foot is down and the machine leans on it. He sits up, looks over one shoulder and the other, and pats the tank.
            gaze = [key(u, (0, 0), (0.14, 0.55), (0.34, 0.65), (0.50, -0.45), (0.74, -0.60), (1, 0)), key(u, (0, 0), (0.12, 0.95), (0.4, 0.95), (0.55, -0.95), (0.8, -0.95), (1, 0)), 0.3 * wave(u)][kind]
            rest = key(u, (0, 0), (0.12, 1), (0.70, 1), (0.86, 0), (1, 0)) if kind == 2 else 0
            self.seat(p, 0.04 + 0.02 * wave(u, 2) + 0.16 * rest, -0.21 + 0.012 * wave(u), 0, 1.0, chest=yaw(0.38 * gaze))
            p.r[HEAD] = p.r[HEAD] @ yaw(0.75 * gaze) @ pitch(0.32 * rest)
            self.bar(p)
            if rest > 0:
                w = self.whole
                p.arm(-1, (w @ [-0.33, 1.055, 0.40]) * (1 - rest) + (w @ [-0.10, 1.02 + 0.03 * wave(u, 9), 0.20]) * rest, w @ [0.15 * rest + 0.05, -0.35, 1], w @ [1, 0.05, 0.15], (-0.8, -0.3, -0.5))
            return tails(p, 0.05)

        def aims(u, t, fires, moving=False):
            p = Pose(self.bones)
            part = np.clip(u * 1.0, 0, 1) if fires else 0
            self.seat(p, 0.20, 0 if moving else -0.10, 0, 0.0 if moving else 1.0, rolls=TAU * u if moving else 0, chest=yaw(key(part, (0, -0.35), (0.25, -0.55), (0.6, 0.35), (1, -0.35))))
            p.r[HEAD] = pitch(0.02)
            self.raised(p, u, part)
            return tails(p, 0.3 if moving else 0.05)

        def drowns(u, t):
            p = Pose(self.bones)
            self.seat(p, 0.2, 0.15 * wave(u))
            self.bar(p)
            return tails(p, 0.1)

        def topples(u, t, how):
            """The machine slides away under him."""
            p = Pose(self.bones)
            side = 1 if how in ("back", "blast") else -1
            over = ease(u / 0.55) ** 1.3 * 1.42
            self.seat(p, 0.42 - 0.5 * ease(u / 0.4), 0, rolls=9 * ease(u))
            limp(p, self, u, 1, ((0.7, 0.4 + 0.3 * np.sin(u * 14) * (1 - u), 0.5), (-0.7, 0.5, 0.4)))
            high = 1.0 * 4 * np.clip(u / 0.6, 0, 1) * (1 - np.clip(u / 0.6, 0, 1)) if how == "blast" else 0
            back = -2.2 * (1 - (1 - u) ** 2) if how == "blast" else 1.3 * (1 - (1 - u) ** 2)
            r = yaw(side * 0.9 * ease(u)) @ roll(-side * over)
            p.all(r, [0, 0.10 * ease(u / 0.5) + high, back], [side * 0.10, 0, 0])
            p.hold(WEAPON, [0.6 * side, 0.06, back + 0.6 * ease(u)], np.eye(3))
            return tails(p, 0.2)

        def cheers_(u, t):
            p = Pose(self.bones)
            self.seat(p, 0.0, -0.10, 0, 1.0)
            self.raised(p, u, 0)
            p.p[WEAPON][1] += 0.0
            return tails(p, 0.1)
        long = 2 * np.pi * self.radius
        self.strides = dict(walk=long, run=long, press=long, left=long, right=long)
        return dict(idle=(5.0, 7, True, lambda u, t: waits(u, t, 0)), look=(5.0, 8, True, lambda u, t: waits(u, t, 1)), fiddle=(4.0, 8, True, lambda u, t: waits(u, t, 2)),
                    walk=(1.0, 16, True, lambda u, t: rides(u, t, False)), run=(0.6, 16, True, lambda u, t: rides(u, t, True)), press=(1.0, 16, True, lambda u, t: aims(u, t, False, True)),
                    aim=(3.0, 5, True, lambda u, t: aims(u, t, False)), fire=(0.7, 24, False, lambda u, t: aims(u, t, True)), swim=(1.5, 10, True, drowns), drown=(1.6, 10, True, drowns), cheer=(1.0, 8, True, cheers_),
                    drop=(0.6, 8, False, lambda u, t: waits(u, t, 0)), **{how: (1.3, 18, False, lambda u, t, how=how: topples(u, t, how)) for how in ("back", "front", "side", "blast")},
                    left=(0.6, 16, True, lambda u, t: curves(u, t, 1)), right=(0.6, 16, True, lambda u, t: curves(u, t, -1)))


class Drums(Style):
    """Two sticks, and a great drum before him. He never stops for long."""
    kneels, bursts = False, 1
    muzzle = (0, 0.06, 0.30)
    lets_go = (ITEM,)
    load = 0.65    # three drums of wood and iron

    def hit(self, p, u, beats=2, wild=1.0, sway=0.0):
        c = p.r[CHEST]
        for side, bone, start in ((-1, WEAPON, 0.0), (1, ITEM, 0.5)):
            x = (u * beats + start) % 1
            up = key(x, (0, 0), (0.55, 1), (0.80, 1), (1.0, 0)) * wild
            hand = self.place(p, [side * (0.205 + 0.09 * up), 1.225 + 0.38 * up, 0.330 - 0.14 * up])
            way = c @ unit([-side * (0.42 - 0.25 * up), -0.34 + 1.35 * up, 0.62])
            r = facing(way, c @ UP if up < 0.9 else c @ [0, 0.3, -1])
            p.hold(bone, hand, r)
            p.arm(side, hand, r @ [0, -0.35, 1], r @ [0, 1, 0.5], (side * 0.95, -0.35, -0.2))

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        self.hit(p, 0.0, 1, 0.18 + 0.03 * sway)

    def stroll(self, p, twist, beat, u):
        self.hit(p, u, 2, 0.8)

    def port(self, p, sway=0.0, bob=0.0):
        self.hit(p, 0.25 + 0.25 * sway, 1, 0.7)

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        self.low(p)

    def aim_body(self, p):
        return dict(chest=pitch(-0.03), head=np.eye(3))

    def slung(self, p):
        for bone, x in ((WEAPON, -0.1), (ITEM, 0.1)):
            p.hold(bone, self.place(p, [x, 1.2, -0.32]), p.r[CHEST] @ pitch(-1.5))

    def cheer(self, p, hop):
        self.hit(p, 0.7, 1, 1.0)

    def more(self):
        def beat(u, t):
            p = Pose(self.bones)
            rock = wave(u, 2)
            p.body([0.02 * wave(u), -0.05 + 0.02 * wave(u, 4), 0], yaw(0.10 * wave(u)), pitch(-0.05 + 0.03 * wave(u, 4)) @ yaw(0.14 * rock), pitch(-0.04 + 0.05 * wave(u, 4)) @ yaw(0.15 * wave(u)))
            stands(p, self, ahead=0.12)
            self.hit(p, u, 4)
            return tails(p, 0.05 * wave(u, 4))
        return dict(idle=(2.0, 18, True, beat), look=(2.0, 18, True, beat), fiddle=(2.0, 18, True, beat), special=(2.0, 18, True, beat), aim=(2.0, 18, True, beat))


class Bird(Style):
    """The falcon sits on the raised left arm. Its wings are bones of their own."""
    kneels, bursts, muzzle_on = False, 1, ITEM
    muzzle = (0, 0.20, 0.15)
    lets_go = (ITEM,)
    wing = (0.055, 0.235, 0.0)

    def __init__(self):
        self.bones = Bones()
        self.bones.at[WHEEL] = self.bones.at[ITEM] + self.wing
        self.bones.at[WHEEL2] = self.bones.at[ITEM] + np.array(self.wing) * [-1, 1, 1]
        self.beat = 0.0

    def perch(self, p, spot, r, open=0.0, flap=0.0):
        p.hold(ITEM, spot, r)
        p.arm(1, spot - r @ np.array([0, 0.02, 0]), [-0.55, 0.12, 0.85], [0.2, 0.2, 0.9], (0.7, -0.9, 0))
        for bone, side in ((WHEEL, 1), (WHEEL2, -1)):
            p.hold(bone, p.on(ITEM, np.array(self.wing) * [side, 1, 1]), r @ roll(side * (-1.05 + 1.05 * open + 0.65 * flap)) @ yaw(side * 0.7 * (1 - open)))

    def low(self, p, t=0.0, sway=0.0, tired=0.0):
        self.perch(p, self.place(p, [0.30, 1.27 + 0.006 * sway, 0.30]), between_level(p.r[CHEST], 0), 0.12)
        swing(self, p, -1, 0.1, 1.0)
        p.hold(WEAPON, self.place(p, [-0.18, 0.99, -0.12]), p.r[CHEST])

    def stroll(self, p, twist, beat, u):
        self.perch(p, self.place(p, [0.30, 1.26 + 0.012 * beat, 0.30]), between_level(p.r[CHEST], 0), 0.30, 0.10 * beat)
        swing(self, p, -1, twist, 0.42)
        p.hold(WEAPON, self.place(p, [-0.18, 0.99, -0.12]), p.r[CHEST])

    def port(self, p, sway=0.0, bob=0.0):
        self.perch(p, self.place(p, [0.30, 1.30 + 0.02 * bob, 0.30]), between_level(p.r[CHEST], 0.1), 0.75, 0.25 * bob)
        swing(self, p, -1, sway, 0.62, True)
        p.hold(WEAPON, self.place(p, [-0.18, 0.99, -0.12]), p.r[CHEST])

    def aim(self, p, kick=0.0, sway=0.0, up=0.0):
        self.perch(p, p.p[ARM_L] + [0.02, 0.16 + 0.22 * kick + 0.01 * sway, 0.42 + 0.05 * kick], pitch(-0.2 - up), 0.9, 0.35 * sway + 0.9 * kick)
        p.arm(-1, p.p[ARM_R] + [0.0, 0.02, 0.50], [0.05, 0.05, 1], [0.3, 1, 0], (-0.8, -0.6, 0))
        p.hold(WEAPON, self.place(p, [-0.18, 0.99, -0.12]), p.r[CHEST])

    def aim_body(self, p):
        return dict(chest=yaw(-0.15) @ pitch(-0.03), head=pitch(-0.05))

    def slung(self, p):
        p.hold(WEAPON, self.place(p, [-0.18, 0.99, -0.12]), p.r[CHEST])
        self.lifts(p)

    def lifts(self, p):
        p.hold(ITEM, self.place(p, [0, 1.55, -0.30]), np.eye(3))
        for bone, side in ((WHEEL, 1), (WHEEL2, -1)):
            p.hold(bone, p.on(ITEM, np.array(self.wing) * [side, 1, 1]), np.eye(3))

    def extra(self, p, u, t):
        # When he falls, the bird flies up and away.
        if np.allclose(p.r[WHEEL], np.eye(3)) and np.allclose(p.p[WHEEL], self.bones.at[WHEEL]) or self.falling(p):
            r = p.r[ITEM]
            for bone, side in ((WHEEL, 1), (WHEEL2, -1)):
                p.hold(bone, p.on(ITEM, np.array(self.wing) * [side, 1, 1]), r @ roll(side * 0.7 * wave(u, 6)))

    def falling(self, p):
        return False

    def dropped_from(self, p, u, at, turned, high=0.5):
        p.hold(WEAPON, self.place(p, [-0.18, 0.99, -0.12]), p.r[CHEST])
        far = ease(u) * 1.0
        r = pitch(-0.5)
        p.hold(ITEM, [0.30 + 0.5 * far, 1.27 + 5.5 * u * u + 0.6 * u, 0.30 + 3.0 * far], r)
        for bone, side in ((WHEEL, 1), (WHEEL2, -1)):
            p.hold(bone, p.on(ITEM, np.array(self.wing) * [side, 1, 1]), r @ roll(side * 0.8 * wave(u, 6)))

    def cheer(self, p, hop):
        self.perch(p, p.p[ARM_L] + [0.16, 0.34 + 0.08 * hop, 0.12], np.eye(3), 1.0, 0.6 * hop - 0.3)
        p.hold(WEAPON, self.place(p, [-0.18, 0.99, -0.12]), p.r[CHEST])
        p.arm(-1, p.p[ARM_R] + [-0.20, 0.38 + 0.12 * hop, 0.05], [0.1, 1, 0], [0, 0, 1], (-1, -0.2, 0.1))

    def more(self):
        def sends(u, t):
            p = Pose(self.bones)
            rise = 0.5 + 0.5 * wave(u)
            p.body([0, -0.03, 0], yaw(0.05), pitch(-0.08 - 0.05 * rise), pitch(-0.20), (0.04 * rise, 0))
            stands(p, self, ahead=0.12)
            self.perch(p, p.p[ARM_L] + [0.10, 0.24 + 0.14 * rise, 0.34], pitch(-0.15), 1.0, 0.8 * wave(u, 3))
            swing(self, p, -1, 0.1, 1.0)
            p.hold(WEAPON, self.place(p, [-0.18, 0.99, -0.12]), p.r[CHEST])
            return tails(p, 0.05)
        return dict(special=(1.6, 18, True, sends))


class Clay(Style):
    """Clay does not hurry, and it never fidgets."""
    grip2, muzzle, bursts, kick, kneels, pace, wide = (0, 0.0, 0.34), (0, 0.09, 0.62), 1, 0.05, True, 1.10, 0.045
    bones = Bones(1.20)
    stock = (0.02, -0.02, 0.33)


STYLES = dict(rifle=Rifle(), old=Old(), long=Long(), launcher=Launcher(), rocket=Rocket(), tool=Tool(), sneak=Sneak(), pad=Pad(), staff=Staff(), disc=Disc(), fan=Fan(), gloves=Gloves(), lance=Lance(), drill=Drill(), exo=Exo(), sword=Sword(),
              shield=Shield(), rider=Rider(), drums=Drums(), bird=Bird(), clay=Clay())


def moves_of(s):
    """Name: (seconds, rows a second, does it go round, how he looks at each part)."""
    out = dict(
        idle=(6.8, 7, True, lambda u, t: idle(s, u, t, 0)),
        look=(6.8, 8, True, lambda u, t: idle(s, u, t, 1)),
        fiddle=(5.0, 12, True, lambda u, t: idle(s, u, t, 2)),
        walk=(1.0, 20, True, lambda u, t: goes(s, u, t, "walk")),
        run=(0.8, 24, True, lambda u, t: goes(s, u, t, "run")),
        press=(1.0, 18, True, lambda u, t: goes(s, u, t, "press")),
        off=(0.7, 24, True, lambda u, t: sets_off(s, u, t)),
        halt=(0.95, 24, False, lambda u, t: halts(s, u, t)),
        aim=(3.0, 5, True, lambda u, t: shoots(s, u, t, "stand", False)),
        fire=(0.55, 24, False, lambda u, t: shoots(s, u, t, "stand", True)),
        aim_up=(3.0, 5, True, lambda u, t: shoots(s, u, t, "stand", False, s.high)),
        fire_up=(0.55, 24, False, lambda u, t: shoots(s, u, t, "stand", True, s.high)),
        swim=(1.5, 16, True, lambda u, t: swims(s, u, t)),
        fly=(1.0, 8, True, lambda u, t: flies(s, u, t)),
        drop=(1.1, 18, False, lambda u, t: drops(s, u, t)),
        rope=(0.8, 10, True, lambda u, t: ropes(s, u, t)),
        cheer=(0.9, 14, True, lambda u, t: cheers(s, u, t)),
        back=(1.25, 18, False, lambda u, t: falls(s, u, t, "back")),
        front=(1.45, 16, False, lambda u, t: falls(s, u, t, "front")),
        side=(1.25, 18, False, lambda u, t: falls(s, u, t, "side")),
        blast=(1.35, 18, False, lambda u, t: falls(s, u, t, "blast")),
        drown=(1.6, 14, True, lambda u, t: falls(s, u, t, "drown")),
    )
    if isinstance(s, Rider):    # he takes no steps
        del out["off"], out["halt"]
    if s.kneels and not isinstance(s, Pad):
        out |= dict(kneel=(3.0, 5, True, lambda u, t: shoots(s, u, t, "kneel", False)), fire_kneel=(0.55, 24, False, lambda u, t: shoots(s, u, t, "kneel", True)))
    if isinstance(s, Tool):
        out |= dict(work=(3.0, 20, True, lambda u, t: works(s, u, t)))
    if s.crawls:
        out |= dict(lie=(3.0, 5, True, lambda u, t: shoots(s, u, t, "lie", False)), fire_lie=(0.55, 24, False, lambda u, t: shoots(s, u, t, "lie", True)))
    out |= s.more()
    if isinstance(s, (Rifle, Old, Long, Launcher, Rocket, Tool, Lance)):
        out |= dict(salute=(3.4, 5, True, lambda u, t: salutes(s, u, t)))    # after those above, so that all others keep their rows
    out |= rest.all_of(s)
    return out


Style.more, Style.strides = (lambda self: {}), None


def at(style, move, part):
    s = STYLES[style]
    seconds, _, _, how = moves_of(s)[move]
    return how(part, seconds).rows()


def write(name):
    s = STYLES[name]
    rows, table, before = [], {}, None
    for move, (seconds, rate, loops, how) in moves_of(s).items():
        count = max(4, round(seconds * rate))
        made = [how(n / count if loops else n / (count - 1), seconds).rows() for n in range(count)]
        if loops:
            made.append(made[0])    # so that the last row can be mixed with the first
        table[move] = dict(first=len(rows), rows=count, seconds=seconds, loops=loops)
        if move in STRIDES:
            table[move]["stride"] = s.strides[move] if s.strides and move in s.strides else STRIDES[move] * s.pace
        rows += made
    data = np.array(rows)
    # Two neighbours are mixed number by number, so their turns must not have opposite signs.
    for n in range(1, len(data)):
        flip = (data[n, :, :4] * data[n - 1, :, :4]).sum(1) < 0
        data[n, flip, :4] *= -1
    OUT.mkdir(parents=True, exist_ok=True)
    head = json.dumps(dict(bones=BONES, rows=len(data), muzzle=[float(n) for n in s.bones.at[s.muzzle_on] * (s.muzzle_on == WEAPON) + s.muzzle], muzzle_on=s.muzzle_on, moves=table)).encode()
    head += b" " * (-len(head) % 4)
    (OUT / f"{name}.bin").write_bytes(struct.pack("<4sI", b"MOVE", len(head)) + head + data.reshape(len(data), BONES * 2, 4).astype("<f2").tobytes())
    print(f"{name}: {len(table)} movements, {len(data)} rows, {(OUT / f'{name}.bin').stat().st_size // 1024} KB")


if __name__ == "__main__":
    sys.modules["moves"] = sys.modules["__main__"]    # for rest.py
    for style in sys.argv[1:] or STYLES:
        write(style)
