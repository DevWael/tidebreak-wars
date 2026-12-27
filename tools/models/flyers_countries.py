"""The aircraft that only one country has. Most of them are animals of that country, drawn as machines: a needle, a swallow, an owl,
a vulture, a stork, a dragon of many bodies, an ibis, a crane, and the great bird of the old tales with its young."""
import importlib.util
from pathlib import Path

import numpy as np

import parts
from shapes import Fine

_spec = importlib.util.spec_from_file_location("flyers_shared", Path(__file__).with_name("flyers.py"))
_flyers = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_flyers)
foil, propeller, turned, hull, pod, disc_rotor = _flyers.foil, _flyers.propeller, _flyers.turned, _flyers.hull, _flyers.pod, _flyers.disc_rotor


def arrow():
    """A needle: almost only length, dark, with a thin wing that begins at the nose and two engines that glow."""
    m = Fine(1024, 51)
    hull(m, [(-7.4, 0.05, 0.75, 0.34), (-4.0, 0.08, 0.95, 0.46), (0, 0.08, 0.62, 0.44), (4.0, 0.03, 0.36, 0.30), (7.0, -0.04, 0.16, 0.14), (9.4, -0.10, 0.015, 0.015)], "gun", 16)
    with m.only(0, 2):
        hull(m, [(2.6, 0.32, 0.16, 0.08), (3.3, 0.30, 0.25, 0.16), (4.2, 0.20, 0.20, 0.13), (4.8, 0.12, 0.07, 0.05)], "glass", 10)
    for side in m.both("wing"):
        foil(m, [([0.12, 0.0, 7.4], [0.12, 0.0, -6.9], 0.10), ([0.95, 0.0, 2.2], [0.95, 0.0, -6.9], 0.09), ([1.7, 0.0, -1.2], [1.7, 0.0, -6.8], 0.08)], "gun", end=False)
        foil(m, [([1.7, 0.0, -1.2], [1.7, 0.0, -6.8], 0.08), ([4.1, 0.0, -6.0], [4.1, 0.0, -6.9], 0.03)], "team")
        pod(m, 1.35, 0.05, [(-8.0, 0.36), (-7.0, 0.50), (-3.4, 0.50), (-2.2, 0.34), (-1.3, 0.03)], "shadow", 14, "engine")
        m.disc([1.35, 0.05, -8.02], [0, 0, -1], 0.33, "hot", 12)
        foil(m, [([1.35, 0.45, -5.0], [1.35, 0.45, -7.2], 0.07), ([1.05, 1.9, -6.6], [1.05, 1.9, -7.7], 0.03)], "team")
    m.box([0, 0.56, -2.0], [0.10, 0.03, 8.0], "yellow")
    return m


def swallow():
    """A swallow: long wings bent like a bow, a red throat, and a tail like a fork."""
    m = Fine(1024, 52)
    hull(m, [(-3.6, 0.10, 0.22, 0.20), (-2.0, 0.12, 0.48, 0.44), (0.4, 0.10, 0.60, 0.54), (2.4, 0.04, 0.48, 0.44), (3.8, -0.04, 0.28, 0.26), (4.9, -0.10, 0.02, 0.02)], "enamel", 16)
    with m.only(0, 2):
        hull(m, [(1.2, 0.48, 0.20, 0.10), (1.9, 0.46, 0.34, 0.26), (2.8, 0.28, 0.28, 0.20), (3.4, 0.14, 0.12, 0.08)], "glass", 12)
    hull(m, [(2.4, -0.24, 0.30, 0.20), (3.3, -0.24, 0.24, 0.16), (4.1, -0.18, 0.10, 0.08)], "red", 10)
    for side in m.both("wing"):
        foil(m, [([0.45, 0.12, 1.3], [0.45, 0.12, -1.6], 0.16), ([1.7, 0.30, 1.75], [1.7, 0.30, -0.5], 0.12), ([3.0, 0.36, 1.45], [3.0, 0.36, -0.2], 0.09)], "enamel", end=False)
        foil(m, [([3.0, 0.36, 1.45], [3.0, 0.36, -0.2], 0.09), ([4.6, 0.26, 0.2], [4.6, 0.26, -0.9], 0.06), ([6.1, 0.06, -2.2], [6.1, 0.06, -2.5], 0.02)], "team")
        # The fork.
        foil(m, [([0.12, 0.14, -2.6], [0.12, 0.14, -3.8], 0.08), ([0.75, 0.20, -3.9], [0.75, 0.20, -4.9], 0.06), ([1.75, 0.34, -6.4], [1.75, 0.34, -6.7], 0.02)], "team")
        pod(m, 0.62, 0.02, [(-3.0, 0.20), (-2.2, 0.32), (0.2, 0.34), (1.0, 0.28)], "shadow", 12, "engine")
        m.disc([0.62, 0.02, 1.02], [0, 0, 1], 0.24, "black", 10)
        m.disc([0.62, 0.02, -3.02], [0, 0, -1], 0.18, "hot", 10)
        for x in (1.5, 2.5):
            with m.only(0, 2):
                pod(m, x, 0.02, [(-0.7, 0.08), (0.7, 0.10), (1.1, 0.02)], "pale", 8, "missile")
    return m


def night_owl():
    """An owl: round and broad, without a tail, two great round eyes in a flat face, and two tufts like ears."""
    m = Fine(1024, 53)
    hull(m, [(-3.0, 0.10, 0.60, 0.12), (-1.8, 0.18, 1.25, 0.52), (0.2, 0.22, 1.50, 0.82), (1.8, 0.16, 1.40, 0.80), (2.6, 0.08, 1.15, 0.62)], "shadow", 20)
    # The face.
    hull(m, [(2.6, 0.08, 1.15, 0.62), (2.85, 0.06, 1.0, 0.50)], "pale", 20)
    m.solid([[(0.20, 0.12, 2.86), (0, 0.18, 3.45), (0, -0.35, 2.9)], [(0, 0.18, 3.45), (-0.20, 0.12, 2.86), (0, -0.35, 2.9)], [(0.20, 0.12, 2.86), (-0.20, 0.12, 2.86), (0, 0.18, 3.45)]], "yellow")
    for side in m.both("wing"):
        with m.only(0, 2):
            m.tube([0.50, 0.12, 2.80], [0.50, 0.12, 2.98], 0.36, "gun", 16)
            m.disc([0.50, 0.12, 2.985], [0, 0, 1], 0.28, "yellow", 14)
            m.disc([0.50, 0.12, 2.995], [0, 0, 1], 0.14, "black", 10)
        with m.only(3):
            m.disc([0.50, 0.12, 2.87], [0, 0, 1], 0.32, "yellow", 6)
        foil(m, [([0.55, 0.70, 2.4], [0.55, 0.70, 1.6], 0.10), ([0.95, 1.45, 1.7], [0.95, 1.45, 1.3], 0.03)], "team")
        # Broad wings with fingers at the end.
        foil(m, [([1.2, 0.22, 2.1], [1.2, 0.22, -2.3], 0.34), ([3.2, 0.34, 1.9], [3.2, 0.34, -1.9], 0.22), ([4.8, 0.30, 1.1], [4.8, 0.30, -1.7], 0.14)], "shadow", end=False)
        foil(m, [([3.6, 0.42, 1.55], [3.6, 0.42, -1.2], 0.14), ([4.7, 0.40, 0.95], [4.7, 0.40, -1.2], 0.11)], "team")
        for k, (z, out, back) in enumerate(((0.85, 7.0, 0.1), (0.15, 6.8, -0.8), (-0.55, 6.4, -1.5), (-1.2, 5.8, -2.1))):
            foil(m, [([4.75, 0.30, z + 0.32], [4.75, 0.30, z - 0.34], 0.09), ([out, 0.36, back + 0.18], [out, 0.36, back - 0.10], 0.03)], "team" if k == 0 else "shadow")
        m.box([0.75, 0.72, -0.9], [0.75, 0.25, 1.5], "black", "grille", bevel=0.05, taper=(0.8, 0.8))
        foil(m, [([0.3, 0.12, -2.6], [0.3, 0.12, -3.3], 0.07), ([1.5, 0.12, -2.3], [1.5, 0.12, -3.5], 0.03)], "pale")
    return m


def lammergeier():
    """The bearded vulture of high mountains: shoulders that rise, wings that hang from them with a great rotor on each, a bare pale head, and claws that hold a vehicle."""
    m = Fine(1024, 54)
    hull(m, [(-4.6, 0.55, 0.12, 0.12), (-3.2, 0.48, 0.34, 0.32), (-1.4, 0.36, 0.72, 0.68), (0.6, 0.30, 0.86, 0.80), (2.0, 0.24, 0.66, 0.62), (2.9, 0.30, 0.36, 0.36)], "enamel", 16)
    # The neck and the head look down.
    hull(m, [(2.7, 0.34, 0.40, 0.38), (3.5, 0.44, 0.34, 0.34), (4.3, 0.34, 0.36, 0.34), (4.9, 0.16, 0.22, 0.20)], "yellow", 12)
    hull(m, [(4.8, 0.14, 0.18, 0.17), (5.4, -0.08, 0.11, 0.14), (5.65, -0.34, 0.03, 0.05)], "gun", 10)
    with m.only(0, 2):
        hull(m, [(3.7, 0.62, 0.20, 0.12), (4.1, 0.58, 0.28, 0.18), (4.6, 0.38, 0.18, 0.12)], "glass", 10)
        # The beard.
        m.solid([[(0.14, -0.05, 4.5), (0, -0.62, 4.75), (-0.14, -0.05, 4.5)][::-1], [(0.14, -0.05, 4.5), (-0.14, -0.05, 4.5), (0, -0.62, 4.75)][::-1]], "red")
    for n, side in enumerate(m.both("wing")):
        foil(m, [([0.6, 0.62, 1.4], [0.6, 0.62, -1.2], 0.24), ([2.0, 1.55, 1.2], [2.0, 1.55, -0.9], 0.20)], "enamel", end=False)
        foil(m, [([2.0, 1.55, 1.2], [2.0, 1.55, -0.9], 0.20), ([4.3, 1.05, 0.8], [4.3, 1.05, -0.7], 0.14)], "team")
        # The engine at the bend, with its rotor.
        m.tube([4.35, 0.55, 0.05], [4.35, 1.75, 0.05], 0.36, "shadow", 14, thin=0.28)
        m.disc([4.35, 0.54, 0.05], [0, -1, 0], 0.28, "hot", 10)
        disc_rotor(m, [4.35, 1.90, 0.05], 2.75, 3, 0.55, 8 + n, 1 if n else -1, "wing rotor")
        # Feathers behind the wing.
        for x, y in ((1.3, 1.05), (2.2, 1.48), (3.2, 1.28)):
            foil(m, [([x - 0.32, y, -0.85], [x + 0.32, y, -0.85], 0.05), ([x + 0.1, y - 0.08, -2.0], [x + 0.3, y - 0.08, -2.0], 0.02)], "shadow")
        foil(m, [([0.1, 0.60, -3.4], [0.1, 0.60, -4.4], 0.08), ([1.5, 0.75, -4.2], [1.5, 0.75, -5.4], 0.03)], "team")
        # The claws.
        with m.only(0, 2):
            for z in (0.9, -0.5):
                m.hose([[0.45, -0.35, z], [1.05, -0.95, z + 0.1], [0.95, -1.65, z + 0.25], [0.45, -1.90, z + 0.35]], 0.11, "gun", 6)
        with m.only(3):
            m.tube([0.8, -0.4, 0.2], [0.7, -1.8, 0.4], 0.12, "gun", 4)
    return m


def stork():
    """A white stork with black tips on its wings and a long orange beak. It stands on tall legs with floats, and brings help."""
    m = Fine(1024, 55)
    hull(m, [(-3.4, 0.75, 0.12, 0.12), (-2.4, 0.70, 0.34, 0.32), (-0.8, 0.45, 0.78, 0.74), (0.9, 0.40, 0.80, 0.76), (2.0, 0.55, 0.60, 0.58), (2.9, 0.78, 0.30, 0.30)], "enamel", 16)
    with m.only(0, 2):
        hull(m, [(1.0, 0.90, 0.34, 0.22), (1.6, 0.92, 0.52, 0.36), (2.3, 0.86, 0.42, 0.32), (2.9, 0.82, 0.22, 0.20)], "glass", 12)
    pod(m, 0, 0.80, [(2.85, 0.20), (3.4, 0.15), (5.1, 0.03)], "yellow", 8, "beak")
    for n, side in enumerate(m.both("side")):
        foil(m, [([0.6, 0.75, 1.0], [0.6, 0.75, -0.8], 0.18), ([2.6, 0.95, 0.8], [2.6, 0.95, -0.6], 0.12)], "enamel", end=False)
        foil(m, [([2.6, 0.95, 0.8], [2.6, 0.95, -0.6], 0.12), ([3.5, 1.0, 0.6], [3.5, 1.0, -0.6], 0.08)], "team", end=False)
        for z in (0.40, 0.0, -0.40):
            foil(m, [([3.5, 1.0, z + 0.18], [3.5, 1.0, z - 0.18], 0.05), ([4.6, 1.06, z - 0.15], [4.6, 1.06, z - 0.30], 0.02)], "gun")
        # Legs and floats: when it stands, they stand on the ground or on the water.
        with m.only(0, 2):
            m.hose([[0.5, -0.1, 0.4], [1.15, -0.75, 0.2], [1.25, -1.45, 0.3]], 0.07, "red", 6)
        pod(m, 1.25, -1.55, [(-1.5, 0.05), (-0.9, 0.22), (1.1, 0.24), (1.9, 0.05)], "yellow", 10, "float")
        foil(m, [([0.1, 0.78, -2.7], [0.1, 0.78, -3.5], 0.06), ([1.0, 0.95, -3.0], [1.0, 0.95, -3.7], 0.03)], "team")
        # Crates in the door.
        with m.only(0, 2):
            m.box([0.82, 0.15, -0.35], [0.22, 0.55, 0.75], "wood", bevel=0.02, bottom=True)
    m.box([0, 1.28, 0.0], [0.6, 0.35, 1.1], "shadow", bevel=0.06, taper=(0.6, 0.7))
    m.tube([0, 1.4, 0.0], [0, 1.85, 0.0], 0.12, "gun", 8)
    disc_rotor(m, [0, 1.95, 0.0], 3.9, 4, 0.44, 8, 1, "rotor")
    return m


def blizzard():
    """A heavy bomber with two balls of cold in rings under its wing: wherever it drops one the ground is ice. Rime grows on its nose and its fins."""
    m = Fine(1024, 56)
    hull(m, [(-6.6, 0.55, 0.20, 0.18), (-4.8, 0.40, 0.60, 0.56), (-2.0, 0.15, 0.95, 0.92), (1.6, 0.05, 1.0, 0.96), (3.8, 0.0, 0.80, 0.78), (5.2, -0.10, 0.36, 0.36), (5.7, -0.12, 0.10, 0.10)], "enamel", 18)
    with m.only(0, 2):
        hull(m, [(2.8, 0.58, 0.40, 0.24), (3.4, 0.52, 0.60, 0.42), (4.2, 0.30, 0.50, 0.34), (4.7, 0.12, 0.28, 0.20)], "glass", 12)
    for side in m.both("wing"):
        foil(m, [([0.8, 0.45, 2.0], [0.8, 0.45, -1.7], 0.28), ([4.2, 0.55, 0.9], [4.2, 0.55, -1.4], 0.18)], "enamel", end=False)
        foil(m, [([4.2, 0.55, 0.9], [4.2, 0.55, -1.4], 0.18), ([7.4, 0.70, -0.8], [7.4, 0.70, -1.7], 0.06)], "team")
        # The ball of cold.
        for first, last, count in ((0, 1, 18), (2, 3, 10)):
            with m.only(first, last):
                m.lathe([2.9, -1.05, 0.2], [(0.03, 0.0), (0.55, 0.14), (0.88, 0.50), (0.98, 0.95), (0.86, 1.42), (0.5, 1.74), (0.03, 1.86)], "blue_glow", count)
        with m.only(0, 2):
            m.lathe([2.9, -0.22, 0.2], [(0.99, 0.0), (1.12, 0.03), (1.12, 0.22), (0.99, 0.25)], "gun", 18)
            m.box([2.9, 0.40, 0.2], [0.35, 0.5, 1.2], "gun", bevel=0.03)
        for x in (1.7, 4.4):
            pod(m, x, 0.95, [(-1.9, 0.26), (-1.2, 0.42), (0.8, 0.44), (1.5, 0.34)], "shadow", 14, "engine")
            m.disc([x, 0.95, 1.52], [0, 0, 1], 0.28, "black", 10)
            m.disc([x, 0.95, -1.92], [0, 0, -1], 0.22, "hot", 10)
        foil(m, [([0.15, 0.70, -5.0], [0.15, 0.70, -6.5], 0.10), ([2.7, 0.85, -6.0], [2.7, 0.85, -6.9], 0.04)], "enamel")
        # Icicles behind the wing.
        for x in (3.6, 5.2, 6.2):
            with m.only(0, 2):
                m.tube([x, 0.58, -1.45], [x, 0.50, -2.5], 0.10, "blue_glow", 5, thin=0.01)
    foil(m, [([0, 0.75, -4.4], [0, 0.75, -6.5], 0.12), ([0, 2.9, -6.0], [0, 2.9, -7.0], 0.05)], "team")
    return m


def dragon_kite():
    """The head of a dragon of paper and steel: gold horns, whiskers in the wind, eyes that glow, and a small wing behind the ears. The others follow it."""
    m = Fine(1024, 57)
    hull(m, [(-1.9, 0.10, 0.62, 0.60), (-0.6, 0.20, 0.95, 0.88), (0.6, 0.18, 0.92, 0.80), (1.5, 0.02, 0.66, 0.50), (2.5, -0.06, 0.52, 0.36), (2.9, -0.04, 0.44, 0.30)], "red", 16)
    m.disc([0, -0.04, 2.91], [0, 0, 1], 0.28, "black", 10)
    hull(m, [(0.7, -0.52, 0.58, 0.16), (2.0, -0.62, 0.42, 0.13), (2.7, -0.62, 0.32, 0.08)], "yellow", 10)
    m.box([0, 0.95, -0.4], [0.28, 0.35, 2.0], "yellow", bevel=0.05, taper=(0.4, 0.8))
    for side in m.both("face"):
        with m.only(0, 2):
            m.lathe([0.62, 0.62, 1.05], [(0.0, -0.05), (0.26, 0.02), (0.28, 0.16), (0.0, 0.36)], "yellow", 10)
            m.disc([0.74, 0.70, 1.30], [0.35, 0.25, 0.9], 0.15, "white_lamp", 10)
            m.hose([[0.40, 0.95, -0.1], [0.72, 1.75, -0.9], [0.98, 2.15, -1.9], [0.90, 2.60, -2.5]], 0.12, "yellow", 6)
            m.hose([[0.40, 0.05, 2.6], [1.10, 0.25, 2.5], [1.75, 0.05, 1.5], [2.15, 0.30, 0.3]], 0.05, "yellow", 5)
        with m.only(3):
            m.tube([0.4, 0.95, -0.1], [0.95, 2.4, -2.2], 0.14, "yellow", 4)
        foil(m, [([0.75, 0.30, 0.1], [0.75, 0.30, -1.6], 0.10), ([2.0, 0.95, -0.9], [2.0, 0.95, -2.0], 0.06), ([2.7, 0.80, -2.0], [2.7, 0.80, -2.5], 0.02)], "team")
        for z in (-0.2, -0.9):
            foil(m, [([0.80, 0.05, z + 0.3], [0.80, 0.05, z - 0.3], 0.05), ([1.45, -0.35, z - 0.35], [1.45, -0.35, z - 0.55], 0.02)], "yellow")
    return m


def dragon_link():
    """One of the bodies behind the head: a red drum with a gold ring, a fin on its back, and two short wings with an engine of its own."""
    m = Fine(512, 58)
    hull(m, [(-1.9, 0.0, 0.50, 0.48), (-0.8, 0.0, 0.74, 0.70), (0.9, 0.0, 0.78, 0.74), (1.8, 0.0, 0.60, 0.58)], "red", 14)
    hull(m, [(0.35, 0.0, 0.84, 0.80), (0.75, 0.0, 0.84, 0.80)], "yellow", 14)
    m.solid([[(0.07, 0.62, 1.0), (0.07, 0.62, -1.5), (0, 1.45, -1.3)][::-1], [(-0.07, 0.62, 1.0), (-0.07, 0.62, -1.5), (0, 1.45, -1.3)], [(0.07, 0.62, -1.5), (-0.07, 0.62, -1.5), (0, 1.45, -1.3)][::-1]], "yellow")
    for side in m.both("wing"):
        foil(m, [([0.65, 0.05, 0.9], [0.65, 0.05, -0.9], 0.10), ([1.9, 0.22, 0.2], [1.9, 0.22, -0.9], 0.06), ([2.6, 0.10, -0.6], [2.6, 0.10, -1.1], 0.02)], "team")
        with m.only(0, 2):
            m.tube([0.95, -0.22, 0.6], [0.95, -0.22, 1.6], 0.09, "gun", 6)
    m.disc([0, 0, -1.92], [0, 0, -1], 0.30, "hot", 10)
    return m


def solar_ibis():
    """An ibis of silk and mirrors: very long thin wings full of cells for the sun, a curved beak, and below it a round mirror that throws light on the ground."""
    m = Fine(1024, 59)
    hull(m, [(-5.6, 0.30, 0.06, 0.06), (-3.0, 0.22, 0.16, 0.16), (-0.8, 0.10, 0.40, 0.38), (1.0, 0.08, 0.44, 0.42), (2.2, 0.18, 0.26, 0.26), (3.4, 0.42, 0.18, 0.18), (4.2, 0.46, 0.20, 0.20)], "enamel", 14)
    with m.only(0, 2):
        m.hose([[0, 0.44, 4.2], [0, 0.40, 4.9], [0, 0.18, 5.6], [0, -0.18, 6.1]], 0.09, "gun", 6)
    with m.only(3):
        m.tube([0, 0.45, 4.2], [0, 0.0, 6.0], 0.10, "gun", 4)
    for n, side in enumerate(m.both("wing")):
        foil(m, [([0.3, 0.42, 1.2], [0.3, 0.42, -1.0], 0.12), ([4.5, 0.55, 1.1], [4.5, 0.55, -0.8], 0.09)], "enamel", end=False)
        foil(m, [([4.5, 0.55, 1.1], [4.5, 0.55, -0.8], 0.09), ([8.8, 0.90, 0.8], [8.8, 0.90, -0.6], 0.06)], "enamel", end=False)
        foil(m, [([8.8, 0.90, 0.8], [8.8, 0.90, -0.6], 0.06), ([11.4, 1.35, 0.1], [11.4, 1.35, -0.4], 0.02)], "team")
        # Cells for the sun lie on the wing.
        for x0, x1, y0, y1 in ((0.7, 4.3, 0.56, 0.66), (4.7, 8.6, 0.665, 0.985)):
            m.face([[x0, y0, 0.72], [x1, y1, 0.66], [x1, y1, -0.5], [x0, y0, -0.62]][::-1] if False else [[x0, y0, -0.62], [x0, y0, 0.72], [x1, y1, 0.66], [x1, y1, -0.5]], "window")
        for x in (3.0, 6.6):
            pod(m, x, 0.50 + 0.04 * x, [(0.9, 0.12), (1.5, 0.14), (1.9, 0.05)], "gun", 8, "motor")
        foil(m, [([0.05, 0.32, -4.6], [0.05, 0.32, -5.5], 0.05), ([1.9, 0.55, -5.0], [1.9, 0.55, -5.6], 0.02)], "team")
    # The mirror looks down.
    m.tube([0, -0.25, 0.2], [0, -0.75, 0.2], 0.10, "gun", 6)
    m.lathe([0, -1.05, 0.2], [(1.42, 0.0), (1.50, 0.08), (1.42, 0.16), (0.3, 0.34)], "brass", 20)
    m.disc([0, -1.04, 0.2], [0, -1, 0], 1.42, "mirror", 18)
    for x in (0.9, -0.9):
        with m.only(0, 2):
            m.tube([x, -0.86, 0.2], [x * 0.4, -0.2, 0.2], 0.05, "gun", 5)
    return m


def night_crane():
    """An old double-decker, painted dark for the night: two wings one above the other, struts and wires, a round engine, and small bombs under it."""
    m = Fine(1024, 60)
    hull(m, [(-4.0, 0.25, 0.10, 0.22), (-2.4, 0.15, 0.30, 0.42), (-0.4, 0.05, 0.50, 0.62), (1.6, 0.0, 0.56, 0.62), (2.3, 0.0, 0.58, 0.60)], "shadow", 14)
    m.tube([0, 0.0, 2.25], [0, 0.0, 2.75], 0.66, "gun", 16, thin=0.58)
    with m.only(0, 2):
        for a in np.arange(7) * 2 * np.pi / 7:
            m.tube([0.25 * np.cos(a), 0.25 * np.sin(a), 2.78], [0.55 * np.cos(a), 0.55 * np.sin(a), 2.78], 0.10, "steel", 6)
        # Two seats without a roof.
        for z in (0.35, -0.75):
            m.box([0, 0.64, z], [0.55, 0.12, 0.62], "black", bevel=0.02)
            m.box([0, 0.80, z + 0.36], [0.44, 0.26, 0.05], "glass")
    m.part = 3
    propeller(m, [0, 0, 2.95], [0, 0, 1], 1.35, 2, 0.34, "propeller", 1, "wood", 0.06)
    m.part = 0
    foil(m, [([0, 1.55, 1.7], [0, 1.55, 0.1], 0.10), ([0.6, 1.55, 1.7], [0.6, 1.55, 0.1], 0.10)], "shadow", end=False)
    foil(m, [([0, 1.55, 0.1], [0, 1.55, 1.7], 0.10), ([-0.6, 1.55, 0.1], [-0.6, 1.55, 1.7], 0.10)], "shadow", end=False)
    for side in m.both("wing"):
        for y, wide, z in ((1.55, 5.0, 0.0), (-0.35, 4.2, -0.3)):
            foil(m, [([0.45, y, 1.7 + z], [0.45, y, 0.1 + z], 0.10), ([wide * 0.62, y + 0.05, 1.7 + z], [wide * 0.62, y + 0.05, 0.1 + z], 0.09)], "shadow", end=False)
            foil(m, [([wide * 0.62, y + 0.05, 1.7 + z], [wide * 0.62, y + 0.05, 0.1 + z], 0.09), ([wide, y + 0.10, 1.35 + z], [wide, y + 0.10, 0.25 + z], 0.04)], "team")
        with m.only(0, 2):
            for z in (1.35, 0.25):
                m.tube([3.0, -0.30, z - 0.15], [3.1, 1.58, z], 0.05, "wood", 5)
                m.tube([0.35, 0.50, z], [0.55, 1.52, z], 0.05, "wood", 5)
        with m.only(0, 1):
            m.tube([0.55, 1.5, 0.8], [3.0, -0.28, 0.6], 0.018, "gun", 3)
            m.tube([0.5, -0.30, 0.6], [3.05, 1.52, 0.8], 0.018, "gun", 3)
        for x in (1.2, 2.0):
            pod(m, x, -0.68, [(-0.1, 0.05), (0.2, 0.15), (0.9, 0.15), (1.2, 0.03)], "red", 8, "bomb")
        with m.only(0, 2):
            m.tube([0.35, -0.55, 1.5], [0.85, -1.25, 1.6], 0.06, "gun", 5)
            m.tube([0.78, -1.28, 1.6], [0.98, -1.28, 1.6], 0.36, "rubber", 12)
        foil(m, [([0.08, 0.35, -3.1], [0.08, 0.35, -4.2], 0.05), ([1.6, 0.40, -3.4], [1.6, 0.40, -4.2], 0.03)], "shadow")
    foil(m, [([0, 0.40, -3.0], [0, 0.40, -4.2], 0.06), ([0, 1.45, -3.7], [0, 1.45, -4.5], 0.03)], "team")
    return m


def feathers(m, x0, x1, y0, y1, back, long, count, material, thick=0.03):
    """A row of feathers behind the arm of a wing, side by side, each a little longer than the one before it."""
    for k in range(count):
        s = (k + 0.5) / count
        x, y, half = x0 + (x1 - x0) * s, y0 + (y1 - y0) * s, (x1 - x0) / count * 0.62
        foil(m, [([x - half, y, back], [x + half, y, back], thick), ([x - half * 0.8 + 0.12, y - 0.04, back - long * (0.75 + 0.35 * s)], [x + half * 0.8 + 0.12, y - 0.04, back - long * (0.75 + 0.35 * s)], thick * 0.5)], material)


def simurgh():
    """The great bird of the old tales, built of brass and feathers of steel. Its wings beat, its tail is as long as itself, and its young ride on its back."""
    m = Fine(2048, 61)
    hull(m, [(-3.6, 0.05, 0.30, 0.26), (-2.0, 0.05, 0.85, 0.72), (0.2, 0.0, 1.15, 0.95), (2.2, 0.05, 0.92, 0.80), (3.6, 0.40, 0.48, 0.46)], "brass", 18)
    hull(m, [(3.3, 0.38, 0.52, 0.48), (4.6, 1.00, 0.36, 0.36), (5.5, 1.25, 0.44, 0.42), (6.2, 1.18, 0.30, 0.28)], "enamel", 12)
    hull(m, [(6.1, 1.16, 0.24, 0.22), (6.8, 0.98, 0.14, 0.16), (7.2, 0.70, 0.03, 0.05)], "yellow", 10)
    # A place on the back for each of the young.
    m.box([0, 0.98, -0.4], [2.6, 0.14, 3.2], "gun", "grille", bevel=0.04, taper=(0.9, 0.9))
    for k, (x, up, back) in enumerate(((0, 1.35, 1.7), (0.16, 1.15, 1.5), (-0.16, 1.15, 1.5))):
        with m.only(0, 2):
            m.hose([[x, 1.55, 5.4], [x * 2.2, 1.6 + up * 0.6, 4.9], [x * 4, 1.5 + up, 5.4 - back]], 0.06, "yellow", 5)
            m.lathe([x * 4, 1.4 + up, 5.4 - back], [(0.0, 0), (0.17, 0.12), (0.0, 0.34)], "team", 8)
    for n, side in enumerate(m.both("wing")):
        with m.only(0, 2):
            m.disc([0.43, 1.36, 5.62], [1, 0.2, 0.3], 0.13, "blue_glow", 8)
        m.part = 6 if n else 4
        foil(m, [([0.8, 0.45, 2.1], [0.8, 0.45, -0.3], 0.26), ([3.0, 0.75, 2.5], [3.0, 0.75, 0.6], 0.20), ([4.6, 0.80, 2.2], [4.6, 0.80, 0.8], 0.16)], "brass", end=False)
        feathers(m, 1.0, 4.6, 0.50, 0.80, 0.5, 2.5, 5, "team")
        feathers(m, 1.2, 4.6, 0.62, 0.90, 1.2, 1.3, 4, "pale")
        m.part = 7 if n else 5
        foil(m, [([4.55, 0.80, 2.2], [4.55, 0.80, 0.8], 0.16), ([6.6, 0.72, 1.2], [6.6, 0.72, 0.3], 0.11), ([8.2, 0.55, -0.6], [8.2, 0.55, -1.0], 0.04)], "brass")
        feathers(m, 4.7, 7.6, 0.76, 0.60, 0.4, 3.0, 5, "team")
        m.part = 0
        # Tail feathers with an eye at the end of each.
        for k, (x, long) in enumerate(((0.35, 5.2), (1.15, 4.4), (1.95, 3.4))):
            foil(m, [([x * 0.45 - 0.14, 0.05, -3.0], [x * 0.45 + 0.20, 0.05, -3.0], 0.05), ([x * 1.5 - 0.10, -0.05 + 0.12 * k, -3.0 - long * 0.7], [x * 1.5 + 0.34, -0.05 + 0.12 * k, -3.0 - long * 0.7], 0.04), ([x * 2.0, 0.12 * k, -3.0 - long], [x * 2.0 + 0.12, 0.12 * k, -3.0 - long], 0.02)], ("team", "brass", "team")[k])
            with m.only(0, 2):
                m.lathe([x * 1.6 + 0.12, 0.02 + 0.12 * k, -3.1 - long * 0.78], [(0.0, -0.02), (0.26, 0.0), (0.26, 0.05), (0.0, 0.09)], "blue_glow", 8)
        with m.only(0, 2):
            m.hose([[0.45, -0.70, 0.3], [0.60, -1.25, -0.2], [0.58, -1.35, -1.2]], 0.12, "yellow", 6)
    return m


def fledgling():
    """One of the young of the great bird: small, quick, all wing and beak."""
    m = Fine(512, 62)
    hull(m, [(-0.75, 0.03, 0.05, 0.05), (-0.3, 0.02, 0.19, 0.17), (0.25, 0.03, 0.20, 0.19), (0.62, 0.10, 0.14, 0.14)], "brass", 10)
    hull(m, [(0.60, 0.10, 0.10, 0.09), (1.0, 0.02, 0.02, 0.03)], "yellow", 8)
    foil(m, [([-0.13, 0.03, -0.62], [0.13, 0.03, -0.62], 0.02), ([-0.34, 0.03, -1.25], [0.34, 0.03, -1.25], 0.01)], "team")
    for n, side in enumerate(m.both("wing")):
        m.part = 6 if n else 4
        foil(m, [([0.14, 0.10, 0.42], [0.14, 0.10, -0.22], 0.04), ([0.75, 0.16, 0.46], [0.75, 0.16, -0.14], 0.03)], "brass", end=False)
        m.part = 7 if n else 5
        foil(m, [([0.75, 0.16, 0.46], [0.75, 0.16, -0.14], 0.03), ([1.55, 0.12, -0.12], [1.55, 0.12, -0.32], 0.01)], "team")
        m.part = 0
        with m.only(0, 2):
            m.disc([0.12, 0.15, 0.62], [1, 0.2, 0.3], 0.045, "blue_glow", 6)
    return m


MODELS = {"arrow": (arrow, "units"), "swallow": (swallow, "units"), "night-owl": (night_owl, "units"), "lammergeier": (lammergeier, "units"), "stork": (stork, "units"), "blizzard": (blizzard, "units"),
          "dragon-kite": (dragon_kite, "units"), "dragon-link": (dragon_link, "units"), "solar-ibis": (solar_ibis, "units"), "night-crane": (night_crane, "units"), "simurgh": (simurgh, "units"), "fledgling": (fledgling, "units", 4)}
