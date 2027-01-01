"""Trees with a crown of heaps: broad ones of every climate. What makes a kind is a table of numbers."""
import numpy as np

from shape import UP, Plant, unit

# How many sprays are left at each level, as a share of the first, and how much larger they are then.
LEFT, LARGER = (1, 0.80, 0.25), (1, 1.12, 2.15)


class Heap:
    def __init__(self, middle, radii):
        self.middle, self.radii = np.asarray(middle, float), np.asarray(radii, float)

    def depth(self, p):
        """Below 1 inside, above 1 outside."""
        return np.linalg.norm((p - self.middle) / self.radii, axis=-1)


def heaps(dice, count, radius, base, tall, flat, size=(0.40, 0.54), top=0.58, spread=0.66, ragged=0.3):
    """Puts heaps of leaves on a dome: a large one in the middle and the others around it."""
    found = [Heap([0, base + tall, 0], [radius * top, radius * top * flat, radius * top])]
    for n in range(1, count):
        turn, far = n * 2.39996 + dice.uniform(-ragged, ragged), radius * spread * np.sqrt((n + 0.35) / count) * dice.uniform(0.9, 1.12)
        r = radius * dice.uniform(*size)
        high = base + tall * (1 - 0.80 * (far / radius) ** 1.6) + dice.uniform(-1, 1) * ragged * 1.4
        found.append(Heap([np.cos(turn) * far, high, np.sin(turn) * far], [r, r * flat * dice.uniform(0.9, 1.1), r]))
    return found


def crown(plant, level, all_, tile, count, size, outline="broad", hull=0.76, hull_tile=None, droop=0.35, luck=(0, 1), core=True, bend=0.25, light=0.55, sway=1.0, gaps=0.14):
    """Leaves on heaps. The same luck for every level, so that they show the same tree."""
    dice = np.random.default_rng(plant.dice.integers(1 << 30))
    middle = np.mean([h.middle for h in all_], 0)
    low, high = min(h.middle[1] - h.radii[1] for h in all_), max(h.middle[1] + h.radii[1] for h in all_)
    wide = max(np.hypot(*(h.middle - middle)[[0, 2]]) + h.radii[0] for h in all_)

    def lit(p):
        """The crown takes the light as one body, and each heap as a smaller one."""
        return unit((p - middle + [0, 0.30 * (high - low), 0]) / [wide, high - low, wide])

    def sky(p, own, out):
        """Dark between the heaps and below."""
        shade = np.ones(len(p))
        for h in all_:
            if h is not own:
                shade *= np.clip((h.depth(p + out * 0.35) - 0.72) / 0.62, 0.45, 1)
        up = np.clip((p[:, 1] - low) / (high - low), 0, 1)
        return np.clip(shade * (0.50 + 0.50 * up ** 0.8) * (0.85 + 0.15 * out[:, 1]), 0.12, 1)

    if core and level > 0:
        def reach(way):
            """How far the outermost heap goes, seen from the middle."""
            far = np.full(len(way), 0.3 * wide)
            for h in all_:
                d, o = way / h.radii, (middle - h.middle) / h.radii
                a, b, c = (d * d).sum(1), 2 * (d @ o), o @ o - 1
                root = b * b - 4 * a * c
                far = np.where(root > 0, np.maximum(far, (-b + np.sqrt(np.maximum(root, 0))) / 2 / a), far)
            return far * (0.95 if level == 2 else 0.80)

        def near(p):
            """The heap whose skin this is."""
            return min(all_, key=lambda h: h.depth(p))
        plant.skin(middle, reach, tile if hull_tile is None else hull_tile, lambda p: np.array([(0.80 if level == 2 else 0.36) * sky(q[None], near(q), unit(q - near(q).middle)[None])[0] for q in p]),
                   lambda p: np.array([unit(0.65 * unit((q - near(q).middle) / near(q).radii) + light * lit(q)) for q in p]))
    elif core:
        for h in all_:
            times = 1 if level == 0 else 0
            plant.blob(h.middle, h.radii * (hull - 0.10) * (1 if times else 1.10), times, tile if hull_tile is None else hull_tile, lambda p, h=h: 0.22 * sky(p, h, unit(p - h.middle)), luck=0.15 + 0.25 * dice.random(),
                       soft=lambda p, h=h: unit(0.65 * unit((p - h.middle) / h.radii) + light * lit(p)))
    # Even points all over each heap, larger heaps get more of them.
    area = np.array([h.radii[0] * h.radii[2] + 2 * h.radii[0] * h.radii[1] for h in all_])
    feet = []
    for h, share in zip(all_, area / area.sum()):
        n = max(3, int(count * 1.45 * share))
        i = np.arange(n) + dice.uniform(0.2, 0.8, n)
        y = 1 - 1.62 * i / n  # nobody sees the leaves from below
        turn = i * 2.39996 + dice.uniform(0, 6)
        r = np.sqrt(np.clip(1 - y * y, 0, 1))
        out = np.stack([np.cos(turn) * r, y, np.sin(turn) * r], 1)
        p = h.middle + out * h.radii * dice.uniform(0.86, 0.99, (n, 1))
        normal = unit(out / h.radii)
        free = np.ones(n, bool)
        for other in all_:
            if other is not h:
                free &= other.depth(p) > 0.86
        dark = sky(p, h, normal)
        feet += [(p[k], normal[k], dark[k]) for k in range(n) if free[k]]
    # A crown has gaps: where no bough grows one looks in, and sees wood and the dark inside. The same gaps at every level.
    if gaps and len(feet) > 40:
        way = dice.normal(0, 2.6, (3, 3))
        open_ = np.array([np.sin(unit(p - middle) @ way + [0.3, 1.7, 4.1]).sum() for p, _, _ in feet])
        feet = [f for f, o in zip(feet, open_) if o < np.quantile(open_, 1 - gaps)]
    order, luck_ = dice.permutation(len(feet)), dice.uniform(*luck, len(feet))
    turns, lengths, tilts = dice.uniform(-.8, .8, len(feet)), dice.uniform(0.82, 1.22, len(feet)), dice.uniform(-.25, .35, (len(feet), 3))
    for rank, k in enumerate(order):
        part = rank / len(feet)
        if part >= LEFT[level]:
            continue
        grow = LARGER[level]
        if level == 2 or level + 1 >= len(LEFT):
            w = 1.0
        else:
            w = LARGER[level + 1] / LARGER[level] if part < LEFT[level + 1] else 0.0
        p, normal, dark = feet[k]
        # It points down the heap and stands out from it, like tiles on a roof.
        down = unit(-UP + normal * (normal @ UP) + tilts[k] * 0.5 + [1e-3, 0, 0])
        side = np.cross(normal, down)
        way = unit(down * np.cos(turns[k]) + side * np.sin(turns[k]) + normal * (0.55 - droop))
        long_ = size * lengths[k] * grow
        foot = p - way * long_ * 0.42 + normal * 0.05 * size
        face = unit(normal + 0.55 * tilts[k])
        plant.spray(foot, foot + way * long_, face, long_ * 0.95, tile, unit(0.75 * normal + light * lit(p) + 0.05 * tilts[k]), min(1, dark * 1.12), level, luck_[k], w, outline, bend, sway)


def trunk(plant, level, tile, radius, tops, base, lean=0.0, flare=1.7, sides=(9, 5, 3), fork=0.55, crooked=0.12):
    """A stem that parts into boughs, one for each heap that hangs lower than the middle one."""
    dice = np.random.default_rng(plant.dice.integers(1 << 30))
    top = np.asarray(tops[0], float)
    ground = np.array([-0.4 * lean, -0.6, 0])
    t = np.array([0, .10, .30, .62, 1.0]) if level < 2 else np.array([0, 1.0])
    path = ground + (top - ground) * t[:, None]
    wild = dice.normal(0, crooked, (len(t), 3)) * [1, 0, 1]
    if level < 2:
        path[2:4] += wild[2:4] * base * 0.3
    thick = radius * np.interp(t, [0, .10, .30, 1], [flare, 1.12, 0.94, 0.42])
    plant.tube(path, thick, sides[level], tile, sky=np.linspace(0.62, 0.42, len(t)), rough=0.10 if level == 0 else 0, repeat=0.35)
    if level < 2:
        for h in tops[1:] if level == 0 else tops[1:4]:
            at = fork + dice.uniform(-.1, .1)
            start = np.array([np.interp(at, t, path[:, i]) for i in range(3)])
            half = start + (np.asarray(h) - start) * 0.5 + [0, -0.10 * base, 0]
            plant.tube([start, half, h], [radius * 0.58, radius * 0.40, radius * 0.16], 6 if level == 0 else 3, tile, sky=0.40, repeat=0.35)


def bush(seed, level, tile, bark, radius, high, flat, count, sprays, size, outline="small", **more):
    """Heaps that sit on the ground."""
    plant = Plant(seed)
    shape = {k: more.pop(k) for k in ("spread", "top", "ragged") if k in more}
    all_ = heaps(plant.dice, count, radius, high * 0.18, high * 0.42, flat, **{"top": 0.55, "spread": 0.70, **shape})
    for h in all_:
        h.radii[1] = min(h.radii[1], high * 0.5)
    crown(plant, level, all_, tile, sprays, size, outline, **more)
    return plant


def column(seed, level, tile, bark, radius, base, high, count, sprays, size, stem, outline="small", **more):
    """A slim crown, heap over heap: poplars and cypresses."""
    plant = Plant(seed)
    dice = plant.dice
    all_ = []
    for n in range(count):
        t = (n + 0.5) / count
        r = radius * (0.55 + 0.75 * np.sin(np.pi * min(1, t * 0.86 + 0.16)) ** 0.8) * dice.uniform(0.92, 1.08)
        a = n * 2.4
        all_.append(Heap([np.cos(a) * radius * 0.18, base + (high - base) * t, np.sin(a) * radius * 0.18], [r, (high - base) / count * 0.92, r]))
    trunk(plant, level, bark, stem, [all_[-1].middle], base, crooked=0.02)
    crown(plant, level, all_, tile, sprays, size, outline, **more)
    return plant


def tree(seed, level, tile, bark, radius, base, tall, flat, count, sprays, size, stem, lean=(0, 0), outline="broad", roots=None, **more):
    plant = Plant(seed)
    shape = {k: more.pop(k) for k in ("spread", "top", "ragged") if k in more}
    if "heap" in more:
        shape["size"] = more.pop("heap")
    all_ = heaps(plant.dice, count, radius, base, tall, flat, **shape)
    for h in all_:
        h.middle[[0, 2]] += np.array(lean) * h.middle[1]
    if roots:
        roots(plant, level)
    trunk(plant, level, bark, stem, [h.middle for h in all_], base, crooked=more.pop("crooked", 0.12), fork=more.pop("fork", 0.55))
    crown(plant, level, all_, tile, sprays, size, outline, **more)
    return plant
