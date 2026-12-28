"""What is no broad tree and no palm: conifers, mangroves on their roots, bamboo, reeds, grass, dead wood and what the sea throws ashore."""
import numpy as np

from palms import frond
from shape import UP, Plant, unit


def conifer(seed, level, tile, bark, high, wide, tiers, boughs, size, start=0.12, hang=0.45, ragged=0.12, stem=0.24, snowy=0.0, outline="needle", point=1.0, core=0.78, gaps=0.0, teeth=6):
    """A cone of boughs, tier over tier. Inside is a dark cone, so nobody looks through it."""
    plant = Plant(seed)
    dice = np.random.default_rng(seed + 7)
    bow = dice.normal(0, 0.012 * high, 2)
    axis = lambda t: np.array([bow[0] * np.sin(t * 2.4), t * high, bow[1] * np.sin(t * 2.0)])
    reach = lambda t: wide * np.clip((1 - (t - start) / (1.02 - start)), 0, 1) ** point
    plant.tube([axis(0) - [0, .5, 0], axis(start + .1), axis(1.0)] if level < 2 else [axis(0) - [0, .5, 0], axis(start + .15)], np.array([stem * 1.3, stem, .03] if level < 2 else [stem * 1.2, stem]), (7, 4, 3)[level], bark, sky=[.6, .4, .6] if level < 2 else [.6, .4], repeat=.4)
    # The dark inside: some stars above each other.
    rings, sides = (6, 8) if level == 0 else (5, 7) if level == 1 else (7, 10)
    fat = core if level < 2 else 1.02
    place, normal, uv, colour, faces = [], [], [], [], []
    for n in range(rings):
        t0 = start + (0.97 - start) * n / rings
        t1 = min(1.0, t0 + (1.0 - start) / rings * (1.75 if n < rings - 1 else 1.3))
        r = reach(t0) * fat * (1 + dice.uniform(-.07, .07))
        a = np.arange(sides) / sides * 2 * np.pi + n * 0.7
        jag = r * (1 + (0.24 if level == 2 else 0.08) * np.where(np.arange(sides) % 2, 1, -1) + dice.uniform(-.06, .06, sides))
        k = len(place)
        top = axis(t1)
        place.append(top); normal.append(UP); uv.append((tile + .5, .94)); colour.append(((0.30 if level < 2 else 0.42) + 0.40 * t1, .5, .35 * t1, 1))
        for i in range(sides):
            out = np.array([np.cos(a[i]), 0, np.sin(a[i])])
            place.append(axis(t0) + out * jag[i] - UP * hang * r * 0.35)
            normal.append(unit(out + 0.55 * UP))
            uv.append((tile + .5 + .46 * np.cos(i * 1.3), .06))
            colour.append(((0.34 if level < 2 else 0.92) * (0.62 + 0.38 * t0), .5, .4, 1))
            faces.append((k, k + 1 + (i + 1) % sides, k + 1 + i))
    plant.add(np.array(place), np.array(normal), np.array(uv), np.array(colour), [0, 0, 0, 1], faces)
    if level == 2:
        return plant
    # The boughs. At the second level fewer and broader ones, and all of them go into the cones of the third.
    count = tiers if level == 0 else max(6, int(tiers * 0.75))
    for n in range(count):
        t = start + (0.985 - start) * (n / count) ** 0.92
        around = max(3, int(round(boughs * (0.35 + 0.65 * (1 - n / count)) * (1 if level == 0 else 0.85))))
        long_ = reach(t) * 1.12 + 0.10 * size
        for i in range(around):
            if gaps and dice.random() < gaps:
                continue
            turn = (i + 0.5 * (n % 2)) / around * 2 * np.pi + dice.uniform(-.25, .25)
            out = np.array([np.cos(turn), 0, np.sin(turn)])
            mine = long_ * (1 + dice.uniform(-ragged, ragged) * 1.6)
            slope = -hang * (1.15 - 0.9 * t) + dice.uniform(-.12, .12) + (0.9 if n == count - 1 else 0)
            sky, luck = 0.62 + 0.36 * t + 0.04 * dice.random(), dice.random()
            if level == 0:
                # A bough is a comb of twigs that hangs over at its tip.
                frond(plant, 0, axis(t) + out * mine * 0.06, turn, slope + 0.30, mine, max(mine * 0.62, size * 0.55), 0.55, tile, sky, luck, 1.0, teeth, lift=0.30, sway=0.45, tip=0.0, belly=0.36, light=0.45)
            else:
                way = unit(out + UP * slope)
                foot = axis(t) + out * mine * 0.10
                plant.spray(foot, foot + way * mine, unit(UP - way * (way @ UP)), max(mine * 0.72, size * 0.5), tile, unit(0.62 * out + 0.72 * UP), sky, 1, luck, 1.0, outline, bend=0.18, sway=0.45)
    return plant


def stilts(plant, level, bark, base, reach, count, thick):
    """Roots like bows that hold a mangrove over the mud, and air roots around it."""
    dice = np.random.default_rng(77)
    count = (count, max(4, count // 2), 3)[level]
    for n in range(count):
        a = n / count * 2 * np.pi + dice.uniform(-.25, .25)
        out, r = np.array([np.cos(a), 0, np.sin(a)]), reach * dice.uniform(0.70, 1.15)
        high = base * dice.uniform(0.62, 0.98)
        t = np.linspace(0, 1, (6, 3, 2)[level])
        path = np.stack([out * r * k + UP * (high * (1 - k ** 2.4) - 0.6 * k) for k in t])
        plant.tube(path, thick * (1 - 0.35 * t), (5, 3, 3)[level], bark, sky=0.62, repeat=0.5)
        if level == 0 and n % 2 == 0:
            low = path[2]
            side = np.array([-out[2], 0, out[0]]) * dice.choice([-1, 1])
            plant.tube([low, low + side * r * 0.3 + out * r * .15 - UP * high * .3, low + side * r * 0.45 + out * r * .2 - UP * (low[1] + .5)], [thick * .7, thick * .6, thick * .4], 4, bark, sky=0.6, repeat=.5)
    if level == 0:
        for n in range(14):
            a, r = dice.uniform(0, 6.28), reach * dice.uniform(1.0, 1.9)
            p = np.array([np.cos(a) * r, -0.2, np.sin(a) * r])
            plant.tube([p, p + UP * dice.uniform(.35, .75)], [thick * .30, thick * .08], 3, bark, sky=.7)


def bamboo(seed, level, tile, cane, high, culms, spread, sprays, size):
    """Canes that rise together and hang over at the top, with feathers of leaves."""
    plant = Plant(seed)
    dice = np.random.default_rng(seed + 3)
    count = (culms, max(6, int(culms * 0.7)), max(4, int(culms * 0.6)))[level]
    for n in range(count):
        a, old = n * 2.39996 + dice.uniform(-.3, .3), np.sqrt((n + .4) / count)
        out = np.array([np.cos(a), 0, np.sin(a)])
        tall, over = high * dice.uniform(0.78, 1.08), high * (0.10 + 0.34 * old) * dice.uniform(.8, 1.2)
        t = np.linspace(0, 1, (7, 4, 3)[level])
        path = np.stack([out * (spread * old + over * k ** 2.6) + UP * (-0.3 + tall * (k - 0.22 * k ** 4 * old)) for k in t])
        if level < 2:
            plant.tube(path, 0.11 * (1 - 0.75 * t), (5, 3, 3)[level], cane, sky=.45 + .45 * t, sway=.5, repeat=.9)
        here = (sprays, max(3, int(sprays * 0.6)), 7)[level]
        for k in range(here):
            f = 0.34 + 0.66 * (k + dice.random()) / here
            at = np.array([np.interp(f, t, path[:, i]) for i in range(3)])
            b = a + dice.uniform(-1.9, 1.9)
            way = unit(np.array([np.cos(b), 0, np.sin(b)]) + UP * dice.uniform(-.55, .25) + out * 0.5 * f)
            long_ = size * dice.uniform(.8, 1.2) * (1, 1.3, 1.7)[level]
            normal = unit(way * .5 + UP + out * .4)
            plant.spray(at, at + way * long_, unit(UP - way * way[1] + dice.normal(0, .2, 3)), long_ * .75, tile, normal, .42 + .56 * f, level, dice.random(), 1.0, "long", bend=.4, sway=1.0)
    return plant


def blades(seed, level, tile, count, high, spread, wide, lean=0.45, plume=None, plumes=0, sky=(0.45, 1.0), steps=(3, 2, 1), curl=1.8):
    """Grass and reeds: blades out of the ground, each one a thin strip that ends in a point."""
    plant = Plant(seed)
    dice = np.random.default_rng(seed + 5)
    share = (1, .52, .24)[level]
    luck, spots = dice.random((count, 6)), []
    for n in range(count):
        if n >= count * share:
            break
        r = luck[n]
        a, b = n * 2.39996, r[0] * 6.28
        foot = np.array([np.cos(a), 0, np.sin(a)]) * spread * np.sqrt((n + .5) / count / share)
        out = unit(np.array([np.cos(b), 0, np.sin(b)]) * .7 + foot / max(spread, .01) + 1e-3)
        tall, side = high * (.60 + .50 * r[1]), unit(np.cross(out, UP))
        broad = wide * (.7 + .6 * r[2]) * (1, 1.6, 2.7)[level]
        t = np.linspace(0, 1, steps[level] + 1)
        bow = lean * (.4 + 1.2 * r[3])
        line = np.stack([foot - UP * .1 + out * tall * bow * k ** curl + UP * tall * (k - .30 * bow * k ** 3) for k in t])
        place, normal, uv, colour, faces = [], [], [], [], []
        for k in range(len(t) - 1):
            w = broad * (1 - .55 * t[k] ** 2) * .5
            for s in (-1, 1):
                place.append(line[k] + side * s * w); normal.append(UP + out * .35 + side * s * .3)
                uv.append((tile + .5 + s * .30 + .15 * (r[4] - .5), 1 - .97 * t[k])); colour.append((sky[0] + (sky[1] - sky[0]) * t[k], r[4], t[k], 1))
        place.append(line[-1]); normal.append(UP + out * .4); uv.append((tile + .5, .03)); colour.append((sky[1], r[4], 1, 1))
        for k in range(len(t) - 2):
            i = 2 * k
            faces += [(i, i + 1, i + 3), (i, i + 3, i + 2)]
        faces.append((len(place) - 3, len(place) - 2, len(place) - 1))
        w_ = 1.0 if level == 2 else (1.0 if n < count * (.52, .24)[level] else 0.0)
        plant.add(place, np.array(normal), np.array(uv), np.array(colour), [*foot, w_], faces)
        spots.append((line[-1], out, r[5]))
    if plume is not None:
        for tip, out, r in spots[:(plumes, max(2, plumes // 2), 2)[level]]:
            way, long_ = unit(UP + out * .6), high * .30 * (.8 + .5 * r) * (1, 1.2, 1.7)[level]
            plant.spray(tip - way * long_ * .3, tip + way * long_ * .7, unit(out - way * (out @ way)), long_ * .42, plume, unit(UP + out * .4), .95, max(1, level), r, 1.0, "long", bend=.3)
    return plant


def dead(seed, level, bark, high, thick, boughs, lean=0.1, broken=True):
    """A tree without a leaf, bleached by salt and sun."""
    plant = Plant(seed)
    dice = np.random.default_rng(seed)
    t = np.linspace(0, 1, (7, 4, 2)[level])
    wild = np.cumsum(dice.normal(0, .035 * high, (7, 3)) * [1, 0, 1], 0)[np.linspace(0, 6, len(t)).astype(int)]
    path = np.stack([lean * high * t, -.5 + (high + .5) * t, 0 * t], 1) + wild
    plant.tube(path, thick * np.interp(t, [0, .08, 1], [1.7, 1.05, .30 if broken else .1]), (8, 5, 3)[level], bark, sky=.85, rough=.12 if level == 0 else 0, repeat=.35)
    for n in range((boughs, boughs, max(2, boughs // 2))[level]):
        f, a = .35 + .6 * n / boughs, n * 2.4 + dice.uniform(-.4, .4)
        at = np.array([np.interp(f, t, path[:, i]) for i in range(3)])
        out, long_ = np.array([np.cos(a), 0, np.sin(a)]), high * dice.uniform(.22, .42) * (1.15 - .6 * f)
        one, two = at + out * long_ * .55 + UP * long_ * .30, at + out * long_ + UP * long_ * dice.uniform(.35, .95)
        plant.tube([at, one, two] if level < 2 else [at, two], np.array([.42, .28, .08] if level < 2 else [.42, .1]) * thick, (5, 3, 3)[level], bark, sky=.85, repeat=.4)
        if level == 0:
            for s in (-1, 1):
                side = np.array([-out[2], 0, out[0]]) * s
                p = at + (one - at) * (.75 + .1 * s)
                plant.tube([p, p + (out + side * 1.1 + UP * .7) * long_ * .32], [.18 * thick, .04 * thick], 3, bark, sky=.85)
    return plant


def drift(seed, level, bark, long_, thick):
    """A trunk that the sea has thrown ashore, with the stump of its root."""
    plant = Plant(seed)
    dice = np.random.default_rng(seed)
    t = np.linspace(-.5, .5, (6, 4, 2)[level])
    path = np.stack([t * long_, thick * .45 + .10 * thick * np.sin(t * 5), .06 * long_ * np.sin(t * 4 + 1)], 1)
    plant.tube(path, thick * np.interp(t, [-.5, -.40, .5], [1.35, .95, .50]), (7, 5, 3)[level], bark, sky=.9, rough=.10, repeat=.4)
    for n in range((6, 3, 0)[level]):
        a = n * 1.05 + dice.uniform(-.2, .2)
        plant.tube([path[0], path[0] + np.array([-.55 * thick * 2, np.sin(a) * thick * 1.9 + .1, np.cos(a) * thick * 1.9])], [thick * .40, thick * .10], 4 if level == 0 else 3, bark, sky=.85)
    if level < 2:
        p = path[len(t) // 2]
        plant.tube([p, p + np.array([.3, .8, .5]) * long_ * .16], [thick * .35, thick * .12], 4, bark, sky=.9)
    return plant


def flowers(seed, level, green, petals, colour, count=5, high=0.50, spread=0.42):
    """Stalks with a head of petals. colour: which of the four in the tile."""
    plant = Plant(seed)
    dice = np.random.default_rng(seed)
    for n in range(count if level < 2 else 2):
        a, r = n * 2.4, spread * np.sqrt((n + .5) / count)
        foot, lean = np.array([np.cos(a) * r, 0, np.sin(a) * r]), dice.normal(0, .12, 2)
        top = foot + [lean[0], high * dice.uniform(.7, 1.1), lean[1]]
        plant.add([foot - [.03, 0, 0], foot + [.03, 0, 0], top], [UP] * 3, [(green + .4, .9), (green + .6, .9), (green + .5, .1)], [(.5, .5, 0, 1), (.5, .5, 0, 1), (1, .5, 1, 1)], [*foot, 1], [(0, 1, 2)])
        s = .13 * dice.uniform(.8, 1.2)
        turn = dice.uniform(0, 6)
        ring = [top + s * np.array([np.cos(turn + k * 1.5708), .15, np.sin(turn + k * 1.5708)]) for k in range(4)]
        plant.add(ring, [UP] * 4, [(petals + (colour + .5) / 4 + .04 * (k % 2), .2 + .3 * (k > 1)) for k in range(4)], [(1, dice.random(), 1, 1)] * 4, [*foot, 1], [(0, 1, 2), (0, 2, 3)])
    return plant


def weed(seed, level, tile, count, long_):
    """Seaweed as the sea leaves it: flat ribbons in a heap."""
    plant = Plant(seed)
    dice = np.random.default_rng(seed)
    for n in range((count, count // 2, max(3, count // 4))[level]):
        a, b, r = dice.uniform(0, 6.28), dice.uniform(-.6, .6), dice.uniform(0, long_ * .35)
        foot = np.array([np.cos(n * 2.4) * r * 1.6, .05 + .02 * (n % 4), np.sin(n * 2.4) * r])
        way = np.array([np.cos(a), 0, np.sin(a)])
        turn = np.array([np.cos(a + b), 0, np.sin(a + b)])
        l, w = long_ * dice.uniform(.6, 1.1), .10 * (1, 1.5, 2.4)[level] * dice.uniform(.8, 1.4)
        side = np.array([-way[2], 0, way[0]]) * w
        mid, end = foot + way * l * .5 + UP * .07, foot + way * l * .5 + turn * l * .5 - UP * .03
        plant.add([foot - side, foot + side, mid - side, mid + side, end], [UP] * 5, [(tile + .3, .9), (tile + .7, .9), (tile + .3, .5), (tile + .7, .5), (tile + .5, .1)], [(.8 + .2 * dice.random(), .5, 0, 0)] * 5, [0, 0, 0, 1], [(0, 1, 3), (0, 3, 2), (2, 3, 4)])
    return plant
