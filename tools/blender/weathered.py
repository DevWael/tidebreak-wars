"""What buildings are made of, and what rain, soot, moss and work have done to them. docs/building-skins.md

A model that says m.told = True gets it. Bricks, boards and sheets then come from the picture that all buildings share (walls.py), so the paint here
is only their colour. On the far levels the paint of before stays: there it is all that one sees.

    m.stain("water", at, long, wide)    it runs down from here: also "rust", "lime" and "tar"
    m.stain("soot", at, radius)         it has spread around this place, upwards more than down
    m.stain("oil", at, radius)          on the ground: also "earth", "wet" and "bare"
    m.stain("off", at, radius)          the plaster has come off
    m.stain("tyres", a, b, apart)       two tracks from a to b
"""
import numpy as np

import kit
from make_models import lattice, noise, smooth

HOUSE = {8: "concrete rawcast cornice jali ashlar", 9: "brick tile_team shingle_team", 10: "cast plaster lime claybrick limestone", 11: "tin sheetteam roofing lead iron_sheet", 12: "apron granite quay slabs masonry sandstone fortstone searock pavement ashfloor crag"}
kit.MADE |= {name: code for code, names in HOUSE.items() for name in names.split()}
CODES = set(HOUSE)
# What the model files of buildings have paints of their own for. What is missing here is paint, and wears off like paint.
for _code, _names in {2: "castiron plated ironwork steelwork blackwork greencopper greyplate oldcopper copper copper_skin verdigris shaftiron ironplate brassy rusty rust shadow bolt weld seam gap gunmetal scorched sieve",
                      3: "canvas_team needles", 4: "planks timber plank",
                      5: "deckgrey basin meadow snowfield black dark sootblack tar tar_black wingblack stripes hazard caution pad flightpad landing jetpad runway bullseye trefoil drillsand sand ore crust magma melted melt lavastone oil heart petal bay_floor antiskid pit",
                      6: "gilt oldbrass golden bullion goldleaf bellygold rocketgold bright_copper",
                      7: "tunnelmouth hall aqua homely warmglass workshop beam lantern ember plasma flame homelight stormpane burningglass optic iris pupil fresnel coldlight ray lens window_light redlamp key sunny amber"}.items():
    for _name in _names.split(): kit.MADE.setdefault(_name, _code)
kit.MADE["dark"] = kit.MADE["black"] = 5
kit.Forge.stains = None


def stain(m, kind, at, *how):
    """See above. Works with m.place."""
    m.stains = m.stains or []
    there = lambda p: m.way @ np.asarray(p, float) + m.at
    m.stains.append((kind, there(at), *((there(how[0]), *how[1:]) if kind == "tyres" else how)))


kit.Forge.stain = stain


def _even(base, much=0.12, size=1.8):
    """A colour that is not the same everywhere, but without any pattern."""
    def paint(s):
        return np.array(base) * (1 + much * (noise(s.P, size, 13, 4) - 0.5) + 0.5 * much * (noise(s.P, size * 0.23, 14) - 0.5))[..., None], 0.93, 0.0, 0, 0
    return paint


def _panels(s):
    """Cast plates of 2.4 x 1.8 m, no two of one white."""
    a, b = np.floor(s.a / 2.4 + 0.5), np.floor(s.P[..., 1] / 1.8)
    own = lattice(np.stack([a, b, a * 0 + round(float(s.wide) * 7)], -1), 91)[..., None]
    colour, *rest = _even((0.99, 0.99, 0.975), 0.05)(s)
    tint = np.where(own > 0.72, np.array([0.90, 0.95, 1.0]), np.where(own < 0.24, np.array([0.93, 0.90, 0.83]), np.array([1.0, 1.0, 1.0])))
    joint = np.maximum(np.abs((s.a / 2.4 + 0.5) % 1 - 0.5) > 0.487, np.abs((s.P[..., 1] / 1.8) % 1 - 0.5) > 0.483) * (min(float(s.wide), float(s.high)) > 1.5)
    return colour * tint * (1 - 0.24 * joint)[..., None], *rest


def _sheet(base):
    """Each sheet has a tone of its own."""
    def paint(s):
        colour, *rest = _even(base, 0.16)(s)
        return colour * (0.95 + 0.10 * lattice(np.stack([np.floor(s.a / 2.4), np.floor(s.b / 3.2), s.a * 0], -1), 52))[..., None], 0.80, *rest[1:]
    return paint


def _brick(s):
    """Bricks of 0.48 x 0.15 m. Each one, and its colour, comes from walls.py and the shader, because a point here is as large as a brick. Here is what is
    broad: some parts of a wall were mended with newer ones, and some were burnt longer."""
    broad = noise(s.P, 1.5, 87)[..., None]
    colour = np.array([0.640, 0.440, 0.325]) * (0.92 + 0.16 * noise(s.P, 1.8, 13, 4))[..., None]
    colour = colour + (np.array([0.480, 0.340, 0.280]) - colour) * 0.55 * smooth(0.40, 0.33, broad)
    return colour + (np.array([0.780, 0.510, 0.350]) - colour) * smooth(0.60, 0.64, broad), 0.93, 0.0, 0, 0


def _poured(base):
    """Concrete, one day's work above the other."""
    def paint(s):
        colour, *rest = _even(base, 0.15)(s)
        day = np.floor((s.P[..., 1] + 0.10 * noise(s.P * [1, 0, 1], 1.6, 88)) / 1.6)
        edge = smooth(0.07, 0.0, np.abs((s.P[..., 1] + 0.10 * noise(s.P * [1, 0, 1], 1.6, 88)) / 1.6 % 1 - 0.5) * -1.6 + 0.8) * (1 - np.abs(s.N[1]))
        return colour * (0.94 + 0.12 * lattice(np.stack([day, day * 0, day * 0 + round(float(s.wide) * 3)], -1), 89) - 0.16 * edge)[..., None], *rest
    return paint


# In place of the paint of the same name, near the camera. What a model file has painted for itself stays when it is not here.
NEAR = dict(brick=_brick, plank=_even((0.60, 0.46, 0.30), 0.3), concrete=_poured((0.63, 0.59, 0.52)), rawcast=_poured((0.735, 0.690, 0.615)), cast=_panels, plaster=_even((0.76, 0.70, 0.56), 0.10),
            tin=_sheet((0.41, 0.41, 0.405)), sheetteam=_sheet((0.84, 0.84, 0.84)), roofing=_even((0.62, 0.61, 0.59)), lead=_even((0.50, 0.515, 0.535)), iron_sheet=_sheet((0.56, 0.57, 0.57)),
            apron=_even((0.76, 0.74, 0.69)), quay=_even((0.52, 0.522, 0.50)), granite=_even((0.55, 0.525, 0.475)), slabs=_even((0.55, 0.53, 0.485)), masonry=_even((0.56, 0.53, 0.47)), ashlar=_even((0.76, 0.715, 0.62), 0.14))


def _far(name):
    """From afar a wall of this kind is only its colour with broad courses."""
    def paint(s):
        colour, *rest = NEAR[name](s)
        return colour, *rest
    return paint


import paints  # noqa: E402  (it needs MADE)
for _name in ("plank", "ashlar", "cast", "plaster", "iron_sheet", "slabs", "masonry"):
    setattr(paints.Paint, _name, staticmethod(_far(_name)))
paints.PAINTED |= {"ashlar", "cast", "plaster", "iron_sheet", "slabs", "masonry"}

BLACK, RUST, MOSS, LIME, EARTH = np.array([0.105, 0.098, 0.090]), np.array([0.330, 0.185, 0.095]), np.array([0.235, 0.255, 0.125]), np.array([0.80, 0.78, 0.72]), np.array([0.40, 0.33, 0.24])


def _lay(rgb, colour, much, dry, team):
    much = (np.clip(much, 0, 1) * dry * (0.62 if team else 1.0))[:, None]
    return rgb * (1 - much) + colour * much


def _stained(kind, at, how, P, rgb, off, wall, up, dry, soft, thin, team):
    lay = lambda rgb, colour, much: _lay(rgb, colour, much, dry, team)
    d = P - at
    if kind in ("water", "rust", "lime", "tar"):
        long, wide = how
        down = -d[:, 1]
        aside = np.hypot(d[:, 0], d[:, 2]) + 0.10 * wide * (noise(P * [1, 0.3, 1], 0.2, 311) - 0.5)
        shape = smooth(-0.05, 0.03, down) * smooth(long, long * 0.15, down) * smooth(wide * 0.62, wide * 0.18, aside) * (0.35 + 0.65 * smooth(0.40, 0.62, noise(P * [1, 0.05, 1], 0.11, 312))) * np.maximum(wall, 0.3)
        rgb = lay(rgb, dict(water=rgb * 0.45, rust=RUST, lime=LIME, tar=BLACK)[kind], dict(water=0.80, rust=0.78, lime=0.60, tar=0.9)[kind] * soft * shape)
    elif kind == "soot":
        r, = how
        rise = np.where(d[:, 1] > 0, d[:, 1] * 0.55, d[:, 1] * 1.6)
        rgb = lay(rgb, BLACK, 0.88 * soft * smooth(1.0, 0.15, np.sqrt(d[:, 0] ** 2 + rise ** 2 + d[:, 2] ** 2) / r + 0.6 * (noise(P, 0.5, 313) - 0.5)))
    elif kind == "off":
        r, = how
        off = np.maximum(off, smooth(1.0, 0.75, np.linalg.norm(d, axis=1) / r + 1.1 * (noise(P, 0.45, 314) - 0.5) + 0.35 * (noise(P, 0.10, 315) - 0.5)))
    elif kind == "tyres":
        to, apart = how
        line = to - at
        long = np.linalg.norm(line)
        t, side = d @ line / long, np.abs(np.cross(np.broadcast_to(line / long, d.shape), d)[:, 1])
        track = np.maximum(smooth(0.24, 0.12, np.abs(side - apart / 2 - 0.10 * np.sin(t * 0.9))), 0.7 * smooth(0.22, 0.10, np.abs(side - apart / 2 + 0.30 + 0.16 * np.sin(t * 0.7 + 1))))
        grip = 0.72 + 0.28 * thin * (np.abs((t / 0.13 + side * 3) % 1 - 0.5) > 0.22)
        rgb = lay(rgb, BLACK * 1.3, 0.62 * soft * track * grip * up * smooth(-0.3, 0.5, t) * smooth(long + 0.3, long - 0.6, t) * smooth(0.28, 0.5, noise(P, 0.8, 316)))
    else:
        r, = how
        spot = smooth(1.0, 0.55, np.linalg.norm(d, axis=1) / r + 0.8 * (noise(P, 0.5 * r + 0.1, 317) - 0.5))
        rgb = lay(rgb, dict(oil=BLACK * 0.75, earth=EARTH, wet=rgb * 0.55, bare=LIME * 0.85)[kind], dict(oil=0.85, earth=0.75, wet=0.8, bare=0.5)[kind] * soft * spot * (up if kind != "earth" else 1))
    return rgb, off


def weather(model, s, rgb, wear, lit, larger, away, team):
    """Everything that happened to it after it was painted. Gives the colour and how far its plaster has gone."""
    P, wall, up = s.P / larger, 1 - np.abs(s.N[1]), np.clip(s.N[1], 0, 1)
    dry = ~lit
    rgb = np.where(dry[:, None] & ~np.broadcast_to(np.asarray(team), dry.shape)[:, None], np.clip(rgb * getattr(model, "gain", 1.0), 0, 1), rgb)    # gain: dirt makes a light wall darker than it was, and this gives it back
    # What is broad and even shows from afar too, so there it is weaker and never thin.
    soft, thin = (0.75, 0.0) if away else (1.0, 1.0)
    full, soft = soft, soft * getattr(model, "clean", 1.0)    # clean: how much of the broad dirt a building takes. What somebody put there with stain() stays

    if team and min(float(s.wide), float(s.high)) > 1.7 * larger:    # no large face in one colour: sheets of 1.6 x 1.2 m, some painted later than others
        a, b = s.a / larger / 1.6, s.b / larger / 1.2
        own = lattice(np.stack([np.floor(a), np.floor(b), a * 0 + round(float(s.wide) * 7)], -1), 93)
        seam = np.maximum(np.abs(a % 1 - 0.5) > 0.487, np.abs(b % 1 - 0.5) > 0.483)
        rgb = np.where(dry[:, None], rgb * (0.86 + 0.20 * own - 0.22 * seam * (0.5 if away else 1.0))[:, None], rgb)
    lay = lambda rgb, colour, much: _lay(rgb, colour, much, dry, team)
    below = smooth(3.4, 0.0, s.high - s.b)
    # Rain: grey curtains below each upper edge, with thin dark runs in them.
    curtain = smooth(0.46, 0.74, noise(P * [1, 0.05, 1], 0.9, 301)) * (0.3 + 0.7 * below) * wall
    runs = smooth(0.58, 0.70, noise(P * [1, 0.03, 1], 0.17, 302)) * smooth(0.40, 0.62, noise(P * [1, 0.25, 1], 1.3, 303)) * (0.15 + 0.85 * below) * wall * thin
    rgb = lay(rgb, rgb * 0.60 + BLACK * 0.2, 0.42 * soft * curtain + (0.15 + 0.35 * getattr(model, "clean", 1.0)) * runs)
    # The foot of a wall: what the rain throws up, then damp, then green.
    ground = model.foot if getattr(model, "foot", None) is not None else 0.6
    high = P[:, 1] - ground + 0.55 * (noise(P * [1, 0.6, 1], 0.55, 304) - 0.5)
    splash = smooth(1.05, 0.05, high) * wall
    rgb = lay(rgb, EARTH * 0.92, 0.42 * soft * splash)
    rgb = lay(rgb, rgb * 0.62, 0.55 * soft * smooth(0.45, 0.05, high) * wall)
    north = smooth(-0.15, -0.75, s.N[2])
    corner = smooth(0.25, 0.80, s.deep)
    lumps = noise(P, 0.42, 305) * 0.6 + noise(P, 0.11, 306) * 0.4
    moss = smooth(0.47, 0.60, lumps + 0.17 * corner + 0.10 * north - 0.05) * np.maximum(north * (smooth(2.6, 0.2, high) * 0.8 + 0.2 * smooth(0.6, 0.0, s.high - s.b)) * wall, corner * up * 0.9)
    rgb = lay(rgb, MOSS, 0.62 * soft * moss)
    # What looks up: rings where puddles dried, dust in corners, a path where people go.
    pool = noise(P, 1.9, 307)
    rgb = lay(rgb, rgb * 0.72, up * soft * (0.42 * smooth(0.55, 0.64, pool) + 0.35 * thin * smooth(0.020, 0.0, np.abs(pool - 0.55))))
    rgb = lay(rgb, BLACK * 1.4, 0.42 * soft * corner * (0.5 + 0.5 * lumps))
    if getattr(model, "sea", False):    # weed as high as the water comes, and a white line of salt above it
        line = P[:, 1] - 1.0 + 0.5 * (noise(P * [1, 0.4, 1], 0.7, 308) - 0.5)
        rgb = lay(rgb, np.array([0.115, 0.145, 0.085]), 0.85 * soft * smooth(0.10, -0.25, line) * wall)
        rgb = lay(rgb, LIME, 0.50 * soft * smooth(0.0, 0.12, line) * smooth(0.5, 0.15, line) * wall)
    off = np.zeros(len(P))
    low, high_ = P.min(0), P.max(0)
    for kind, at, *how in model.stains or ():
        # Only where it reaches: a building has hundreds of pieces and dozens of stains.
        reach = how[0] + how[1] if kind in ("water", "rust", "lime", "tar") else 2.4 * how[0] if kind != "tyres" else np.linalg.norm(how[0] - at) + how[1] + 1
        if np.linalg.norm(np.maximum(np.maximum(low - at, at - high_), 0)) > reach: continue
        near = np.flatnonzero(np.linalg.norm(P - at, axis=1) < reach)
        if len(near) == 0: continue
        rgb[near], off[near] = _stained(kind, at, how, P[near], rgb[near], off[near], wall[near], up[near], dry[near], full * (0.55 + 0.45 * getattr(model, "clean", 1.0) if kind == "water" else 1), thin, team)
    # Broken edges show what is inside.
    chips = smooth(0.30, 0.70, s.rim) * smooth(0.56, 0.66, noise(P, 0.16, 318)) * thin
    rgb = lay(rgb, rgb * 0.55 + np.array([0.30, 0.285, 0.26]), 0.55 * chips)
    return rgb, off
