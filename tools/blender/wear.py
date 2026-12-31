"""What years do to a machine: plates that are not all the same, rust that runs down from seams, salt and weed at the water, oil, soot at the muzzles, bare metal on
the ways of boots. Only for models that ask for it:

    m.worn = wear.ship(soot=[((x, y, z), reach)])        a hull in the sea
    m.worn = wear.aircraft(...)                          thin plates, oil behind the engines, soot at the exhausts
    m.worn = wear.gun(...)                               stands in the rain on the shore
"""
import numpy as np

from make_models import lattice, noise, smooth


def _with(base, more):
    return {**base, **more}


def ship(**more):
    return _with(dict(plates=1.7, tone=0.13, joints=0.22, rust=0.75, salt=0.55, sea=1.2, oil=0.35, boots=0.35, soot=[]), more)


def aircraft(**more):
    return _with(dict(plates=0.9, tone=0.10, rust=0.0, salt=0.0, sea=None, oil=0.6, wind=True, joints=0.24, boots=0.2, soot=[]), more)


def gun(**more):
    return _with(dict(plates=1.4, tone=0.12, joints=0.20, rust=0.7, salt=0.0, sea=None, oil=0.3, boots=0.4, soot=[], mud=0.6), more)


RUST, DARK = np.array([0.36, 0.145, 0.045]), np.array([0.17, 0.070, 0.028])


def put_on(model, s, name, rgb, rough, metal, lit, soft):
    """rgb, rough and metal of one piece, worn. soft: it is cloth, glass, wood: that only gets dirty."""
    how = model.worn
    P, up = s.P, s.N[1]
    wall, roof = np.clip(1 - np.abs(up) * 1.15, 0, 1), smooth(0.45, 0.85, up)
    open_ = ~lit
    if not soft:
        # Each plate came from another roll and was painted on another day.
        size = how["plates"]
        flat = np.stack([np.floor(P[..., 0] / size + 0.31), np.floor(P[..., 1] / (size * 0.7) + 0.17), np.floor(P[..., 2] / (size * 1.35))], -1)
        rgb = rgb * (1 + how["tone"] * 2 * (lattice(flat, 401) - 0.5) * open_)[..., None]
        # Where two of them meet runs a thin dark line, with a bright edge below it.
        line = np.zeros(P.shape[:-1])
        for k, step, off in ((0, size, 0.31), (1, size * 0.7, 0.17), (2, size * 1.35, 0.0)):
            at = np.abs((P[..., k] / step + off + 0.5) % 1 - 0.5) * step
            line = np.maximum(line, smooth(0.034, 0.010, at) * (np.abs(s.N[k]) < 0.6))
        rgb = rgb * (1 - how["joints"] * line * open_)[..., None]
        fine = noise(P * [3.0, 1.0, 0.35], 0.05, 402, 2) - 0.5
        rgb = rgb * (1 + 0.10 * fine * open_)[..., None]
    if how["boots"] and not soft:
        way = roof * smooth(0.50, 0.70, noise(P, 0.8, 403)) * how["boots"] * open_
        rgb = rgb * (1 - 0.35 * way)[..., None] + np.array([0.40, 0.39, 0.36]) * (0.35 * way)[..., None]
        rough = rough - 0.18 * way
    if how["oil"] and not soft:
        if how.get("wind"):    # the air draws it out behind
            spot = smooth(0.60, 0.78, noise(P * [1, 1, 0.12], 0.11, 404)) * smooth(0.45, 0.65, noise(P, 0.9, 415)) * how["oil"] * open_
        else:
            spot = smooth(0.70, 0.78, noise(P * [1, 1, 0.6], 0.42, 404)) * how["oil"] * (0.4 + 0.6 * roof) * open_
        rgb, rough = rgb * (1 - 0.55 * spot)[..., None], rough - 0.35 * spot
    if how["rust"] and not soft:
        # It begins where plates meet and at edges, and rain draws it down.
        from_ = np.clip(1.1 * smooth(0.10, 0.50, s.deep) + 0.7 * smooth(0.25, 0.6, s.rim), 0, 1)
        patch = smooth(0.53, 0.66, noise(P, 0.62, 405, 4) + 0.10 * from_)
        run = smooth(0.56, 0.74, noise(P * [1.0, 0.075, 1.0], 0.105, 406)) * wall * smooth(0.40, 0.60, noise(P, 1.3, 407))
        much = np.clip(from_ * patch * 1.0 + 0.62 * run + 0.35 * patch * smooth(0.60, 0.72, noise(P, 0.16, 408)), 0, 1) * how["rust"] * open_
        colour = DARK + (RUST - DARK) * noise(P, 0.09, 409)[..., None]
        rgb = rgb * (1 - much)[..., None] + colour * much[..., None]
        rough, metal = np.minimum(1, rough + 0.35 * much), metal * (1 - 0.8 * much)
    if how["sea"] is not None:
        high = P[..., 1] - how["sea"] + 0.35 * (noise(P, 0.7, 410) - 0.5)
        weed = smooth(0.12, -0.10, high) * (0.45 + 0.55 * noise(P, 0.22, 411)) * open_ * 0.8
        rgb = rgb * (1 - weed)[..., None] + np.array([0.060, 0.090, 0.030]) * weed[..., None]
        wet = smooth(0.55, 0.05, high) * (1 - weed)
        rgb, rough = rgb * (1 - 0.30 * wet)[..., None], rough - 0.25 * wet
        salt = smooth(0.52, 0.70, noise(P * [1, 0.16, 1], 0.17, 412)) * smooth(1.9, 0.35, high) * smooth(0.05, 0.35, high) * wall * how["salt"] * open_
        rgb = rgb * (1 - 0.6 * salt)[..., None] + np.array([0.70, 0.71, 0.69]) * (0.6 * salt)[..., None]
        rough = np.minimum(1, rough + 0.2 * salt)
    if how.get("mud"):
        low = smooth(1.3, 0.0, P[..., 1] + 0.7 * (noise(P, 0.5, 413) - 0.5)) * how["mud"] * open_
        rgb = rgb * (1 - 0.75 * low)[..., None] + np.array([0.27, 0.205, 0.130]) * (0.75 * low)[..., None]
    for (x, y, z), reach in how["soot"]:
        far = np.linalg.norm(P - np.array([x, y, z]), axis=-1) + 0.5 * reach * (noise(P, 0.45, 414) - 0.5)
        black = smooth(reach, 0.15 * reach, far) * 0.85 * open_
        rgb = rgb * (1 - black)[..., None] + np.array([0.020, 0.018, 0.017]) * black[..., None]
        rough = np.minimum(1, rough + 0.3 * black)
    return rgb, np.clip(rough, 0.05, 1), np.clip(metal, 0, 1)


# Who is worn, and how. Engines blow soot on what lies behind them, guns on their mouths.
_dark = dict(rust=0.9, tone=0.16)
WORN = {
    **{name: ship(**_dark) for name in ("groundswell", "bristler", "splinter", "oxcart", "black-ice", "night-net")},
    **{name: ship(rust=0.5, salt=0.7) for name in ("lamplighter", "dovecote", "drawbridge", "coxswain", "beeline", "seawall", "ricochet", "hearthlight", "ninelink", "ninelink-part")},
    **{name: ship(rust=0.25, salt=0.6, oil=0.2) for name in ("saltkeep", "noonday", "lenj", "lenj-boat", "snare")},
    **{name: aircraft() for name in ("cloudbreaker", "sky-carrier", "haversack", "shrike", "hush", "arrow", "swallow", "night-owl", "lammergeier", "stork", "solar-ibis", "wren", "kestrel", "nightjar", "gull", "ghost")},
    **{name: aircraft(rust=0.55, tone=0.15) for name in ("humpback", "comet", "storm-glider", "hornets", "blizzard", "zeppelin")},
    "hammerhead": aircraft(soot=[((0.66, 0.95, -2.3), 0.9), ((-0.66, 0.95, -2.3), 0.9), ((2.96, 0, 5.2), 0.45), ((-2.96, 0, 5.2), 0.45)]),
    "boar": aircraft(rust=0.7, tone=0.16, oil=0.8, soot=[((0.86, 1.24, -2.9), 1.1), ((-0.86, 1.24, -2.9), 1.1), ((2.6, -0.56, 1.3), 0.7), ((-2.6, -0.56, 1.3), 0.7), ((0.62, -1, 5.2), 0.5), ((-0.62, -1, 5.2), 0.5)]),
    "refractor": aircraft(plates=1.1, oil=0.4, mud=0.8),
    "lightkeeper": aircraft(plates=1.1, oil=0.4, mud=0.8),
    **{name: gun(rust=0.45) for name in ("concord-sentinel", "concord-skyguard", "lens-tower", "shield-dome", "harpoon-pier", "pulse-array", "vanishing-gun", "iron-watch", "field-turret", "crystal-spire", "windmill-coil")},
    **{name: gun(rust=0.85, tone=0.15) for name in ("ironward-pillbox", "ironward-flak", "storm-coil", "siege-mortar", "fire-gate", "winter-tower", "firework-battery", "pharos", "tunnel-gun", "falcon-loft")},
}
