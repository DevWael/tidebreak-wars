"""Measures whether a big map is fair and keeps the rules, before the game can load it.

    python3 tools/maps/check_big.py FOLDER/NAME [--pictures]     reads NAME.rules.npz and NAME.plan.json
    python3 tools/maps/check_big.py data/maps/bay                the maps of the game can be measured too
    python3 tools/maps/check_big.py --self-test [FOLDER]         a fair map of its own, and that map broken in many ways

One line for each rule: "ok" or "WRONG"; lines with "note" only tell something. It ends with 1 when a rule is broken.
Closed times, steps, speeds, footing, sites and sight are those of src/Rules (Map.cs, Map.Placement.cs, Places.cs, Vision.cs), in the
same whole numbers: mm, ticks and 1/16 ticks. Starts are numbered from 1, as a player reads them.

The plan may say a little more than the contract: "wet": true at the top (more sea or land than usual, on purpose) and "island": true
in a start (no tank gets there or away, but hovercraft and ships do at every tide). A weak side may have "wide" in metres, 20 without it,
and a fort "breaches": [[x, z], ...] for more gaps in its wall than the one that is its weak side.
"""
import csv
import gzip
import json
import math
import os
import struct
import subprocess
import sys
import tempfile
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

os.environ.setdefault("NUMBA_NUM_THREADS", str(min(4, os.cpu_count() or 1)))    # before numba is loaded: other people work here too

import numba as nb  # noqa: E402
import numpy as np  # noqa: E402
from scipy import ndimage as nd  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]

# ---- Limits, each with its reason ----

LEVEL_ROOM = 15000          # m2 that never flood within 130 m: the command and 12 buildings with their streets (docs/rules.md)
BUILDINGS = 12              # that many must really find a place beside the command, big ones too
YARD_WALL, YARDS = 88, 8    # m slantwise from the walls of the command to the yard: it builds 90 m far. And how many places in and around the harbour have to be near enough
RAMP_WIDE = 34              # m: two columns of tanks pass each other (docs/maps.md). One cell of 2 m less is forgiven, because slanting edges make steps
GUARD = 70                  # m: what the first turret reaches, and it stands at the front (weapons.csv, twin-lance). Every way of tanks into the base passes within its reach, or a start loses to whoever comes the other way: seen on Storm Coast, 3 to 17
WAYS = 2                    # into every base, or one turret and one mine close it for good
STILL_VENTS = 2            # own vents that work for each start in a match whose sea never moves: with fewer nobody can pay for an army
HIDDEN = 10                 # percent of the last way (60 to 150 m away) that the command does not see, on one way at least. It sees all ground up to 9 m above its own, so that takes a hill or a rock. The maps for two have 2 to 6%
NEIGHBOURS = 0.25           # how much longer the worst start may drive to a neighbour than the best: at 60 s that is 15 s, one tank out of the factory
NEARBY = 1.4                # who lies within this many times the usual way to the nearest neighbour counts as nearby
NEARBY_APART = 1            # so many more neighbours nearby may one start have than another. With 2 more it is attacked from everywhere
SAILING = 0.35              # ships: looser than tanks, since the sea goes around the land and one fleet serves many shores
FORTRESS = 0.25             # way to the great fortress: it decides matches, so nobody may be there much earlier
SMALL_FORT = 0.35           # way to the nearest small fort: it only helps, and there are several of them
OWN_VENTS = 0.10            # the first minutes decide a match, and they are paid by the own vents
OWN_SLACK = 2.5             # s: with ways of 10 s a tenth is less than two cells, which nobody notices
VENTS_EACH, FIELDS_EACH, VENTS_MOST = 4, 2, 48     # own vents and own salvage of every start at least, and vents on the whole map at most (docs/maps.md, "The map file")
OWN_SALVAGE = 0.20          # salvage comes later and lies wider apart
CONTESTED = 0.30            # way to the nearest vent that is fought over
TERRITORY = (0.65, 1.45)    # land that a start reaches first, as part of the mean. Below that it cannot grow, above that nobody stops it
SCORE = 0.25                # the best place may be so much better than the worst: more than that was seen to win far more than its share
APART = 34                  # m between vents: nobody holds two of them from one place (radius 16 m each)
WET_SALVAGE = -0.3          # m: a hand deep in the water at Ebb is still dry enough to pick something up, as on the reefs of Malacca
SALVAGE_OFF = 16            # m between salvage and vents, as in the game's own check
TARGETS = 2                 # places worth it for ships in every phase
STRAIT = 16                 # m: a warship is 17 m long and must get past one that comes the other way
FORT_ROOM = (1200, 400)     # m2 of level ground inside a great and a small fort: room to build a few things, or to park ten tanks
DRY = ((58, 77), (24, 41))  # percent of the map at Ebb and at Flood, as in the game's own check
TOP, TOP_SHARE = 26.0, 0.2  # m, and percent of the map that may be higher: the camera is at 40 m
ALIKE = 0.80                # so much of the land may be the same when turned, cell by cell as in the game
SHAPES = (0.90, 0.80, 0.50) # and of its shape seen from far away, where 0 is chance: on a map for two, on a map for more, and from where on a person should look. The maps for two have up to 0.82

FLOOD, WADE, DRAFT, STEP, ICE = 3000, 1200, 1100, 1400, 200     # mm, see Map.cs
PHASES = (("Ebb", 600), ("Rising", 3900), ("Flood", 5400), ("Falling", 8700))      # and the tick at which each is measured, as in MapCheck.cs
CYCLE, RISING_AT, FLOOD_AT, FALLING_AT, ICE_BREAKS = 9600, 3000, 4800, 7800, 3200
TANK, HOVER, SHIP, FOOT = 0, 1, 2, 3
SPEED = (325, 650, 400, 200)                                    # mm for each tick: Halberd, Skiff Lancer, Lamplighter, Riflemen
COMMAND, YARD, TURRET, EXTRACTOR = (13, 13), (15, 13), (3, 3), (5, 5)              # cells
TOWN = ((20, 12), (13, 14), (10, 12), (8, 8), (8, 6), (6, 5), (6, 5), (6, 5), (4, 4), (3, 3), (3, 3), (3, 3))      # airfield, a national weapon, hangar, silo, barracks, three power plants, radar, two turrets, anti-air
NEVER = np.iinfo(np.int32).max


# ---- Fast loops ----

@nb.njit(cache=True, nogil=True)
def _find_steps(ever, barred, floor, ship, ice):
    """Map.FindSteps: a bit for each neighbour that can be entered at some time. Nobody cuts across the corner of a cliff."""
    high, wide = floor.shape
    out = np.zeros(floor.shape, np.uint8)

    def can(ar, ac, br, bc):
        if barred[br, bc] and not barred[ar, ac]:
            return False
        a, b = floor[ar, ac], floor[br, bc]
        return ship or abs(a - b) <= STEP or ice and abs(max(0, a) - max(0, b)) <= STEP

    for r in range(high):
        for c in range(wide):
            bits, bit = 0, 1
            for dr in (-1, 0, 1):
                for dc in (-1, 0, 1):
                    if dr == 0 and dc == 0:
                        continue
                    rr, cc = r + dr, c + dc
                    if 0 <= rr < high and 0 <= cc < wide and ever[rr, cc] and can(r, c, rr, cc) and (dr == 0 or dc == 0 or can(r, c, r, cc) and can(r, c, rr, c) and can(r, cc, rr, cc) and can(rr, c, rr, cc)):
                        bits |= bit
                    bit <<= 1
            out[r, c] = bits
    return out


@nb.njit(cache=True, nogil=True)
def _drive(steps, closed, straight, slanting, starts, stop, trail):
    """
    Time from the starts to every cell. All costs are small whole numbers, so cells wait in a ring of buckets, one for each
    time: several times faster than a heap on a million cells. trail: also from where each cell was reached.
    """
    high, wide = steps.shape
    count = high * wide
    time_ = np.full(count, NEVER, np.int32)
    before = np.full(count if trail else 1, -1, np.int32)
    ring = 2
    longest = max(straight.max(), slanting.max())
    while ring <= longest:
        ring *= 2
    first = np.full(ring, -1, np.int32)
    room = max(4096, len(starts) + 1)
    after, cell_of = np.empty(room, np.int32), np.empty(room, np.int32)
    used, free, waiting = 0, -1, 0
    move = (-wide - 1, -wide, -wide + 1, -1, 1, wide - 1, wide, wide + 1)
    for s in starts:
        if time_[s] != 0:
            time_[s] = 0
            cell_of[used], after[used], first[0] = s, first[0], used
            used += 1
            waiting += 1
    now = 0
    while waiting:
        item = first[now & (ring - 1)]
        first[now & (ring - 1)] = -1
        while item >= 0:
            cell, following = cell_of[item], after[item]
            after[item], free = free, item
            waiting -= 1
            item = following
            if time_[cell] != now:
                continue
            if cell == stop:
                return time_, before
            bits = steps.flat[cell]
            for n in range(8):
                if not bits >> n & 1:
                    continue
                to = cell + move[n]
                if closed.flat[to]:
                    continue
                new = now + (straight.flat[to] if n in (1, 3, 4, 6) else slanting.flat[to])
                if new >= time_[to]:
                    continue
                time_[to] = new
                if trail:
                    before[to] = cell
                if free >= 0:
                    place = free
                    free = after[free]
                else:
                    if used == len(after):
                        after, cell_of = np.concatenate((after, np.empty(used, np.int32))), np.concatenate((cell_of, np.empty(used, np.int32)))
                    place = used
                    used += 1
                b = new & (ring - 1)
                cell_of[place], after[place], first[b] = to, first[b], place
                waiting += 1
        now += 1
    return time_, before


@nb.njit(cache=True, nogil=True)
def _regions(steps, ground):
    """Cells with the same number reach each other at some time. Straight steps only, like Map.FindRegions."""
    high, wide = steps.shape
    out = np.zeros(high * wide, np.int32)
    queue = np.empty(high * wide, np.int32)
    number = 0
    for start in range(high * wide):
        if out[start] or not ground.flat[start]:
            continue
        number += 1
        out[start], queue[0], head, tail = number, start, 0, 1
        while head < tail:
            cell = queue[head]
            head += 1
            for n, move in ((1, -wide), (3, -1), (4, 1), (6, wide)):
                if steps.flat[cell] >> n & 1 and out[cell + move] == 0:
                    out[cell + move] = number
                    queue[tail] = cell + move
                    tail += 1
    return out.reshape(steps.shape)


@nb.njit(cache=True, nogil=True)
def _widest(steps, open_, half, starts, goal):
    """The way whose narrowest place is as wide as can be. Returns from where each cell was reached, and how wide its way is at the narrowest place."""
    high, wide = steps.shape
    best = np.full(high * wide, -1, np.int32)
    before = np.full(high * wide, -1, np.int32)
    move = (-wide - 1, -wide, -wide + 1, -1, 1, wide - 1, wide, wide + 1)
    top = half.max()
    piles = [[nb.int32(0)] for _ in range(top + 1)]
    for s in starts:
        if open_.flat[s] and best[s] < 0:
            best[s] = half.flat[s]
            piles[best[s]].append(nb.int32(s))
    for level in range(top, 0, -1):
        # In rings from the edge, so that the way is short among all that are equally wide.
        pile, at = piles[level], 1
        while at < len(pile):
            cell = pile[at]
            at += 1
            if best[cell] != level:
                continue
            for n in range(8):
                to = cell + move[n]
                if not steps.flat[cell] >> n & 1 or not open_.flat[to]:
                    continue
                new = min(level, half.flat[to])
                if new > best[to]:
                    best[to] = new
                    before[to] = cell
                    piles[new].append(nb.int32(to))
        if best[goal] == level:
            break
    return before, best


@nb.njit(cache=True, nogil=True)
def _look(ground, low, cx, cy, limit, reach, near):
    """Vision.LookAmongTrees on cells of 4 m: ground higher than the limit is a wall, and trees too, except the first ones."""
    high, wide = ground.shape
    side = 2 * reach + 1
    clear, seen = np.zeros((side, side), np.bool_), np.zeros(ground.shape, np.bool_)
    clear[reach, reach] = seen[cy, cx] = True
    for far in range(1, reach + 1):         # the place before is always one ring further in
        for y in range(-far, far + 1):
            for x in range(-far, far + 1):
                if max(abs(x), abs(y)) != far or x * x + y * y > reach * reach or not (0 <= cy + y < high and 0 <= cx + x < wide):
                    continue
                bx = (1 if x > 0 else -1 if x < 0 else 0) * ((2 * abs(x) * (far - 1) + far) // (2 * far))
                by = (1 if y > 0 else -1 if y < 0 else 0) * ((2 * abs(y) * (far - 1) + far) // (2 * far))
                sees = clear[reach + by, reach + bx] and low[cy + y, cx + x] <= limit
                clear[reach + y, reach + x] = sees and (ground[cy + y, cx + x] <= limit or x * x + y * y <= near * near)
                seen[cy + y, cx + x] = sees
    return seen


# ---- The land as the rules see it ----

class Land:
    def __init__(self, height, kind, plan):
        rows = list(csv.DictReader((ROOT / "data/game/ground.csv").open(encoding="utf-8")))
        self.names = [r["id"] for r in rows]
        self.kind, self.ground = kind, np.rint(np.asarray(height, np.float64) * 1000).astype(np.int32)
        self.high, self.wide = kind.shape
        table = {k: np.array([int(r[k]) for r in rows]) for k in ("foot", "tracks", "hover", "keel", "wet", "dries_s", "tall_m")}
        self.percent = [table[k][kind] for k in ("tracks", "hover", "keel", "foot")]
        self.barred = [p == 0 for p in self.percent]
        self.wet, self.dries, self.tall = table["wet"][kind], table["dries_s"][kind] * 20, table["tall_m"][kind] * 1000
        self.ice, self.quick = kind == self.names.index("ice"), kind == self.names.index("quicksand")
        self.z, self.x = np.mgrid[0:self.high, 0:self.wide].astype(np.float32) * 2 + 1
        self.deck, self.above, self.hooks = (np.zeros(kind.shape, bool) for _ in range(3))      # above: decks with water under them (high bridges and cranes), hooks: only the cranes
        self.floor = np.where(self.ice, ICE, self.ground).astype(np.int32)
        self.bridges = []
        for b in plan.get("bridges") or []:
            (ax, az), (bx, bz) = b["from"], b["to"]
            length = max(0.001, math.hypot(bx - ax, bz - az))
            dx, dz = self.x - (ax + bx) / 2, self.z - (az + bz) / 2
            on = (np.abs(dx * (bx - ax) + dz * (bz - az)) / length <= length / 2) & (np.abs(dz * (bx - ax) - dx * (bz - az)) / length <= b["wide"] / 2)
            self.bridges.append(on)
            self.deck |= on
            self.above |= on & bool(b.get("high") or b.get("crane"))
            self.hooks |= on & bool(b.get("crane"))
            self.floor[on & ~self.ice] = round(b["deck"] * 1000)
        self.settle()

    def settle(self):
        """Everything that follows from the heights. Again after a bridge has fallen."""
        g, ice, deck = self.ground, self.ice, self.deck
        low = deck & ~self.above                                            # Map.PassesBelow: ships and hovercraft go under a high bridge, soldiers only under a crane
        tank, ship = (g + WADE >= FLOOD) & ~ice | deck, (g + DRAFT - 1 < 0) & ~ice & ~low
        under = np.where(ice, ICE, g).astype(np.int32)
        floors = [self.floor, np.where(self.above, under, self.floor), self.floor, np.where(self.hooks, under, self.floor)]
        everywhere = np.ones(g.shape, bool)
        self.never = [tank, everywhere, ship, everywhere]                                                  # never closed by the sea
        self.ever = [(g + WADE >= 0) | ice | deck, everywhere, (g + DRAFT - 1 < FLOOD) & ~low, everywhere]  # open at some time
        self.steps = [_find_steps(self.ever[m], self.barred[m], floors[m], m == SHIP, bool(ice.any()) and m != TANK) for m in range(4)]
        level = np.zeros(g.shape, bool)
        f = self.floor
        level[1:-1, 1:-1] = (np.abs(f[1:-1, 2:] - f[1:-1, :-2]) < 450) & (np.abs(f[2:, 1:-1] - f[:-2, 1:-1]) < 450)
        self.level = level
        self.park = level & ~self.barred[TANK] & ~deck & ~self.quick        # Map.CanPark for tanks
        slope = np.zeros(g.shape, bool)
        slope[1:-1, 1:-1] = np.maximum(np.abs(g[1:-1, 2:] - g[1:-1, :-2]), np.abs(g[2:, 1:-1] - g[:-2, 1:-1])) >= 450
        self.ramp = slope & (g >= 1750) & (self.steps[HOVER] == 255) | deck
        self._known = {}

    def water(self, tick):
        t = tick % CYCLE
        return 0 if t < RISING_AT else (t - RISING_AT) * FLOOD // (FLOOD_AT - RISING_AT) if t < FLOOD_AT else FLOOD if t < FALLING_AT else FLOOD - (t - FALLING_AT) * FLOOD // (CYCLE - FALLING_AT)

    def closed(self, mover, phase):
        """What the sea closes at a phase."""
        key = "closed", mover, phase
        if key not in self._known:
            tick = PHASES[phase][1]
            level, frozen = self.water(tick), self.ice & (tick < ICE_BREAKS)
            if mover == TANK:
                shut = np.where(self.ice, ~frozen, level - self.ground > WADE) & ~self.deck
            elif mover == SHIP:
                shut = (level < self.ground + DRAFT) | self.deck & ~self.above | frozen
            else:
                shut = np.zeros(self.ground.shape, bool)
            self._known[key] = shut
        return self._known[key]

    def cost(self, mover, phase):
        """1/16 ticks for a straight and a slanting step into each cell: PathFinder.SpeedOn."""
        key = "cost", mover, phase
        if key not in self._known:
            tick, best, percent = PHASES[phase][1], SPEED[mover], np.maximum(20, self.percent[mover])
            depth, frozen, dry = self.water(tick) - self.ground, self.ice & (tick < ICE_BREAKS), best * percent // 100
            if mover == SHIP:
                speed = np.full(self.ground.shape, best)
            elif mover == HOVER:
                speed = np.where((depth > 0) & ~frozen & ~(self.deck & ~self.above), best, dry)
            else:
                left = FALLING_AT + (FLOOD - np.maximum(0, self.ground)) * (CYCLE - FALLING_AT) // FLOOD
                muddy = (depth <= 0) & (self.dries > 0) & (self.ground < FLOOD) & (tick >= FALLING_AT) & ((tick - left) % CYCLE < self.dries)
                wading = best * np.minimum(70, percent) // 100
                speed = np.where(depth <= 0, np.where(muddy, best * self.wet // 100 * percent // 100, dry), np.where(depth <= WADE, wading, best * 4 // 10 if mover == FOOT else best // 4))
                speed = np.where(frozen, dry, speed)
            speed = np.where(self.deck & ~(self.above & (mover == HOVER) | self.hooks & (mover == FOOT)) & (mover != SHIP), best, speed)
            self._known[key] = (32000 // speed).astype(np.int32), (45248 // speed).astype(np.int32)
        return self._known[key]

    def cell(self, place):
        return min(self.high - 1, max(0, int(place[1] // 2))) * self.wide + min(self.wide - 1, max(0, int(place[0] // 2)))

    def drive(self, mover, phase, place):
        """Seconds from a place to every cell, as float32 with inf where it does not get."""
        ticks, _ = _drive(self.steps[mover], self.closed(mover, phase), *self.cost(mover, phase), np.array([self.cell(place)], np.int32), -1, False)
        return np.where(ticks == NEVER, np.inf, ticks / 320).astype(np.float32).reshape(self.ground.shape)

    def trail(self, mover, phase, place, goal):
        """The cells on the fastest way from a place to a cell."""
        _, before = _drive(self.steps[mover], self.closed(mover, phase), *self.cost(mover, phase), np.array([self.cell(place)], np.int32), goal, True)
        way = [goal]
        while before[way[-1]] >= 0:
            way.append(int(before[way[-1]]))
        return way

    def fill(self, mover, sources, shut):
        """All cells that somebody gets to from the sources, through whatever is not shut."""
        one = np.ones(self.ground.shape, np.int32)
        return _drive(self.steps[mover], shut, one, one, np.asarray(sources, np.int32), -1, False)[0].reshape(self.ground.shape) != NEVER

    def disc(self, place, reach):
        return np.hypot(self.x - place[0], self.z - place[1]) < reach

    # ---- Buildings: Map.Placement.cs ----

    def under(self, size, cell, extra=0):
        """Rows and columns under a building, or None where it would leave the map."""
        left, top = cell % self.wide - size[0] // 2 - extra, cell // self.wide - size[1] // 2 - extra
        return None if left < 0 or top < 0 or left + size[0] + 2 * extra > self.wide or top + size[1] + 2 * extra > self.high else (slice(top, top + size[1] + 2 * extra), slice(left, left + size[0] + 2 * extra))

    def footing(self, size, cell):
        at = self.under(size, cell)
        if at is None or self.ice[at].any() or self.quick[at].any():
            return "Uneven"
        deep = self.never[SHIP][at]
        if deep.any():
            return "Deep" if deep.all() else "Uneven"
        return "Uneven" if not self.level[at].all() else "Dry" if self.never[TANK][at].all() else "Floods"

    def site(self, size, cell, vents=(), water=False, legs=False):
        """Fine, or what is wrong with the place."""
        if any(abs(v[0] - (cell % self.wide * 2 + size[0] % 2)) < 16 + size[0] and abs(v[1] - (cell // self.wide * 2 + size[1] % 2)) < 16 + size[1] for v in vents):
            return "NearVent"
        at = self.under(size, cell)
        if at is not None and self.ice[at].any():
            return "OnIce"
        if at is not None and (self.tall[at] > 0).any():
            return "Taken"
        footing = self.footing(size, cell)
        if footing == "Uneven":
            return "Uneven"
        if water != (footing == "Deep") and not legs:
            return "NeedsWater" if water else "NeedsLegs"
        r, c = cell // self.wide, cell % self.wide
        if self.ramp[max(0, r - size[1] // 2 - 4):r - size[1] // 2 + size[1] + 4, max(0, c - size[0] // 2 - 4):c - size[0] // 2 + size[0] + 4].any():
            return "OnRamp"
        return "ShutsIn" if any(self.cuts(m, size, cell) for m in (TANK, HOVER, SHIP)) else "Fine"

    def cuts(self, mover, size, cell):
        """Whether a building would part ground that was joined before, except a corner of up to 16 cells: Map.Cuts."""
        ring = self.under(size, cell, 2)
        if ring is None:
            return False
        shut = ~self.ever[mover]
        shut[self.under(size, cell, 1)] = True
        around = np.zeros(shut.shape, bool)
        around[ring] = True
        arcs, large = np.flatnonzero(around & ~shut & (self.steps[mover] > 0)), 0
        if len(arcs) == 0:
            return mover == (SHIP if size == YARD else HOVER)
        regions = self.region(mover).ravel()
        for number in np.unique(regions[arcs]):
            left, large = arcs[regions[arcs] == number], 0
            while len(left):
                # Usually everything is joined close by: only when it is not, the whole map is asked.
                r, c = cell // self.wide, cell % self.wide
                part = slice(max(0, r - 60), r + 60), slice(max(0, c - 60), c + 60)
                near = np.ones(shut.shape, bool)
                near[part] = shut[part]
                got = self.fill(mover, left[:1], near).ravel()
                if not got[left].all():
                    got = self.fill(mover, left[:1], shut).ravel()
                large += got.sum() > 16
                left = left[~got[left]]
            if large > 1:
                return True
        return False

    def region(self, mover):
        if ("region", mover) not in self._known:
            self._known["region", mover] = _regions(self.steps[mover], self.ever[mover] & ~self.barred[mover])
        return self._known["region", mover]


def label(points):
    """Neighbours count over corners too."""
    return nd.label(points, np.ones((3, 3), int))


# ---- What is said about it ----

class Report:
    def __init__(self, quiet=False):
        self.quiet, self.broken, self.lines = quiet, [], []

    def say(self, rule, good, text):
        self.line("ok   " if good else "WRONG", rule, text)
        if not good:
            self.broken.append(rule)

    def note(self, rule, text):
        self.line("note ", rule, text)

    def line(self, how, rule, text):
        self.lines.append(f"{how} {rule}: {text}")
        if not self.quiet:
            print("  " + self.lines[-1], flush=True)

    def each(self, rule, bad, good_text):
        """A rule for every start: bad is a list of what is wrong, empty when all is well."""
        self.say(rule, not bad, "; ".join(bad) if bad else good_text)

    def spread(self, rule, what, values, limit, unit=" s", slack=0.0, more_is_better=False, who=None):
        """The best and the worst start and how far they are apart."""
        who = list(range(1, len(values) + 1)) if who is None else who
        if len(values) < 2:
            return
        v = np.array(values, float)
        low, high = int(np.argmin(v)), int(np.argmax(v))
        apart = v[high] / v[low] - 1 if np.isfinite(v[high]) and v[low] > 0 else (0.0 if v[high] == v[low] else math.inf)
        best, worst = (high, low) if more_is_better else (low, high)
        number = lambda n: ("never" if math.isinf(v[n]) else f"{v[n]:.0f}{unit}" if v.max() >= 10 or unit == " s" else f"{v[n]:.2f}{unit}")
        self.say(rule, apart <= limit or v[high] - v[low] <= slack, f"{what}: best start {who[best]} ({number(best)}), worst start {who[worst]} ({number(worst)}), {apart * 100:.0f}% apart, limit {limit * 100:.0f}%   [{' '.join(number(n).split(' ')[0] for n in range(len(v)))}]")


# ---- The rules ----

class Check:
    def __init__(self, height, kind, plan, report):
        self.plan, self.say = plan, report
        self.land = Land(height, kind, plan)
        self.starts = plan["starts"]
        self.count = len(self.starts)
        self.homes = [self.land.cell(s["land"]) for s in self.starts]
        self.island = [bool(s.get("island")) for s in self.starts]
        self.main = [n for n in range(self.count) if not self.island[n]]        # starts that tanks reach
        self.vents = [(v["name"], v["ground"], v["start"], tuple(p)) for v in plan["vents"] for p in v["places"]]
        self.salvage = [(s["start"], tuple(p)) for s in plan["salvage"] for p in s["places"]]
        self.forts = plan.get("forts") or []

    def run(self):
        self.measure()
        for part in (self.form, self.bases, self.guard, self.ways_in, self.between, self.still, self.wealth, self.ships, self.walls, self.sites, self.look, self.places):
            part()
        return self

    def workers(self):
        return ThreadPoolExecutor(max(1, int(os.environ["NUMBA_NUM_THREADS"])))     # the loops do not hold Python up

    def measure(self):
        """All times at once, on a few processors."""
        jobs = [(m, p, n) for m, phases in ((TANK, range(4)), (HOVER, (0, 2)), (FOOT, (0, 2)), (SHIP, range(4))) for p in phases for n in range(self.count)]
        for m, p, _ in jobs:
            self.land.cost(m, p), self.land.closed(m, p)
        self.times = {}
        with self.workers() as pool:
            for (m, p, _), t in zip(jobs, pool.map(lambda j: self.land.drive(j[0], j[1], self.starts[j[2]]["sea" if j[0] == SHIP else "land"]), jobs)):
                self.times.setdefault((m, p), []).append(t)

    def at(self, mover, phase, start, where):
        return float(self.times[mover, phase][start].flat[self.land.cell(where)])

    # ---- The form of the plan ----

    def form(self):
        """What the map file of the game asks for: docs/maps.md, "The map file"."""
        if self.count == 2:
            return                      # maps for two have a form of their own, and MapCheck.cs looks at it
        say, count = self.say, self.count
        cx, cz = np.mean([s["land"] for s in self.starts], axis=0)
        turn = [math.atan2(s["land"][1] - cz, s["land"][0] - cx) for s in self.starts]
        steps = [(turn[(n + 1) % count] - turn[n]) % math.tau for n in range(count)]        # clockwise is upwards, since z goes south
        order = [n + 1 for n in sorted(range(count), key=lambda n: turn[n])]
        first = order.index(1)
        say.say("clockwise", abs(sum(steps) - math.tau) < 0.01, "the starts are numbered clockwise around the map" if abs(sum(steps) - math.tau) < 0.01 else f"the starts are not numbered clockwise: around the map they come as {' '.join(map(str, order[first:] + order[:first]))}")
        bad = []
        try:
            import big
            big.for_the_game(json.loads(json.dumps(self.plan)))
        except Exception as wrong:      # whatever stops it there would stop the map from being written
            bad.append(f"big.for_the_game does not take the plan: {type(wrong).__name__}: {wrong}")
        if len(self.plan["vents"]) > VENTS_MOST:
            bad.append(f"{len(self.plan['vents'])} vents, and a map can have {VENTS_MOST}")
        if self.land.wide > 1024 or self.land.high > 1024 or self.land.wide % 2 or self.land.high % 2:
            bad.append(f"{self.land.wide} x {self.land.high} cells: at most 1024 x 1024, and even numbers")
        say.each("game form", bad, f"the game takes the plan: {len(self.plan['vents'])} vents (at most {VENTS_MOST}), {self.land.wide} x {self.land.high} cells")

    # ---- A start for itself ----

    def bases(self):
        land, keys = self.land, ("base", "town", "harbour", "front")
        bad, told = {k: [] for k in keys}, {k: [] for k in keys}
        self.level_room = []
        region, sea = land.region(TANK), self.open_sea()
        live = land.never[TANK] & (land.ground > FLOOD) & land.park & ~land.ramp
        spots = [v[3] for v in self.vents]
        for n, s in enumerate(self.starts):
            who, home = f"start {n + 1}", self.homes[n]
            room = int((live & land.disc((home % land.wide * 2 + 1, home // land.wide * 2 + 1), 130) & (region == region.flat[home])).sum()) * 4
            site = land.site(COMMAND, home, spots)
            if site == "Fine" and land.footing(COMMAND, home) != "Dry":
                site = "on ground that floods"
            self.level_room.append(room)
            told["base"].append(f"{room}")
            if room < LEVEL_ROOM or site != "Fine":
                bad["base"].append(f"{who} at {place(s['land'])} has {room} m2 of level ground that never floods within 130 m, and the site of the command is {site}")
            fit = self.town(n, live, spots)
            if fit < BUILDINGS:
                bad["town"].append(f"{who} has room for {fit} buildings beside the command")
            harbour = land.cell(s["harbour"])
            yards = 0
            for dy in range(-12, 13, 2):                                    # as the computers look for a place, see Builder.PlaceReady
                for dx in range(-12, 13, 2):
                    at = harbour + dy * land.wide + dx
                    if 0 <= at < land.wide * land.high and yards < 40:
                        wall = math.hypot(max(0, abs(at % land.wide - home % land.wide) * 2 - COMMAND[0] - YARD[0]), max(0, abs(at // land.wide - home // land.wide) * 2 - COMMAND[1] - YARD[1]))
                        yards += wall <= YARD_WALL and land.site(YARD, at, spots, water=True) == "Fine"
            told["harbour"].append(str(yards))
            why = [f"the yard has only {yards} places that are near enough to the command, {YARDS} are wanted"] * (yards < YARDS)
            why += [f"the {name} at {place(s[key])} is not joined to the open sea at every tide" for name, key in (("harbour", "harbour"), ("fleet", "sea")) if not sea.flat[land.cell(s[key])]]
            if why:
                bad["harbour"].append(f"{who}: " + ", ".join(why))
            front = land.cell(s["front"])
            site = land.site(TURRET, front, spots) if land.park.flat[front] else "Uneven"
            far = math.dist(s["front"], s["land"])
            told["front"].append(f"{far:.0f}")
            if site != "Fine" or region.flat[front] != region.flat[home] or far > 130:
                bad["front"].append(f"{who}: the site of a turret at the front {place(s['front'])} is {site}, {far:.0f} m from the command")
        self.say.each("base", bad["base"], f"level ground that never floods within 130 m: {' '.join(told['base'])} m2 (at least {LEVEL_ROOM}), the command stands")
        self.say.each("town", bad["town"], f"{BUILDINGS} more buildings with their streets fit beside every command")
        self.say.each("harbour", bad["harbour"], f"places for the yard, near enough to the command: {' '.join(told['harbour'])} (at least {YARDS}, counted up to 40), joined to the open sea at every tide")
        self.say.each("front", bad["front"], f"a turret stands at the front, {' '.join(told['front'])} m from the command")

    def guard(self):
        """How far from its front the ways of all other starts lead into a base."""
        land, bad, told = self.land, [], []
        for n in self.main:
            home, front, most = self.starts[n]["land"], self.starts[n]["front"], 0
            for phase in range(len(PHASES)):
                closed = land.closed(TANK, phase)
                if closed.flat[self.homes[n]]:
                    continue
                for other in self.main:
                    way = np.array(land.trail(TANK, phase, self.starts[other]["land"], self.homes[n])) if other != n else []
                    if len(way) < 2:                        # the sea is in between
                        continue
                    x, z = way % land.wide * 2 + 1, way // land.wide * 2 + 1
                    out = np.hypot(x - home[0], z - home[1]) > 45           # nearer than that, it is too late anyway
                    far = float(np.hypot(x - front[0], z - front[1])[out].min()) if out.any() else 0
                    if far > max(most, GUARD):
                        worst = f"start {n + 1}: tanks from start {other + 1} pass the front at {far:.0f} m at {PHASES[phase][0]}"
                    most = max(most, far)
            told.append(f"{most:.0f}")
            if most > GUARD:
                bad.append(worst)
        self.say.each("guard", bad, f"every way of tanks into a base passes its front within reach of a turret, at {' '.join(told)} m (at most {GUARD})")

    def open_sea(self):
        """The largest water that is deep at every tide."""
        self.waters, _ = label(self.land.never[SHIP] & ~self.land.barred[SHIP])
        self.sea_sizes = np.bincount(self.waters.ravel())
        self.sea_sizes[0] = 0
        return (self.waters == self.sea_sizes.argmax()) & (self.waters > 0)

    def town(self, n, live, spots):
        """Puts the buildings of a whole base beside the command, big ones first, each as near as it can: how many find a place."""
        land, home = self.land, self.homes[n]
        r, c = home // land.wide, home % land.wide
        r0, c0 = max(0, r - 66), max(0, c - 66)
        part = slice(r0, r + 67), slice(c0, c + 67)
        free = live[part] & (land.tall[part] == 0) & ~nd.binary_dilation(land.ramp[part], np.ones((9, 9))) & (land.region(TANK)[part] == land.region(TANK).flat[home])
        for v in spots:
            free &= (np.abs(land.x[part] - v[0]) > 16) | (np.abs(land.z[part] - v[1]) > 16)
        far = np.hypot(land.x[part] - self.starts[n]["land"][0], land.z[part] - self.starts[n]["land"][1])
        free &= far < 130
        def put(wide, deep, row, column):
            free[max(0, row - 3):row + deep + 3, max(0, column - 3):column + wide + 3] = False      # with the streets around it
        put(*COMMAND, r - r0 - COMMAND[1] // 2, c - c0 - COMMAND[0] // 2)
        fit = 0
        for wide, deep in TOWN:
            total = np.pad(free.astype(np.int32).cumsum(0).cumsum(1), ((1, 0), (1, 0)))
            whole = total[deep:, wide:] - total[:-deep, wide:] - total[deep:, :-wide] + total[:-deep, :-wide] == wide * deep
            if whole.any():
                middle = far[deep // 2:, wide // 2:][:whole.shape[0], :whole.shape[1]]
                put(wide, deep, *np.unravel_index(np.where(whole, middle, np.inf).argmin(), whole.shape))
                fit += 1
        return fit

    def ways_in(self):
        land = self.land
        fine = lambda f: f[:land.high // 2 * 2, :land.wide // 2 * 2].reshape(land.high // 2, 2, land.wide // 2, 2).sum((1, 3))
        half = lambda h: np.where(h < 0, -((-h + 499) // 500) * 500, h // 500 * 500)          # Sightlines.HalfMetres
        mean = lambda total: half((np.sign(total) * (np.abs(total) // 4)).astype(np.int64))
        low, trees = mean(fine(land.floor.astype(np.int64))), mean(fine(land.floor.astype(np.int64) + land.tall))
        def one(n):
            home = self.homes[n]
            others = [self.homes[m] for m in range(self.count) if m != n]
            seen = _look(trees, low, home % land.wide // 2, home // land.wide // 2, int(half(np.int64(land.ground.flat[home] + 6000 + 3000))), 37, 4)
            return self.ways(HOVER, 0, others, home, seen), [len(self.ways(TANK, p, others, home, None)) for p in range(4)], self.ramps(n)
        with self.workers() as pool:
            found = list(pool.map(one, range(self.count)))
        bad, open_, narrow = [], [], []
        for n, (ways, tanks, ramps) in enumerate(found):
            hidden = max([w[1] for w in ways], default=0)
            if len(ways) < WAYS:
                bad.append(f"start {n + 1} has {len(ways)} ways in for hovercraft (at every tide)")
            if tanks[0] < WAYS and not self.island[n]:
                bad.append(f"start {n + 1} has {tanks[0]} ways in for tanks at Ebb")
            if hidden < HIDDEN:
                open_.append(f"start {n + 1} sees every way in ({hidden}% out of sight at best)")
            if len(ramps) < 2 or ramps[1][0] < RAMP_WIDE - 2:
                narrow.append(f"start {n + 1} has " + (" and ".join(f"a way {w} m wide at {place(p)}" for w, p in ramps) or "no way") + f" up to the command, it needs two of {RAMP_WIDE} m")
        self.found_ways = found
        self.say.each("ways in", bad, "at every tide, and in brackets how many there are for tanks at Ebb, Rising, Flood and Falling: " + "; ".join(f"start {n + 1} {'/'.join(str(w[0]) for w in ways)} m ({' '.join(map(str, tanks))})" for n, (ways, tanks, _) in enumerate(found)))
        # Only a note: the five maps that players know miss it too, and the check of the game prints it without judging.
        self.say.note("hidden way", f"part of the best hidden way that the command does not see: {' '.join(str(max([w[1] for w in ways], default=0)) for ways, _, _ in found)}% (wanted: {HIDDEN})" + ("; " + "; ".join(open_) if open_ else ""))
        self.say.each("ramps", narrow, f"two ways into each base, at their narrowest place {' '.join('/'.join(str(w) if w < 60 else '60+' for w, _ in r) for _, _, r in found)} m wide (at least {RAMP_WIDE})")

    def ways(self, mover, phase, sources, home, seen):
        """MapCheck.Ways: after each way the 60 m around the place where it comes in are closed. Metres, and how much of it is hidden in percent."""
        land = self.land
        shut, out, most = land.closed(mover, phase).copy(), [], 1400
        s, d = np.full(shut.shape, 20, np.int32), np.full(shut.shape, 28, np.int32)
        off = np.hypot(land.x - (home % land.wide * 2 + 1), land.z - (home // land.wide * 2 + 1))
        while len(out) < 5:
            far, before = _drive(land.steps[mover], shut, s, d, np.array(sources, np.int32), home, True)
            if far[home] == NEVER or far[home] // 10 > most:
                break
            most = max(most, int(far[home]) // 5)           # on a big map also the first way may be long. Nobody goes more than twice as far round
            way = [home]
            while before[way[-1]] >= 0:
                way.append(before[way[-1]])
            way = np.array(way)
            away = off.flat[way]
            gate = way[np.argmax(away > 74)]
            last = way[(away >= 60) & (away <= 150)]
            hidden = 0 if seen is None or not len(last) else 100 - 100 * int(seen[np.minimum(last // land.wide // 2, seen.shape[0] - 1), np.minimum(last % land.wide // 2, seen.shape[1] - 1)].sum()) // len(last)
            out.append((int(far[home]) // 10, hidden))
            shut |= land.disc((gate % land.wide * 2 + 1, gate // land.wide * 2 + 1), 60) & (off > 40)
        return out

    def ramps(self, n):
        """The two widest ways from 150 m away up to the command, each with its narrowest place. The second may not use the narrow place of the first."""
        land, home = self.land, self.homes[n]
        mover = HOVER if self.island[n] else TANK
        r, c = home // land.wide, home % land.wide
        r0, c0 = max(0, r - 80), max(0, c - 80)
        part = slice(r0, r + 81), slice(c0, c + 81)
        open_ = ~land.closed(mover, 0)[part] & ~land.barred[mover][part]
        floor = land.floor[part]
        cliff = np.zeros(floor.shape, bool)
        for a, b in (((slice(1, None), slice(None)), (slice(None, -1), slice(None))), ((slice(None), slice(1, None)), (slice(None), slice(None, -1)))):
            steep = np.abs(floor[a] - floor[b]) > STEP
            cliff[a] |= steep
            cliff[b] |= steep
        # The width at a cell, in m: up to a wall or deep water whole cells are free, at a cliff one drives up to its very edge.
        far = lambda free: nd.distance_transform_edt(np.pad(free, 1, constant_values=True))[1:-1, 1:-1]
        wide = np.where(open_, np.clip(np.minimum(4 * far(open_) - 2, 4 * far(~cliff) + 2), 2, 60), 0).astype(np.int32)
        off = np.hypot(land.x[part] - self.starts[n]["land"][0], land.z[part] - self.starts[n]["land"][1])
        wide[(off < 40) & open_] = 60                                                       # there it is the base itself, not the way
        steps = land.steps[mover][part].copy()
        steps[0], steps[-1], steps[:, 0], steps[:, -1] = 0, 0, 0, 0
        reached = np.isfinite(np.minimum.reduce([self.times[mover, 0][m][part] for m in range(self.count) if m != n]))
        starts = np.flatnonzero((off > 146) & (off < 152) & open_ & reached).astype(np.int32)
        goal, found = (r - r0) * steps.shape[1] + c - c0, []
        while len(found) < 2 and len(starts):
            before, best = _widest(steps, open_, wide, starts, goal)
            width = int(best[goal])
            if width <= 0:
                break
            way = [goal]
            while before[way[-1]] >= 0:
                way.append(before[way[-1]])
            way = np.array([w for w in way if off.flat[w] >= 40] or [goal])
            # Seen from outside the way is wide until it reaches the narrow place: that is where its width drops. Open land has none, so there it is 74 m away as in the game.
            spot = way[best[way] == width][-1] if width < 60 else way[np.argmin(np.abs(off.flat[way] - 74))]
            x, z = float(land.x[part].flat[spot]), float(land.z[part].flat[spot])
            found.append((width, (x, z)))
            open_ &= (np.hypot(land.x[part] - x, land.z[part] - z) > width / 2 + 10) | (off <= 40)
        return found

    # ---- Between the starts ----

    def between(self):
        land, say, count = self.land, self.say, self.count
        table = lambda mover, phase, key: np.array([[self.at(mover, phase, a, self.starts[b][key]) for b in range(count)] for a in range(count)])
        tank, hover, ship = table(TANK, 0, "land"), np.maximum(table(HOVER, 0, "land"), table(HOVER, 2, "land")), [table(SHIP, p, "sea") for p in range(4)]
        self.tank = tank
        bad = []
        for a in range(count):
            for b in range(a):
                if self.island[a] or self.island[b]:
                    if not (np.isfinite(hover[a, b]) and all(np.isfinite(s[a, b]) for s in ship)):
                        bad.append(f"hovercraft or ships do not get from start {b + 1} to start {a + 1} at every tide, and one of them is an island")
                elif not np.isfinite(tank[a, b]):
                    bad.append(f"no tank ever gets from start {b + 1} to start {a + 1}")
                elif not np.isfinite(hover[a, b]):
                    bad.append(f"no hovercraft gets from start {b + 1} to start {a + 1}")
        pairs = [(a, b) for a in self.main for b in self.main if b < a]
        still = [sum(math.isfinite(self.at(TANK, p, a, self.starts[b]["land"])) for a, b in pairs) for p in range(4)]
        say.each("cut off", bad, f"of {len(pairs)} pairs of starts tanks join {' '.join(map(str, still))} at Ebb, Rising, Flood and Falling, so nobody is cut off for good"
                 + (f"; starts {', '.join(str(n + 1) for n in range(count) if self.island[n])} are islands, and hovercraft and ships get there at every tide" if any(self.island) else ""))
        everyone = list(range(count))
        for rule, what, times, who, limit in (("neighbours", "tank at Ebb", tank, self.main, NEIGHBOURS), ("sailing", "ship at Flood", ship[2], everyone, SAILING)):
            if len(who) < 2:
                continue
            t = np.sort(np.where(np.eye(len(who), dtype=bool), np.inf, times[np.ix_(who, who)]), axis=1)[:, :-1]
            for kind, values in (("to the nearest start", t[:, 0]), ("to the second nearest", t[:, min(1, t.shape[1] - 1)]), ("to all others on average", t.mean(1))):
                if count > 2 or kind == "to the nearest start":
                    say.spread(rule, f"{what} {kind}", values, limit, who=[n + 1 for n in who])
        # How hard a neighbour presses: tanks as they are, hovercraft count as if they needed half as long again, because they are weak.
        self.press = np.where(np.eye(count, dtype=bool), np.inf, np.minimum(tank, 1.5 * hover))
        self.usual = float(np.median(self.press.min(1)))
        if not math.isfinite(self.usual):
            self.usual = 60.0
        nearby = (self.press < NEARBY * self.usual).sum(1)
        say.say("nearby", nearby.max() - nearby.min() <= NEARBY_APART, f"other starts within {NEARBY * self.usual:.0f} s: {' '.join(map(str, nearby))}, at most {NEARBY_APART} apart" + (f"; start {nearby.argmax() + 1} has the most, start {nearby.argmin() + 1} the fewest" if nearby.max() > nearby.min() else ""))

        self.to_fort = None
        great, small = [f for f in self.forts if f.get("great")], [f for f in self.forts if not f.get("great")]
        if not great:
            say.note("fortress", "the plan has no great fortress")
        for forts, rule, limit in ((great, "fortress", FORTRESS), (small, "small forts", SMALL_FORT)):
            inside = [self.court(f) for f in forts]
            for mover, phase, what in ((TANK, 0, "tank at Ebb"), (HOVER, 2, "hovercraft at Flood"), (FOOT, 0, "soldiers at Ebb")) if forts else ():
                who = everyone if mover == HOVER else self.main
                values = [min(float(self.times[mover, phase][n].flat[cell]) for cell in inside) for n in who]
                say.spread(rule, f"{what} to the {'great fortress' if rule == 'fortress' else 'nearest small fort'}", values, limit, who=[n + 1 for n in who])
            if forts and rule == "fortress":
                self.to_fort = np.array([min(min(float(self.times[TANK, 0][n].flat[cell]), 1.5 * float(self.times[HOVER, 2][n].flat[cell])) for cell in inside) for n in everyone])

    def still(self):
        """A match can have a sea that never moves, at low or at high water. Then nobody may be out of reach, and nobody poorer than the others."""
        land, count = self.land, self.count
        for phase, name in ((0, "low"), (2, "high")):
            bad, rich = [], []
            for a in range(count):
                for b in range(a):
                    lanes = [what for mover, what, key in ((TANK, "tanks", "land"), (HOVER, "hovercraft", "land"), (SHIP, "ships", "sea")) if math.isfinite(self.at(mover, phase, a, self.starts[b][key]))]
                    if "ships" not in lanes or "hovercraft" not in lanes:
                        bad.append(f"from start {b + 1} to start {a + 1} only {' and '.join(lanes) or 'nobody'} can go")
                works = 0
                for v in self.plan["vents"]:
                    if v["start"] == a:
                        good = lambda p: math.isfinite(self.at(SHIP if v["ground"] == "sea" else TANK, phase, a, p)) and (phase == 0 or land.footing(EXTRACTOR, land.cell(p)) != "Floods")
                        works += all(good(p) for p in v["places"])
                rich.append(works)
            if min(rich) < STILL_VENTS or max(rich) - min(rich) > 1:
                bad.append(f"own vents that work without sea legs: {' '.join(map(str, rich))} (at least {STILL_VENTS} for everybody, at most 1 apart)")
            self.say.each("still sea", bad, f"when the sea stands at {name} water, ships and hovercraft join all starts, and {' '.join(map(str, rich))} own vents work without sea legs")

    def court(self, fort):
        """The cell nearest to the middle of a fort that somebody reaches: in the middle itself often stands a tower."""
        land = self.land
        if "court" not in fort:
            off = land.disc(fort["middle"], fort["reach"] * 0.8)
            far = np.hypot(land.x - fort["middle"][0], land.z - fort["middle"][1])
            fort["court"] = land.cell(fort["middle"])
            for mover in (TANK, HOVER):
                fits = np.isfinite(np.minimum.reduce(self.times[mover, 0])) & land.level & ~land.barred[mover] & off
                if fits.any():
                    fort["court"] = int(np.where(fits, far, np.inf).argmin())
                    break
        return fort["court"]

    # ---- Vents and salvage ----

    def reach(self, ground, start, where):
        """Seconds from a start to a vent in the way that suits it: deep ones by ship at Flood, others by tank at Ebb, or by hovercraft where no tank gets."""
        if ground == "sea":
            return self.at(SHIP, 2, start, where)
        t = self.at(TANK, 0, start, where)
        return t if math.isfinite(t) else 1.5 * self.at(HOVER, 2, start, where)

    def choices(self, rule, what, own, limit):
        """
        The seed takes choice number n of a group for all starts at once, so each choice has to be fair by itself. own: for each start its
        things, each a list of seconds. Thing by thing in the order of the plan, because that is how the game puts them into groups.
        """
        worst = None
        for thing in range(len(own[0])):
            for n in range(min(len(o[thing]) for o in own)):
                t = [o[thing][n] for o in own]
                apart = max(t) - min(t) if not math.isfinite(max(t)) or max(t) - min(t) <= OWN_SLACK else max(t) / max(0.1, min(t)) - 1
                score = (max(t) - min(t) > OWN_SLACK, apart)
                if worst is None or score > worst[0]:
                    worst = score, t, thing, n
        if worst:
            _, t, thing, n = worst
            more = f", number {thing + 1}" * (len(own[0]) > 1) + (f", in choice {n + 1}, the least fair of {min(len(o[thing]) for o in own)}" if min(len(o[thing]) for o in own) > 1 else "")
            self.say.spread(rule, f"way to the own {what}{more}", t, limit, slack=OWN_SLACK)

    def wealth(self):
        say, count, kinds, plan = self.say, self.count, ("home", "field", "flats", "sea"), self.plan
        own = {k: [[[self.reach(k, n, p) for p in v["places"]] for v in plan["vents"] if v["start"] == n and v["ground"] == k] for n in range(count)] for k in kinds}
        fields = [[[self.reach("flats", n, p) for p in s["places"]] for s in plan["salvage"] if s["start"] == n] for n in range(count)]
        for rule, groups, least, what in (("own vents", own, VENTS_EACH, "own vents"), ("salvage", {"salvage": fields}, FIELDS_EACH, "own fields of salvage")):
            bad = []
            for k, all_ in groups.items():
                if len({len(o) for o in all_}) > 1:
                    bad.append(f"not everybody has equally many of kind {k}: {' '.join(str(len(o)) for o in all_)}")
                elif any(len({len(o[t]) for o in all_}) > 1 for t in range(len(all_[0]))):
                    bad.append(f"not everybody has equally many choices for {k}: {'; '.join(' '.join(str(len(t)) for t in o) for o in all_)}")
            total = [sum(len(all_[n]) for all_ in groups.values()) for n in range(count)]
            if min(total) < least:
                bad.append(f"every start needs at least {least} {what}, they have {' '.join(map(str, total))}")
            say.each(rule, bad, f"every start has {total[0]} {what} (at least {least})" + (": " + ", ".join(f"{len(own[k][0])} {k}" for k in kinds) if rule == "own vents" else f", and {sum(s is None for s, _ in self.salvage)} places belong to nobody"))
        for k in kinds:
            if all(own[k][n] for n in range(count)) and len({len(o) for o in own[k]}) == 1:
                self.choices("own vents", f"vent of kind {k}", own[k], OWN_VENTS)
        if all(fields) and len({len(o) for o in fields}) == 1:
            self.choices("salvage", "salvage", fields, OWN_SALVAGE)
        lost = []
        for name, ground, start, where in self.vents:
            if start is not None:
                times = [self.reach(ground, n, where) for n in range(count)]
                if times[start] > min(times) or not math.isfinite(times[start]):
                    lost.append(f"{name} at {place(where)} belongs to start {start + 1} ({times[start]:.0f} s), but start {int(np.argmin(times)) + 1} is there in {min(times):.0f} s" if math.isfinite(min(times)) else f"nobody gets to {name} at {place(where)}")
        say.each("first there", lost, "every start is the first at its own vents")
        fought = [v for v in self.vents if v[2] is None]
        if fought:
            t = np.sort([[self.reach(g, n, p) for _, g, _, p in fought] for n in range(count)], axis=1)
            say.spread("contested vents", f"way to the nearest of {len(fought)} places for vents that belong to nobody", t[:, 0], CONTESTED, slack=OWN_SLACK)
            part = np.zeros(count)                                          # a vent counts in parts for those who are there nearly as soon as the first
            for v in fought:
                times = np.array([self.reach(v[1], n, v[3]) for n in range(count)])
                if np.isfinite(times.min()):
                    how = np.exp((times.min() - times) / 12)
                    part += how / how.sum() / sum(o[0] == v[0] for o in fought)
            say.note("contested vents", f"what each start can hope for of those that belong to nobody: {' '.join(f'{v:.1f}' for v in part)}. On Great Delta a start with 0.9 came in last")
            say.note("contested vents", f"within {1.2 * self.usual:.0f} s: {' '.join(str(int((row < 1.2 * self.usual).sum())) for row in t)}")
        else:
            say.note("contested vents", "none in the plan")

    # ---- Ships ----

    def ships(self):
        land, say = self.land, self.say
        bad, told = [], []
        for p, (phase, _) in enumerate(PHASES):
            counts, known = [], {}
            for n in range(self.count):
                water = np.isfinite(self.times[SHIP, p][n])
                key = hash(water.tobytes())         # nearly always all fleets sail the same water
                if key not in known:
                    known[key] = nd.distance_transform_edt(~water) * 2 if water.any() else np.full(water.shape, np.inf)
                goals = [v[3] for v in self.vents if v[2] != n] + [s[1] for s in self.salvage] + [f["middle"] for f in self.forts] + [s[k] for m, s in enumerate(self.starts) if m != n for k in ("land", "front")]
                counts.append(sum(known[key].flat[land.cell(g)] < 70 for g in goals))
                if counts[-1] < TARGETS:
                    bad.append(f"at {phase} the ships of start {n + 1} have {counts[-1]} targets")
            told.append(f"{phase} {' '.join(map(str, counts))}")
        say.each("ship targets", bad, "vents, salvage, forts and bases within 70 m of the water that each start reaches: " + "; ".join(told))

        # Water that is wide enough for two ships, and what joins it.
        water = land.never[SHIP] & ~land.barred[SHIP]
        roomy = nd.distance_transform_edt(np.pad(water, 1, constant_values=True))[1:-1, 1:-1] >= STRAIT / 4
        parts, _ = label(roomy)
        off, near = nd.distance_transform_edt(~roomy, return_indices=True)
        belongs = parts[near[0], near[1]]
        sizes = np.bincount(parts.ravel())
        sizes[0] = 0
        sea, bad = int(sizes.argmax()), []
        for n, s in enumerate(self.starts):
            for key in ("sea", "harbour"):
                cell = land.cell(s[key])
                if self.waters.flat[cell] == self.sea_sizes.argmax() and (off.flat[cell] > 10 or belongs.flat[cell] != sea):
                    bad.append(f"the {'fleet' if key == 'sea' else 'harbour'} of start {n + 1} at {place(s[key])} only gets out to sea through water narrower than {STRAIT} m" + self.narrowest(water, cell, parts == sea))
        straits, blind = [], []
        pieces, _ = label(water & (off >= STRAIT / 4))
        for number, box in enumerate(nd.find_objects(pieces), 1):
            box = tuple(slice(max(0, a.start - 1), a.stop + 1) for a in box)
            piece = pieces[box] == number
            if piece.sum() < 6:
                continue
            touches = set(np.unique(belongs[box][nd.binary_dilation(piece, np.ones((3, 3))) & ~piece & water[box]])) - {0}
            spot = place((box[1].start + box[1].stop, box[0].start + box[0].stop))
            if sum(sizes[t] > 150 for t in touches) > 1:
                straits.append(spot)
            elif max(piece.shape) * 2 > 50 and touches:
                blind.append(spot)
        say.each("straits", bad, f"every harbour is joined to the sea by water at least {STRAIT} m wide" + (f"; {len(straits)} narrower straits elsewhere, at {' '.join(straits[:4])}" if straits else ""))
        if blind:
            say.note("dead ends", f"{len(blind)} creeks narrower than {STRAIT} m and longer than 50 m, where a ship cannot turn, at {' '.join(blind[:4])}")
        # Pools: deep at Ebb, but only the Flood joins them to the sea. Who is in there then waits for the next one.
        flood = np.isfinite(np.minimum.reduce(self.times[SHIP, 2]))
        pools = [n for n in np.unique(self.waters[flood]) if self.sea_sizes[n] >= 100 and n != self.sea_sizes.argmax()]
        say.note("dead ends", f"{len(pools)} pools hold ships back when the sea falls" + (", at " + " ".join(place([v * 2 for v in nd.center_of_mass(self.waters == n)[::-1]]) for n in pools[:4]) if pools else ""))

    def narrowest(self, water, cell, sea):
        """Where the best way out to sea is narrowest."""
        land = self.land
        wide = np.where(water, np.clip(4 * nd.distance_transform_edt(np.pad(water, 1, constant_values=True))[1:-1, 1:-1] - 2, 2, 60), 0).astype(np.int32)
        out = np.flatnonzero(sea & water & (wide >= STRAIT)).astype(np.int32)
        if not len(out):
            return ""
        before, best = _widest(land.steps[SHIP], water, wide, out, cell)
        way = [cell]
        while before[way[-1]] >= 0:
            way.append(before[way[-1]])
        spot = [w for w in way if best[w] == best[cell]][-1]
        return f" ({best[cell]} m at {place((spot % land.wide * 2 + 1, spot // land.wide * 2 + 1))})"

    # ---- Forts ----

    def walls(self):
        """Closes every gate and the weak side, and looks whether anybody still gets in. Then opens them one by one."""
        land, say = self.land, self.say
        if not self.forts:
            return
        plug, gap = 13, lambda weak: weak.get("wide", 20) / 2 + 6         # m around a gate with its towers, and around a weak side
        every = [(tuple(g), plug) for f in self.forts for g in [*f["gates"], *(b for b in f.get("breaches") or [] if not f.get("weak") or math.dist(b[:2], f["weak"]["place"]) > 16)]] + [(tuple(f["weak"]["place"]), gap(f["weak"])) for f in self.forts if f.get("weak")]
        doors, nearest, owner = np.zeros(land.ground.shape, bool), np.full(land.ground.shape, np.inf, np.float32), np.full(land.ground.shape, -1, np.int16)
        for n, (where, reach) in enumerate(every):              # where two lie close together each place belongs to the nearer one
            far = np.hypot(land.x - where[0], land.z - where[1])
            doors |= far < reach
            owner[far < nearest] = n
            nearest = np.minimum(far, nearest)
        outside = {m: land.fill(m, self.homes, doors | ~land.ever[m]) for m in (TANK, HOVER, FOOT)}
        keys = ("walls", "gates", "weak side", "room", "soldiers")
        bad, told = {k: [] for k in keys}, {k: [] for k in keys}
        for f in self.forts:
            name, cell, weak, kind = f["name"], self.court(f), f.get("weak"), 0 if f.get("great") else 1
            holes = [m for m in (TANK, HOVER) if outside[m].flat[cell]]
            if holes:
                bad["walls"].append(f"{name} is open: with gates and weak side closed a {'tank' if holes[0] == TANK else 'hovercraft'} still gets in, at about {self.hole(f, cell, doors, holes[0])}")
                continue
            near = land.disc(f["middle"], f["reach"] + 70)
            away = near & ~land.disc(f["middle"], f["reach"] + 38)          # past the raised ground around the wall: at Flood that is often an island, and nobody comes from there
            court = land.fill(TANK, [cell], doors | ~land.ever[TANK] | ~near)
            told["walls"].append(name)
            room = int((court & land.park & ~land.ramp).sum()) * 4
            told["room"].append(f"{name} {room} m2")
            if room < FORT_ROOM[kind]:
                bad["room"].append(f"{name} has {room} m2 of level ground inside, a {('great', 'small')[kind]} fort needs {FORT_ROOM[kind]}")

            def passes(mover, phase, where, reach):
                """Whether one gets from the land outside to the court through this one door, when the sea stands like that."""
                shut = doors & (owner != every.index((tuple(where), reach))) | land.closed(mover, phase) | ~near
                begin = np.flatnonzero(outside[mover] & away & ~shut)
                return len(begin) > 12 and bool(land.fill(mover, begin, shut).flat[cell])
            blind = [place(g) for g in f["gates"] if not passes(TANK, 0, g, plug)]
            if blind or not f["gates"] and not weak:
                bad["gates"].append(f"{name}: no tank gets in at Ebb through the gate at {' '.join(blind)}" if blind else f"{name} has no gate")
            told["gates"].append(f"{name} {len(f['gates'])}")
            if weak:
                tank = [passes(TANK, p, weak["place"], gap(weak)) for p in range(4)]
                ship = [any(np.isfinite(t[land.disc(weak["place"], 26)]).any() for t in self.times[SHIP, p]) for p in range(4)]
                over = passes(HOVER, 2, weak["place"], gap(weak)) or passes(FOOT, 2, weak["place"], gap(weak))
                yes = lambda v: " ".join("yes" if t else "no" for t in v)
                shown = f"tanks get in {yes(tank)}, ships get beside it {yes(ship)} (Ebb, Rising, Flood, Falling)"
                good = tank[0] and not tank[2] if weak["opens"] == "Ebb" else ship[2] and not ship[0] and not tank[0] and over
                told["weak side"].append(f"{name} opens at {weak['opens']}: {shown}")
                if not good:
                    bad["weak side"].append(f"{name} should open at {weak['opens']} only: {shown}{'' if over else ', and neither hovercraft nor soldiers get in there'}" + (self.dry_way(f, weak, cell, doors & (owner != every.index((tuple(weak["place"]), gap(weak)))) | ~near, np.flatnonzero(outside[TANK] & away)) if tank[2] else ""))
            walk = all(np.isfinite(self.times[FOOT, p][n].flat[cell]) for p in (0, 2) for n in range(self.count))
            glide = all(np.isfinite(self.times[HOVER, 2][n].flat[cell]) for n in range(self.count))
            if not walk or not glide:
                bad["soldiers"].append(f"{name}: {'hovercraft' if walk else 'soldiers'} of some start never get in")
            top = land.disc(f["middle"], f["reach"] + 12) & (land.kind == land.names.index("wall"))
            share = 100 * int((top & land.fill(FOOT, [cell], ~near)).sum()) // max(1, int(top.sum()))
            told["soldiers"].append(f"{name} {share}%")
            if top.any() and share < 50:
                bad["soldiers"].append(f"{name}: soldiers get onto {share}% of the wall")
        say.each("walls", bad["walls"], "closed except at gates and weak sides: " + ", ".join(told["walls"]))
        say.each("gates", bad["gates"], "tanks drive in through every gate at Ebb: " + ", ".join(told["gates"]))
        say.each("weak side", bad["weak side"], "; ".join(told["weak side"]) or "no fort has one")
        say.each("fort room", bad["room"], "level ground inside: " + ", ".join(told["room"]))
        say.each("fort access", bad["soldiers"], "soldiers and hovercraft of every start get in, and soldiers get onto the wall: " + ", ".join(told["soldiers"]))

    def dry_way(self, fort, weak, cell, shut, begin):
        """How tanks still get to a weak side at Flood: the lowest place on their way there is the one to dig deeper."""
        land = self.land
        shut = shut | land.closed(TANK, 2)
        ones = np.ones(land.ground.shape, np.int32)
        _, before = _drive(land.steps[TANK], shut, ones, ones, begin[~shut.flat[begin]].astype(np.int32), cell, True)
        way = [cell]
        while before[way[-1]] >= 0:
            way.append(before[way[-1]])
        spot = int(way[land.floor.flat[way].argmin()])
        return f"; at Flood tanks come to it over {place((spot % land.wide * 2 + 1, spot // land.wide * 2 + 1))}, {land.floor.flat[spot] / 1000:.1f} m high there (below 1.8 m the Flood stops them)"

    def hole(self, fort, cell, doors, mover):
        """Where a way comes through the wall of a fort that should be closed: its narrowest place near the wall."""
        land = self.land
        ones = np.ones(land.ground.shape, np.int32)
        _, before = _drive(land.steps[mover], doors | ~land.ever[mover], ones, ones, np.array(self.homes, np.int32), cell, True)
        way = [cell]
        while before[way[-1]] >= 0:
            way.append(before[way[-1]])
        way = np.array(way)
        way = way[land.disc(fort["middle"], fort["reach"] + 14).flat[way] & ~land.disc(fort["middle"], fort["reach"] * 0.4).flat[way]]
        if not len(way):
            return place(fort["middle"])
        spot = int(way[nd.distance_transform_edt(~land.barred[mover]).flat[way].argmin()])
        return place((spot % land.wide * 2 + 1, spot // land.wide * 2 + 1))

    # ---- Places where something is built or found ----

    def sites(self):
        land, say = self.land, self.say
        bad, close, wet, seabed = [], [], [], np.isfinite(np.minimum.reduce(self.times[SHIP, 2]))
        for name, ground, start, where in self.vents:
            cell = land.cell(where)
            footing = land.footing(EXTRACTOR, cell)
            site = land.site(EXTRACTOR, cell, water=footing == "Deep", legs=footing == "Floods")
            around = land.under(EXTRACTOR, cell, 3)
            free = around is not None and not (land.barred[SHIP] if footing == "Deep" else land.barred[TANK])[around].any()
            fits = {"home": ("Dry",), "sea": ("Deep",), "field": ("Dry", "Floods"), "flats": ("Floods",)}[ground]
            if site != "Fine":
                bad.append(f"no extractor can stand on {name} at {place(where)}: {site}")
            elif not free:
                bad.append(f"{name} at {place(where)} has no 6 m of free ground around it")
            elif footing not in fits:
                bad.append(f"{name} at {place(where)} is a vent of kind {ground}, but the ground there is {footing}")
            elif footing == "Floods" and len({bool(v) for v in (land.ground[land.under(EXTRACTOR, cell)] <= FLOOD - DRAFT).ravel()}) > 1:
                bad.append(f"{name} at {place(where)} lies half above and half below {(FLOOD - DRAFT) / 1000:.1f} m, so it is uneven when the sea stands at high water")
            elif (start is None or ground == "flats") and footing == "Floods" and land.ground[land.under(EXTRACTOR, cell)].max() <= FLOOD - DRAFT and not (seabed.flat[cell] and np.isfinite(min(t.flat[cell] for t in self.times[TANK, 0]))):
                bad.append(f"{name} at {place(where)} lies low, so a race for vents uses it, but ships at Flood or tanks at Ebb do not get there")
            elif footing == "Deep" and not seabed.flat[cell]:
                bad.append(f"no ship reaches {name} at {place(where)}")
        say.each("vent sites", bad, f"an extractor stands on all {len(self.vents)} places for vents, with free ground around")
        # Two choices of the same vent are never there together.
        spots = [(v["name"], n, p) for n, v in enumerate(self.plan["vents"]) for p in v["places"]]
        for a, (name, n, p) in enumerate(spots):
            close += [f"{name} at {place(p)} and {other} at {place(q)} are {math.dist(p, q):.0f} m apart" for other, m, q in spots[:a] if m != n and math.dist(p, q) < APART]
        say.each("vents apart", close, f"no two vents lie nearer than {APART} m")
        for start, where in self.salvage:
            cell = land.cell(where)
            if land.closed(TANK, 0).flat[cell] or land.ground.flat[cell] < WET_SALVAGE * 1000 and not land.ice.flat[cell] or not land.park.flat[cell] or not math.isfinite(min(self.at(t, 0, n, where) for t in (TANK, HOVER) for n in range(self.count))):
                wet.append(f"salvage at {place(where)} cannot be collected at Ebb (height {land.ground.flat[cell] / 1000:.1f} m)")
            elif FLOOD - DRAFT < land.ground.flat[cell] < FLOOD:
                wet.append(f"salvage at {place(where)} lies at {land.ground.flat[cell] / 1000:.1f} m, where no ship comes at Flood (at most {(FLOOD - DRAFT) / 1000:.1f} m)")
            elif land.ground.flat[cell] >= FLOOD:
                wet.append(f"salvage at {place(where)} lies at {land.ground.flat[cell] / 1000:.1f} m, where the sea never comes to bring it")
            wet += [f"salvage at {place(where)} lies on top of {v[0]}" for v in self.vents if math.dist(v[3], where) < SALVAGE_OFF]
        say.each("salvage dry", wet, f"all {len(self.salvage)} places for salvage are dry at Ebb and covered at Flood, away from vents")
        if land.bridges:
            self.over_bridges()

    def over_bridges(self):
        """Both ends of a bridge meet the land, and nobody is cut off for ever when they fall."""
        land, bad = self.land, []
        for b, on in zip(self.plan["bridges"], land.bridges):
            (ax, az), (bx, bz) = b["from"], b["to"]
            length = max(1, math.hypot(bx - ax, bz - az))
            ux, uz = (bx - ax) / length, (bz - az) / length
            ends = (ax - ux * 5, az - uz * 5), (bx + ux * 5, bz + uz * 5)
            shut = ~(on | land.disc(ends[0], 9) | land.disc(ends[1], 9)) | ~land.ever[TANK]
            if not land.fill(TANK, [land.cell(ends[0])], shut).flat[land.cell(ends[1])]:
                bad.append(f"no tank gets over {b['name']} from {place(b['from'])} to {place(b['to'])}")
        if self.main:
            deck, floor, above, hooks = land.deck, land.floor, land.above, land.hooks
            land.above = land.hooks = np.zeros(deck.shape, bool)
            land.deck, land.floor = np.zeros(deck.shape, bool), np.where(land.ice, ICE, land.ground).astype(np.int32)
            land.settle()
            left = land.fill(TANK, [self.homes[self.main[0]]], ~land.ever[TANK])
            land.deck, land.floor, land.above, land.hooks = deck, floor, above, hooks
            land.settle()
            bad += [f"when the bridges fall, start {n + 1} is cut off for good from start {self.main[0] + 1}: it needs a ford" for n in self.main if not left.flat[self.homes[n]] and math.isfinite(self.tank[self.main[0], n])]
        self.say.each("bridges", bad, f"tanks get over all {len(land.bridges)} bridges, and without them there is still a ford to every start")

    # ---- The land as a whole ----

    def look(self):
        land, say = self.land, self.say
        ebb, flood = 100 * float((land.ground > 0).mean()), 100 * float((land.ground > FLOOD).mean())
        fine = DRY[0][0] <= ebb <= DRY[0][1] and DRY[1][0] <= flood <= DRY[1][1]
        say.say("dry land", fine or bool(self.plan.get("wet")), f"at Ebb {ebb:.0f}% ({DRY[0][0]} to {DRY[0][1]}), at Flood {flood:.0f}% ({DRY[1][0]} to {DRY[1][1]}){'' if fine or not self.plan.get('wet') else ', on purpose'}; ships always sail on {100 * float(land.never[SHIP].mean()):.0f}%")
        shares = sorted(((100 * float((land.kind == k).mean()), name) for k, name in enumerate(land.names)), reverse=True)
        say.say("ground", sum(s >= 1 for s, _ in shares) >= 4, "kinds: " + ", ".join(f"{name} {s:.0f}%" for s, name in shares if s >= 1) + " (at least 4)")
        high = 100 * float((land.ground > TOP * 1000).mean())
        say.say("heights", high <= TOP_SHARE and land.ground.max() < 34000, f"{high:.2f}% above {TOP:.0f} m (at most {TOP_SHARE}%), the highest point {land.ground.max() / 1000:.1f} m; safe from the great wave (9.6 m) {100 * float((land.ground > 9600).mean()):.0f}%")
        # Turned and mirrored. A quarter turn only fits a square, so for that the middle of the map is measured.
        def square(f):
            side = min(f.shape)
            top, left = (f.shape[0] - side) // 2, (f.shape[1] - side) // 2
            return f[top:top + side, left:left + side]
        whole = lambda f: f
        turns = (("90", square, lambda f: np.rot90(f)), ("180", whole, lambda f: f[::-1, ::-1]), ("270", square, lambda f: np.rot90(f, 3)), ("left and right", whole, lambda f: f[:, ::-1]), ("top and bottom", whole, lambda f: f[::-1]))
        rough = land.ground[:land.high // 8 * 8, :land.wide // 8 * 8].reshape(land.high // 8, 8, land.wide // 8, 8).mean((1, 3))
        shape = np.digitize(rough, [-1100, 0, FLOOD, 9600])          # deep, shallow, flats, dry, hills: what the eye knows a coast by, from far away
        found = []
        for name, cut, turn in turns:
            k, g, s = cut(land.kind), cut(land.ground), cut(shape)
            cells = float(((k == turn(k)) & (np.abs(g - turn(g)) < 500)).mean())
            chance = float(((np.bincount(s.ravel(), minlength=5) / s.size) ** 2).sum())        # so much is the same anyway
            found.append((name, cells, (float((s == turn(s)).mean()) - chance) / max(1e-6, 1 - chance)))
        say.say("looks", all(a < ALIKE and b < SHAPES[self.count > 2] for _, a, b in found), f"like itself when turned or mirrored, cell by cell and in the shape of the coast from afar (below {100 * ALIKE:.0f} and {100 * SHAPES[self.count > 2]:.0f}%): " + ", ".join(f"{n} {100 * a:.0f} and {100 * b:.0f}%" for n, a, b in found))
        if self.count > 2 and max(b for _, _, b in found) > SHAPES[2]:
            say.note("looks", f"over {100 * SHAPES[2]:.0f}% of the same shape: look at the picture whether one sees that the land repeats itself")

    # ---- The score of a place ----

    def places(self):
        """Who is first at every cell: tanks at Ebb and hovercraft at Flood. And one number for each start."""
        land, say, count = self.land, self.say, self.count
        self.race, shares = {}, []
        for mover, phase, dry in ((TANK, 0, 0), (HOVER, 2, FLOOD)):
            stack = np.stack(self.times[mover, phase])
            self.race[mover, phase] = first = np.where(np.isfinite(stack.min(0)), stack.argmin(0), -1)
            there = (land.ground > dry) & (first >= 0)
            shares.append(np.bincount(first[there], minlength=count) / max(1, there.sum()) * 100)
        bad, (low, high) = [], TERRITORY
        for s, what, group in ((shares[0], "by tank at Ebb", self.main), (shares[1], "by hovercraft at Flood", range(count))):
            mean = np.mean([s[n] for n in group]) if len(group) else 0
            bad += [f"start {n + 1} is first on {s[n]:.0f}% of the dry land {what}, the mean is {mean:.0f}%" for n in group if not low * mean <= s[n] <= high * mean]
        say.each("territory", bad, f"dry land that each start reaches first: by tank at Ebb {' '.join(f'{v:.0f}' for v in shares[0])}%, by hovercraft at Flood {' '.join(f'{v:.0f}' for v in shares[1])}%")
        # Vents and salvage are shared out by how much sooner each start is there: who comes a second later still has nearly half of it.
        times = np.array([[self.reach(g, n, p) for n in range(count)] for _, g, _, p in self.vents]).reshape(-1, count)
        extra = np.array([[self.reach("flats", n, p) for n in range(count)] for _, p in self.salvage]).reshape(-1, count)
        first = lambda t: " ".join(map(str, np.bincount(t[np.isfinite(t.min(1))].argmin(1), minlength=count)))
        say.note("first at", f"places for vents {first(times)}, for salvage {first(extra)}")
        weight = np.array([1 / len(v["places"]) for v in self.plan["vents"] for _ in v["places"]] + [0.4 / len(s["places"]) for s in self.plan["salvage"] for _ in s["places"]])
        pull = 1 / np.maximum(3, np.concatenate([times, extra])) ** 2
        reached = pull.sum(1) > 0
        wealth = (weight[reached, None] * pull[reached] / pull[reached].sum(1, keepdims=True)).sum(0)
        room = np.where(self.island, 2 * shares[1], shares[0] + shares[1])
        exposure = ((self.usual / self.press) ** 2).sum(1)
        part = lambda v, up: (np.maximum(np.array(v, float), 1e-6) / np.mean(v)) ** up if np.mean(v) > 0 else np.ones(count)
        self.score = 100 * part(wealth, 0.4) * part(room, 0.2) * part(exposure, -0.25) * (part(1 / self.to_fort, 0.15) if self.to_fort is not None else 1)
        table = lambda v: " ".join(f"{x / np.mean(v) * 100:.0f}" for x in v) if np.mean(v) > 0 else "none"
        say.note("score parts", f"100 is the mean. Wealth in reach {table(wealth)}; land {table(room)}; exposure {table(exposure) if exposure.any() else 'none'} (more is worse)" + (f"; way to the fortress {table(self.to_fort)}" if self.to_fort is not None and np.isfinite(self.to_fort).all() else ""))
        say.spread("score", "score of the place (wealth, land, exposure, way to the fortress)", self.score, SCORE, unit="", more_is_better=True)


def place(p):
    return f"({p[0]:.0f}, {p[1]:.0f})"


# ---- Files ----

def read(name):
    """A map from NAME.rules.npz and NAME.plan.json, or one of the game: NAME.land and NAME.json."""
    if Path(f"{name}.plan.json").exists() or not Path(f"{name}.land").exists():
        data = np.load(f"{name}.rules.npz")
        return data["height"], data["kind"], json.loads(Path(f"{name}.plan.json").read_text(encoding="utf-8"))
    raw = Path(f"{name}.land").read_bytes()
    if raw[8:10] != b"\x1f\x8b":                    # the form of the game: back into that of pack.py
        with tempfile.TemporaryDirectory() as folder:
            subprocess.run([Path(__file__).parent / "tight.sh", "plain", Path(f"{name}.land").resolve(), folder], check=True)
            raw = (Path(folder) / Path(f"{name}.land").name).read_bytes()
    wide, high = struct.unpack("<HH", raw[4:8])
    body = gzip.decompress(raw[8:])
    height = np.cumsum(np.frombuffer(body[:wide * high * 2], "<i2").reshape(high, wide).astype(np.int32), axis=1) / 1000
    return height, np.frombuffer(body[wide * high * 2:], np.uint8).reshape(high, wide), as_plan(json.loads(Path(f"{name}.json").read_text(encoding="utf-8")), height)


def as_plan(plan, height):
    """The plan of a map of the game in the words of a big one. Its vents have no kinds, so the ground gives them."""
    m = lambda p: [p[0] / 1000, p[1] / 1000]
    def kind_of(p):
        h = height[int(p[1] // 2), int(p[0] // 2)]
        return "sea" if h < -1.1 else "flats" if h < 1.8 else "home" if min(math.dist(p, m(s["land"])) for s in plan["starts"]) < 80 else "field"
    vents = [{"name": name, "ground": kind_of(m(v["places"][0][0])), "start": side if len(v["names"]) > 1 else None, "places": [m(p[side]) for p in v["places"]]}      # that of the first side speaks for all
             for v in plan["vents"] for side, name in enumerate(v["names"])]
    forts = [{"name": f["name"], "great": f.get("great", False), "middle": m(f["place"]), "reach": f["reach"] * 2 + 2, "gates": [m(g) for g in f.get("gates", [])],
              **({"weak": {"place": m(f["weak"][0]["place"]), "opens": f["weak"][0]["phase"]}} if f.get("weak") else {})} for f in plan.get("forts") or []]
    return {"title": plan["title"], "about": plan["about"], "players": len(plan["starts"]), "size": [height.shape[1] * 2, height.shape[0] * 2], "wet": plan.get("wet", False),
            "starts": [{k: m(v) if isinstance(v, list) else v for k, v in s.items()} for s in plan["starts"]], "vents": vents, **({"forts": forts} if forts else {}),
            "salvage": [{"start": side if len(group[0]) > 1 else None, "places": [m(p[side]) for p in group]} for group in plan["salvage"] for side in range(len(group[0]))],
            "lands": plan.get("lands") or [], "bridges": [{"name": b["name"], "from": m(b["from"]), "to": m(b["to"]), "wide": b["wide"] / 1000, "deck": b["deck"] / 1000, **{k: True for k in ("high", "crane", "solid") if b.get(k)}} for b in plan.get("bridges") or []]}


def faults(height, kind, plan):
    """What is missing or impossible in the plan itself, before anything is measured."""
    bad = [f"'{k}' is missing" for k in ("title", "starts", "vents", "salvage", "size") if k not in plan]
    if bad:
        return bad
    high, wide = kind.shape
    if height.shape != kind.shape or [wide * 2, high * 2] != [int(v) for v in plan["size"]]:
        bad.append(f"the plan says {plan['size']} m, height is {height.shape[1] * 2} x {height.shape[0] * 2} m and kind {wide * 2} x {high * 2} m")
    if not np.isfinite(height).all():
        bad.append("some heights are no numbers")
    if kind.max() >= sum(1 for _ in (ROOT / "data/game/ground.csv").open(encoding="utf-8")) - 1:
        bad.append(f"there is no kind of ground {kind.max()}")
    count = len(plan["starts"])
    if plan.get("players", count) != count or count < 2:
        bad.append(f"{plan.get('players')} players and {count} starts: there must be one for each, and at least two")
    spots = [(f"start {n + 1} {k}", s.get(k)) for n, s in enumerate(plan["starts"]) for k in ("land", "sea", "harbour", "front")]
    for thing in ("vents", "salvage"):
        for n, v in enumerate(plan[thing]):
            v.setdefault("start", None)
            name = v.get("name", f"{thing} {n}")
            if v["start"] is not None and v["start"] not in range(count):
                bad.append(f"{name} belongs to start {v['start']}, but in the plan they are numbered 0 to {count - 1}")
            if not v.get("places"):
                bad.append(f"{name} has no place")
            if thing == "vents" and v.get("ground") not in ("home", "sea", "field", "flats"):
                bad.append(f"{name} is of the unknown kind {v.get('ground')}")
            spots += [(name, p) for p in v.get("places") or []]
    for f in plan.get("forts") or []:
        if not {"name", "middle", "reach", "gates"} <= f.keys() or f.get("weak") and (f["weak"].get("opens") not in ("Ebb", "Flood") or "place" not in f["weak"]):
            bad.append(f"fort {f.get('name')} needs a name, middle, reach and gates, and a weak side needs a place and opens at Ebb or Flood")
            continue
        spots += [(f["name"], p) for p in [f["middle"], *f["gates"], *([f["weak"]["place"]] if f.get("weak") else [])]]
    return bad + [f"{name} lies at {p}, outside the map" for name, p in spots if not p or not (0 <= p[0] < wide * 2 and 0 <= p[1] < high * 2)]


def check(height, kind, plan, quiet=False):
    """Everything about one map. Gives the report, and the measures for a picture."""
    report, plan = Report(quiet), json.loads(json.dumps(plan))         # its own copy: some measures are kept in it
    bad = faults(height, kind, plan)
    report.each("plan", bad, f"{plan.get('title')}: {len(plan.get('starts', []))} starts on {kind.shape[1] * 2} x {kind.shape[0] * 2} m")
    return report, None if bad else Check(height, kind, plan, report).run()


# ---- A picture of who is where first ----

COLOURS = ((214, 69, 65), (66, 133, 200), (236, 178, 46), (106, 168, 79), (155, 95, 192), (238, 130, 60), (64, 178, 170), (222, 120, 170))


def picture(found, path):
    """Four phases of the tide: whose tanks are first at each place, paler whose hovercraft where no tank gets, and the ways to the nearest starts."""
    from PIL import Image, ImageDraw, ImageFont
    land, count, edge = found.land, found.count, 26
    size = 790
    scale = size / max(land.high, land.wide)                  # points for each cell
    wide, high = round(land.wide * scale), round(land.high * scale)
    sheet = Image.new("RGB", (2 * wide + 30, 2 * (high + edge) + 48), (24, 26, 30))
    draw = ImageDraw.Draw(sheet)
    font, big = ImageFont.load_default(15), ImageFont.load_default(20)
    dz, dx = np.gradient(land.ground / 1000)
    light = np.clip(0.80 - 0.22 * dx - 0.22 * dz, 0.35, 1.15)
    colours = np.array([COLOURS[n % len(COLOURS)] for n in range(count)] + [(120, 120, 120)], float)
    hovers = np.stack(found.times[HOVER, 2])
    hover_first = np.where(np.isfinite(hovers.min(0)), hovers.argmin(0), -1)
    for p, (phase, tick) in enumerate(PHASES):
        left, top = 10 + (p % 2) * (wide + 10), edge + (p // 2) * (high + edge)
        tanks = np.stack(found.times[TANK, p])
        first = np.where(np.isfinite(tanks.min(0)), tanks.argmin(0), -1)
        wet = (land.water(tick) > land.ground) & ~(land.deck & ~land.hooks) & ~(land.ice & (tick < ICE_BREAKS))
        base = np.where(wet[..., None], np.array((58, 84, 112)), np.array((176, 170, 156))) * np.where(wet, 0.9, light)[..., None]
        tint = lambda who, much: base * (1 - much[..., None]) + colours[who] * np.where(wet, 0.8, light)[..., None] * much[..., None]
        show = np.where((first >= 0)[..., None], tint(first, np.full(first.shape, 0.62)), tint(hover_first, np.where(hover_first >= 0, 0.22, 0.0)))
        who = np.where(first >= 0, first, hover_first)
        border = np.zeros(who.shape, bool)
        border[1:] |= who[1:] != who[:-1]
        border[:, 1:] |= who[:, 1:] != who[:, :-1]
        show[border] = show[border] * 0.35
        for name, colour in (("wall", (40, 36, 34)), ("block", (70, 64, 60))):
            show[land.kind == land.names.index(name)] = colour
        sheet.paste(Image.fromarray(np.clip(show, 0, 255).astype(np.uint8)).resize((wide, high), Image.LANCZOS), (left, top))
        spot = lambda q: (left + q[0] / 2 * scale, top + q[1] / 2 * scale)
        for a in range(count):
            near = sorted((b for b in range(count) if b != a), key=lambda b: found.press[a, b])[:2]
            for b in near:
                if a > b and a in sorted((c for c in range(count) if c != b), key=lambda c: found.press[b, c])[:2]:
                    continue                                    # drawn already from the other end
                goal = land.cell(found.starts[b]["land"])
                mover, q = (TANK, p) if math.isfinite(found.times[TANK, p][a].flat[goal]) else (HOVER, 2)
                if not math.isfinite(found.times[mover, q][a].flat[goal]):
                    continue
                way = land.trail(mover, q, found.starts[a]["land"], goal)
                line = [spot((c % land.wide * 2 + 1, c // land.wide * 2 + 1)) for c in way]
                if mover == TANK:
                    draw.line(line, (20, 20, 20), 5)
                    draw.line(line, (255, 255, 255), 2)
                else:
                    for n in range(0, len(line) - 1, 12):
                        draw.line(line[n:n + 7], (255, 255, 255), 2)
                x, y = line[len(line) // 2]
                text = f"{found.times[mover, q][a].flat[goal]:.0f} s"
                draw.rectangle((x - 2, y - 9, x + draw.textlength(text, font) + 3, y + 10), (20, 20, 20))
                draw.text((x, y - 9), text, (255, 255, 255), font)
        for name, ground, start, where in found.vents:
            x, y = spot(where)
            draw.ellipse((x - 5, y - 5, x + 5, y + 5), COLOURS[start % len(COLOURS)] if start is not None else (255, 255, 255), (0, 0, 0), 2)
        for start, where in found.salvage:
            x, y = spot(where)
            draw.rectangle((x - 4, y - 4, x + 4, y + 4), COLOURS[start % len(COLOURS)] if start is not None else (255, 255, 255), (0, 0, 0))
        for f in found.forts:
            (x, y), r = spot(f["middle"]), f["reach"] / 2 * scale
            draw.ellipse((x - r, y - r, x + r, y + r), None, (255, 240, 120), 3 if f.get("great") else 1)
            for g in f["gates"]:
                x, y = spot(g)
                draw.ellipse((x - 3, y - 3, x + 3, y + 3), (255, 240, 120))
            if f.get("weak"):
                x, y = spot(f["weak"]["place"])
                draw.line((x - 5, y - 5, x + 5, y + 5), (255, 90, 60), 3)
                draw.line((x - 5, y + 5, x + 5, y - 5), (255, 90, 60), 3)
        for n, s in enumerate(found.starts):
            x, y = spot(s["land"])
            draw.ellipse((x - 14, y - 14, x + 14, y + 14), COLOURS[n % len(COLOURS)], (0, 0, 0), 3)
            draw.text((x, y), str(n + 1), (0, 0, 0), big, anchor="mm")
        draw.text((left, top - 23), f"{phase if p % 2 == 0 else 'half ' + phase}, water {land.water(tick) / 1000:.1f} m", (240, 240, 240), big)
    draw.text((10, sheet.height - 42), "Colour: whose tanks are first there; pale: whose hovercraft, where no tank gets. White line: way of a tank, dashed: only hovercraft. Circle: vent, square: salvage (white: nobody's).", (220, 220, 220), font)
    draw.text((10, sheet.height - 22), "Yellow ring: fort, dots: its gates, red cross: its weak side.   Score: " + "   ".join(f"{n + 1}: {v:.0f}" for n, v in enumerate(found.score)), (220, 220, 220), font)
    sheet.save(path)
    return path


# ---- Does the checker see what it should? ----

def made_up(count=4, **wrong):
    """
    A map that is fair because every start has the same piece of it, like the pieces of a cake: a great fort in the middle, bases in a ring,
    hills between them, the sea around. Only the kinds of ground and the land in the corners are left to chance. It is no map to play on.
    wrong: what to spoil, see BROKEN. The place of a thing is (outwards from the middle, sideways) for one start.
    """
    ring = wrong.get("ring") or (175 if count == 4 else 341)
    size = 2 * (ring + 165)
    kinds = [r["id"] for r in csv.DictReader((ROOT / "data/game/ground.csv").open(encoding="utf-8"))]
    z, x = np.mgrid[0:size // 2, 0:size // 2] * 2.0 + 1 - size / 2
    cut, begin = math.tau / count, 0 if count == 4 else math.tau / 16
    r, turn = np.hypot(x, z), np.arctan2(z, x) - begin
    piece = np.floor(turn / cut + 0.5).astype(int) % count
    a = (turn + cut / 2) % cut - cut / 2
    u, v = r * np.cos(a), r * np.sin(a)
    dice = np.random.default_rng(5)
    clouds = lambda soft: (lambda f: f / f.std())(nd.gaussian_filter(dice.standard_normal(x.shape), soft))
    mix = lambda one, other, t: one + (other - one) * np.clip(t, 0, 1)
    mine = lambda n: piece == n
    corner, flats = clouds(14), clouds(16)
    h = np.where(r < ring + 84, 1.0, np.where(r < ring + 150, -5.0, np.where(corner > (0.1 if count == 4 else 0.0), 4.5, np.where(corner > -0.6, 1.2, -5.0))))
    h = np.where((r < ring + 84) & (np.hypot(u - ring, v) > 84), h + np.clip(0.9 * flats, -0.4, 2.6) * np.clip((r - ring + 20) / 12, 0, 1) * np.clip((np.abs(v) - 108) / 12, 0, 1), h)       # low dunes, where nobody wants anything
    home, reach = np.hypot(u - ring, v), np.where(mine(2) & bool(wrong.get("small")), 56, 82)
    h = np.where(home < reach, 5.0, h)
    half = np.where(mine(1) & bool(wrong.get("narrow")), 9, 20)
    h = np.where((np.abs(u - ring) < half) & (np.abs(v) > reach - 18) & (np.abs(v) < reach + 18), mix(5.0, 1.0, (np.abs(v) - reach + 18) / 36), h)     # two ways up
    h = np.where((u > ring + 82) & (np.abs(v) < 60) & (r < ring + 140), -5.0, h)
    along, off = r * np.cos(np.abs(a) - cut / 2), r * np.abs(np.sin(np.abs(a) - cut / 2))
    if not wrong.get("flat"):
        h = np.where((off < 5) & (along > ring * math.cos(cut / 2) - 20) & (r < ring + 90), 17.0, h)       # a ridge between neighbours hides who comes around it
    # The fort: a round wall with a gate for every start, and a gap whose ground the Flood covers.
    court = 3.6
    h = np.where(r < 66, mix(court, 1.0, (r - 42) / 24), h)
    kind = np.array([kinds.index(k) for k in ("sand", "grass", "gravel", "packed")])[np.digitize(np.zeros_like(x) + r if wrong.get("mirror") else clouds(9), [60, 160, 230] if wrong.get("mirror") else [-0.6, 0, 0.6])]
    wall = (r > 36) & (r < 43)
    doors = [n if count == 4 else 2 * n + 0.5 for n in range(4)]         # with eight starts each gate lies between two of them
    beside = lambda n: np.where(np.cos(turn - n * cut) > 0, np.abs(np.sin(turn - n * cut)) * r, 999)
    gap = (beside(0.5 if count == 4 else 1.5) < 7) & (r > 16)
    gates = wall & (np.minimum.reduce([beside(n) for n in doors]) < 7)
    h = np.where(gap & (r < 66), mix(court, 2.3 if wrong.get("dry gap") else 1.0, (r - 18) / 14), h)
    if wrong.get("dry gap"):
        h = np.where(gap & (r < 100), np.maximum(h, 2.3), h)
    h = np.where(wall & ~gates & ~gap, court + (4 if wrong.get("high wall") else 1.2), h)
    kind = np.where(wall & ~gates & ~gap, kinds.index("wall"), kind)
    spot = lambda n, out, side: [round(size / 2 + math.cos(begin + n * cut) * out - math.sin(begin + n * cut) * side, 1), round(size / 2 + math.sin(begin + n * cut) * out + math.cos(begin + n * cut) * side, 1)]
    each = range(count)
    plan = {"title": "Made up", "about": "For the self-test.", "players": count, "size": [size, size],
            "starts": [{"land": spot(n, ring, 0), "sea": spot(n, ring + 125, 25), "harbour": spot(n, ring + 104, 0), "front": spot(n, ring - 46, 0), "landReach": 42, "seaReach": 24} for n in each],
            "vents": [{"name": f"{ground} {n + 1}", "ground": ground, "start": n, "places": [spot(n, ring + o, s) for o, s in places]} for n in each for ground, places in (("home", [(44, -44)]), ("field", [(-70, 80), (-76, 70)]), ("flats", [(-74, -66)]), ("sea", [(115, -50)]))]
                     + [{"name": "Fort Vent", "ground": "field", "start": None, "places": [spot(0, 0, 0)]}] + [{"name": f"Outer {n + 1}", "ground": "sea", "start": None, "places": [spot(n + 0.5, ring + 118, 0)]} for n in each],
            "salvage": [{"start": n, "places": [spot(n, ring + o, s)]} for n in each for o, s in ((-97, 0), (-34, 102))],
            "forts": [{"name": "Middle Fort", "great": True, "style": "north", "middle": [size / 2, size / 2], "reach": 45, "gates": [spot(n, 40, 0) for n in doors], "weak": {"place": spot(0.5 if count == 4 else 1.5, 40, 0), "opens": "Ebb", "how": "a gap that the Flood covers"}}],
            "bridges": [], "lands": [["Flats", "Dry at Ebb"]]}
    kind = np.where(h > 9, kinds.index("rock"), kind)
    return h.astype(np.float32), kind.astype(np.uint8), plan, dict(x=x + size / 2, z=z + size / 2, u=u, v=v, r=r, a=a, piece=piece, home=home, ring=ring, spot=spot, kinds=kinds, off=off, wall=wall, home_of=staticmethod(lambda n: np.hypot(x + size / 2 - spot(n, ring, 0)[0], z + size / 2 - spot(n, ring, 0)[1])), gap=beside(0.5 if count == 4 else 1.5))


def spoil(how):
    """A map with one thing changed after it was made."""
    def do(count=4):
        h, kind, plan, g = made_up(count)
        out = how(h, kind, plan, type("Pieces", (), g))
        return out or (h, kind, plan)
    return do


def _set(field, where, value):
    field[where] = value


def _move(thing, key, place_):
    thing[key] = place_


def _moat(h, g, bridge=None, plan=None):
    """Deep water all around the base of start 2."""
    h[:] = np.where(g.home_of(1) < 140, np.minimum(h, -4 + 0.45 * np.maximum(0, np.abs(g.home_of(1) - 116) - 6)), h)       # with gentle banks for hovercraft
    if bridge:
        a, b = g.spot(1, g.ring, -92), g.spot(1, g.ring, -140)
        plan["bridges"].append({"name": "The Bridge", "from": a, "to": b, "wide": 16, "deck": bridge})


def _fence(h, kind, g):
    """Houses all around the base of start 2 with one gap."""
    kind[(g.piece == 1) & (g.home > 104) & (g.home < 112) & (g.r < g.ring + 90) & ~((np.abs(g.u - g.ring) < 18) & (g.v > 0))] = g.kinds.index("block")


def _lake(h, g, gap=0):
    """A dam around the harbour of start 3."""
    x, z = g.spot(2, g.ring + 104, 0)
    far = np.hypot(g.x - x, g.z - z)
    h[(far > 26) & (far < 34) & (h < 0) & ~((np.abs(g.v) < gap / 2) & (g.u > g.ring + 104))] = 1.0


# What is spoiled, the rule that has to say so, and how to do it.
BROKEN = [
    ("a base with deep water all around it", "cut off", spoil(lambda h, k, p, g: _moat(h, g))),
    ("vents that all lie under the Flood", "still sea", spoil(lambda h, k, p, g: [v.update(places=[list(q) for f in p["vents"] if f["start"] == 1 and f["ground"] == "flats" for q in f["places"]]) for v in p["vents"] if v["start"] == 1 and v["ground"] in ("home", "field")] and None)),
    ("a harbour filled up with sand", "harbour", spoil(lambda h, k, p, g: _set(h, (g.piece == 1) & (g.u > g.ring + 60) & (g.home < 135) & (h < 0), 0.5))),
    ("a harbour behind a dam", "harbour", spoil(lambda h, k, p, g: _lake(h, g))),
    ("a harbour whose way out is 8 m wide", "straits", spoil(lambda h, k, p, g: _lake(h, g, 8))),
    ("a field vent 60 m further away", "own vents", spoil(lambda h, k, p, g: _move(p["vents"][5], "places", [g.spot(1, g.ring - 125, 60), g.spot(1, g.ring - 120, 66)]))),
    ("only the second choice of a vent far away", "own vents", spoil(lambda h, k, p, g: p["vents"][5]["places"].__setitem__(1, g.spot(1, g.ring - 125, 60)))),
    ("a start with one vent less", "own vents", spoil(lambda h, k, p, g: p["vents"].pop(5) and None)),
    ("a start with one vent less, for the game", "game form", spoil(lambda h, k, p, g: p["vents"].pop(5) and None)),
    ("salvage missing for one start", "salvage", spoil(lambda h, k, p, g: p["salvage"].pop(1) and None)),
    ("starts in the wrong order", "clockwise", spoil(lambda h, k, p, g: p["starts"].insert(1, p["starts"].pop(2)))),
    ("a vent nearer to another start", "first there", spoil(lambda h, k, p, g: (_move(p["vents"][1], "places", p["vents"][5]["places"]), _move(p["vents"][5], "places", g.spot(0, 0, 0) and [g.spot(0, g.ring - 70, 80), g.spot(0, g.ring - 76, 70)])) and None)),
    ("a hole in the wall of the fort", "walls", spoil(lambda h, k, p, g: (_set(k, g.wall & (g.piece == 2) & (g.off < 5), g.kinds.index("sand")), _set(h, g.wall & (g.piece == 2) & (g.off < 5), 3.6)) and None)),
    ("a gate that is walled up", "gates", spoil(lambda h, k, p, g: _set(k, g.wall & (g.piece == 1) & (np.abs(g.v) < 8), g.kinds.index("wall")))),
    ("a weak side that stays open at Flood", "weak side", lambda count=4: made_up(count, **{"dry gap": True})[:3]),
    ("a weak side that never opens", "weak side", spoil(lambda h, k, p, g: _set(k, g.wall & (g.gap < 9), g.kinds.index("wall")))),
    ("a weak side said to open at Flood", "weak side", spoil(lambda h, k, p, g: _move(p["forts"][0]["weak"], "opens", "Flood"))),
    ("a fort full of houses", "fort room", spoil(lambda h, k, p, g: _set(k, (g.r > 8) & (g.r < 36) & (np.abs(g.v) > 3) & (g.gap > 6), g.kinds.index("block")))),
    ("a wall that soldiers cannot climb", "fort access", lambda count=4: made_up(count, **{"high wall": True})[:3]),
    ("a ramp 18 m wide", "ramps", lambda count=4: made_up(count, narrow=True)[:3]),
    ("a base too small", "base", lambda count=4: made_up(count, small=True)[:3]),
    ("a base full of houses", "town", spoil(lambda h, k, p, g: _set(k, (g.piece == 1) & (g.home < 80) & (g.home > 20) & (np.abs(g.v) % 16 < 4), g.kinds.index("block")))),
    ("only one way into a base", "ways in", spoil(lambda h, k, p, g: _fence(h, k, g))),
    ("a front on a slope", "front", spoil(lambda h, k, p, g: _move(p["starts"][1], "front", g.spot(1, g.ring - 82, 0)))),
    ("a front behind the command", "guard", spoil(lambda h, k, p, g: _move(p["starts"][1], "front", g.spot(1, g.ring + 58, 0)))),
    ("reeds around one base", "neighbours", spoil(lambda h, k, p, g: _set(k, (g.piece == 1) & (h < 3) & (h > 0), g.kinds.index("reeds")))),
    ("reeds around one base, for the fort", "fortress", spoil(lambda h, k, p, g: _set(k, (g.piece == 1) & (h < 3) & (h > 0), g.kinds.index("reeds")))),
    ("a poor and slow place", "score", spoil(lambda h, k, p, g: (_set(k, (g.piece == 1) & (h < 3) & (h > 0), g.kinds.index("reeds")), [_move(v, "places", [g.spot(0, g.ring - 20 - 30 * n, 20 - 40 * n)]) for n, v in enumerate(p["vents"][4:7])]) and None)),
    ("two vents side by side", "vents apart", spoil(lambda h, k, p, g: _move(p["vents"][-1], "places", [[v + 14 for v in p["vents"][-2]["places"][0]]]))),
    ("a vent on a slope", "vent sites", spoil(lambda h, k, p, g: _set(h, np.hypot(g.x - p["vents"][6]["places"][0][0], g.z - p["vents"][6]["places"][0][1]) < 5, 2.2))),
    ("salvage in deep water", "salvage dry", spoil(lambda h, k, p, g: _move(p["salvage"][2], "places", [g.spot(1, g.ring + 120, -20)]))),
    ("a bridge and no ford", "bridges", spoil(lambda h, k, p, g: _moat(h, g, 1.3, p))),
    ("a bridge that is too high", "bridges", spoil(lambda h, k, p, g: _moat(h, g, 6.0, p))),
    ("a mountain above the camera", "heights", spoil(lambda h, k, p, g: _set(h, (g.off < 7) & (h > 9), 31.0))),
    ("far too much sea", "dry land", spoil(lambda h, k, p, g: _set(h, g.r > g.ring + 84, -5.0))),
    ("one kind of ground everywhere", "ground", spoil(lambda h, k, p, g: _set(k, ~g.wall, g.kinds.index("sand")))),
    ("the same land four times", "looks", lambda count=4: (lambda h, k, p, g: (np.maximum(np.maximum(h, h[::-1]), np.maximum(h[:, ::-1], h[::-1, ::-1])) * 0 + np.where(g["r"] > g["ring"] + 150, 4.5, np.where(g["home"] > 84, np.round(h), h)), k, p))(*made_up(count, mirror=True))),
    ("no ships out of a harbour full of sand", "ship targets", spoil(lambda h, k, p, g: _set(h, (g.piece == 1) & (g.u > g.ring + 60) & (g.home < 135) & (h < 0), 0.5))),
    ("dams on both sides of a harbour", "sailing", spoil(lambda h, k, p, g: _set(h, (g.piece == 1) & (g.off < 12) & (g.r > 50) & (h < 2.2), 2.2))),
    ("a base that is hard to reach has no neighbours", "nearby", spoil(lambda h, k, p, g: _fence(h, k, g))),
    ("nobody's vents only beside starts 4 and 1", "contested vents", spoil(lambda h, k, p, g: p["vents"].__delitem__(slice(-4, -1)))),
    ("a small fort at the door of start 1", "small forts", spoil(lambda h, k, p, g: p["forts"].append({"name": "Door Fort", "great": False, "middle": g.spot(0, g.ring - 95, 20), "reach": 20, "gates": []}))),
    ("a start whose land nobody can leave", "territory", spoil(lambda h, k, p, g: _moat(h, g))),
    ("a start outside the map", "plan", spoil(lambda h, k, p, g: _move(p["starts"][1], "land", [-5, 100]))),
]


def self_test(folder=None):
    """The fair map must pass, each spoiled one must be told by the right rule, and the maps of the game must give the numbers that the game itself prints."""
    begun, failed = time.time(), 0
    def tell(good, text):
        nonlocal failed
        failed += not good
        print(f"  {'ok   ' if good else 'WRONG'} {text}", flush=True)
    for count in (4, 8):
        h, kind, plan, _ = made_up(count)
        t = time.time()
        report, found = check(h, kind, plan, quiet=True)
        tell(not report.broken, f"a fair map with {count} starts passes ({plan['size'][0]} m, {time.time() - t:.0f} s)")
        for line in report.lines:
            if line.startswith("WRONG"):
                print("          " + line)
        if folder and found:
            print("        " + str(picture(found, f"{folder}/made-up-{count}.ways.png")))
    h, kind, plan, g = made_up(4)
    _moat(h, type("Pieces", (), g))
    plan["starts"][1]["island"] = True
    report, _ = check(h, kind, plan, quiet=True)
    tell("cut off" not in report.broken, "the same base with deep water all around it may be cut off when the plan calls it an island")
    h, kind, plan, g = made_up(4)
    h = np.where((g["gap"] < 9) & (g["r"] > 14) & (g["r"] < 84), np.minimum(h, np.maximum(-2, 3.6 - 0.28 * (g["r"] - 14))), h)        # a channel from the flats through the gap
    plan["forts"][0]["weak"]["opens"] = "Flood"
    report, _ = check(h, kind, plan, quiet=True)
    tell(not {"weak side", "walls", "gates"} & set(report.broken), "a water gate that opens at Flood: " + next(text for text in report.lines if " weak side:" in text)[6:])
    h, kind, plan, _ = made_up(8, ring=859)
    t = time.time()
    check(h, kind, plan, quiet=True)
    tell(time.time() - t < 90, f"the largest map, {kind.shape[1]} x {kind.shape[0]} cells with 8 starts, takes {time.time() - t:.0f} s")
    for what, rule, make in BROKEN:
        report, found = check(*make()[:3], quiet=True)
        line = next((text for text in report.lines if text.startswith(f"WRONG {rule}:")), "")
        others = [r for r in dict.fromkeys(report.broken) if r != rule]
        tell(rule in report.broken, f"{what}: {line[6:170] if line else f'NOT SEEN by the rule {rule}'}" + (f"   (also {', '.join(others)})" if others else ""))
    # What `dotnet run -c Release --project src/SpeedTest -- check` printed on December 25, 2026: tank from base to base, level ground of both sides, shortest way in.
    for name, seconds, level, way in (("bay", 75, (29400, 28824), 434), ("malacca", 73, (30892, 29984), 401), ("nile-delta", 72, (33820, 32680), 447), ("wadden-sea", 61, (32660, 32196), 371), ("white-sea", 58, (30244, 31692), 357)):
        report, found = check(*read(ROOT / "data/maps" / name), quiet=True)
        tank, room = [int(found.tank[0, 1]), int(found.tank[1, 0])], tuple(found.level_room)
        ways = found.found_ways[0][0][0][0]
        tell(tank == [seconds] * 2 and room == level and ways == way, f"{name} as the game measures it: tank {tank[0]} and {tank[1]} s ({seconds}), level ground {room[0]} and {room[1]} m2 ({level[0]} and {level[1]}), shortest way in {ways} m ({way})")
    print(f"{'The checker sees everything it should' if not failed else f'{failed} tests failed'} ({time.time() - begun:.0f} s)")
    return 1 if failed else 0


def main(words):
    names = [w for w in words if not w.startswith("--")]
    if "--self-test" in words:
        return self_test(names[0] if names else None)
    if len(names) != 1:
        print(__doc__)
        return 2
    begun = time.time()
    report, found = check(*read(names[0]))
    if found and "--pictures" in words:
        print(f"  wrote {picture(found, names[0] + '.ways.png')}")
    print(f"{'All rules are kept' if not report.broken else f'{len(report.broken)} lines WRONG, in: ' + ', '.join(dict.fromkeys(report.broken))} ({time.time() - begun:.0f} s)")
    return 1 if report.broken else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
