"""The aircraft that whole unions share: Hammerhead and Cloudbreaker of NATO, Boar and Storm Glider of the Soviet Union, and the
flying carrier of the United States with its small fighters. Each is told apart from far by one big shape: a hammer in front, four
engines on a long wing, two tusks under two rotors, a manta with a coil, a deck in the sky."""
import importlib.util
from pathlib import Path

import numpy as np

import parts
from shapes import Fine

_spec = importlib.util.spec_from_file_location("drones", Path(__file__).with_name("drones.py"))
_drones = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_drones)
foil, propeller, turned = _drones.foil, _drones.propeller, _drones.turned


def hull(m, stations, material, count=20, power=2.4, name=None, ends=True):
    """A smooth body. stations from the back to the front: place, middle height, half width, half height."""
    for first, last, sides in ((0, 0, count + 8), (1, 2, count), (3, 3, max(6, count // 2))):
        with m.only(first, last), m.same(name or f"hull {material} {stations[0][0]} {len(stations)}"):
            m.loft([parts.section(parts.oval(w, h, sides, power), z, 0, y) for z, y, w, h in stations], material, ends=ends, crease=60)


def pod(m, x, y, stations, material, count=12, name="pod"):
    """A round body along the way it flies, at any side. stations: place, radius."""
    for first, last, sides in ((0, 0, count + 6), (1, 2, count), (3, 3, 6)):
        with m.only(first, last), m.same(name):
            m.loft([parts.section(parts.oval(r, r, sides), z, x, y) for z, r in stations], material, crease=60)


def disc_rotor(m, middle, radius, blades, wide, part, way=1, name="rotor"):
    m.part = part
    propeller(m, middle, [0, 1, 0], radius, blades, wide, name, way, "blade", 0.08)
    with m.only(0, 2):
        m.lathe([middle[0], middle[1] - 0.12, middle[2]], [(0.30, 0), (0.34, 0.12), (0.20, 0.30), (0.0, 0.34)], "gun", 10)
    m.part = 0


def missiles(m, x, y, z, long, radius, rows=1, name="missile"):
    """Missiles side by side under a wing: dark tubes with red noses."""
    for n in range(rows):
        at = x + (n - (rows - 1) / 2) * radius * 2.5
        with m.same(name):
            pod(m, at, y, [(z - long / 2, radius * 0.8), (z - long / 2 + 0.1, radius), (z + long * 0.32, radius)], "pale", 10, name + " tube")
            pod(m, at, y, [(z + long * 0.32, radius), (z + long * 0.42, radius * 0.8), (z + long / 2, radius * 0.05)], "red", 10, name + " nose")


def hammerhead():
    """Its head is a hammer: a broad bar across the nose with a pod of missiles at each end. Behind it a slim body, one rotor, and a fan in the fin."""
    m = Fine(1024, 41)
    hull(m, [(-5.4, 0.55, 0.10, 0.14), (-4.2, 0.52, 0.20, 0.24), (-2.6, 0.40, 0.34, 0.42), (-1.2, 0.20, 0.72, 0.80), (0.6, 0.10, 0.80, 0.86), (2.2, 0.02, 0.62, 0.70), (3.6, -0.10, 0.52, 0.52), (4.5, -0.14, 0.34, 0.30)], "enamel")
    hull(m, [(0.9, 0.62, 0.30, 0.20), (1.5, 0.66, 0.50, 0.42), (2.3, 0.50, 0.50, 0.46), (3.1, 0.22, 0.38, 0.36), (3.7, 0.02, 0.20, 0.20)], "glass", 14)
    # The hammer.
    foil(m, [([0, -0.05, 4.75], [0, -0.05, 3.30], 0.24), ([1.6, -0.02, 4.70], [1.6, -0.02, 3.40], 0.20)], "team", end=False)
    for side in m.both("hammer"):
        foil(m, [([0.3, -0.05, 4.75], [0.3, -0.05, 3.30], 0.25), ([1.7, 0.0, 4.72], [1.7, 0.0, 3.36], 0.22), ([2.75, 0.02, 4.60], [2.75, 0.02, 3.50], 0.17)], "team", end=False)
        m.box([2.95, -0.04, 4.0], [0.62, 0.62, 2.0], "gun", bevel=0.05, taper=(0.86, 0.94), bottom=True)
        with m.only(0, 2):
            for up in (-0.17, 0.12):
                for over in (-0.15, 0.15):
                    with m.same("tube"):
                        m.tube([2.95 + over, up, 4.95], [2.95 + over, up, 5.10], 0.12, "red", 8)
        m.disc([2.95, -0.04, 2.98], [0, 0, -1], 0.24, "black", 8)
        # Engines beside the mast, and skids.
        pod(m, 0.72, 0.92, [(-1.5, 0.20), (-1.1, 0.34), (0.4, 0.36), (0.9, 0.26)], "shadow", 12, "engine")
        m.disc([0.72, 0.92, -1.52], [0, 0, -1], 0.18, "hot", 8)
        with m.only(0, 2):
            m.hose([[0.80, -1.30, 2.4], [0.84, -1.42, 2.0], [0.84, -1.42, -1.2], [0.80, -1.36, -1.5]], 0.07, "gun", 6)
            for z in (1.3, -0.7):
                m.hose([[0.45, -0.55, z], [0.80, -1.0, z], [0.84, -1.42, z]], 0.06, "gun", 6)
        foil(m, [([0.12, 0.60, -3.7], [0.12, 0.60, -4.4], 0.05), ([1.35, 0.66, -4.0], [1.35, 0.66, -4.5], 0.03)], "enamel")
    # The fin with its fan.
    foil(m, [([0, 0.45, -4.3], [0, 0.45, -5.9], 0.16), ([0, 1.3, -4.7], [0, 1.3, -6.2], 0.15), ([0, 2.15, -5.4], [0, 2.15, -6.4], 0.07)], "team")
    for x in (0.17, -0.17):
        m.disc([x, 1.02, -5.35], [np.sign(x), 0, 0], 0.46, "grille", 16)
    m.box([0, 1.1, -0.3], [0.9, 0.55, 1.7], "shadow", bevel=0.08, taper=(0.6, 0.7))
    m.tube([0, 1.2, -0.2], [0, 1.75, -0.2], 0.16, "gun", 8)
    disc_rotor(m, [0, 1.78, -0.2], 4.7, 5, 0.46, 8, name="main rotor")
    return m


def cloudbreaker():
    """A fat gunship that only turns left: a long straight wing with four engines, two fins at the end, and all its guns on one side."""
    m = Fine(1024, 42)
    hull(m, [(-8.6, 1.05, 0.30, 0.26), (-6.6, 0.75, 0.75, 0.75), (-4.0, 0.25, 1.15, 1.30), (0, 0.0, 1.25, 1.45), (4.2, 0.0, 1.20, 1.38), (6.0, -0.08, 0.95, 1.05), (7.2, -0.22, 0.45, 0.45)], "enamel", 22, 2.6)
    with m.only(0, 2):
        hull(m, [(4.4, 0.72, 0.55, 0.30), (5.1, 0.62, 0.90, 0.62), (5.8, 0.40, 0.88, 0.55), (6.4, 0.18, 0.66, 0.42)], "glass", 14)
    for n, side in enumerate(m.both("side")):
        foil(m, [([0.7, 1.30, 2.6], [0.7, 1.30, -0.6], 0.30), ([5.0, 1.42, 2.3], [5.0, 1.42, -0.4], 0.22)], "enamel", end=False)
        foil(m, [([5.0, 1.42, 2.3], [5.0, 1.42, -0.4], 0.22), ([9.6, 1.62, 1.6], [9.6, 1.62, -0.1], 0.10)], "team")
        for k, x in enumerate((3.0, 6.0)):
            pod(m, x, 1.30, [(-0.4, 0.22), (0.6, 0.46), (2.6, 0.50), (3.5, 0.42)], "shadow", 14, "engine")
            m.part = 8 + 2 * k + n
            propeller(m, [x, 1.30, 3.62], [0, 0, 1], 1.45, 4, 0.36, "propeller", 1 if n else -1, "blade", 0.10)
            with m.only(0, 2):
                pod(m, x, 1.30, [(3.5, 0.22), (3.8, 0.18), (4.0, 0.03)], "yellow", 10, "spinner")
            m.part = 0
        foil(m, [([0.25, 1.15, -6.9], [0.25, 1.15, -8.5], 0.12), ([3.1, 1.30, -7.3], [3.1, 1.30, -8.5], 0.07)], "enamel")
        foil(m, [([3.1, 0.55, -7.1], [3.1, 0.55, -8.5], 0.06), ([3.1, 1.3, -6.9], [3.1, 1.3, -8.7], 0.09), ([3.1, 3.1, -7.7], [3.1, 3.1, -8.8], 0.05)], "team")
        pod(m, 1.35, -1.05, [(-2.2, 0.15), (-1.4, 0.46), (0.6, 0.48), (1.4, 0.16)], "enamel", 10, "wheel house")
    # The guns look out on the left, and a lamp shows them where.
    with m.only(0, 2):
        for z, r, long in ((2.9, 0.12, 1.1), (1.6, 0.12, 1.1), (-0.6, 0.20, 1.9), (-2.4, 0.15, 1.5)):
            m.box([1.25, -0.25, z], [0.35, 0.75, 0.75], "gun", bevel=0.04)
            m.tube([1.35, -0.35, z], [1.35 + long, -0.62, z], r, "gun", 8)
        m.tube([1.1, -0.9, 4.0], [1.6, -1.15, 4.0], 0.34, "gun", 10)
        m.disc([1.61, -1.155, 4.0], [0.9, -0.44, 0], 0.30, "white_lamp", 10)
    with m.only(0, 1):
        m.lathe([0, 1.35, -2.4], [(0.42, 0), (0.46, 0.18), (0.30, 0.40), (0, 0.46)], "pale", 12)
        m.box([0, 1.45, 1.0], [0.5, 0.12, 3.0], "gun", "grille")
    return m


def boar():
    """Thick, low and stubborn: two rotors one above the other, a snout with two curved tusks, short wings full of rockets, and three fat wheels."""
    m = Fine(1024, 43)
    hull(m, [(-5.6, 0.95, 0.14, 0.18), (-4.2, 0.82, 0.28, 0.32), (-2.8, 0.50, 0.62, 0.66), (-1.5, 0.12, 1.20, 1.12), (0.4, 0.0, 1.38, 1.24), (2.2, -0.05, 1.26, 1.10), (3.3, -0.22, 0.95, 0.78), (4.3, -0.42, 0.58, 0.44), (4.7, -0.46, 0.40, 0.30)], "enamel", 18, 3.0)
    # Two cabins like two eyes, one behind the other.
    for z, y, s in ((2.2, 0.80, 1.0), (0.75, 1.12, 1.05)):
        with m.same("cabin"):
            hull(m, [(z - 0.72 * s, y, 0.30, 0.16), (z - 0.3, y + 0.05, 0.62 * s, 0.40), (z + 0.35, y - 0.08, 0.56 * s, 0.36), (z + 0.85, y - 0.32, 0.26, 0.16)], "glass", 12, name=f"cabin {z}")
    m.box([0, -0.45, 4.62], [0.85, 0.60, 0.3], "rubber", bevel=0.08, taper=(0.8, 0.8))
    for x in (0.18, -0.18):
        m.disc([x, -0.42, 4.80], [0, 0, 1], 0.10, "black", 8)
    for n, side in enumerate(m.both("side")):
        # The tusks: guns that curve up beside the snout.
        with m.only(0, 2):
            m.hose([[0.75, -0.72, 3.2], [1.02, -0.92, 4.1], [1.05, -0.80, 5.0], [0.88, -0.30, 5.7]], 0.17, "pale", 8)
            m.hose([[0.88, -0.32, 5.68], [0.80, -0.02, 5.92]], 0.09, "steel", 6)
        with m.only(3):
            m.tube([0.8, -0.8, 3.4], [0.95, -0.5, 5.5], 0.17, "pale", 4)
        foil(m, [([1.1, 0.10, 0.9], [1.1, 0.10, -0.9], 0.20), ([3.4, -0.12, 0.5], [3.4, -0.12, -0.8], 0.12)], "team")
        for x in (2.0, 3.1):
            pod(m, x, -0.52, [(-1.0, 0.24), (-0.8, 0.40), (0.9, 0.40), (1.1, 0.36)], "gun", 12, "rocket pod")
            m.disc([x, -0.52, 1.12], [0, 0, 1], 0.32, "red", 10)
        pod(m, 0.80, 1.25, [(-2.0, 0.24), (-1.4, 0.44), (0.0, 0.46), (0.45, 0.34)], "shadow", 12, "engine")
        m.disc([0.80, 1.25, -2.02], [0, 0, -1], 0.22, "hot", 8)
        m.disc([0.80, 1.25, 0.47], [0, 0, 1], 0.28, "black", 8)
        with m.only(0, 2):
            m.tube([1.10, -0.85, -1.3], [1.35, -1.30, -1.3], 0.12, "gun", 6)
            m.tube([1.20, -1.32, -1.3], [1.62, -1.32, -1.3], 0.42, "rubber", 12)
        foil(m, [([0.2, 0.95, -4.6], [0.2, 0.95, -5.6], 0.08), ([1.75, 1.0, -4.8], [1.75, 1.0, -5.6], 0.05)], "enamel")
        foil(m, [([1.75, 0.45, -4.7], [1.75, 0.45, -5.6], 0.05), ([1.75, 1.9, -5.1], [1.75, 1.9, -5.9], 0.04)], "team")
        m.solid([[(1.40, -0.55, 2.0), (1.40, -0.55, -0.9), (1.42, 0.35, -0.9), (1.42, 0.35, 1.6)]], "team")
    with m.only(0, 2):
        m.tube([0, -0.95, 2.6], [0, -1.35, 2.7], 0.12, "gun", 6)
        m.tube([-0.2, -1.36, 2.7], [0.2, -1.36, 2.7], 0.38, "rubber", 12)
    m.box([0, 1.45, -0.7], [0.9, 0.5, 1.4], "gun", bevel=0.08, taper=(0.6, 0.6))
    m.tube([0, 1.6, -0.6], [0, 2.75, -0.6], 0.17, "gun", 8)
    disc_rotor(m, [0, 2.05, -0.6], 4.3, 3, 0.52, 8, 1, "rotor")
    disc_rotor(m, [0, 2.80, -0.6], 4.3, 3, 0.52, 9, -1, "upper rotor")
    return m


def storm_glider():
    """A manta that skims the sea: one broad wing without a body, a coil of copper on its back that glows, and a horn at each tip from which the lightning jumps."""
    m = Fine(1024, 44)
    hull(m, [(-3.4, 0.10, 0.10, 0.08), (-2.4, 0.14, 0.55, 0.34), (-0.6, 0.18, 0.95, 0.62), (1.2, 0.12, 0.92, 0.56), (2.6, 0.02, 0.60, 0.34), (3.6, -0.06, 0.18, 0.10)], "enamel", 18)
    with m.only(0, 2):
        hull(m, [(1.2, 0.46, 0.24, 0.12), (1.7, 0.40, 0.42, 0.28), (2.3, 0.24, 0.36, 0.24), (2.8, 0.08, 0.18, 0.12)], "glass", 12)
    for n, side in enumerate(m.both("wing")):
        # The wing bends down like that of a ray, and its tip turns up.
        foil(m, [([0.5, 0.18, 2.5], [0.5, 0.18, -2.7], 0.34), ([1.9, 0.12, 1.5], [1.9, 0.12, -2.3], 0.24)], "enamel", end=False)
        foil(m, [([1.9, 0.12, 1.5], [1.9, 0.12, -2.3], 0.24), ([3.6, -0.18, 0.0], [3.6, -0.18, -2.2], 0.14), ([4.7, -0.10, -1.2], [4.7, -0.10, -2.3], 0.08)], "team", end=False)
        foil(m, [([4.7, -0.10, -1.2], [4.7, -0.10, -2.3], 0.08), ([5.2, 0.75, -1.9], [5.2, 0.75, -2.6], 0.03)], "copper")
        # A fan lies in each wing.
        turned(m, [2.0, 0.10, -0.6], [(0.88, 0.0), (0.98, 0.10), (1.0, 0.30), (0.90, 0.36)], "gun", 20, "duct", 2)
        m.part = 8 + n
        propeller(m, [2.0, 0.36, -0.6], [0, 1, 0], 0.86, 5, 0.34, "fan", 1 if n else -1, "blade", 0.12)
        m.part = 0
        # Horns with rings of copper.
        with m.only(0, 2):
            m.hose([[0.55, 0.05, 2.8], [0.85, 0.02, 3.7], [0.75, 0.10, 4.5]], 0.11, "gun", 8)
            for z in (3.3, 3.7, 4.1):
                with m.same("ring"):
                    m.tube([0.80, 0.04, z - 0.06], [0.80, 0.04, z + 0.06], 0.21, "copper", 10)
            m.tube([0.76, 0.09, 4.45], [0.75, 0.12, 4.75], 0.16, "blue_glow", 8, thin=0.03)
        with m.only(3):
            m.tube([0.6, 0.05, 2.8], [0.75, 0.1, 4.6], 0.14, "copper", 4)
        foil(m, [([0.7, 0.35, -2.0], [0.7, 0.35, -3.0], 0.06), ([1.15, 1.35, -2.8], [1.15, 1.35, -3.4], 0.03)], "team")
        # Floats.
        pod(m, 1.0, -0.62, [(-1.8, 0.08), (-1.0, 0.26), (1.0, 0.28), (2.0, 0.06)], "pale", 10, "float")
    # The coil.
    for y, r in ((0.80, 0.66), (1.05, 0.56), (1.30, 0.46)):
        m.lathe([0, y, -0.7], [(r * 0.8, 0), (r, 0.05), (r, 0.12), (r * 0.8, 0.17)], "copper", 16)
        m.lathe([0, y - 0.10, -0.7], [(r * 0.55, 0), (r * 0.55, 0.12)], "gun", 10)
    m.lathe([0, 1.44, -0.7], [(0.30, 0), (0.40, 0.18), (0.32, 0.40), (0.0, 0.52)], "blue_glow", 12)
    return m


def sky_carrier():
    """A deck in the sky: long and flat with a ramp at its end, a tower at one side, and six great fans in rings that hold it up."""
    m = Fine(2048, 45)
    deck = [(3.9, -9.6), (4.3, -8.8), (4.3, 6.2), (3.3, 9.4), (1.6, 10.6), (-1.6, 10.6), (-3.3, 9.4), (-4.3, 6.2), (-4.3, -8.8), (-3.9, -9.6)]
    m.slab(deck[::-1], 0.55, 1.0, "enamel", "antiskid", bevel=0.06, bottom=True)
    hull(m, [(-8.6, -0.1, 1.6, 0.5), (-6.5, -0.4, 2.9, 0.95), (0, -0.55, 3.1, 1.15), (5.5, -0.45, 2.6, 1.0), (8.6, 0.0, 1.2, 0.5)], "enamel", 18, 3.4)
    with m.only(0, 2):
        # Lines on the deck, and the ramp that lifts them off.
        for x in (2.9, -2.9):
            m.box([x, 1.012, -0.6], [0.14, 0.02, 15.5], "yellow")
            for z in (-6.8, -0.4 - 0.0, 3.6):
                m.box([x, 1.015, z - 2.2], [1.7, 0.02, 0.12], "pale")
        m.box([0, 1.014, 0.4], [0.16, 0.02, 17.0], "pale")
        for x in (3.96, -3.96):
            m.box([x, 1.012, -1.0], [0.55, 0.02, 14.5], "team")
        m.solid([[(-1.6, 1.0, 8.2), (1.6, 1.0, 8.2), (1.5, 1.75, 10.6), (-1.5, 1.75, 10.6)][::-1], [(1.6, 1.0, 8.2), (1.5, 1.0, 10.6), (1.5, 1.75, 10.6)], [(-1.6, 1.0, 8.2), (-1.5, 1.75, 10.6), (-1.5, 1.0, 10.6)], [(1.5, 1.0, 10.6), (-1.5, 1.0, 10.6), (-1.5, 1.75, 10.6), (1.5, 1.75, 10.6)]], "hazard")
    # The tower.
    m.box([-4.35, 1.75, -1.6], [1.15, 1.6, 3.4], "enamel", bevel=0.08, taper=(0.85, 0.82))
    m.box([-4.30, 2.75, -1.2], [1.10, 0.55, 2.2], "glass", bevel=0.04, taper=(0.9, 0.9))
    m.box([-4.30, 3.12, -1.3], [1.15, 0.20, 2.3], "team", bevel=0.03)
    with m.only(0, 2):
        m.tube([-4.3, 3.2, -2.0], [-4.3, 4.9, -2.0], 0.09, "gun", 6)
        for y in (3.9, 4.4):
            m.box([-4.3, y, -2.0], [1.0, 0.07, 0.07], "gun")
    m.part = 3
    m.box([-4.3, 3.62, -0.8], [1.5, 0.55, 0.16], "gun", "gun", bevel=0.03, bottom=True)
    m.part = 0
    for n, side in enumerate(m.both("fans")):
        for k, z in enumerate((-6.6, 0.0, 6.4)):
            x = 6.35 if k == 1 else 6.0
            m.box([(4.0 + x - 1.5) / 2, 0.35, z], [x - 5.2, 0.42, 1.3], "shadow", bevel=0.05, bottom=True)
            turned(m, [x, -0.10, z], [(1.55, 0.05), (1.60, 0.0), (1.80, 0.25), (1.84, 0.65), (1.74, 0.92), (1.60, 0.90), (1.55, 0.75)], "enamel" if k != 1 else "team", 26, f"ring {k == 1}", 2)
            turned(m, [x, -0.10, z], [(1.55, 0.75), (1.52, 0.40), (1.55, 0.05)], "gun", 26, "inside", 2)
            with m.only(3):
                m.lathe([x, -0.10, z], [(1.70, 0.05), (1.84, 0.55), (1.65, 0.90)], "enamel" if k != 1 else "team", 14)
                m.lathe([x, -0.10, z], [(1.65, 0.90), (1.58, 0.05)], "gun", 14)
            with m.only(0, 2):
                for a in (0.0, np.pi / 2):
                    m.place(x, 0.10, z, a)
                    m.box([0, 0, 0], [0.10, 0.18, 3.1], "gun", bottom=True)
                m.place()
            m.part = 8 + 2 * k + n
            propeller(m, [x, 0.52, z], [0, 1, 0], 1.5, 5, 0.50, "fan", 1 if n else -1, "blade", 0.12)
            m.part = 0
        with m.only(0, 2):
            # Guns against whoever comes near.
            for z in (3.4, -3.6):
                m.lathe([3.9, -0.55, z], [(0.0, -0.45), (0.38, -0.28), (0.45, 0.05)], "gun", 10)
                m.tube([3.95, -0.70, z + 0.2], [4.35, -0.80, z + 1.4], 0.09, "gun", 6)
        for z in (-8.9,):
            m.box([1.7, -0.2, z], [1.5, 0.9, 0.7], "gun", bevel=0.05, bottom=True)
            m.disc([1.7, -0.2, z - 0.36], [0, 0, -1], 0.36, "hot", 12)
    return m


def wren():
    """A small fighter for the deck of the carrier: a dart with wings that point forward."""
    m = Fine(512, 46)
    hull(m, [(-1.9, 0.02, 0.18, 0.16), (-1.2, 0.05, 0.30, 0.26), (0.2, 0.05, 0.28, 0.28), (1.3, 0.0, 0.17, 0.17), (2.1, -0.03, 0.02, 0.02)], "enamel", 12)
    with m.only(0, 2):
        hull(m, [(0.0, 0.26, 0.10, 0.06), (0.4, 0.27, 0.17, 0.15), (0.9, 0.17, 0.12, 0.10), (1.2, 0.08, 0.04, 0.04)], "glass", 8)
    m.disc([0, 0.02, -1.92], [0, 0, -1], 0.14, "hot", 8)
    for side in m.both("wing"):
        foil(m, [([0.22, 0.02, -0.5], [0.22, 0.02, -1.4], 0.06), ([1.55, 0.02, 0.45], [1.55, 0.02, -0.05], 0.03)], "team")
        foil(m, [([0.15, 0.16, -1.2], [0.15, 0.16, -1.8], 0.04), ([0.55, 0.80, -1.7], [0.55, 0.80, -2.0], 0.02)], "team")
        foil(m, [([0.18, 0.02, 1.0], [0.18, 0.02, 0.7], 0.03), ([0.62, 0.02, 0.8], [0.62, 0.02, 0.62], 0.015)], "pale")
        with m.only(0, 2):
            m.tube([0.80, -0.10, -0.6], [0.80, -0.10, 0.5], 0.06, "red", 6)
    return m


MODELS = {"hammerhead": (hammerhead, "units"), "cloudbreaker": (cloudbreaker, "units"), "boar": (boar, "units"), "storm-glider": (storm_glider, "units"), "sky-carrier": (sky_carrier, "units"), "wren": (wren, "units", 3)}
