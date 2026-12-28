"""Palms, bananas and ferns: long leaves that spring from one place."""
import numpy as np

from shape import UP, Plant, unit


def frond(plant, level, foot, turn, rise, long_, wide, droop, tile, sky, luck, w, teeth=12, lift=0.30, sway=1.0, tip=0.10, belly=0.45, light=0.5, twist=0.0):
    """One leaf along a bow, folded at its rib like a roof. rise: the angle at its foot. teeth: leaflets on each side, from near."""
    out = np.array([np.cos(turn), 0, np.sin(turn)])
    side = np.array([-np.sin(turn), 0, np.cos(turn)])
    steps = teeth if level == 0 else 3 if level == 1 else 2
    t = np.linspace(0, 1, steps + 1)
    angle = rise - droop * t ** 1.25
    fine = np.linspace(0, 1, 33)
    a = rise - droop * fine ** 1.25
    bow = np.cumsum(np.concatenate([[[0, 0, 0]], (np.cos(a)[:, None] * out + np.sin(a)[:, None] * UP)[:-1] / 32]), 0) * long_
    rib = foot + np.stack([np.interp(t, fine, bow[:, i]) for i in range(3)], 1)
    ahead = np.cos(angle)[:, None] * out + np.sin(angle)[:, None] * UP
    flat = np.cross(side, ahead) * -1
    flat = flat * np.sign(flat[:, 1:2] + 1e-6)
    half = wide * 0.5 * np.clip(np.sin(np.pi * np.clip(t, 0.0, 1) ** (np.log(0.5) / np.log(belly))) ** 0.7 + tip * t, 0.10, 1)
    place, normal, uv, colour, faces = [], [], [], [], []
    shade = sky * (0.42 + 0.58 * np.clip(t * 2.2, 0, 1))

    def point(p, n, u, v, s):
        place.append(p); normal.append(n); uv.append((tile + 0.5 + u * 0.48, 1 - np.clip(v, .01, .99))); colour.append((s, luck, sway * (0.15 + 0.85 * v), 1))
        return len(place) - 1
    # As one body the crown is lit like a ball.
    round_ = [unit(flat[n] * (1 - light) + light * unit(out * (0.35 + t[n]) + UP * (1.1 - 1.1 * t[n]))) for n in range(steps + 1)]
    ribs = [point(rib[n], round_[n], 0, t[n], shade[n]) for n in range(steps + 1)]
    for s in (-1, 1):
        lean = twist * s
        edge = [rib[n] + s * side * half[n] - flat[n] * half[n] * (lift + lean) for n in range(steps + 1)]
        bright = [unit(round_[n] + 0.38 * s * side) for n in range(steps + 1)]
        if level == 0 and teeth > 4:
            # Leaflets: each a thin triangle that points forward.
            for n in range(steps):
                m = n + 0.5
                half_ = np.interp(m, range(steps + 1), half)
                at = rib[n] * 0.5 + rib[n + 1] * 0.5
                tip_ = at + s * side * half_ * 1.06 + ahead[n] * long_ / steps * 1.15 - flat[n] * half_ * (lift + lean + plant.dice.uniform(-.06, .10))
                k = point(tip_, bright[n], s, min(1, (n + 1.6) / steps), min(1, shade[n] * 1.12))
                faces.append((ribs[n], ribs[n + 1], k))
        else:
            k = [point(edge[n], bright[n], s * half[n] / (wide * 0.5), t[n], min(1, shade[n] * 1.08)) for n in range(steps + 1)]
            for n in range(steps):
                faces.append((ribs[n], ribs[n + 1], k[n + 1]))
                if n or half[0] > 0.12 * wide:
                    faces.append((ribs[n], k[n + 1], k[n]))
    plant.add(np.array(place), np.array(normal), np.array(uv), np.array(colour), [*foot, w], faces)


def palm(seed, level, tile, bark, high, stem, fronds, long_, wide, lean=0.0, bow=1.0, rise=(1.25, -0.35), droop=(1.15, 1.5), dry=None, dry_count=3, fruit=None, teeth=12, foot_flare=1.7, lift=0.30, belly=0.45, rings=0.9):
    """A stem that bows and a crown on it. rise: the angle of the youngest and the oldest leaf."""
    plant = Plant(seed)
    dice = np.random.default_rng(seed + 100)
    t = np.linspace(0, 1, (8, 4, 2)[level])
    path = np.stack([lean * high * t ** (1 + 0.8 * bow), -0.5 + (high + 0.5) * t, 0.10 * lean * high * np.sin(t * 3)], 1)
    plant.tube(path, stem * np.interp(t, [0, .06, .2, 1], [foot_flare, 1.2, 1.0, 0.72]), (8, 5, 3)[level], bark, sky=np.linspace(0.75, 0.40, len(t)), sway=0.0, rough=0.05 if level == 0 else 0, repeat=rings)
    top = path[-1] + [0, 0.05, 0]
    turns, lengths = dice.uniform(-.22, .22, fronds + dry_count), dice.uniform(0.86, 1.10, fronds + dry_count)
    luck, twist = dice.random(fronds + dry_count), dice.uniform(-.12, .12, fronds + dry_count)
    keep = level < 2
    for n in range(fronds):
        old = n / max(1, fronds - 1)
        goes = n % 5 in (1, 3) and old < 0.95  # two of five are not there from far away
        if goes and not keep:
            continue
        w = (0.0 if goes else 1.12) if level == 1 else 1.0
        up = rise[0] + (rise[1] - rise[0]) * old ** 0.85
        frond(plant, level, top + [0, 0.25 * (1 - old), 0], n * 2.39996 + turns[n], up, long_ * lengths[n] * (0.80 + 0.20 * np.sin(np.pi * min(1, old * 1.3 + .1))) * (1.12 if level == 2 else 1), wide * (1.3 if level == 2 else 1), droop[0] + (droop[1] - droop[0]) * (1 - old), tile,
              0.98 - 0.42 * old ** 1.3, luck[n], w, teeth, lift=lift, belly=belly, twist=twist[n])
    if dry is not None and level < 2:
        for n in range(dry_count):
            k = fronds + n
            frond(plant, level, top - [0, .15, 0], n * 2.2 + turns[k] * 3, -0.75 - 0.4 * luck[k], long_ * 0.72 * lengths[k], wide * 0.75, 0.7, dry, 0.62, luck[k], 1.0 if level == 0 else 0.0, max(6, teeth // 2), lift=0.6)
    if fruit is not None and level < 2:
        for n in range(6 if level == 0 else 3):
            a = n * 2.4 + 0.5
            r = fruit[2]
            plant.blob(top + [np.cos(a) * (stem + r * 0.7), -0.30 - r * fruit[3], np.sin(a) * (stem + r * 0.7)], np.array([r, r * fruit[3], r]), 0, fruit[0], lambda p: np.full(len(p), fruit[1]), lumps=0.05, w=1.0 if level == 0 else 0.0)
    return plant


def tuft(seed, level, tile, fronds, long_, wide, rise=(1.2, 0.5), droop=(1.2, 1.6), teeth=0, stem=None, lift=0.2, belly=0.5, spread=0.1, tip=0.1, sky=(0.98, 0.55)):
    """Leaves straight out of the ground: ferns, bananas, agaves, tufts of grass."""
    plant = Plant(seed)
    dice = np.random.default_rng(seed + 100)
    base = np.array([0, 0.0, 0])
    if stem:
        high, thick, bark = stem
        plant.tube([[0, -.4, 0], [0, high * .5, 0], [0, high, 0]], [thick * 1.2, thick, thick * 0.6], (7, 4, 3)[level], bark, sky=[.5, .6, .5], repeat=0.4)
        base = np.array([0, high * 0.95, 0])
    for n in range(fronds):
        old, r = n / max(1, fronds - 1), dice.random(4)
        goes = n % 2 == 1
        if goes and level == 2:
            continue
        turn = n * 2.39996 + r[0] * 0.6
        foot = base + spread * np.array([np.cos(turn), 0, np.sin(turn)]) * np.sqrt(old)
        frond(plant, level if teeth else max(1, level), foot, turn, rise[0] + (rise[1] - rise[0]) * old, long_ * (0.75 + 0.45 * r[1]), wide * (1.5 if level == 2 else 1), droop[0] + (droop[1] - droop[0]) * r[2], tile, sky[0] + (sky[1] - sky[0]) * old, r[3],
              (0.0 if goes else 1.3) if level == 1 else 1.0, teeth, lift=lift, belly=belly, tip=tip)
    return plant
