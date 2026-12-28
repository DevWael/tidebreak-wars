"""What they wear: a body, and layers that lie on it."""
import numpy as np
from sculpt import ball, block, curve, cut, join, meet, rod, soft, step, stroke, tube


def torso(wide=15.0, deep=1.0, high=0.0, thick=1.0, bust=0.0):
    """The body under a jacket."""
    def form(p):
        q = np.stack([np.abs(p[..., 0]), p[..., 1], p[..., 2] - high], -1)
        d = rod(q, (0, -2.4, -24.0), (wide, -2.6, -25.4), 6.4 * thick, 6.0 * thick)
        d = join(d, rod(q, (0, -3.2, -18.6), (wide * 0.7, -2.8, -22.7), 4.9, 4.2 * thick), 3.6)
        d = join(d, ball(q, (0, -1.6, -38), (wide * 1.15, 11.5 * deep * thick, 19)), 5.0)
        d = join(d, rod(q, (wide + 0.6, -2.4, -26), (wide + 4.2, -1.0, -46), 6.2 * thick, 5.6 * thick), 2.0)
        if bust:
            d = join(d, ball(q, (6.2, 5.6, -37.5), (6.0, 5.0 * bust, 6.5)), 4.0)
        return d
    return form


def folds(p, much=1.0, seed=0.0):
    """Cloth that is worn: long soft folds, more of them near the arms."""
    x, z = p[..., 0], p[..., 2]
    a = np.sin(0.55 * z + 0.42 * np.abs(x) + 1.6 * np.sin(0.21 * x + seed) + seed)
    b = np.sin(0.95 * z - 0.60 * x + 1.9 * np.sin(0.33 * z + seed * 2) + 1.3 * seed)
    arm = step(9, 17, np.abs(x))
    return much * (0.16 * np.abs(a) ** 0.6 * (0.4 + arm) + 0.10 * b * (0.3 + arm))


def shell(d, over, thick):
    """A layer over a form."""
    return np.abs(d - over) - thick


def stars(p, at, size, thick=0.18, normal="f", spin=0.0):
    """A star of five points that looks to the front, or up."""
    q = p - np.asarray(at, np.float32)
    u, v, w = (q[..., 0], q[..., 2], q[..., 1]) if normal == "f" else (q[..., 0], q[..., 1], q[..., 2])
    a = np.arctan2(u, v) + spin
    r = np.sqrt(u * u + v * v)
    s = np.abs((a / (2 * np.pi / 5) + 0.5) % 1 - 0.5) * 2 * np.pi / 5
    x, y = r * np.sin(s), r * np.cos(s)
    # the edge from the point (0, size) to the inner corner
    inner = size * 0.42
    c = np.array([inner * np.sin(np.pi / 5), inner * np.cos(np.pi / 5)])
    e = c - np.array([0, size])
    n = np.array([-e[1], e[0]]) / np.hypot(*e)
    d = x * n[0] + (y - size) * n[1]
    ridge = np.abs(w) - thick * np.clip(-d / (size * 0.35), 0.0, 1.0) - 0.03
    return np.maximum(d, ridge * 0.6)


def ring(p, middle, radius, tilt, low, high, thick, gap=0.0, flare=0.0, oval=1.12, front=0.0):
    """A collar that stands around the neck. gap: how open it is in front; front: how much lower it is there."""
    q = p - np.asarray(middle, np.float32)
    q = np.stack([q[..., 0], q[..., 1] + tilt * q[..., 2], q[..., 2]], -1)
    r = np.sqrt((q[..., 0]) ** 2 + (q[..., 1] / oval) ** 2)
    d = np.abs(r - radius - flare * (q[..., 2] - low)) - thick
    top = high - front * step(-2, 6, q[..., 1])
    d = meet(d, np.maximum(q[..., 2] - top, low - q[..., 2]), 0.25)
    if gap:
        wedge = np.where(q[..., 1] > 0, np.abs(q[..., 0]) - gap - 0.42 * np.maximum(q[..., 2] - low, 0) * (gap > 0.3), 9.0)
        d = meet(d, -wedge, 0.3)
    return d


def loop(points, radius, flat=0.62, ribs=0.0, many=8, pitch=1.0):
    """A thick band of wool along a line: a scarf. Gives the form and the line, for the pattern."""
    line = curve(points, many)
    v = np.gradient(line, axis=0)
    along = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(line, axis=0), axis=1))])

    def form(p):
        s, h, away, off = where(p, True)
        d = (np.sqrt((away / flat) ** 2 + off ** 2) - radius) * flat
        if ribs:
            fold = np.sin(1.5 * h + 0.25 * s + 0.8)
            d = d + 0.30 * radius * flat * np.exp(-(fold / 0.30) ** 2) - ribs * np.abs(np.sin(off * 4.6)) ** 0.7
        return np.minimum(d, tube(p, line, radius * flat * 0.80)).astype(np.float32)     # a core, so that no fold tears a hole

    def where(p, all=False):
        """How far along the line a place is, and how far around it."""
        a, b = line[:-1].astype(np.float32), line[1:].astype(np.float32)
        best, s, at = np.full(p.shape[0], 1e9, np.float32), np.zeros(p.shape[0], np.float32), np.zeros(p.shape, np.float32)
        for n in range(len(a)):
            w = b[n] - a[n]
            t = np.clip((p - a[n]) @ w / (w @ w), 0, 1)
            c = a[n] + t[:, None] * w
            d = ((p - c) ** 2).sum(1)
            near = d < best
            best, s, at = np.where(near, d, best), np.where(near, along[n] + t * np.linalg.norm(w), s), np.where(near[:, None], c, at)
        o = p - at
        out = np.stack([at[:, 0], at[:, 1] + 3, 0 * at[:, 0]], -1)
        out /= np.maximum(np.linalg.norm(out, axis=1, keepdims=True), 1e-6)
        away = (o * out).sum(1)
        off = np.sqrt(np.maximum((o * o).sum(1) - away ** 2, 0)) * np.sign(o[:, 2] + 0.5 * o[:, 0] * (np.abs(o[:, 0]) > np.abs(o[:, 2])))
        turnby = np.arctan2(off, away)
        return (s, turnby, away, off) if all else (s, turnby)
    form.where, form.core = where, lambda p: tube(p, line, radius * flat * 0.80)
    return form


# ---- Things for the head ----

def cap(tilt=6.0, at=(0, -0.6, 6.2)):
    """The cap of an officer: a band, a wide top that rises to the front, and a visor. Three forms."""
    from sculpt import turn
    c, lean = np.array(at, np.float32), turn("x", tilt)

    def own(p):
        q = (p - c) @ lean
        return q, np.sqrt((q[:, 0] / 8.5) ** 2 + (q[:, 1] / 10.3) ** 2)

    def band(p):
        q, r = own(p)
        return meet(np.abs((r - 1) * 9.0) - 0.35, np.abs(q[:, 2] - 0.8) - 1.7, 0.25)

    def top(p):
        q, r = own(p)
        rise = 3.9 + 0.21 * q[:, 1] + 0.012 * q[:, 1] * np.abs(q[:, 1])
        out = 1.0 + 0.30 * step(2.2, 5.0, q[:, 2] - 0.10 * q[:, 1])
        side = (r - out) * 9.0
        lid = q[:, 2] - rise + 0.9 * step(1.32, 1.0, r) * 0 + 0.035 * np.maximum(6 - r * 6, 0) ** 2
        d = meet(meet(side, lid, 1.3), 2.0 - q[:, 2], 0.3)
        return d + 0.05 * np.sin(q[:, 0] * 1.1) * step(3, 5, q[:, 2])

    def visor(p):
        q, r = own(p)
        a = np.abs(q[:, 0]) / 8.4
        reach = 10.0 + 4.8 * np.sqrt(np.maximum(1 - a * a, 0))
        sheet = np.abs(q[:, 2] + 0.35 + 0.42 * (q[:, 1] - 9.0 * np.sqrt(np.maximum(1 - a * a * 0.8, 0))) - 0.02 * q[:, 0] ** 2 * 0.6) - 0.16
        return np.maximum(np.maximum(sheet, q[:, 1] - reach), np.maximum((0.98 - r) * 9, np.maximum(2.5 - q[:, 1], np.abs(q[:, 0]) - 8.3)))
    return band, top, visor, own


def beret(p):
    from sculpt import turn
    q = (p - np.array([1.6, -1.6, 9.4], np.float32)) @ turn("f", -17) @ turn("x", 9)
    d = ball(q, (0, 0, 0), (10.6, 11.6, 3.6))
    droop = ball(p, (7.6, -2.0, 7.4), (4.2, 8.0, 3.6))
    d = join(d, droop, 2.5)
    return d + 0.12 * np.sin(0.9 * q[:, 0] + 0.8 * np.sin(q[:, 1] * 0.6)) * step(12, 4, np.abs(q[:, 0]))
