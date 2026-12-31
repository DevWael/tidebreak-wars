"""The bones of all soldiers: where they lie while a body is made, and how a pose is put together. In m, y up, z ahead, x > 0 is left.

While a body is made it stands with its arms a little away from it, and every bone is turned by nothing. A pose is a turn and a
place for each bone. Legs and arms are not posed by hand: a pose says where the feet are and what the hands hold, and the
knees and elbows follow (reach)."""
import numpy as np

HIPS, BELLY, CHEST, HEAD, ARM_L, FORE_L, HAND_L, ARM_R, FORE_R, HAND_R, THIGH_L, SHIN_L, FOOT_L, THIGH_R, SHIN_R, FOOT_R = range(16)
WEAPON, ITEM, PACK, TAIL, FRONT, WHEEL, WHEEL2, CAPE = range(16, 24)
PANEL_L, PANEL_R = 24, 25    # the front halves of a coat: see Pose.cloth
BONES = 32    # room for so many in the file
UP = np.array([0.0, 1, 0])
AWAY = np.array([0.0, 1.2, 3.0])    # the weapon is made here, around its grip, and what the other hand holds behind him: far from the body, so that they throw no shade on each other
BEHIND = np.array([0.0, 1.2, -3.0])


def unit(v):
    v = np.asarray(v, float)
    return v / max(np.linalg.norm(v), 1e-9)


class Bones:
    """The joints of one build. leg: how much longer the shins are (the walking frame of the Exo Ranger)."""

    def __init__(self, wide=1.0, stilts=0.0, tall=0.0):
        s = np.array([1.0, 1, 1])
        up = np.array([0, stilts, 0])
        self.stilts = stilts
        self.hip = np.array([0.105, 0.92, 0.0]) + up
        self.knee = np.array([0.115, 0.50 + stilts * 0.62, 0.012]) 
        self.ankle = np.array([0.120, 0.095, -0.012])
        self.hips, self.belly, self.chest = np.array([0, 0.96, 0.0]) + up, np.array([0, 1.04, 0.0]) + up, np.array([0, 1.20, -0.01]) + up
        self.neck = np.array([0, 1.535, -0.012]) + up
        self.arm = np.array([0.198 * wide, 1.445, -0.012]) + up
        d = unit([0.60, -0.80, 0.0])
        self.elbow = self.arm + d * 0.285
        self.wrist = self.elbow + d * 0.255
        self.hand = self.wrist + d * 0.085    # what he holds goes through here
        self.down = d
        self.at = np.zeros((BONES, 3))
        flip = np.array([-1.0, 1, 1])
        for bone, place in ((HIPS, self.hips), (BELLY, self.belly), (CHEST, self.chest), (HEAD, self.neck), (PACK, self.chest), (TAIL, self.hips + [0, 0.02, -0.12]), (FRONT, self.hips + [0, 0.02, 0.12]),
                            (CAPE, self.arm * [0, 1, 1] + [0, 0.05, -0.10]), (WEAPON, AWAY), (ITEM, BEHIND), (PANEL_L, self.hip), (PANEL_R, self.hip * [-1, 1, 1])):
            self.at[bone] = place
        for l, r, place in ((ARM_L, ARM_R, self.arm), (FORE_L, FORE_R, self.elbow), (HAND_L, HAND_R, self.wrist), (THIGH_L, THIGH_R, self.hip), (SHIN_L, SHIN_R, self.knee), (FOOT_L, FOOT_R, self.ankle)):
            self.at[l], self.at[r] = place, place * flip


# ---- Turns ----

def turn(axis, angle):
    x, y, z = unit(axis)
    c, s = np.cos(angle), np.sin(angle)
    k = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]])
    return np.eye(3) + s * k + (1 - c) * k @ k


def yaw(a):
    """To his left when a is above 0."""
    return turn([0, 1, 0], a)


def pitch(a):
    """Bends forward when a is above 0."""
    return turn([1, 0, 0], a)


def roll(a):
    """Leans to his right when a is above 0."""
    return turn([0, 0, 1], a)


def facing(way, up=UP):
    """The turn that brings z to way, and y as near to up as it goes."""
    z = unit(way)
    x = np.cross(up, z)
    x = unit(x) if np.linalg.norm(x) > 1e-5 else np.array([1.0, 0, 0])
    return np.stack([x, np.cross(z, x), z], 1)


def quat(r):
    """x, y, z, w."""
    t = np.trace(r)
    if t > 0:
        s = np.sqrt(t + 1) * 2
        q = [(r[2, 1] - r[1, 2]) / s, (r[0, 2] - r[2, 0]) / s, (r[1, 0] - r[0, 1]) / s, s / 4]
    else:
        i = int(np.argmax(np.diag(r)))
        j, k = (i + 1) % 3, (i + 2) % 3
        s = np.sqrt(max(1e-12, r[i, i] - r[j, j] - r[k, k] + 1)) * 2
        q = np.zeros(4)
        q[i], q[j], q[k], q[3] = s / 4, (r[j, i] + r[i, j]) / s, (r[k, i] + r[i, k]) / s, (r[k, j] - r[j, k]) / s
    return np.array(q)


def of_quat(q):
    x, y, z, w = q / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def between(a, b, t):
    p, q = quat(a), quat(b)
    if p @ q < 0:
        q = -q
    return of_quat(p * (1 - t) + q * t)


def frame(way, toward):
    """way along x, y as near to toward as it goes."""
    x = unit(way)
    y = unit(np.asarray(toward, float) - x * (x @ toward))
    return np.stack([x, y, np.cross(x, y)], 1)


def reach(start, end, a, b, pole):
    """Where the elbow or knee is when an arm or leg of two bones goes from start to end. It points towards pole."""
    way = end - start
    far = np.linalg.norm(way)
    most = (a + b) * 0.998
    if far > most:
        end, far = start + way / far * most, most
    x = way / max(np.linalg.norm(way), 1e-9)
    along = (a * a - b * b + far * far) / (2 * max(far, 1e-6))
    high = np.sqrt(max(0, a * a - along * along))
    y = np.asarray(pole, float) - x * (x @ pole)
    return start + x * along + unit(y) * high, end


class Pose:
    """One moment of a movement. Say first where the hips, the chest and the head are, then the feet, then what the hands hold."""

    def __init__(self, bones):
        self.bones, self.r, self.p = bones, np.repeat(np.eye(3)[None], BONES, 0), bones.at.copy()
        self.held = {WEAPON, ITEM}
        self.whole = None

    def body(self, at=(0, 0, 0), hips=np.eye(3), chest=np.eye(3), head=np.eye(3), shrug=(0, 0)):
        """at: how far the hips are from where they stand. The turns are those in the world, not from bone to bone."""
        b = self.bones
        p, r = self.p, self.r
        r[HIPS], r[BELLY], r[CHEST], r[HEAD] = hips, between(hips, chest, 0.5), chest, head
        p[HIPS] = b.hips + at
        p[BELLY] = p[HIPS] + hips @ (b.belly - b.hips)
        p[CHEST] = p[BELLY] + r[BELLY] @ (b.chest - b.belly)
        p[HEAD] = p[CHEST] + chest @ (b.neck - b.chest)
        for bone, sign, up in ((ARM_L, 1, shrug[0]), (ARM_R, -1, shrug[1])):
            p[bone] = p[CHEST] + chest @ (b.arm * [sign, 1, 1] - b.chest + [-sign * 0.3 * max(up, 0), up, 0])
        for bone, sign in ((THIGH_L, 1), (THIGH_R, -1)):
            p[bone] = p[HIPS] + hips @ (b.hip * [sign, 1, 1] - b.hips)
        r[PACK], p[PACK] = chest, p[CHEST].copy()
        r[TAIL] = r[FRONT] = hips
        for bone in (TAIL, FRONT):
            p[bone] = p[HIPS] + hips @ (b.at[bone] - b.hips)
        r[CAPE], p[CAPE] = chest, p[CHEST] + chest @ (b.at[CAPE] - b.chest)
        return self

    def leg(self, side, foot, tilt=0.0, out=0.10, pole=None, ankle=None):
        """side: 1 left, -1 right. foot: where the middle of the sole is, from the place between his feet. tilt: toes down when above 0."""
        b, (thigh, shin, bone) = self.bones, (THIGH_L, SHIN_L, FOOT_L) if side > 0 else (THIGH_R, SHIN_R, FOOT_R)
        flip = np.array([side, 1, 1])
        turned = yaw(out * side) @ pitch(tilt)
        if ankle is None:
            # It rolls over the toes or the heel, never through the ground.
            sole = np.array([0, 0, 0.10 if tilt > 0 else -0.10])
            low = np.array([b.ankle[0] * side, 0, b.ankle[2] + 0.03])
            ankle = np.asarray(foot, float) + yaw(out * side) @ sole + turned @ (b.ankle * flip - low - sole)
        ankle = np.asarray(ankle, float)
        hip = self.p[thigh]
        pole = np.asarray(pole if pole is not None else self.r[HIPS] @ [side * 0.18, 0, 1.0] + yaw(out * side) @ [0, 0, 0.5], float)
        long, short = np.linalg.norm(b.knee - b.hip), np.linalg.norm(b.ankle - b.knee)
        knee, ankle = reach(hip, ankle, long, short, pole)
        still = lambda a, c: frame((c - a) * flip, [0, 0, 1.0])
        self.r[thigh] = frame(knee - hip, pole) @ still(b.hip, b.knee).T
        self.r[shin] = frame(ankle - knee, pole) @ still(b.knee, b.ankle).T
        self.r[bone] = turned
        self.p[shin], self.p[bone] = knee, ankle
        return self

    def hold(self, bone, grip, r):
        """What he holds: where its grip is, in the world, and how it is turned."""
        self.p[bone], self.r[bone] = np.asarray(grip, float), r
        return self

    def on(self, bone, spot):
        """A place on something he holds, measured from its grip."""
        return self.p[bone] + self.r[bone] @ np.asarray(spot, float)

    def arm(self, side, grip, fingers, rod, pole):
        """grip: where the hand closes. fingers: from the wrist to the knuckles. rod: where the thumb is, along what he holds. pole: where the elbow points."""
        b, (upper, fore, bone) = self.bones, (ARM_L, FORE_L, HAND_L) if side > 0 else (ARM_R, FORE_R, HAND_R)
        flip = np.array([side, 1, 1])
        fingers = unit(fingers)
        turned = frame(fingers, rod) @ frame(b.down * flip, [0, 0, 1.0]).T
        wrist = np.asarray(grip, float) - fingers * np.linalg.norm(b.hand - b.wrist)
        start = self.p[upper]
        long, short = np.linalg.norm(b.elbow - b.arm), np.linalg.norm(b.wrist - b.elbow)
        elbow, wrist = reach(start, wrist, long, short, pole)
        still = frame(b.down * flip, [0, 0, -1.0])
        # The side to which the elbow is bent. The pole itself will not do: when the arm points along it, the sleeve would jump around.
        line = unit(wrist - start)
        bend = elbow - start - line * (line @ (elbow - start))
        self.r[upper] = frame(elbow - start, bend) @ still.T
        # The forearm turns half as far as the hand, or the sleeve would be wrung out.
        plain = frame(wrist - elbow, bend) @ still.T
        wrung = frame(wrist - elbow, turned @ [0, 0, 1.0]) @ frame(b.down * flip, [0, 0, 1.0]).T
        # Near half a turn it could go either way round, and where the hand lies along the arm it is not known: there it stays as it is.
        turn = np.degrees(np.arccos(np.clip((np.trace(plain.T @ wrung) - 1) / 2, -1, 1)))
        along = abs(unit(wrist - elbow) @ (turned @ [0, 0, 1.0]))
        self.r[fore] = between(plain, wrung, 0.5 * np.clip((170 - turn) / 70, 0, 1) * np.clip((0.95 - along) / 0.15, 0, 1))
        self.r[bone] = turned
        self.p[fore], self.p[bone] = elbow, wrist
        return self

    def all(self, r, at, around=(0, 0, 0)):
        """Turns the whole man, for falls."""
        around = np.asarray(around, float)
        self.p = (self.p - around) @ r.T + around + at
        self.r = np.einsum("ij,njk->nik", r, self.r)
        return self

    def cloth(self):
        """A coat before a leg goes ahead with it, but not back; the leg behind pushes the back of the coat out. Below the knee it hangs: that is done by soldier.gdshader."""
        h, most = self.r[HIPS], 0.0
        for panel, thigh, side in ((PANEL_L, THIGH_L, 1), (PANEL_R, THIGH_R, -1)):
            d = h.T @ self.r[thigh] @ np.array([0.0, -1, 0])
            ahead, out = np.arctan2(d[2], max(-d[1], 1e-6) if d[1] < 0 else 1e-6), np.arcsin(np.clip(d[0], -1, 1))
            most = max(most, -ahead)
            ahead -= 0.11    # so far a leg goes before it touches the cloth
            ahead = 0.5 * (ahead + np.sqrt(ahead * ahead + 0.03)) - 0.02    # never behind him
            self.r[panel], self.p[panel] = h @ pitch(-ahead) @ roll(np.clip(out, -0.5, 0.5) * 0.8), self.p[thigh].copy()
        d = h.T @ self.r[TAIL] @ np.array([0.0, -1, 0])
        behind = np.arctan2(-d[2], -d[1])
        push = max(most - 0.28, 0) * 0.95
        if 0 < push - behind < 2 and behind > -0.6:
            self.r[TAIL] = h @ pitch(push - behind) @ h.T @ self.r[TAIL]
        return self

    def rows(self):
        """For the file: the turn as four numbers, and where a point at the origin comes to."""
        self.cloth()
        return np.array([[*quat(r), *(p - r @ still), 1] for r, p, still in zip(self.r, self.p, self.bones.at)])
