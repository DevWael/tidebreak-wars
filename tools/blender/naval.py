"""Words for ships, on top of kit.py and details.py. The sea stands at 1.2 m above the keel, the bow looks along z, and x > 0 is port, where the lamp is red.

From the normal height a ship is seen on level 2, so everything that makes it what it is (turrets, funnels, cranes, boats) is on levels 0 to 2 or 3; rails, ropes and
handles are on 0 and 1, and bolts, seams and louvres are baked. Decks are what one sees most of: planks or rough paint, hatches, lines, and a large field in the
colour of the side."""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent / "models"))
import details as d  # noqa: E402
import paints  # noqa: E402
from make_models import UP, lattice, lines, noise, smooth, unit  # noqa: E402
from ships import door, porthole, quad, rail  # noqa: E402, F401
from soviet_units import forged, iron, lowsteel  # noqa: E402, F401

TURN = 2 * np.pi
SEA = 1.2


# ---- Paint. What must not wear the coat of a country keeps its blue below 0.235, or is far more red than blue. ----

def teak(s):
    """Planks along the ship, bleached, with dark seams and butts."""
    wide, long = 0.26, 3.4
    row = np.floor(s.P[..., 0] / wide)
    along = s.P[..., 2] + (row * 0.37 % 1) * long
    tone = lattice(np.stack([row, np.floor(along / long), row * 0], -1), 301)
    seam = np.maximum(smooth(0.41, 0.48, np.abs(s.P[..., 0] / wide % 1 - 0.5)), lines(along, long, 0.035))
    colour = np.array([0.68, 0.555, 0.345]) * (0.80 + 0.30 * tone + 0.16 * (noise(s.P * [2, 1, 0.4], 0.8, 302) - 0.5))[..., None]
    return colour * (1 - 0.42 * seam)[..., None], 0.88, 0.0, 0, -0.012 * seam


def slate(s):
    """Rough dark paint on a steel deck."""
    seam = np.maximum(lines(s.P[..., 0], 1.6, 0.04), lines(s.P[..., 2], 2.4, 0.04))
    return np.array([0.218, 0.250, 0.262]) * (0.88 + 0.30 * noise(s.P, 1.3, 303) - 0.28 * seam)[..., None] * np.array([1, 1, 0.88]), 0.95, 0.05, 0, -0.01 * seam


def coppered(s):
    """Copper sheets below the water line, gone green."""
    green = smooth(0.25, 0.65, noise(s.P, 0.7, 304))[..., None]
    seam = np.maximum(lines(s.P[..., 1], 0.6, 0.03), lines(s.P[..., 2], 1.2, 0.03))
    return (np.array([0.40, 0.27, 0.17]) * (1 - green) + np.array([0.20, 0.42, 0.225]) * green) * (1 - 0.3 * seam)[..., None], 0.7, 0.3, 0, 0


def keelred(s):
    return np.array([0.42, 0.085, 0.07]) * (0.80 + 0.40 * noise(s.P, 0.9, 305))[..., None], 0.7, 0.0, 0, 0


def litpane(s):
    """The windows of a bridge: blue glass by day, with the warm light of the room behind its lower half."""
    colour, rough, metal, _, lift = paints.pane(s)
    warm = smooth(0.95, 0.10, s.b / np.maximum(s.high, 0.01)) * (0.65 + 0.35 * noise(s.P, 1.1, 306))
    return colour * (1 - 0.6 * warm)[..., None] + warm[..., None] * np.array([1.0, 0.70, 0.28]), rough, metal, 0.42 * warm, lift


def lit(colour, glow):
    return lambda s: (np.broadcast_to(np.array(colour, float), s.P.shape), 0.3, 0.0, glow, 0)


def warnline(s):
    """Broad yellow and black stripes."""
    band = smooth(-0.1, 0.1, np.sin((s.P[..., 0] + s.P[..., 2] + s.P[..., 1]) * 6.5))[..., None]
    return np.array([0.80, 0.58, 0.05]) * band + np.array([0.06, 0.06, 0.055]) * (1 - band), 0.7, 0.0, 0, 0


def polished(s):
    """Brass that somebody rubs every morning."""
    return np.array([0.86, 0.70, 0.235]) * (0.82 + 0.30 * noise(s.P * [1, 0.5, 1], 0.4, 307))[..., None], 0.34, 0.75, 0, 0


_new = dict(teak=teak, slate=slate, coppered=coppered, keelred=keelred, litpane=litpane, warnline=warnline, polished=polished,
            portlamp=lit((0.95, 0.03, 0.02), 0.42), starlamp=lit((0.02, 0.80, 0.16), 0.42), warmlamp=lit((1.0, 0.72, 0.28), 0.55), coollamp=lit((0.55, 0.86, 0.95), 0.5), coilglow=lit((0.06, 0.72, 0.84), 0.45),
            signplate=paints.Paint.enamel, signteam=paints.Paint.team)    # plates that carry letters: level 1 keeps them (bake.LIT)
for _name, _paint in _new.items():
    setattr(paints.Paint, _name, staticmethod(_paint))
paints.SOFT |= {"litpane", "portlamp", "starlamp", "warmlamp", "coollamp", "coilglow"}
paints.BARE |= dict(polished=0.3, coppered=0.3)


# ---- The hull ----

class Hull:
    """rows from the stern to the bow: z, half the width of the deck and its height, half the width at the water, half the width of the bottom and its height.
    wide(z), deck(z) and side(z, share, out) give places on it afterwards. share: 0 at the water line, 1 at the edge of the deck."""

    def __init__(self, m, rows, side="enamel", low="keelred", upper="team", split=0.60, deck="teak", rake=0.45, bow=3.0, lip="pale", bulwark=None, inner="pale", plates=2.6, boot="gun", transom=None, seam="seam"):
        self.m, self.rows = m, np.array(rows, float)
        z, w, h, c, k, y = self.rows.T
        self.z, self.w, self.h, self.c, self.split = z, w, h, c, split
        n, far = len(z), None
        self.lean = lean = lambda high, at: at - (np.interp(at, z, h) - high) * rake * np.clip((at - (z[-1] - bow)) / bow, 0, 1)
        order = range(n)[::-1]
        line, water = 1.46, 1.16
        skin = lambda share, up=None: [[c[i] * (1 - share) + w[i] * share, line + (h[i] - line) * share if up is None else up, lean(line + (h[i] - line) * share if up is None else up, z[i])] for i in order]
        for _ in m.both("hull"):
            m.sheet([[[k[i], y[i], lean(y[i], z[i])] for i in order], skin(0, water)], low, crease=60)
            m.sheet([skin(0, water), skin(0, line)], boot, crease=60)
            m.sheet([skin(0), skin(split * 0.5), skin(split)], side, crease=60)
            m.sheet([skin(split), skin(1)], upper, crease=60)
            # The edge of the deck: a rounded strake that catches the light.
            rim = [i for i in order if w[i] > 0.12]
            with m.only(0, 2):
                m.sheet([[[w[i] + 0.02, h[i] - 0.20, z[i]] for i in rim], [[w[i] + 0.11, h[i] - 0.10, z[i]] for i in rim], [[w[i] + 0.09, h[i] + 0.03, z[i]] for i in rim], [[w[i] - 0.12, h[i] + 0.04, z[i]] for i in rim]], lip, crease=60)
            m.weld(skin(split)[1:], 0.035, seam)
            for at in np.arange(z[0] + plates * 0.7, z[-1] - 1.0, plates):
                m.gap([self.side(at, s, 0.012) for s in (0.02, split * 0.5, split, 0.96)], [1, 0.05, 0], 0.035, seam)
            m.gap([self.side(at, split * 0.45, 0.012) for at in np.arange(z[0] + 0.3, z[-1] - 0.6, 1.2)], [1, 0.05, 0], 0.03, seam)
            if bulwark:
                start, tall = bulwark
                own = [i for i in order if z[i] >= start]
                top = lambda i, out: [max(0.0, w[i] + out), h[i] + tall * (1 if z[i] > start + 0.1 else 0.25), z[i] + tall * rake * np.clip((z[i] - (z[-1] - bow)) / bow, 0, 1)]
                m.sheet([[[w[i], h[i], z[i]] for i in own], [top(i, 0.10 * tall) for i in own]], upper, crease=60)
                m.sheet([[top(i, 0.10 * tall) for i in own], [top(i, 0.10 * tall - 0.16) for i in own]], lip, crease=60)
                m.sheet([[top(i, 0.10 * tall - 0.16) for i in own], [[max(0.0, w[i] - 0.10), h[i], z[i]] for i in own]], inner, crease=60)
        a = lambda i, share: (c[i] * (1 - share) + w[i] * share, line + (h[i] - line) * share)
        (x0, y0), (x1, y1), (x2, y2) = a(0, 0), a(0, split), a(0, 1)
        m.face([[-k[0], y[0], z[0]], [-x0, y0, z[0]], [x0, y0, z[0]], [k[0], y[0], z[0]]], low)
        m.face([[-x0, y0, z[0]], [-x1, y1, z[0]], [x1, y1, z[0]], [x0, y0, z[0]]], transom or side)
        m.face([[-x1, y1, z[0]], [-x2, y2, z[0]], [x2, y2, z[0]], [x1, y1, z[0]]], upper)
        if deck:
            m.sheet([[[s * (w[i] - 0.02), h[i] + 0.05 * (1 - abs(s)), z[i]] for i in range(n)] for s in (-1, 0, 1)], deck, crease=60, coarse=(range(3), range(n)))    # all its places far away too, or it would stick out through what is painted on it

    wide = lambda self, z: float(np.interp(z, self.z, self.w))
    deck = lambda self, z: float(np.interp(z, self.z, self.h))

    def side(self, z, share, out=0.0):
        w, c, h = (float(np.interp(z, self.z, v)) for v in (self.w, self.c, self.h))
        high = 1.46 + (h - 1.46) * share
        return [c * (1 - share) + w * share + out, high, float(self.lean(high, z))]

    def out(self, z, share=0.5):
        """Where the side looks at this place, for x > 0."""
        a, b, e = (np.array(self.side(*p)) for p in ((z, share), (z + 0.3, share), (z, share + 0.1)))
        return unit(np.cross(e - a, b - a))

    def rail(self, *places, high=0.75, inside=0.14, name=None):
        for _ in self.m.both():
            rail(self.m, [[self.wide(z) - inside, self.deck(z) + 0.02, z] for z in places], high, name or f"rail {places}")

    def ports(self, places, share=0.45, radius=0.17, paint="warmlamp", rim="gun"):
        """Round windows in the side. Light burns behind them."""
        for _ in self.m.both("ports"):
            for z in places:
                at, way = np.array(self.side(z, share)), self.out(z, share)
                with self.m.only(0, 1):
                    self.m.tube(at - way * 0.05, at + way * 0.045, radius * 1.35, rim, 12)
                    self.m.disc(at + way * 0.05, way, radius, paint, 12)
                spot(self.m, at, way, radius, paint)

    def anchor(self, z, share=0.62, size=0.75, paint="gun"):
        """In its pocket on both sides of the bow, with its chain."""
        for _ in self.m.both("anchor"):
            at, way = np.array(self.side(z, share)), self.out(z, share)
            up = unit(UP - way * way[1])
            along = np.cross(up, way)
            with self.m.only(0, 2):
                self.m.tube(at - way * 0.1, at + way * 0.07, size * 0.62, "shadow", 12)
                self.m.tube(at + up * size * 0.55 + way * 0.12, at - up * size * 0.45 + way * 0.14, 0.075, paint, 6)
                self.m.hose([at - along * size * 0.48 + way * 0.12 - up * size * 0.08, at - along * size * 0.30 + way * 0.15 - up * size * 0.40, at + way * 0.17 - up * size * 0.52, at + along * size * 0.30 + way * 0.15 - up * size * 0.40, at + along * size * 0.48 + way * 0.12 - up * size * 0.08], 0.075, paint, 6)

    def name(self, text, z, share=0.80, high=0.62, colour=(0.05, 0.05, 0.055)):
        """Its number on both sides of the bow, on plates of their own: both sides share a picture, and one of them would be mirrored.
        The letters are dark: on the paint of a side the game sees only how bright a colour is."""
        paint = "signteam"
        for side in (-1, 1):
            half = high * 0.42 * len(text)
            places = np.linspace(z + half, z - half, 4)[::side]
            grid = [[np.array(self.side(at, s, 0.055)) * [side, 1, 1] for at in places] for s in (share - high * 0.42 / (self.deck(z) - 1.46), share + high * 0.42 / (self.deck(z) - 1.46))]
            with self.m.only(0, 2):
                self.m.sheet(grid, paint, crease=60, coarse=(range(2), range(4)))
            self.m.write(text, np.mean(np.array(grid).reshape(-1, 3), 0), self.out(z, share) * [side, 1, 1], [0, 1, 0], high * 0.8, colour, 1.0, depth=0.4)
            self.m.marks[-1]["on"] = "sign"


def spot(m, at, way, radius, paint):
    """A round window as it is seen from the normal height: a square of light, a little too large, or nothing of it would be left."""
    along = unit(np.cross(UP, way))
    up = np.cross(way, along)
    with m.only(2):
        m.face([at + way * 0.06 + radius * 1.15 * (along * a + up * b) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], paint)


# ---- Houses ----

def plan(w, front, back, nose, share=0.55, tail=0.0, stern=0.7):
    """The outline of a house with a pointed front. Walls: 0 port bow, 1 port, 2 stern, 3 starboard, 4 starboard bow, 5 front. With a tail 2 and 4 are its corners, 3 the stern, 5 starboard, 6, 7."""
    if tail:
        return [(w * share, front), (w, front - nose), (w, back + tail), (w * stern, back), (-w * stern, back), (-w, back + tail), (-w, front - nose), (-w * share, front)]
    return [(w * share, front), (w, front - nose), (w, back), (-w, back), (-w, front - nose), (-w * share, front)]


def house(m, low, y0, y1, high=None, wall="enamel", roof="slate", bevel=0.05, lip="pale", over=0.10, thick=0.12, last=2):
    """A storey: its walls, and a roof that stands out a little. Returns the corners of its walls for windows and doors."""
    high = high or low
    m.slab(low, y0, y1, wall, roof, high=high, bevel=bevel)
    if lip:
        grown = [(x + over * np.sign(x), z + over * (1 if z > np.mean([p[1] for p in high]) else -1)) for x, z in high]
        with m.only(0, last):
            m.slab(grown, y1 - 0.02, y1 + thick, lip, roof, bottom=True, bevel=0.03)
    walls = [quad(low, high, k, y0, y1) for k in range(len(low))]
    for k in range(len(low)):
        m.outline(walls[k], 0.10, 0.35, 0.028, 0.02)
    return walls


def glazing(m, walls, which, span=(0.06, 0.94), high=(0.42, 0.88), step=0.8, paint="litpane", frame="gun", bar=0.045):
    """A band of windows along these walls. It is on all levels: at night it is how one finds the ship."""
    for k in which:
        q = np.asarray(walls[k], float)
        a, b = span[k] if isinstance(span, dict) else span
        m.face([d.on(q, x, y, 0.02) for x, y in ((a, high[0]), (b, high[0]), (b, high[1]), (a, high[1]))], paint)
        count = max(1, int(round(np.linalg.norm(q[1] - q[0]) * (b - a) / step)))
        with m.only(0, 1):
            for n in range(count + 1):
                x = a + (b - a) * n / count
                m.tube(d.on(q, x, high[0] - 0.03, 0.025), d.on(q, x, high[1] + 0.03, 0.025), bar, frame, 4, ends=False)
        with m.baked():
            for y in high:
                m.tube(d.on(q, a - 0.01, y, 0.03), d.on(q, b + 0.01, y, 0.03), bar * 1.3, frame, 6)


def lights(m, walls, which, count, high=0.60, radius=0.15, paint="warmlamp", span=(0.10, 0.90), rim="gun"):
    """A row of round windows in these walls."""
    for k in which:
        q = np.asarray(walls[k], float)
        way = unit(np.cross(q[1] - q[0], q[3] - q[0]))
        for x in np.linspace(*span, count):
            at = d.on(q, x, high)
            with m.only(0, 1):
                m.tube(at - way * 0.03, at + way * 0.04, radius * 1.35, rim, 10)
                m.disc(at + way * 0.045, way, radius, paint, 10)
            spot(m, at, way, radius, paint)


# ---- What stands on a deck ----

def funnel(m, x, z, y0, y1, wide, long, lean=0.5, body="enamel", band="team", cap="gun", hot="black", bands=1, n=12):
    """An oval funnel that leans back, with a broad band and a dark cap. hot: what is seen when one looks into it."""
    ring = lambda t, grow=1.0, up=0.0: [[x + wide * grow * np.cos(a), y0 + (y1 - y0) * t + up, z - lean * t + long * grow * np.sin(a)] for a in np.arange(n)[::-1] * TURN / n]
    share = 0.94
    m.sheet([ring(0, 1.04), ring(0.46, 1.0), ring(0.46, 1.0)], body, True)
    m.sheet([ring(0.46), ring(0.78, 0.97)], band, True)
    m.sheet([ring(0.78, 0.97), ring(share, 0.95), ring(share, 1.06), ring(1.0, 1.05), ring(1.0, 0.82)], cap, True, 30)
    m.sheet([ring(1.0, 0.82), ring(0.86, 0.80)], "black", True)
    m.face(ring(0.90, 0.80)[::-1], hot)
    for t in (0.46, 0.78):
        m.weld([*ring(t, 1.0), ring(t, 1.0)[0]], 0.05, cap)
    with m.only(0, 1):
        m.tube([x, y0, z + long * 1.02], [x, y0 + (y1 - y0) * 1.10, z - lean * 1.10 + long * 1.0], 0.07, cap, 6)
    with m.baked():
        for t in np.arange(0.06, 0.44, 0.06):
            m.box([x + wide * 1.02, y0 + (y1 - y0) * t, z - lean * t], [0.10, 0.06, long * 0.8], cap)
            m.box([x - wide * 1.02, y0 + (y1 - y0) * t, z - lean * t], [0.10, 0.06, long * 0.8], cap)


def mast(m, x, y, z, high, wide=0.8, lean=0.0, yards=(0.62, 0.85), across=1.7, paint="gun", bays=4):
    """A lattice mast with yards. Far away four bare legs are left."""
    foot = [np.array([x + a * wide / 2, y, z + b * wide / 2]) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    head = [np.array([x + a * wide / 7, y + high, z + lean + b * wide / 7]) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    with m.only(0, 2):
        for a, b in zip(foot, head):
            m.tube(a, b, 0.055, paint, 4, ends=False)
    with m.only(3):
        m.tube([x, y, z], [x, y + high, z + lean], wide * 0.30, paint, 4, False, ends=False, thin=wide * 0.12)
    with m.only(0, 1), m.thin():
        for n in range(bays):
            lower, upper = ([f + (h - f) * t for f, h in zip(foot, head)] for t in ((n + 0.15) / bays, (n + 1) / bays))
            for k in range(4):
                m.tube(lower[k], upper[(k + 1) % 4], 0.028, paint, 4, ends=False)
                m.tube(upper[k], upper[(k + 1) % 4], 0.028, paint, 4, ends=False)
    with m.only(0, 2):
        for t in yards:
            at = np.array([x, y + high * t, z + lean * t])
            m.tube(at - [across * (1.3 - t), 0, 0], at + [across * (1.3 - t), 0, 0], 0.05, paint, 5)
    with m.only(0, 1), m.thin():
        m.tube([x, y + high, z + lean], [x, y + high + 1.5, z + lean], 0.035, paint, 5, thin=0.012)
        for s in (-1, 1):
            m.tube([x + s * across * 0.55, y + high * yards[0], z + lean * yards[0]], [x + s * across * 0.55, y + high * yards[0] + 0.9, z + lean * yards[0]], 0.022, paint, 4)
    m.lathe([x, y + high, z + lean], [(0.12, 0), (0.12, 0.16), (0.0, 0.22)], "warmlamp", 8)


def barbette(m, x, y, z, radius, high=0.5, paint="shadow", teeth=0, tooth="polished"):
    """The ring under a turret, with bolts, or with the teeth of a great gear."""
    m.lathe([x, y, z], [(radius * 1.06, 0), (radius * 1.06, high * 0.55), (radius, high)], paint, 22, cap="gun")
    if teeth:
        with m.only(0, 2):
            for t in np.arange(teeth) * TURN / teeth:
                m.place(x + np.sin(t) * radius * 1.13, y, z + np.cos(t) * radius * 1.13, t)
                with m.same(f"tooth {radius}"):
                    m.box([0, high * 0.32, 0], [radius * TURN / teeth * 0.52, high * 0.64, radius * 0.22], tooth, bevel=0.03, taper=(0.8, 1))
                m.place()
    else:
        m.bolts([[x + np.sin(t) * radius * 1.03, y + high * 0.56, z + np.cos(t) * radius * 1.03] for t in np.arange(26) * TURN / 26], UP, 0.045)


def barrel(m, x, y, z, long, radius, rise=0.0, paint="gun", sleeve="shadow", bands="polished", name="barrel", brake=True, last=3):
    """A gun: a thick sleeve, bands, a muzzle with holes. It points along z and rises so much for each m."""
    at = lambda t: [x, y + rise * t, z + t]
    with m.same(name):
        m.tube(at(0), at(long * 0.30), radius * 1.75, sleeve, 10, thin=radius * 1.5)
        m.tube(at(long * 0.28), at(long), radius * 1.05, paint, 10, thin=radius * 0.92)
        with m.only(0, 2):
            for t in (0.30, 0.52) if bands else ():
                m.tube(at(long * t - radius * 0.5), at(long * t + radius * 0.5), radius * 1.75 if t < 0.4 else radius * 1.35, bands, 10)
            if brake:
                m.tube(at(long - radius * 3.4), at(long + radius * 0.4), radius * 1.45, paint, 10)
        with m.only(0, 1):
            m.disc(at(long + radius * 0.4 + 0.006), [0, rise, 1], radius * 0.72, "black", 10)
        with m.baked():
            for t in (1.0, 2.2):
                m.tube([x - radius * 1.6, y + rise * long, z + long - radius * t], [x + radius * 1.6, y + rise * long, z + long - radius * t], radius * 0.36, "black", 8)


def lifeboat(m, x, y, z, long=3.0, wide=0.55, body="orange", cover="canvas", davits="gun", side=1):
    """A boat on its cradle below two davits. side: where the water is."""
    with m.only(0, 2), m.same(f"boat {long} {body}"):
        form = [(-0.5, 0.55, 0.50), (-0.36, 0.86, 0.80), (0.0, 1.0, 1.0), (0.30, 0.80, 0.85), (0.47, 0.22, 0.55), (0.5, 0.04, 0.40)]
        m.place(x, y, z)
        m.loft([[(wide * w * a, 0.62 * wide * (1.4 + b * (0.9 + 0.5 * h)), long * t) for a, b in ((0, -1), (0.72, -0.62), (1, 0.25), (1, 0.6), (-1, 0.6), (-1, 0.25), (-0.72, -0.62))] for t, w, h in form], body, crease=50)
        m.loft([[(wide * w * 0.94 * a, 0.62 * wide * (1.4 + 0.6 * (0.9 + 0.5 * h)) + b * 0.42 * wide, long * t * 0.97) for a, b in ((1, 0), (0.5, 0.8), (0, 1), (-0.5, 0.8), (-1, 0))] for t, w, h in form], cover, crease=60, closed=False, ends=False)
        m.place()
    with m.only(0, 1):
        for t in (-0.34, 0.34):
            m.hose([[x - side * wide * 0.9, y - 0.1, z + long * t], [x - side * wide * 0.9, y + wide * 2.3, z + long * t], [x - side * wide * 0.4, y + wide * 2.9, z + long * t], [x + side * wide * 0.2, y + wide * 2.8, z + long * t]], 0.06, davits, 5)
            m.tube([x + side * wide * 0.15, y + wide * 2.8, z + long * t], [x + side * wide * 0.15, y + wide * 1.5, z + long * t], 0.02, "steel", 4)


def raft(m, x, y, z, turned=0.0, paint="plain"):
    """A life raft in its white drum."""
    m.place(x, y, z, turned)
    with m.only(0, 2), m.same("raft"):
        m.tube([0, 0.30, -0.50], [0, 0.30, 0.50], 0.27, paint, 10, bevel=0.05)
    with m.baked():
        for k in (-0.26, 0.26):
            m.tube([0, 0.30, k - 0.035], [0, 0.30, k + 0.035], 0.295, "gun", 16)
        m.box([0, 0.06, 0], [0.5, 0.12, 0.8], "gun")
    m.place()


def crane(m, x, y, z, turned=0.0, reach=5.0, up=0.45, tall=1.6, body="enamel", jib="yellow", cab="team", hook=1.6, thick=0.36, name="crane"):
    """A pillar, a cabin, and a lattice arm with its hook."""
    m.place(x, y, z, turned)
    with m.same(name):
        m.lathe([0, 0, 0], [(0.62, 0), (0.62, 0.22), (0.42, 0.34), (0.40, tall)], body, 12, cap="gun")
        with m.only(0, 2):
            m.box([0, tall + 0.36, -0.30], [0.95, 0.72, 1.45], cab, bevel=0.05)
            m.face([[-0.34, tall + 0.20, 0.432], [0.34, tall + 0.20, 0.432], [0.34, tall + 0.60, 0.432], [-0.34, tall + 0.60, 0.432]], "litpane")
        way = unit([0, np.sin(up), np.cos(up)])
        top = np.array([0, way[2], -way[1]])
        a, b = np.array([0, tall + 0.35, 0.35]), np.array([0, tall + 0.35, 0.35]) + way * reach
        chords = [(s, h) for s in (-1, 1) for h in (-0.5, 0.5)]
        at = lambda t, s, h: a + (b - a) * t + np.array([s * thick * (1 - 0.6 * t), 0, 0]) + top * thick * 1.7 * h * (1 - 0.6 * t)
        with m.only(0, 2):
            for s, h in chords:
                m.tube(at(0, s, h), at(1, s, h), 0.05, jib, 4, ends=False)
        bays = max(3, int(reach / 0.8))
        with m.only(0, 1):
            for n in range(bays):
                t, u = n / bays, (n + 1) / bays
                for s in (-1, 1):
                    m.tube(at(t, s, -0.5), at(u, s, 0.5), 0.028, jib, 4, ends=False)
                m.tube(at(t, -1, 0.5), at(u, 1, 0.5), 0.028, jib, 4, ends=False)
        with m.only(2, 3):
            m.face([at(0, 1, 0.5), at(1, 1, 0.5), at(1, -1, 0.5), at(0, -1, 0.5)], jib)
        with m.only(0, 1):
            m.tube([0, tall + 0.72, -0.8], b, 0.022, "steel", 4, ends=False)
            m.tube(b, b - [0, hook, 0], 0.022, "steel", 4, ends=False)
        with m.only(0, 2):
            m.box(b - [0, hook, 0], [0.26, 0.36, 0.26], "warnline", bottom=True, bevel=0.04)
        with m.only(0, 1):
            m.hose([b - [0, hook + 0.18, 0], b - [0.12, hook + 0.40, 0], b - [0, hook + 0.52, 0], b - [-0.12, hook + 0.40, 0]], 0.04, "gun", 5)
    m.place()


def cowl(m, x, y, z, high=1.1, radius=0.24, turned=0.0, paint="pale", mouth="red"):
    """A trumpet that catches the wind for those below."""
    m.place(x, y, z, turned)
    with m.only(0, 2), m.same(f"cowl {high} {radius}"):
        m.lathe([0, 0, 0], [(radius * 0.8, 0), (radius * 0.72, high * 0.7)], paint, 8)
        m.loft([[(radius * 0.72 * np.cos(t), high * 0.7 + radius * 0.72 * np.sin(t) * 0.0, -radius * 0.72 * np.sin(t)) for t in np.arange(8) * TURN / 8],
                [(radius * 0.95 * np.cos(t), high * 0.94 + radius * 0.60 * -np.sin(t) * -1.0, 0.05 - radius * 0.60 * np.sin(t)) for t in np.arange(8) * TURN / 8],
                [(radius * 1.35 * np.cos(t), high + radius * 1.35 * np.sin(t), radius * 1.05) for t in np.arange(8) * TURN / 8]], paint, ends=False)
        m.disc([0, high, radius * 1.03], [0, 0, 1], radius * 1.24, mouth, 8)
    m.place()


def winch(m, x, y, z, turned=0.0, wide=0.9, rope="rope", paint="pale"):
    m.place(x, y, z, turned)
    with m.only(0, 2), m.same(f"winch {wide}"):
        m.tube([-wide * 0.34, 0.42, 0], [wide * 0.34, 0.42, 0], 0.27, rope, 10)
        for s in (-1, 1):
            m.tube([s * wide * 0.34, 0.42, 0], [s * wide * 0.42, 0.42, 0], 0.40, "gun", 10)
        m.box([wide * 0.62, 0.30, 0], [wide * 0.32, 0.60, 0.62], paint, bevel=0.04)
    with m.baked():
        m.box([0, 0.05, 0], [wide * 1.3, 0.10, 0.95], "gun")
        for k in np.linspace(-0.3, 0.3, 9):
            m.tube([k * wide - 0.018, 0.42, 0], [k * wide + 0.018, 0.42, 0], 0.285, rope, 18)
    m.place()


def capstan(m, x, y, z, size=1.0, head="polished"):
    with m.only(0, 2), m.same(f"capstan {size}"):
        m.place(x, y, z)
        m.lathe([0, 0, 0], [(0.42 * size, 0), (0.42 * size, 0.10 * size), (0.22 * size, 0.18 * size), (0.22 * size, 0.42 * size), (0.36 * size, 0.50 * size), (0.33 * size, 0.60 * size)], "gun", 10, cap=head)
        m.place()


def chain(m, a, b, size=0.10, paint="rust"):
    """Links on the deck, baked."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    with m.baked():
        for n, t in enumerate(np.arange(0, np.linalg.norm(b - a), size * 1.5) / np.linalg.norm(b - a)):
            m.box(a + (b - a) * t + [0, 0.04, 0], [size * (1.1 if n % 2 else 0.5), size * 0.6, size * 1.5], paint)


def bollards(m, hull, places, paint="gun"):
    with m.only(0, 1):
        for _ in m.both("bollards"):
            for z in places:
                for k in (-0.20, 0.20):
                    m.lathe([hull.wide(z) - 0.42, hull.deck(z) + 0.02, z + k], [(0.11, 0), (0.09, 0.22), (0.13, 0.30)], paint, 7, cap=paint)


def coil(m, x, y, z, radius=0.38):
    """A rope laid down in rings."""
    with m.only(0, 1), m.same(f"coil {radius}"):
        m.lathe([x, y, z], [(radius, 0), (radius, 0.16), (radius * 0.45, 0.17), (radius * 0.42, 0.04)], "rope", 12)


def cargo_hatch(m, x, y, z, wide, long, lid="team", rim="pale", ribs=4, high=0.32):
    """A large lid over the hold, in panels."""
    m.box([x, y + high * 0.35, z], [wide + 0.24, high * 0.7, long + 0.24], rim, bevel=0.03)
    m.box([x, y + high * 0.6, z], [wide, high * 0.8, long], lid, bevel=0.05)
    for n in range(1, ribs):
        at = z - long / 2 + long * n / ribs
        m.gap([[x + wide / 2, y + high + 0.005, at], [x - wide / 2, y + high + 0.005, at]], UP, 0.06)
    with m.baked():
        for n in range(ribs):
            at = z - long / 2 + long * (n + 0.5) / ribs
            for s in (-1, 1):
                m.box([x + s * wide * 0.36, y + high + 0.02, at], [0.10, 0.06, 0.34], "gun")
                m.box([x + s * (wide / 2 + 0.05), y + high * 0.75, at], [0.10, 0.14, 0.14], "gun")


def dome(m, x, y, z, radius, foot=0.4, paint="plain", band="team"):
    """A white ball that hides a radar."""
    with m.only(0, 3), m.same(f"dome {radius}"):
        m.place(x, y, z)
        m.lathe([0, 0, 0], [(radius * 0.62, 0), (radius * 0.62, foot)], "gun", 10)
        m.lathe([0, foot, 0], [(radius * 0.66, 0), (radius * 0.98, radius * 0.40)], band, 12)
        m.lathe([0, foot, 0], [(radius * 0.98, radius * 0.40), (radius, radius * 0.72), (radius * 0.86, radius * 1.22), (radius * 0.5, radius * 1.58), (0.0, radius * 1.70)], paint, 12)
        m.place()


def searchlight(m, x, y, z, turned=0.0, radius=0.26, paint="gun", light="coollamp"):
    m.place(x, y, z, turned)
    with m.only(0, 2), m.same(f"searchlight {radius}"):
        m.tube([0, 0, 0], [0, radius * 1.3, 0], 0.07, paint, 5)
        m.tube([0, radius * 2.1, -radius * 0.9], [0, radius * 2.1, radius * 0.7], radius, paint, 10, bevel=0.02)
        m.disc([0, radius * 2.1, radius * 0.71], [0, 0, 1], radius * 0.86, light, 10)
    m.place()


def navlamps(m, x, y, z, size=0.22):
    """Red to port, green to starboard, on dark boards. Large enough to be seen from the normal height at night."""
    for s, paint in ((1, "portlamp"), (-1, "starlamp")):
        with m.only(0, 3):
            m.box([s * x, y, z], [size * 0.9, size, size * 1.5], paint, bottom=True)
        with m.only(0, 1):
            m.box([s * (x - size * 0.55), y, z], [0.05, size * 2.0, size * 2.6], "gun", bottom=True)


def field(m, hull, z0, z1, paint="team", inside=0.30, up=0.075, columns=5, edge=None):
    """A field of paint across the deck from z0 to z1: what tells friend from enemy from above."""
    own = getattr(hull, "z", [])
    zs = np.array(sorted({z0, z1, *[z for z in own if min(z0, z1) + 0.2 < z < max(z0, z1) - 0.2]})) if len(own) else np.linspace(z0, z1, columns)    # it bends where the deck bends
    wide = [max(0.03, hull.wide(z) - inside) for z in zs]
    m.sheet([[[s * w, hull.deck(z) + up, z] for z, w in zip(zs, wide)] for s in (-1, 0, 1)], paint, crease=60)
    if edge:
        for z, w in ((z0, wide[0]), (z1, wide[-1])):
            with m.baked():
                m.box([0, hull.deck(z) + up, z], [2 * w, 0.03, 0.14], edge)


def loftpipe(m, points, radius, paint="gun", sides=8, last=2):
    with m.only(0, last):
        m.hose(points, radius, paint, sides)


def lathe_z(m, x, y, z, profile, paint, sides=12, last=3, cap=None):
    """Rings around a line along z. profile: (how far along z, radius)."""
    ring = lambda t, r: [[x + r * np.cos(a), y + r * np.sin(a), z + t] for a in np.arange(sides) * TURN / sides]
    with m.only(0, last):
        m.sheet([ring(t, max(r, 1e-4)) for t, r in profile], paint, True, 38)
        if cap:
            m.face(ring(*profile[-1]), cap)
