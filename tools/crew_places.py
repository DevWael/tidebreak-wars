#!/usr/bin/env python3
"""Development only: does everybody in game/Dressing.Places.cs stand on a floor, with air around him, and does each lamp touch the model?

  tools/crew_places.py [NAME ...]             names what is wrong
  tools/crew_places.py --repair [NAME ...]    and moves it to the nearest good place

A man is 1.8 m high. Who stands on the base of a turning gun must be clear of it wherever it points."""
import re, sys
from pathlib import Path

import numpy as np

import deck_places

here = Path(__file__).resolve().parents[1]
source = here / 'game/Dressing.Places.cs'
Levels = (0.5, 0.9, 1.25, 1.6)


def nearest(tris, p):
    """How far a place is from the model, and where that is."""
    if not len(tris):
        return 99, p
    a, b, c = tris[:, 0], tris[:, 1], tris[:, 2]
    ab, ac, w = b - a, c - a, p - a
    n = np.cross(ab, ac)
    size = (n * n).sum(1)
    safe = np.where(size > 1e-12, size, 1)
    u, v = (np.cross(w, ac) * n).sum(1) / safe, (np.cross(ab, w) * n).sum(1) / safe
    spots = [np.where(((size > 1e-12) & (u >= 0) & (v >= 0) & (u + v <= 1))[:, None], a + u[:, None] * ab + v[:, None] * ac, 999)]
    for s, e in ((a, b), (b, c), (c, a)):
        m = e - s
        spots.append(s + np.clip(((p - s) * m).sum(1) / np.maximum((m * m).sum(1), 1e-12), 0, 1)[:, None] * m)
    spots = np.concatenate(spots)
    far = np.linalg.norm(spots - p, axis=1)
    return float(far.min()), spots[far.argmin()]


class Model:
    def __init__(self, name):
        self.tris, self.part = deck_places.triangles(name)
        self.part = self.part.astype(int)
        found = re.search(rf'new\("{name}", [\d.f]+, [\d.f]+, new\(([^)]*)\)', (here / 'game/BuildingModels.cs').read_text())
        self.axle = [float(n.strip().rstrip('f')) for n in found[1].split(',')] if found else None

    def near(self, p, reach=3.2):
        low, top = self.tris.min(1), self.tris.max(1)
        return ((low[:, 0] < p[0] + reach) & (top[:, 0] > p[0] - reach) & (low[:, 2] < p[2] + reach) & (top[:, 2] > p[2] - reach))

    def wrong(self, x, y, z, part, room=0.2):
        """0 where he stands well; else how badly, and why."""
        floor, _ = deck_places.height(self.tris, self.part, x, z, y + 0.45)
        if abs(floor - y) > 0.12:
            return 3, floor, f'floor at {floor:.2f}'
        edge = sum(abs(deck_places.height(self.tris, self.part, x + dx, z + dz, y + 0.45)[0] - floor) > 0.25 for dx, dz in ((0.2, 0), (-0.2, 0), (0, 0.2), (0, -0.2)))
        mine = self.near((x, y, z), 0.6)
        tris = self.tris[mine]
        inside = [h for h in Levels if nearest(tris, np.array([x, floor + h, z]))[0] < room]
        if inside:
            return 2, floor, f'in something at {inside} m'
        if self.axle and part == 0 and (self.part == 1).any():
            gun = self.tris[self.part == 1]
            for turn in np.radians(range(0, 360, 20)):
                dx, dz = x - self.axle[0], z - self.axle[2]
                at = np.array([self.axle[0] + dx * np.cos(turn) - dz * np.sin(turn), 0, self.axle[2] + dx * np.sin(turn) + dz * np.cos(turn)])
                if any(nearest(gun, at + [0, floor + h, 0])[0] < room for h in Levels):
                    return 1.5, floor, f'the gun goes through him, turned {np.degrees(turn):.0f}'
        return (1, floor, 'over the edge') if edge else (0, floor, '')


    def round(self, x, y, z):
        """Whether the floor goes on all the way round the axle of the gun."""
        reach, start = np.hypot(x - self.axle[0], z - self.axle[2]), np.arctan2(z - self.axle[2], x - self.axle[0])
        base = self.tris[self.part == 0]
        for turn in np.radians(range(0, 360, 30)):
            a, b = self.axle[0] + reach * np.cos(start + turn), self.axle[2] + reach * np.sin(start + turn)
            if abs(deck_places.height(base, np.zeros(len(base)), a, b, y + 0.45)[0] - y) > 0.15:
                return False
        return True


def number(v):
    text = f'{v:.2f}'.rstrip('0').rstrip('.')
    return ('0' if text == '-0' else text) + ('f' if '.' in text else '')


def main():
    repair, names = '--repair' in sys.argv, [a for a in sys.argv[1:] if not a.startswith('--')]
    lines, count = source.read_text().split('\n'), 0
    for n, line in enumerate(lines):
        found = re.match(r'\s*\["([\w-]+)"\] = new', line)
        if not found or names and found[1] not in names:
            continue
        model = Model(found[1])

        def man(m):
            nonlocal count
            words = m[2].split(', ')
            v = [float(w.rstrip('f')) for w in words]
            (x, y, z), part = v[:3], int(v[4]) if len(v) > 4 else 0
            walks = m[1] == 'Walks' and len(v) > 6
            if m[1] in ('Sits', 'Loads', 'Serves'):
                return m[0]    # they have something in their hands
            if walks:
                way = [(v[0] + (v[5] - v[0]) * t, v[2] + (v[6] - v[2]) * t) for t in np.linspace(0, 1, 13)]
                bad = [model.wrong(a, y, b, part) for a, b in way]
                worst = max(bad)
            else:
                worst = model.wrong(x, y, z, part)
            if worst[0] == 0:
                return m[0]
            count += 1
            print(f'{found[1]}: {m[1]} {m[2]}: {worst[2]}', end='')
            if not repair:
                print()
                return m[0]
            if walks:
                # the longest clear part of the way, or of one beside it
                side = np.array([-(v[6] - v[2]), v[5] - v[0]])
                side = side / max(np.hypot(*side), 1e-6)
                best = (0, None)
                for off in sorted(np.arange(-1.2, 1.21, 0.15), key=abs):
                    good, run = [model.wrong(a + side[0] * off, y, b + side[1] * off, part)[0] == 0 for a, b in way], []
                    for k in range(14):
                        if k < 13 and good[k]:
                            run.append(k)
                        else:
                            if len(run) - abs(off) * 2 > best[0]:
                                best = (len(run) - abs(off) * 2, (off, run[0], run[-1]))
                            run = []
                if best[1]:
                    off, a, b = best[1]
                    (p, q), (r, s) = ((way[k][0] + side[0] * off, way[k][1] + side[1] * off) for k in (a, b))
                    if np.hypot(r - p, s - q) > 1.5:
                        floor = np.mean([model.wrong(p + (r - p) * t, y, q + (s - q) * t, part)[1] for t in np.linspace(0, 1, 6)])
                        now = f'new(Duty.Walks, {number(p)}, {number(floor + 0.02)}, {number(q)}, {words[3]}, {words[4]}, {number(r)}, {number(s)})'
                        print(' ->', now)
                        return now
            spots = sorted(((dx, dz) for dx in np.arange(-1.8, 1.81, 0.15) for dz in np.arange(-1.8, 1.81, 0.15) if dx * dx + dz * dz < 3.3), key=lambda d: d[0] ** 2 + d[1] ** 2)
            tried = []
            for a, b in ([(x, z)] if not walks else way[::4]):
                for dx, dz in spots:
                    bad = model.wrong(a + dx, y, b + dz, part, 0.26)
                    tried.append((bad[0], np.hypot(dx, dz), a + dx, bad[1], b + dz))
                    if bad[0] == 0:
                        break
            bad, far, a, floor, b = min(tried)
            if bad and model.axle and part == 0 and not walks:    # then he goes round with the gun, if the floor lets him
                with_it = [(np.hypot(dx, dz), x + dx, z + dz) for dx, dz in spots if model.wrong(x + dx, y, z + dz, 1, 0.24)[0] == 0 and model.round(x + dx, y, z + dz)]
                if with_it:
                    _, a, b = min(with_it)
                    now = f'new(Duty.{m[1]}, {number(a)}, {number(model.wrong(a, y, b, 1)[1] + 0.02)}, {number(b)}, {words[3] if len(words) > 3 else 0}, 1)'
                    print(' ->', now, 'with the gun')
                    return now
            if bad >= worst[0]:
                print(' -> no better place')
                return m[0]
            now = f'new(Duty.{"Stands" if walks else m[1]}, {number(a)}, {number(floor + 0.02)}, {number(b)}, ' + ', '.join(words[3:5] if len(words) > 3 else ['0']) + ')'
            print(' ->', now, f'({bad})' if bad else '')
            return now

        def lamp(m):
            nonlocal count
            words = m[1].split(', ')
            p, part = np.array([float(w.rstrip('f')) for w in words[:3]]), int(words[6]) if len(words) > 6 else 0
            far, at = nearest(model.tris, p)
            if far < 0.22:
                return m[0]
            count += 1
            at = at + (p - at) / far * 0.06
            now = f'new({", ".join(map(number, at))}, {", ".join(words[3:])})'
            print(f'{found[1]}: lamp {m[1]}: {far:.2f} m from the model', f'-> {now}' if repair else '')
            return now if repair else m[0]

        line = re.sub(r'new\(Duty\.(\w+), ([^)]*)\)', man, line)
        lines[n] = re.sub(r'(?<=Lamps: \[).*?(?=\])', lambda m: re.sub(r'new\(([^)]*)\)', lamp, m[0]), line)
    if repair:
        source.write_text('\n'.join(lines))
    print(count, 'wrong')


if __name__ == '__main__':
    main()
