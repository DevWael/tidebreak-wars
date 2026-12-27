"""The toolbox for natural land: noise, shores, channels, creeks, dunes, dykes and fields.

Everything works on one grid with a point for each metre, over the map and 320 m of land and sea around it. Heights are
in metres above the line of the Ebb. x goes east, z goes south, and (WEST, NORTH) is the north-west corner of the map.
"""
import math

import numba as nb
import numpy as np
from scipy import ndimage as nd
from scipy.spatial import cKDTree

BEYOND = 320            # metres of world outside the map
FLOOD = 3.0             # height of the Flood
SAFE = 1.8              # from here up tanks are safe at every tide
SAIL = -1.1             # from here down ships are safe at every tide
WEST, NORTH = 0, 0      # the north-west corner of the map. A map that has grown on all sides keeps the numbers of its old land this way
GRID = 1                # metres between two points: 2 makes a quick sketch, the real map is always drawn with 1


class World:
    """The grid. Fields of it are arrays [z, x]."""

    def __init__(self, wide, high, facing=False):
        """facing: the sides are like left and right hand, with the sea along one edge for both. Otherwise the map is turned half around."""
        self.wide, self.high, self.facing = wide, high, facing
        self.shape = ((high + 2 * BEYOND) // GRID, (wide + 2 * BEYOND) // GRID)
        z, x = np.mgrid[0:self.shape[0], 0:self.shape[1]].astype(np.float32) * GRID
        self.x, self.z = x - BEYOND + WEST, z - BEYOND + NORTH
        self.outside = np.maximum(np.maximum(WEST - self.x, self.x - WEST - wide), np.maximum(NORTH - self.z, self.z - NORTH - high))

    def turn(self, points):
        """The same points as the other side sees them."""
        return [(self.wide - p[0], p[1] if self.facing else self.high - p[1], *p[2:]) for p in points]


# ---- Numbers ----

def step(a, b, x):
    """0 below a, 1 above b, smooth in between. Also works with a > b."""
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    return a + (b - a) * t


def smooth_max(a, b, k):
    h = np.clip(0.5 + 0.5 * (a - b) / k, 0, 1)
    return mix(b, a, h) + k * h * (1 - h)


def smooth_min(a, b, k):
    return -smooth_max(-a, -b, k)


@nb.njit(cache=True)
def _way(gx, gz, seed):
    """The direction, as a cosine and a sine, that the dice give a corner of the lattice."""
    h = (gx * 374761393 + gz * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    h = ((h ^ (h >> 16)) * 2246822519) & 0xFFFFFFFF
    a = (h ^ (h >> 13)) % 6283 / 1000.0
    return math.cos(a), math.sin(a)


@nb.njit(parallel=True, cache=True)
def _noise(x, z, seed):
    out = np.empty(x.shape, np.float32)
    for r in nb.prange(x.shape[0]):
        lx, lz = -(1 << 40), 0                      # neighbours lie mostly between the same four corners
        c0 = s0 = c1 = s1 = c2 = s2 = c3 = s3 = 0.0
        for c in range(x.shape[1]):
            px, pz = x[r, c], z[r, c]
            cx, cz = math.floor(px), math.floor(pz)
            fx, fz = px - cx, pz - cz
            sx, sz = fx * fx * fx * (fx * (fx * 6 - 15) + 10), fz * fz * fz * (fz * (fz * 6 - 15) + 10)
            if int(cx) != lx or int(cz) != lz:
                lx, lz = int(cx), int(cz)
                (c0, s0), (c1, s1), (c2, s2), (c3, s3) = _way(lx, lz, seed), _way(lx + 1, lz, seed), _way(lx, lz + 1, seed), _way(lx + 1, lz + 1, seed)
            v0, v1, v2, v3 = c0 * fx + s0 * fz, c1 * (fx - 1) + s1 * fz, c2 * fx + s2 * (fz - 1), c3 * (fx - 1) + s3 * (fz - 1)
            out[r, c] = 1.5 * ((v0 * (1 - sx) + v1 * sx) * (1 - sz) + (v2 * (1 - sx) + v3 * sx) * sz)
    return out


def noise(x, z, size, seed, octaves=1, rough=0.5, stretch=1.0, turn=0.0):
    """Smooth hills from about -1 to 1. stretch > 1 draws them out along the direction turn (in degrees from east)."""
    if turn or stretch != 1:
        c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
        x, z = (x * c + z * s) / stretch, z * c - x * s
    total, part, sum_ = 0, 1.0, 0.0
    for o in range(octaves):
        total = total + part * _noise((x / size + 13.7 * o).astype(np.float32), (z / size - 7.3 * o).astype(np.float32), seed + 101 * o)
        sum_ += part
        part *= rough
        size /= 2.03
    return total / sum_ ** 0.7


def ridges(x, z, size, seed, **more):
    """Sharp crests with round valleys, 0 to 1."""
    return 1 - np.abs(np.clip(noise(x, z, size, seed, **more) * 1.4, -1, 1))


def bend(world, seed, *steps):
    """Coordinates pushed about by noise, so that a line drawn by hand gets the bays and spits of a real shore."""
    x, z = world.x, world.z
    for n, (size, far) in enumerate(steps):
        x, z = x + far * noise(world.x, world.z, size, seed + 2 * n), z + far * noise(world.x, world.z, size, seed + 2 * n + 1)
    return x, z


# ---- Lines and areas ----

def curve(points, gap=3.0):
    """A soft line through the points (Catmull-Rom). Values after x and z (such as widths) are carried along."""
    p = np.array(points, float)
    p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        n = max(2, int(np.hypot(*(c - b)[:2]) / gap))
        t = np.linspace(0, 1, n, endpoint=False)[:, None]
        out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return np.vstack([*out, p[-2:-1]])


@nb.njit(parallel=True, cache=True)
def _nearest(x, z, line, most):
    """Distance to a line, on which side (left of the way is below 0), and where along it. The grid is cut into tiles, and each looks only at the pieces of the line that can be nearest there."""
    high, wide, tile = x.shape[0], x.shape[1], 16
    far = np.empty(x.shape, np.float32)
    at = np.empty(x.shape, np.float32)
    side = np.empty(x.shape, np.float32)
    count = len(line) - 1
    for part in nb.prange((high + tile - 1) // tile):
        off, near = np.empty(count), np.empty(count, np.int64)
        r0, r1 = part * tile, min(high, part * tile + tile)
        for c0 in range(0, wide, tile):
            c1 = min(wide, c0 + tile)
            mx, mz, reach = float(x[(r0 + r1) // 2, (c0 + c1) // 2]), float(z[(r0 + r1) // 2, (c0 + c1) // 2]), 0.0
            for r in range(r0, r1):
                for c in range(c0, c1):
                    reach = max(reach, (x[r, c] - mx) ** 2 + (z[r, c] - mz) ** 2)
            first = 1e18
            for n in range(count):
                ax, az = line[n, 0], line[n, 1]
                bx, bz = line[n + 1, 0] - ax, line[n + 1, 1] - az
                t = min(1.0, max(0.0, ((mx - ax) * bx + (mz - az) * bz) / (bx * bx + bz * bz + 1e-9)))
                off[n] = math.sqrt((mx - ax - bx * t) ** 2 + (mz - az - bz * t) ** 2)
                first = min(first, off[n])
            first += 2 * math.sqrt(reach) + 0.01
            some = 0
            for n in range(count):
                if off[n] <= first:
                    near[some] = n
                    some += 1
            for r in range(r0, r1):
                for c in range(c0, c1):
                    best, where, hand = most * most, 0.0, 1.0
                    for k in range(some):
                        n = near[k]
                        ax, az = line[n, 0], line[n, 1]
                        bx, bz = line[n + 1, 0] - ax, line[n + 1, 1] - az
                        px, pz = x[r, c] - ax, z[r, c] - az
                        t = min(1.0, max(0.0, (px * bx + pz * bz) / (bx * bx + bz * bz + 1e-9)))
                        dx, dz = px - bx * t, pz - bz * t
                        d = dx * dx + dz * dz
                        if d < best:
                            best, where, hand = d, n + t, (1.0 if bx * pz - bz * px > 0 else -1.0)
                    far[r, c], at[r, c], side[r, c] = math.sqrt(best), where, hand
    return far, at, side


def near_line(x, z, line, most=4000.0):
    return _nearest(x.astype(np.float32), z.astype(np.float32), np.asarray(line, np.float64)[:, :2].copy(), most)


def along(line, at, column):
    """The value that belongs to each place along a line."""
    line = np.asarray(line)
    return np.interp(at, np.arange(len(line)), line[:, column])


@nb.njit(parallel=True, fastmath=True, cache=True)
def _inside(x, z, line):
    out = np.zeros(x.shape, np.bool_)
    count = len(line)
    for r in nb.prange(x.shape[0]):
        for c in range(x.shape[1]):
            inside, px, pz = False, x[r, c], z[r, c]
            j = count - 1
            for i in range(count):
                if (line[i, 1] > pz) != (line[j, 1] > pz) and px < (line[j, 0] - line[i, 0]) * (pz - line[i, 1]) / (line[j, 1] - line[i, 1]) + line[i, 0]:
                    inside = not inside
                j = i
            out[r, c] = inside
    return out


def area(x, z, points, soft=True):
    """Metres to the edge of an area: above 0 inside, below 0 outside."""
    line = curve([*points, points[0]]) if soft else np.array([*points, points[0]], float)
    far, _, _ = near_line(x, z, line)
    return np.where(_inside(x.astype(np.float32), z.astype(np.float32), line[:, :2].astype(np.float64)), far, -far)


def to_edge(mask):
    """Metres to the edge of a mask that is already on the grid: above 0 inside."""
    return (nd.distance_transform_edt(mask) - nd.distance_transform_edt(~mask)).astype(np.float32) * GRID


def blur(field, reach):
    return nd.gaussian_filter(field, reach / GRID, mode="nearest")


def pads(w, height, places, reach=24.0, both=True):
    """Level ground at places (with both also at the same places for the other side), so that something can be built there."""
    for px, pz in [*places, *(w.turn(places) if both else [])]:
        row, column = int((pz - NORTH + BEYOND) / GRID), int((px - WEST + BEYOND) / GRID)
        far = np.hypot(w.x - px, w.z - pz) + 3 * noise(w.x, w.z, 14, 991)
        near = far < reach
        height = mix(height, float(np.median(height[near])) if near.any() else height[row, column], step(reach + 12, reach, far))
    return height.astype(np.float32)


def shared(w, field, clear, home, level, reach=260, other=None):
    """
    Shifts a field of noise a little on each side, so that around both bases the same area lies above a level. Use it for
    woods and groves: who has more of them around his base wins less often.
    """
    far = [np.hypot(w.x - p[0], w.z - p[1]) for p in (home, other or w.turn([home])[0])]
    here = [np.sort(field[clear & (f < reach) & (w.outside < 0) & (f == np.minimum(*far))])[::-1] for f in far]
    most = [int((v > level).sum()) for v in here]
    want = min(sum(most) // 2, len(here[0]) - 1, len(here[1]) - 1)
    first, second = [level - v[want] for v in here]
    return field + mix(second, first, step(-50, 50, far[1] - far[0]))


def slope(height):
    dz, dx = np.gradient(height, GRID)
    return np.hypot(dx, dz)


def parcels(x, z, size, seed):
    """Fields of old times, each with its own shape: metres to the nearest border, and a number from 0 to 1 for each field."""
    dice = np.random.default_rng(seed)
    gx, gz = np.meshgrid(np.arange(WEST - BEYOND, x.max() + size, size), np.arange(NORTH - BEYOND, z.max() + size, size))
    seeds = np.stack([gx.ravel(), gz.ravel()], 1) + dice.uniform(-0.42, 0.42, (gx.size, 2)) * size
    far, who = cKDTree(seeds).query(np.stack([x.ravel(), z.ravel()], 1), k=2)
    a, b = seeds[who[:, 0]], seeds[who[:, 1]]
    border = (far[:, 1] ** 2 - far[:, 0] ** 2) / (2 * np.maximum(np.hypot(*(a - b).T), 1e-3))
    return border.reshape(x.shape).astype(np.float32), dice.random(len(seeds))[who[:, 0]].reshape(x.shape).astype(np.float32)


# ---- Water that runs ----

@nb.njit(cache=True)
def _drain(cost, open_, start):
    """From every place the easiest way to the water. Gives the order in which they are reached and where each flows."""
    high, wide = cost.shape
    time = np.full(cost.size, np.inf, np.float32)
    to = np.full(cost.size, -1, np.int32)
    order = np.empty(cost.size, np.int32)
    heap = [(np.float32(0), np.int32(0))]
    heap.pop()
    for n in range(cost.size):
        if start.flat[n]:
            time[n] = 0
            heap.append((np.float32(0), np.int32(n)))
    count = 0
    done = np.zeros(cost.size, np.bool_)
    heapq_heapify(heap)
    while heap:
        t, n = heapq_pop(heap)
        if done[n]:
            continue
        done[n] = True
        order[count] = n
        count += 1
        r, c = n // wide, n % wide
        for dr in (-1, 0, 1):
            for dc in (-1, 0, 1):
                if dr == 0 and dc == 0:
                    continue
                rr, cc = r + dr, c + dc
                if rr < 0 or cc < 0 or rr >= high or cc >= wide or not open_[rr, cc]:
                    continue
                m = rr * wide + cc
                far = 1.41421 if dr and dc else 1.0
                new = np.float32(t + far * cost[rr, cc])
                if new < time[m]:
                    time[m] = new
                    to[m] = n
                    heapq_push(heap, (new, np.int32(m)))
    return order[:count], to


from heapq import heapify as heapq_heapify, heappop as heapq_pop, heappush as heapq_push  # noqa: E402  numba knows these


@nb.njit(cache=True)
def _gather(order, to, rain):
    water = rain.copy()
    for k in range(len(order) - 1, -1, -1):
        n = order[k]
        if to[n] >= 0:
            water[to[n]] += water[n]
    return water


def creeks(world, open_, sea, seed, wild=1.6, size=26, stretch=None):
    """
    How much water runs off through each place at Ebb, in square metres of ground behind it. It is a tree: every place
    drains by its easiest way, and ways join. wild says how crooked they are.
    """
    ground = noise(world.x, world.z, size, seed, octaves=4, rough=0.62)
    cost = np.exp(wild * 2.2 * ground).astype(np.float32)
    if stretch is not None:
        cost *= stretch
    order, to = _drain(cost, open_ | sea, sea)
    return _gather(order, to, (open_ & ~sea).astype(np.float32).ravel() * GRID * GRID).reshape(world.shape)


def carve(water, least, wide, deep, power=0.42, most=9.0, soft=0.8):
    """
    Turns running water into channels: how deep each place is cut, from 0 to deep. A creek with `least` behind it is a
    thread, and width grows with the water.
    """
    cut = np.zeros(water.shape, np.float32)
    strength = np.where(water > least, (water / least) ** power, 0)
    level = 1.0
    top = strength.max()
    while level <= top:
        here = (strength >= level) & (strength < level * 1.35)
        if here.any():
            half = min(most, wide * level * 0.5)
            far = nd.distance_transform_edt(~here).astype(np.float32) * GRID
            share = min(1.0, 0.35 + 0.65 * (level - 1) / 5)
            cut = np.maximum(cut, share * step(half + 1.6 * soft, max(0.0, half - 1.2 * soft) * 0.4, far))
        level *= 1.35
    return blur(cut, soft * 0.7) * deep


# ---- Things on the ground ----

def pick(field, x, z):
    """The value of a field at places in metres."""
    row = np.clip(((np.asarray(z) - NORTH + BEYOND) / GRID).astype(int), 0, field.shape[0] - 1)
    return field[row, np.clip(((np.asarray(x) - WEST + BEYOND) / GRID).astype(int), 0, field.shape[1] - 1)]


def scatter(dice, name, chance, count, size, sink=0.0, power=1.0, gap=0.0, taken=None):
    """
    Throws `count` things over the world; each stays with the chance of its place. The size goes from size[0] to size[1],
    small ones more often with a higher power. Big things keep `gap` metres apart.
    """
    high, wide = chance.shape
    x, z = WEST + dice.uniform(-BEYOND + 2, wide * GRID - BEYOND - 2, count), NORTH + dice.uniform(-BEYOND + 2, high * GRID - BEYOND - 2, count)
    stay = dice.random(count) < pick(chance, x, z)
    out, near = [], {}
    for px, pz in zip(x[stay], z[stay]):
        if gap:
            cx, cz = int(px // gap), int(pz // gap)
            if any((qx - px) ** 2 + (qz - pz) ** 2 < gap * gap for a in (-1, 0, 1) for b in (-1, 0, 1) for qx, qz in near.get((cx + a, cz + b), ())):
                continue
            near.setdefault((cx, cz), []).append((px, pz))
        out.append((name, px, pz, size[0] + (size[1] - size[0]) * dice.random() ** power, dice.uniform(0, math.tau), sink))
    return out


# ---- What the rules make of it: cells of 2 m ----

def cells(field, w, how=np.mean):
    """The map without the world around it, in cells of 2 m."""
    edge, size = BEYOND // GRID, 2 // GRID
    part = field[edge:edge + w.high // GRID, edge:edge + w.wide // GRID]
    return how(part.reshape(w.high // 2, size, w.wide // 2, size), axis=(1, 3))


@nb.njit(cache=True)
def _travel(height, speed, start, least, most, step_):
    high, wide = height.shape
    time = np.full(height.size, np.inf)
    heap = [(0.0, start)]
    time[start] = 0
    while heap:
        t, n = heapq_pop(heap)
        if t > time[n]:
            continue
        r, c = n // wide, n % wide
        for dr in (-1, 0, 1):
            for dc in (-1, 0, 1):
                rr, cc = r + dr, c + dc
                if (dr == 0 and dc == 0) or rr < 0 or cc < 0 or rr >= high or cc >= wide or not least <= height[rr, cc] <= most or abs(height[rr, cc] - height[r, c]) > step_:
                    continue
                if dr and dc and (abs(height[r, cc] - height[r, c]) > step_ or abs(height[rr, c] - height[r, c]) > step_):
                    continue
                new = t + (2.828 if dr and dc else 2.0) / speed[rr, cc]
                if new < time[rr * wide + cc]:
                    time[rr * wide + cc] = new
                    heapq_push(heap, (new, rr * wide + cc))
    return time.reshape(height.shape)


def travel(height, percent, place, ship=False, ice=None, decks=None):
    """Seconds from a place (in m) to every cell: for a tank at Ebb, or for a ship at Flood. decks: how high the roads of bridges lie, nan elsewhere."""
    if decks is not None:
        over = ~np.isnan(decks)
        height, percent = np.where(over, 99.0 if ship else decks, height), np.where(over, 100, percent)
    if ice is not None and not ship:
        height = np.where(ice, 0.05, height)        # it lies on the water
    height, percent = np.where(np.asarray(percent) == 0, 999.0, height), np.maximum(percent, 1)      # nobody gets in there
    start = int(place[1] // 2) * height.shape[1] + int(place[0] // 2)
    if ship:
        height = np.where(height == 999.0, 98.0, height)
        return _travel(height.astype(np.float64), np.full(height.shape, 8.0), start, -99.0, 1.9, 99.0)
    return _travel(height.astype(np.float64), 6.5 * np.where(height < 0, np.minimum(70, percent), percent) / 100, start, -1.2, 99.0, 1.4)


class Fair:
    """Finds places for both sides that take each of them equally long to reach."""

    def __init__(self, height, percent, lands, seas, ice=None, decks=None, facing=False):
        self.facing, self.lands = facing, lands
        self.height, self.ways = height, [[travel(height, percent, lands[s], ice=ice, decks=decks), travel(height, percent, seas[s], True, decks=decks)] for s in (0, 1)]
        gx, gz = np.gradient(height, axis=1) * 2, np.gradient(height, axis=0) * 2
        self.level = (np.abs(gx) < 0.42) & (np.abs(gz) < 0.42)

    def room(self, low, high, metres):
        """Cells with level ground between two heights all around them."""
        fits = self.level & (self.height >= low) & (self.height <= high)
        fits[[0, 1, -2, -1]] = fits[:, [0, 1, -2, -1]] = False
        return nd.distance_transform_edt(fits) * 2 > metres

    def pair(self, place, fits, reach=36, kinds=(0, 1)):
        """The best place near a wanted one, and its fair partner: ((x, z), (x, z)) in mm and the difference in percent."""
        high, wide = self.height.shape
        r, c = np.nonzero(fits)
        near = np.hypot(c * 2 + 1 - place[0], r * 2 + 1 - place[1])
        order = np.argsort(near)[:40]
        best = None
        for n in order:
            if near[n] > reach:
                break
            far = np.hypot(c - (wide - 1 - c[n]), r - (r[n] if self.facing else high - 1 - r[n])) * 2
            there = np.nonzero((far < reach) & (np.hypot(c - c[n], r - r[n]) * 2 > 34))[0]   # not the same place for both
            if not len(there):
                continue
            wrong = np.zeros(len(there))
            for k in kinds:
                a, b = self.ways[0][k], self.ways[1][k]
                for one, other in ((a[r[n], c[n]], b[r[there], c[there]]), (a[r[there], c[there]], b[r[n], c[n]])):
                    one, other = np.broadcast_arrays(np.asarray(one, float), np.asarray(other, float))
                    both = np.isinf(one) & np.isinf(other)      # nobody gets there: that is fair too
                    with np.errstate(invalid="ignore"):
                        wrong = np.maximum(wrong, np.where(both, 0, np.nan_to_num(np.abs(one - other) / np.minimum(one, other), nan=9, posinf=9) * 100))
            # Computers and people judge by the straight distance from the base, so that has to be alike as well.
            straight = lambda s, row, column: np.hypot(column * 2 + 1 - self.lands[s][0], row * 2 + 1 - self.lands[s][1])
            for one, other in ((straight(0, r[n], c[n]), straight(1, r[there], c[there])), (straight(0, r[there], c[there]), straight(1, r[n], c[n]))):
                wrong = np.maximum(wrong, np.abs(one - other) / np.minimum(one, other) * 100)
            wrong_all = wrong + near[n] * 0.05 + far[there] * 0.03
            m = there[np.argmin(wrong_all)]
            if best is None or wrong_all.min() < best[0]:
                best = (wrong_all.min(), (c[n], r[n]), (c[m], r[m]), wrong[np.argmin(wrong_all)])
        assert best, f"no fair place near {place}"
        return [[int(v) * 2000 + 1000 for v in best[1]], [int(v) * 2000 + 1000 for v in best[2]]], best[3]


# ---- Pictures ----

def light(height, sun=(-0.55, 0.62, -0.56), strong=1.0):
    """How bright each place is with the sun low in the north-west."""
    dz, dx = np.gradient(height * strong, GRID)
    length = np.sqrt(dx * dx + dz * dz + 1)
    s = np.array(sun) / np.linalg.norm(sun)
    return np.clip((-dx * s[0] + s[1] - dz * s[2]) / length, 0, 1.5) / s[1]


def colour(text):
    """A colour from its web code, as linear light."""
    c = np.array([int(text[n:n + 2], 16) for n in (0, 2, 4)]) / 255
    return (c ** 2.2).astype(np.float32)
