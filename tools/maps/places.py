"""
Finds the places for vents and salvage on a big map: the same seconds from every start to its own things, and vents that belong
to nobody where two neighbours get there equally soon. A map calls it in plan():

    find = Finder(w, r, h, kind, out, starts)
    find.own("home", 9, gap=36)...          one place for each start, see there
    find.between([...]), find.near([...]), find.salvage(...), find.finish()

starts are those of the map module, out is the plan so far. r needs the fields of big.homes, "level" and "court" of the forts.
"""
import math
from concurrent.futures import ThreadPoolExecutor

import numpy as np
from scipy import ndimage as nd

import check_big
from big import fair_flats, guard_fronts
from land import cells
from pack import KINDS


class Finder:
    def __init__(self, w, r, h, kind, out, starts, soft=()):
        """soft: kinds of ground on which no vent may lie, such as mangrove."""
        self.out, self.starts, self.h, self.kind = out, starts, h, kind
        self.land = land_ = check_big.Land(h, kind, out)
        self.tank, self.ship, self.hover = self.ways((check_big.TANK, 0, "land"), (check_big.SHIP, 2, "sea"), (check_big.HOVER, 1, "land"))
        room = lambda fits: nd.distance_transform_edt(np.pad(fits, 1))[1:-1, 1:-1] * 2
        free = land_.park & (land_.tall == 0) & ~nd.binary_dilation(land_.ramp, np.ones((9, 9))) & ~np.isin(kind, [KINDS.index(k) for k in soft])
        never, deep = land_.never[check_big.TANK] & (h > 3), land_.never[check_big.SHIP]
        base, harbour, court = cells(r["base"], w), cells(r["basin"], w), cells(r["court"].astype(np.float32), w) > 0.5
        fort = cells(r["level"], w) > 0.02
        sea, field, flats, home = deep & (harbour < 0.05), free & never & (base < -3) & ~fort, free & (h < 1.6) & (h > 0.1) & ~fort, free & never & (base > 6)
        self.small = room(flats) > 5
        self.fits = {"sea": room(sea) > 17, "field": room(field) > 17, "flats": nd.minimum_filter(flats, check_big.EXTRACTOR[0] + 6), "home": room(home) > 9, "yard": nd.minimum_filter(free & court, check_big.EXTRACTOR[0] + 6), "any": nd.minimum_filter(field | flats, check_big.EXTRACTOR[0] + 8)}
        self.far = np.full(h.shape, np.inf)                              # metres to the nearest place that is taken
        self.take([s[k] for s in starts for k in ("land", "harbour", "front")])
        self.middle = np.mean([s["land"] for s in starts], 0)

    def ways(self, *wanted):
        """Seconds from every start to every cell, for each row of mover, phase and "land" or "sea". The searches do not hold Python up, so they run side by side."""
        for mover, phase, _ in wanted:
            self.land.cost(mover, phase), self.land.closed(mover, phase)
        with ThreadPoolExecutor(4) as pool:
            got = list(pool.map(lambda j: self.land.drive(*j).reshape(self.h.shape), [(m, p, s[k]) for m, p, k in wanted for s in self.starts]))
        return [np.stack(got[n:n + len(self.starts)]) for n in range(0, len(got), len(self.starts))]

    def apart(self, gap):
        return self.far > gap

    def take(self, places):
        for q in places:
            self.far = np.minimum(self.far, np.hypot(self.land.x - q[0], self.land.z - q[1]))

    def spot(self, n):
        return [float(self.land.x.flat[n]), float(self.land.z.flat[n])]

    def own(self, ground, wanted, gap, within=0.05, lead=0.85, inward=0.0, small=False, by=None):
        """One place for each start, all about equally many seconds away, or None. inward: how much a place nearer to the middle of the map is liked. by: for each start a place, and how near and how far from it (metres) its own may lie."""
        times, count = self.ship if ground == "sea" else self.tank, len(self.starts)
        cand, best = [], None
        far = (self.small if small else self.fits[ground]) & self.apart(gap)
        for n in range(count):
            at = np.flatnonzero(far & (times[n] < wanted * 2) & (times[n] < np.delete(times, n, 0).min(0) * lead))
            x, z = self.land.x.flat[at], self.land.z.flat[at]
            if by:
                (bx, bz), least, most = by[0][n], *by[1:]
                there = (np.hypot(x - bx, z - bz) > least) & (np.hypot(x - bx, z - bz) < most)
                at, x, z = at[there], x[there], z[there]
            like = inward * np.hypot(x - self.middle[0], z - self.middle[1]) / 1000 + 0.12 * np.sin(x / 17 + n) * np.cos(z / 13)
            if ground == "sea":         # hovercraft take the vents at sea before the first ship is built: better a place that those of the neighbours reach late
                like = like + np.clip(self.hover[n].flat[at] / np.delete(self.hover, n, 0).min(0).flat[at] - 0.7, 0, 1.5)
            cand.append((at, times[n].flat[at], like))
        for t in np.arange(wanted * 0.6, wanted * 1.8, wanted * 0.02):
            picks = []
            for at, seconds, like in cand:
                good = np.abs(seconds - t) < max(t * within, 1.0)
                if not good.any():
                    break
                picks.append(int(at[np.where(good, np.abs(seconds - t) / t + like, 99).argmin()]))
            if len(picks) == count and (best is None or abs(t - wanted) < best[0]):
                best = abs(t - wanted), t, picks
        if best is None:
            print(f"no {ground} for all starts near {wanted} s", [(len(c[1]), f"{c[1].min():.0f}-{c[1].max():.0f}" if len(c[1]) else "none") for c in cand])
            return None
        print(f"{ground}: {best[1]:.0f} s for {wanted:.0f}")
        got = [self.spot(p) for p in best[2]]
        self.take(got)
        return got

    def vents(self, ground, title, wanted, gap, choices=1, more=0.25, **k):
        """An own vent for each start. choices: how many places the seed can choose from, each `more` further away."""
        got = [g for g in (self.own(ground, wanted * (1 + more * n), gap, **k) for n in range(choices)) if g]
        for n, s in enumerate(self.starts):
            if got:
                self.out["vents"].append({"name": f"{s['name']} {title} Vent", "ground": ground, "start": n, "places": [g[n] for g in got]})

    def between(self, rows, wanted=56):
        """Vents between two starts: name, the numbers of both from 0 on, ground."""
        for name, a, b, ground in rows:
            late, early = np.maximum(self.tank[a], self.tank[b]), np.minimum(self.tank[a], self.tank[b])
            others = np.delete(self.tank, (a, b), 0).min(0)
            with np.errstate(invalid="ignore"):
                good = self.fits[ground] & self.apart(35) & (late < early * 1.12) & (others > late)
                cost = np.where(good, np.abs(late - wanted) + 1.5 * (late - early), 1e9)
            if not good.any():
                print("no place for", name)
                continue
            p = self.spot(int(cost.argmin()))
            print(name, p, f"{late.flat[self.land.cell(p)]:.0f} s")
            self.add(name, ground, p)

    def add(self, name, ground, p):
        self.take([p])
        self.out["vents"].append({"name": name, "ground": "field" if ground in ("yard", "any") else ground, "start": None, "places": [p]})

    def near(self, rows, reach=90):
        """Vents at places drawn by hand: name, (x, z), ground. They take the nearest ground that fits."""
        for name, place, ground in rows:
            far = np.hypot(self.land.x - place[0], self.land.z - place[1])
            good = self.fits[ground] & self.apart(36) & (far < reach)
            if good.any():
                self.add(name, ground, self.spot(int(np.where(good, far, 1e9).argmin())))
            else:
                print("no place for", name)

    def salvage(self, own, free, lead=0.85, beside=None):
        """own: seconds of the fields of each start. lead: how much sooner than anybody else it is there: with 0.98 one start of Coral Isles lost its fields to a neighbour, and 32 of 40 duels. free: places of those for nobody; the seed takes one of two near each. beside: the own vents on the flats: the first field lies in sight of whoever takes that vent, and the others on the same beach. On Ember Island starts whose field lay further away had 1200 instead of 5000 after three minutes, and lost."""
        for k, wanted in enumerate(own):
            got = self.own("flats", wanted, 24, within=0.06, lead=lead, inward=0.25, small=True, by=(beside, 40, 175 if k else 76) if beside else None)
            for n in range(len(self.starts)):
                if got:
                    self.out["salvage"].append({"start": n, "places": [got[n]]})
        for place in free:
            found = []
            for px, pz in (place, (place[0] + 70, place[1] + 50)):
                far = np.hypot(self.land.x - px, self.land.z - pz)
                good = self.small & (far < 75) & self.apart(28)
                if good.any():
                    found.append(self.spot(int(np.where(good, far, 1e9).argmin())))
                    self.take(found[-1:])
            if found:
                self.out["salvage"].append({"start": None, "places": found})
            else:
                print("no salvage at", place)

    def even_flats(self, apart=0.045, wish={}):
        """Moves the own vents on the flats to where they are fair, before the salvage is laid beside them, and tells where they are. finish() must then leave them there."""
        fair_flats(self.out, self.h, self.kind, apart=apart, wish=wish, room=check_big.EXTRACTOR[0] + 6)
        got = [v["places"][0] for v in sorted((v for v in self.out["vents"] if v["ground"] == "flats" and v["start"] is not None), key=lambda v: v["start"])]
        self.take(got)
        return got

    def finish(self, least=34, apart=0.045, wish={}, flats=True):
        guard_fronts(self.out, self.h, self.kind, least=least)
        if flats:
            fair_flats(self.out, self.h, self.kind, apart=apart, wish=wish, room=check_big.EXTRACTOR[0] + 6)
        return self.out
