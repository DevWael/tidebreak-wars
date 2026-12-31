"""What soldiers do when nobody tells them anything, and what they do for each other: they stand easy, smoke, sit down, watch on one knee,
duck when shots fall beside them, wave, look up at aircraft, get up after a blow, and help a friend to his feet. For moves.py."""
import numpy as np

from rig import *  # noqa: F401,F403
from rig import ARM_L, ARM_R, CHEST, FRONT, HEAD, HIPS, ITEM, PACK, TAIL, WEAPON, Pose, between, facing, pitch, roll, unit, yaw

TAU = 2 * np.pi


def armed(s):
    """Whether he holds something that he can let hang from one hand. The others keep it as they always do."""
    from moves import Launcher, Old, Lance, Long, Rifle, Tool
    return isinstance(s, (Rifle, Old, Long, Launcher, Tool, Lance))


def easy_hands(s, p, sway=0.0):
    """The weapon hangs from the right hand beside his leg, and the left arm is free."""
    from moves import Launcher, Tool, swing
    if isinstance(s, (Launcher, Tool)) or not armed(s):
        s.low(p, 0, sway)
        return
    c = p.r[CHEST]
    p.hold(WEAPON, s.place(p, [-0.265, 1.000 + 0.004 * sway, 0.135]), facing(c @ unit([0.30, -0.56, 0.76]), c @ unit([0.2, 1, 0.5])))
    s.right(p, (-0.80, -0.35, -0.65))
    swing(s, p, 1, 0.12 + 0.05 * sway, 0.5)


def easy(s, u, t):
    """All his weight on one leg, then on the other one. He rolls his shoulders."""
    from moves import bump, key, stands, tails, wave
    p = Pose(s.bones)
    side = key(u, (0, 1), (0.40, 1), (0.52, -1), (0.88, -1), (1, 1))
    breath, roll_ = wave(u, 2), bump(u, 0.70, 0.07)
    step = bump(u, 0.46, 0.05) + bump(u, 0.94, 0.05)
    gaze = 0.45 * wave(u, 1, 0.12) + 0.18 * wave(u, 3)
    p.body([0.052 * side, -0.030 - 0.004 * breath, 0.004], yaw(-0.10 * side) @ roll(-0.095 * side), yaw(0.10 * gaze) @ pitch(0.05 - 0.02 * breath - 0.05 * roll_) @ roll(0.085 * side), yaw(gaze) @ pitch(0.05 + 0.06 * wave(u, 1, 0.4)) @ roll(-0.05 * side), (0.008 * breath + 0.030 * roll_,) * 2)
    ahead = 0.10 * side
    p.leg(1, [0.135 + s.wide - 0.01 * side, 0.02 * step * (side < 0), -min(ahead, 0) + 0.02], 0.10 * step, out=0.34 + 0.12 * (side < 0))
    p.leg(-1, [-0.140 - s.wide - 0.01 * side, 0.02 * step * (side > 0), max(ahead, 0) + 0.02], 0.10 * step, out=0.34 + 0.12 * (side > 0))
    easy_hands(s, p, breath)
    tails(p, 0.02 + 0.015 * breath, -0.05 * side)
    s.extra(p, u, t)
    return p


def smokes(s, u, t):
    """The cigarette goes to his mouth, he draws, lets the hand sink, and blows the smoke out slowly. The game knows the moments: UnitModels.Rest.cs."""
    from moves import ease, key, stands, tails, wave
    p = Pose(s.bones)
    lift = key(u, (0, 0), (0.06, 0), (0.18, 1), (0.34, 1), (0.46, 0), (1, 0))
    up = key(u, (0, 0), (0.40, 0), (0.50, 1), (0.66, 1), (0.80, 0), (1, 0))
    breath, slow = wave(u, 2), wave(u)
    gaze = 0.35 * up + 0.10 * slow - 0.12 * lift
    p.body([0.045, -0.026 - 0.004 * breath, 0], yaw(-0.10) @ roll(-0.08), yaw(-0.06 + 0.2 * gaze) @ pitch(0.05 - 0.05 * up + 0.03 * lift) @ roll(0.075), yaw(gaze) @ pitch(0.07 + 0.13 * lift - 0.22 * up), (0.02 * lift + 0.01 * breath, 0.01 * breath))
    p.leg(1, [0.125 + s.wide, 0, 0.02], out=0.35)
    p.leg(-1, [-0.150 - s.wide, 0, 0.12], out=0.45)
    easy_hands(s, p, breath)
    h, c = p.r[HEAD], p.r[CHEST]
    mouth = p.p[HEAD] + h @ np.array([0.045, 0.045, 0.175])
    side = p.p[ARM_L] + c @ np.array([0.115, -0.47 + 0.012 * breath, 0.20])
    spot = side * (1 - lift) + mouth * lift + c @ np.array([0.07, 0, 0.09]) * np.sin(np.pi * lift)
    p.arm(1, spot, unit((1 - lift) * (c @ [-0.10, -0.80, 0.55]) + lift * (h @ [-0.55, 0.75, -0.10])), unit((1 - lift) * (c @ [-0.6, 0.2, 0.7]) + lift * (h @ [0.45, 0.40, 0.75])), (0.85, -0.65, -0.25 + 0.3 * lift))
    tails(p, 0.02)
    s.extra(p, u, t)
    return p


def sits(s, u, t, down=1.0):
    """On the ground, his knees up, and what he carries across them. down: 0 stands, 1 sits."""
    from moves import Launcher, Tool, ease, idle, key, wave
    k = down
    if k <= 0:
        return idle(s, 0, 6.8, 0)
    p = Pose(s.bones)
    breath, gaze = wave(u, 2), key(u, (0, 0), (0.12, 0.5), (0.30, 0.55), (0.42, -0.1), (0.55, -0.6), (0.75, -0.5), (0.9, 0), (1, 0)) * (k == 1)
    bow = np.sin(np.pi * k) if k < 1 else 0.0
    p.body([0, -0.885 * k, -0.34 * k - 0.05 * bow], pitch(-0.22 * k + 0.55 * bow), pitch(0.24 * k + 0.75 * bow - 0.02 * breath) @ yaw(0.35 * gaze), pitch(0.12 + 0.35 * bow + 0.05 * wave(u, 1, 0.3)) @ yaw(gaze), (0.01 * breath,) * 2)
    p.leg(1, [0.15 + 0.03 * k, 0, 0.36 * k], -0.05 * k, out=0.22, pole=[0.24, 0.5 * k, 1])
    p.leg(-1, [-0.15 - 0.03 * k, 0, 0.24 * k], 0.0, out=0.26, pole=[-0.26, 0.5 * k, 1])
    c = p.r[CHEST]
    if isinstance(s, (Launcher, Tool)):
        # The tube, or the case, stands on the ground beside him.
        low = ease((k - 0.2) / 0.8)
        q = Pose(s.bones)
        q.body()
        s.low(q)
        tube = isinstance(s, Launcher)
        p.hold(WEAPON, q.p[WEAPON] * (1 - low) + np.array([-0.42, 0.62, -0.02] if tube else [-0.36, 0.06, 0.12]) * low, between(q.r[WEAPON], facing([0.10, 1.0, 0.18], [0, 0.1, -1]) if tube else facing([0.4, 0.0, 1], [0, 1, 0]), low))
        p.hold(ITEM, q.p[ITEM] * (1 - low) + np.array([0.46, 0.335, 0.05]) * low, between(q.r[ITEM], yaw(0.4), low))
        if tube:
            s.right(p, (-0.9, -0.3, -0.3))
        else:
            p.arm(-1, [-0.20 * k, 1.05 - 0.45 * k, 0.32 * k], [0.4, -0.3, 0.8], [0.8, 0.4, 0], (-0.9, -0.5, -0.2))
        p.arm(1, [0.20, 0.98 - 0.42 * k, 0.05 + 0.30 * k], c @ [-0.45, -0.5, 0.75], c @ [-0.8, 0.5, 0], (0.9, -0.3, -0.3))
    else:
        q = facing([0.98, 0.16 - 0.35 * (1 - k), 0.12 + 0.4 * (1 - k)], [0.0, 1, 0.55])
        p.hold(WEAPON, s.place(p, [-0.16, 1.120 - 0.02 * k, 0.235 + 0.17 * k]), q)
        s.both(p, (-0.90, -0.45, -0.30), (0.75, -0.75, 0.0))
        lift = key(u, (0, 0), (0.40, 0), (0.50, 1), (0.66, 1), (0.76, 0), (1, 0)) * (k == 1)
        if lift > 0:    # he pushes his helmet back
            h, w = p.r[HEAD], p.r[WEAPON]
            p.arm(1, p.on(WEAPON, s.grip2) * (1 - lift) + (p.p[HEAD] + h @ np.array([0.075, 0.205, 0.145])) * lift + c @ np.array([0.06, 0, 0.10]) * np.sin(np.pi * lift), unit((1 - lift) * (w @ [-0.62, 0.66, 0.30]) + lift * (h @ [-0.80, 0.50, 0.10])), unit((1 - lift) * (w @ [0, 0, 1]) + lift * (h @ [0.1, -0.35, 0.95])), (0.85, -0.65 + 0.3 * lift, 0.1))
    lies(p, k)
    s.extra(p, u, t)
    return p


def lies(p, k):
    """The skirts of a coat lie on the ground behind him, and over his knees."""
    from moves import tails
    tails(p, 0.05)
    p.r[TAIL] = pitch(1.36 * k + 0.05)
    p.r[FRONT] = pitch(-1.25 * k)


def sit_down(s, u, t):
    from moves import ease
    return sits(s, 0, t, float(ease(u)) if u < 0.999 else 1.0)


def get_up(s, u, t):
    from moves import ease
    return sits(s, 0, t, float(1 - ease(u)))


def watches(s, u, t):
    """Danger is near: on one knee, what he fires half up, and his eyes go over the land."""
    from moves import key, tails, wave
    p = Pose(s.bones)
    breath, gaze = wave(u, 2), key(u, (0, 0), (0.10, 0.6), (0.28, 0.65), (0.42, 0.0), (0.52, -0.55), (0.76, -0.5), (0.90, 0), (1, 0))
    p.body([-0.01, -0.440 + 0.003 * breath, -0.02], yaw(-0.25) @ pitch(0.05), yaw(-0.18 + 0.35 * gaze) @ pitch(0.14 - 0.02 * breath), yaw(gaze) @ pitch(0.04), (0.01, 0.02))
    p.leg(1, [0.140 + s.wide, 0, 0.33], out=0.12, pole=[0.24, 0.4, 1])
    p.leg(-1, None, 1.15, out=0.35, ankle=[-0.20, 0.125, -0.42], pole=[-0.35, -0.8, 1.0])
    if s.__class__.__name__ in ("Launcher", "Rocket", "Tool", "Lance"):
        s.low(p, 0, breath)
    else:
        c = p.r[CHEST]
        p.hold(WEAPON, s.place(p, [-0.150, 1.205 + 0.004 * breath, 0.225]), facing(c @ unit([0.42, -0.10, 0.90]), c @ unit([0.1, 1, 0])))
        s.both(p, (-0.85, -0.55, -0.25), (0.50, -0.88, 0.1))
    tails(p, -0.10)
    s.extra(p, u, t)
    return p


def ducks(s, u, t):
    """Something hits the ground beside him: as low as he can on both feet, his head between his shoulders, one hand on the helmet."""
    from moves import Tool, tails, wave
    p = Pose(s.bones)
    shake = 0.012 * wave(u, 3)
    p.body([0, -0.560 + shake, -0.10], pitch(0.42) @ yaw(-0.10), pitch(0.98 + shake), pitch(0.78 + 0.10 * wave(u)) @ yaw(0.14 * wave(u, 1, 0.3)), (0.055, 0.055))
    p.leg(1, [0.150 + s.wide, 0, 0.20], 0.10, out=0.22, pole=[0.45, 0.2, 1])
    p.leg(-1, [-0.150 - s.wide, 0.0, -0.10], 0.55, out=0.28, pole=[-0.45, -0.1, 1])
    h, c = p.r[HEAD], p.r[CHEST]
    if isinstance(s, Tool) or not armed(s):
        s.low(p)
    else:
        p.hold(WEAPON, s.place(p, [-0.150, 1.10, 0.30]), facing(unit([0.80, 0.12, 0.45]), [0, 1, 0]))
        s.right(p, (-0.9, -0.3, -0.3))
        p.arm(1, p.p[HEAD] + h @ np.array([0.080, 0.265, 0.010]), h @ [-0.75, 0.35, 0.35], h @ [-0.2, 0.0, 1], (0.95, -0.1, 0.2))
    tails(p, -0.05, 0, 0, 0.35)
    s.extra(p, u, t)
    return p


def waves(s, u, t):
    """A tank of his own comes home."""
    from moves import tails, wave
    p = Pose(s.bones)
    beat = wave(u, 2)
    p.body([-0.02, -0.015 + 0.006 * wave(u, 4), 0], yaw(-0.08) @ roll(0.03), yaw(0.10) @ pitch(-0.06) @ roll(-0.05 + 0.03 * beat), pitch(-0.10) @ roll(0.05 * beat), (0.045, 0.0))
    p.leg(1, [0.14 + s.wide, 0, 0.05], out=0.30)
    p.leg(-1, [-0.14 - s.wide, 0, 0.0], out=0.40)
    easy_hands(s, p, 0)
    p.arm(1, p.p[ARM_L] + [0.16 + 0.17 * beat, 0.47 - 0.03 * abs(beat), 0.08], [0.30 * beat, 1, 0.05], [-0.1, 0, 1], (1, -0.3, 0.0))
    if ITEM in s.lets_go:
        p.hold(ITEM, [0.40, 0.335, 0.12], yaw(0.4))
    tails(p, 0.03)
    s.extra(p, u, t)
    return p


def gazes(s, u, t):
    """Something flies over him: his hand over his eyes, he follows it."""
    from moves import key, tails, wave
    p = Pose(s.bones)
    turn_ = key(u, (0, -0.45), (0.5, 0.45), (1, -0.45))
    hand = 1.0
    p.body([0, -0.02, -0.02], yaw(-0.05 + 0.2 * turn_), yaw(0.45 * turn_) @ pitch(-0.17), yaw(turn_) @ pitch(-0.52), (0.03, 0.0))
    p.leg(1, [0.135 + s.wide, 0, 0.08], out=0.25)
    p.leg(-1, [-0.145 - s.wide, 0, -0.06], out=0.45)
    easy_hands(s, p, 0.2 * wave(u))
    h = p.r[HEAD]
    if ITEM not in s.lets_go and armed(s):
        p.arm(1, p.p[HEAD] + h @ np.array([0.075, 0.215, 0.175]), h @ [-0.92, 0.18, 0.18], h @ [0.1, -0.35, 0.95], (0.95, -0.35, 0.25))
    tails(p, 0.02)
    s.extra(p, u, t)
    return p


def mixed(a, b, k):
    """A pose between two."""
    p = Pose(a.bones)
    k = float(k)
    for bone in range(len(p.p)):
        p.p[bone], p.r[bone] = a.p[bone] * (1 - k) + b.p[bone] * k, between(a.r[bone], b.r[bone], k)
    return p


def knocked(s, u, t):
    """The blast of something near throws him on his back. He sits up, comes to one knee, and stands."""
    from moves import ease, falls, idle
    if u < 0.30:
        return falls(s, u / 0.30, 1.25, "back")
    down, sat, knee, up = falls(s, 1.0, 1.25, "back"), sits(s, 0, 1), watches(s, 0, 1), idle(s, 0, 6.8, 0)
    if u < 0.50:
        return mixed(down, down, 0)
    if u < 0.68:
        return mixed(down, sat, ease((u - 0.50) / 0.18))
    if u < 0.84:
        return mixed(sat, knee, ease((u - 0.68) / 0.16))
    return mixed(knee, up, ease((u - 0.84) / 0.16))


def helps(s, u, t):
    """He bends down to a friend who fell, takes his hand, pulls, and claps him on the shoulder. As long as knocked, from when that one sits up."""
    from moves import bump, key, tails
    p = Pose(s.bones)
    bend = key(u, (0, 0), (0.22, 1), (0.42, 1), (0.72, 0.05), (1, 0))
    pull, clap = key(u, (0, 0), (0.40, 0), (0.60, 1), (0.75, 0), (1, 0)), bump(u, 0.86, 0.05)
    p.body([0, -0.02 - 0.17 * bend, -0.06 * bend - 0.10 * pull], pitch(0.35 * bend) @ yaw(-0.1), pitch(0.95 * bend + 0.04) @ yaw(0.15 * bend), pitch(0.55 * bend - 0.05) @ yaw(0.05), (0.02, 0))
    p.leg(1, [0.15 + s.wide, 0, 0.22 * min(1, bend + pull)], out=0.15)
    p.leg(-1, [-0.15 - s.wide, 0, -0.16 * min(1, bend + pull)], 0.15 * bend, out=0.4)
    easy_hands(s, p)
    c = p.r[CHEST]
    out_ = np.array([0.02, 0.62, 0.66]) * bend + (p.p[ARM_L] + c @ [0.06, 0.02, 0.50]) * (1 - bend)
    p.arm(1, out_ + [0, 0.05 * clap, 0], unit([-0.05, -0.55 * bend + 0.05 - 0.6 * clap, 0.8]), [-0.3, 0.9, 0.2], (0.8, -0.7, -0.2))
    if ITEM in s.lets_go:
        p.hold(ITEM, [0.40, 0.335, 0.05], yaw(0.4))
    tails(p, 0.05 - 0.3 * bend)
    s.extra(p, u, t)
    return p


def dashes(s, u, t):
    """Under fire: quick short steps, bent as low as a man can run."""
    from moves import STRIDES, gait, tails
    p, m = gait(s, u, "run", STRIDES["run"] * s.pace)
    twist = m["step"]
    p.body([m["sway"], m["bob"] - 0.150, -0.10], m["hips"] @ pitch(0.32), yaw(0.15 * twist) @ pitch(0.80 + 0.03 * m["beat"]), yaw(0.04 * twist) @ pitch(0.22), (0.02, 0.02))
    for side, foot, tilt in m["feet"]:
        p.leg(side, foot, tilt, out=0.08)
    s.port(p, twist, m["beat"])
    tails(p, 0.12 + 0.10 * np.cos(4 * np.pi * (u + 0.13)), 0.07 * np.sin(2 * np.pi * (u + 0.1)))
    s.extra(p, u, t)
    return p


def peers(s, u, t):
    """A hand above the eyes: he looks far out over the land, from one side to the other, and leans ahead where he sees something."""
    from moves import key, tails, wave
    p = Pose(s.bones)
    breath = wave(u, 3)
    gaze = key(u, (0, -0.55), (0.16, -0.60), (0.34, 0.05), (0.50, 0.12), (0.66, 0.65), (0.84, 0.60), (1, -0.55))
    sees = key(u, (0, 0), (0.34, 0), (0.40, 1), (0.54, 1), (0.62, 0), (1, 0))
    p.body([0.02, -0.030 - 0.02 * sees, 0.02 + 0.05 * sees], yaw(0.18 * gaze), yaw(0.40 * gaze) @ pitch(0.04 + 0.13 * sees - 0.01 * breath), yaw(0.95 * gaze) @ pitch(0.02 + 0.04 * sees), (0.06, 0.01 * breath))
    p.leg(1, [0.150 + s.wide, 0, 0.12], out=0.25)
    p.leg(-1, [-0.150 - s.wide, 0, -0.10], out=0.40)
    easy_hands(s, p, breath)
    h = p.r[HEAD]
    p.arm(1, p.p[HEAD] + h @ np.array([0.085, 0.165, 0.150]), h @ unit([-0.95, 0.10, 0.18]), h @ unit([0.1, -0.35, 0.9]), (0.95, 0.10, 0.30))
    if ITEM in s.lets_go:
        p.hold(ITEM, [0.40, 0.335, 0.12], yaw(0.4))    # his case stands beside him
    tails(p, 0.03)
    s.extra(p, u, t)
    return p


def checks(s, u, t):
    """He lifts what he fires before his chest, turns it to the light, pulls the bolt back twice, and wipes it."""
    from moves import bump, key, tails, wave
    p = Pose(s.bones)
    breath = wave(u, 3)
    turned = key(u, (0, 0), (0.12, 0), (0.22, 1), (0.60, 1), (0.72, 0), (1, 0))
    pull = bump(u, 0.32, 0.035) + bump(u, 0.44, 0.035)
    wipe = key(u, (0, 0), (0.66, 0), (0.72, 1), (0.92, 1), (1, 0))
    p.body([-0.03, -0.028 - 0.004 * breath, 0], yaw(0.08) @ roll(0.05), pitch(0.12 - 0.01 * breath) @ yaw(0.06 * wipe * wave(u, 6)) @ roll(-0.05), pitch(0.40 - 0.10 * turned) @ yaw(-0.10 - 0.12 * turned), (0.02, 0.01 + 0.02 * pull))
    p.leg(1, [0.140 + s.wide, 0, 0.10], out=0.35)
    p.leg(-1, [-0.135 - s.wide, 0, 0.0], out=0.35)
    c = p.r[CHEST]
    p.hold(WEAPON, s.place(p, [-0.150, 1.170 + 0.035 * turned, 0.285]), facing(c @ unit([0.80, 0.18 + 0.30 * turned, 0.42]), c @ unit([-0.75 * turned, 1, 0.45])))
    w = p.r[WEAPON]
    s.right(p, (-0.85, -0.65, -0.25))
    along = 0.02 + 0.20 * (1 - wipe) - 0.13 * pull + 0.17 * wipe * (1 + wave(u, 6))
    p.arm(1, p.on(WEAPON, [0.015, 0.075, along]), w @ unit([-0.75, -0.55, 0.25]), w @ unit([0, 0.2, 1]), (0.80, -0.80, 0.10))
    tails(p, 0.02)
    s.extra(p, u, t)
    return p


def stamps(s, u, t):
    """It is cold: he steps from one foot to the other, his shoulders high, and beats his free arm against his side."""
    from moves import bump, swing, tails, wave
    p = Pose(s.bones)
    beat = 4    # double steps in a round
    x = (u * beat) % 1
    left, right = max(0.0, np.sin(TAU * x)), max(0.0, -np.sin(TAU * x))
    beats, shiver = wave(u, beat * 2), 0.006 * wave(u, 31)
    p.body([0.045 * (right - left), -0.050 + 0.018 * abs(np.sin(TAU * x)), 0], roll(0.05 * (left - right)), pitch(0.17) @ yaw(0.05 * (left - right) + shiver), pitch(0.10) @ yaw(0.25 * wave(u) + shiver), (0.055, 0.050))
    p.leg(1, [0.110 + s.wide, 0.13 * left ** 1.3, 0.03 + 0.03 * left], 0.25 * left, out=0.20)
    p.leg(-1, [-0.115 - s.wide, 0.13 * right ** 1.3, 0.03 * right], 0.25 * right, out=0.20)
    easy_hands(s, p, 0)
    c = p.r[CHEST]
    p.arm(1, s.place(p, [-0.03 + 0.05 * beats, 1.215, 0.215 + 0.02 * beats]), c @ unit([-0.95, 0.12, -0.10]), c @ unit([0, 1, 0.2]), (0.95, -0.55, 0.45))
    if ITEM in s.lets_go:
        p.hold(ITEM, [0.40, 0.335, 0.12], yaw(0.4))    # his case stands beside him
    tails(p, 0.03 + 0.02 * beats)
    s.extra(p, u, t)
    return p


def charges(s, u, t):
    """Of him with the gloves: he lifts his hands before him, and draws them apart and together. The lightning between them is made by the game."""
    from moves import key, stands, tails, wave
    p = Pose(s.bones)
    up = key(u, (0, 0), (0.10, 1), (0.88, 1), (1, 0))
    breath, wide = wave(u, 2), 0.20 + 0.07 * wave(u, 3)
    p.body([0.02 * wave(u), -0.030 - 0.02 * up, 0], yaw(0.05 * wave(u)), pitch(0.06 + 0.10 * up - 0.01 * breath) @ yaw(0.10 * wave(u, 1, 0.2)), pitch(0.06 + 0.22 * up) @ yaw(0.12 * wave(u, 2)), (0.03 * up, 0.03 * up))
    p.leg(1, [0.150 + s.wide, 0, 0.10], out=0.30)
    p.leg(-1, [-0.150 - s.wide, 0, -0.04], out=0.35)
    c = p.r[CHEST]
    for side, arm in ((1, ARM_L), (-1, ARM_R)):
        low, high = p.p[arm] + c @ np.array([side * 0.20, -0.42, 0.20]), s.place(p, [side * wide, 1.200 + 0.05 * side * wave(u, 2, 0.1), 0.420])
        p.arm(side, low * (1 - up) + high * up, unit((1 - up) * (c @ [side * 0.10, -0.75, 0.65]) + up * (c @ [-side * 0.35, 0.30, 0.90])), unit((1 - up) * (c @ [-side * 0.8, 0.3, 0.5]) + up * (c @ [-side * 0.2, 1.0, -0.2])), (side * 0.9, -0.5, -0.3))
    tails(p, 0.02)
    s.extra(p, u, t)
    return p


def runs(s, u, t, how):
    """Two more ways to run, so that no squad runs like one man. b: short steps, what he fires held upright before his shoulder. c: long steps, it swings in his right hand
    beside him, and the left arm works."""
    from moves import STRIDES, gait, swing, tails
    p, m = gait(s, u, "run", STRIDES["run_" + how] * s.pace)
    twist, beat = m["step"], m["beat"]
    c_ = how == "c"
    lean = 0.46 if c_ else 0.24
    p.body([m["sway"] * (0.8 if c_ else 1.3), m["bob"] - (0.045 if c_ else 0.0), 0.02], m["hips"] @ pitch(0.05 if c_ else -0.04), yaw((0.30 if c_ else 0.11) * twist) @ pitch(lean + 0.04 * beat) @ roll(-0.03 * twist), yaw(0.05 * twist) @ pitch(0.02 if c_ else 0.12), (0.010 * beat, 0.03 + 0.010 * beat))
    for side, foot, tilt in m["feet"]:
        p.leg(side, foot, tilt, out=0.04 if c_ else 0.12)
    c = p.r[CHEST]
    if c_:
        p.hold(WEAPON, s.place(p, [-0.300, 1.020 + 0.012 * beat, 0.080 - 0.140 * twist]), facing(c @ unit([0.06, 0.32 - 0.20 * twist, 1.0]), c @ unit([0.05, 1, 0.1])))
        s.right(p, (-0.80, -0.20, -0.75))
        swing(s, p, 1, twist, 0.75, True)
    else:
        p.hold(WEAPON, s.place(p, [-0.085 + 0.020 * twist, 1.135 + 0.014 * beat, 0.250]), facing(c @ unit([0.36, 0.86, 0.36]), c @ unit([-0.3, -0.35, 0.9])))
        s.both(p, (-0.85, -0.55, -0.25), (0.75, -0.75, 0.0))
    p.p[PACK] = p.p[PACK] + [0, -0.016 * beat, 0]
    tails(p, 0.18 + 0.10 * np.cos(4 * np.pi * (u + 0.13)), 0.08 * np.sin(2 * np.pi * (u + 0.1)))
    s.extra(p, u, t)
    return p


def dashes_covered(s, u, t):
    """Under fire: one hand on his helmet, what he fires low beside him."""
    from moves import STRIDES, gait, tails
    p, m = gait(s, u, "run", STRIDES["dash_b"] * s.pace)
    twist = m["step"]
    p.body([m["sway"], m["bob"] - 0.115, -0.06], m["hips"] @ pitch(0.22), yaw(0.18 * twist) @ pitch(0.66 + 0.03 * m["beat"]), yaw(0.04 * twist) @ pitch(0.34), (0.05, 0.02))
    for side, foot, tilt in m["feet"]:
        p.leg(side, foot, tilt, out=0.10)
    c, h = p.r[CHEST], p.r[HEAD]
    p.hold(WEAPON, s.place(p, [-0.300, 1.040, 0.100 - 0.110 * twist]), facing(c @ unit([0.10, 0.42 - 0.16 * twist, 1.0]), c @ unit([0.05, 1, -0.4])))
    s.right(p, (-0.80, -0.20, -0.75))
    p.arm(1, p.p[HEAD] + h @ np.array([0.060, 0.285, 0.040]), h @ unit([-0.85, 0.25, 0.20]), h @ unit([0.1, -0.3, 0.95]), (0.95, 0.15, 0.25))
    tails(p, 0.10 + 0.08 * np.cos(4 * np.pi * (u + 0.13)), 0.07 * np.sin(2 * np.pi * (u + 0.1)))
    s.extra(p, u, t)
    return p


def all_of(s):
    """Name: (seconds, rows a second, does it go round, how he looks at each part)."""
    from moves import Clay, Exo, Lance, Launcher, Rider, Tool
    if isinstance(s, (Clay, Rider)):
        return {}
    if not armed(s):    # heroes and special soldiers: calm, and each in his own bearing
        out = dict(easy=(9.0, 5, True, lambda u, t: easy(s, u, t)), gaze=(5.0, 5, True, lambda u, t: gazes(s, u, t)))
        if s.__class__.__name__ == "Gloves":
            out |= dict(check=(6.0, 9, True, lambda u, t: charges(s, u, t)))
        return out if isinstance(s, Exo) else out | dict(duck=(1.8, 8, True, lambda u, t: ducks(s, u, t)))
    out = dict(
        dash=(0.72, 24, True, lambda u, t: dashes(s, u, t)),
        easy=(9.0, 5, True, lambda u, t: easy(s, u, t)),
        sit=(9.0, 4, True, lambda u, t: sits(s, u, t)),
        sit_down=(1.3, 12, False, lambda u, t: sit_down(s, u, t)),
        get_up=(1.1, 12, False, lambda u, t: get_up(s, u, t)),
        watch=(7.0, 5, True, lambda u, t: watches(s, u, t)),
        duck=(1.8, 8, True, lambda u, t: ducks(s, u, t)),
        wave=(1.5, 12, True, lambda u, t: waves(s, u, t)),
        gaze=(5.0, 5, True, lambda u, t: gazes(s, u, t)),
        knocked=(4.2, 10, False, lambda u, t: knocked(s, u, t)),
        help=(2.3, 10, False, lambda u, t: helps(s, u, t)),
    )
    out |= dict(peer=(8.0, 6, True, lambda u, t: peers(s, u, t)), stamp=(3.6, 14, True, lambda u, t: stamps(s, u, t)))
    if not isinstance(s, (Tool, Launcher, Lance)):
        out |= dict(check=(7.0, 9, True, lambda u, t: checks(s, u, t)))
        out |= dict(run_b=(0.74, 24, True, lambda u, t: runs(s, u, t, "b")), run_c=(0.84, 24, True, lambda u, t: runs(s, u, t, "c")), dash_b=(0.66, 24, True, lambda u, t: dashes_covered(s, u, t)))
    if not isinstance(s, (Tool, Lance)):    # through a mask nobody smokes
        out |= dict(smoke=(8.0, 6, True, lambda u, t: smokes(s, u, t)))
    return out
