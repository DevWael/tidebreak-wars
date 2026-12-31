"""What the second man of a squad wears on his head: each of the ten countries has its own. The others of the squad keep the helmet of their union.
Places are measured from his neck."""
import numpy as np

from rig import *  # noqa: F401,F403
from rig import HEAD

USA, FRANCE, GERMANY, PAKISTAN, UKRAINE, RUSSIA, CHINA, EGYPT, NORTH_KOREA, IRAN = range(10)
HELMET_OF_NATO, HAT_OF_THE_UNION = 18, 19    # for whoever has no cap of his own: a Rifleman who has changed sides, or a Conscript of Russia


def ring(y, w, d, z=-0.010, front=0.0, x=0.0, lean=0.0, sides=14):
    """One row around his head. front: how much higher it is over the brow. lean: how much lower it hangs on his right side."""
    return [[x + w * np.sin(u), y + front * max(0, np.cos(u)) + lean * np.sin(u), z + d * np.cos(u)] for u in np.linspace(0, 2 * np.pi, sides, endpoint=False)]


def peak(m, y, long, material, wide=0.112, drop=0.022, sides=9):
    """What keeps the sun out of his eyes, from both sides."""
    rows = np.array([[[r * np.sin(a), yy, -0.006 + d * np.cos(a)] for a in np.linspace(-0.95, 0.95, sides)] for r, yy, d in ((wide, y, 0.124), (wide * 1.05, y - drop, 0.124 + long))])
    with m.whole():
        m.cloth(rows[::-1], material, 0, False, far=(0, 1))
        m.cloth(rows - [0, 0.008, 0], "dark", 0, False, far=(0, 1))


def badge_of_side(m, at, size=0.022):
    m.disc(at, [0, 0.15, 1], size, "team_plate", 8)


def field_cap(m, cloth, crown=0.292, long=0.075, band=None):
    """Soft, with a peak."""
    m.cloth([ring(0.172, 0.106, 0.126, front=0.024), ring(0.215, 0.110, 0.130, front=0.010), ring(crown - 0.016, 0.106, 0.124), ring(crown, 0.086, 0.100), ring(crown + 0.004, 0.004, 0.005)], cloth, 0.006, True)
    if band:
        m.cloth([ring(0.176, 0.109, 0.129, front=0.024), ring(0.204, 0.112, 0.132, front=0.016)], band, 0, True)
    peak(m, 0.196, long, cloth)


def beret(m, cloth, lean=-0.034):
    """Pulled to his right, with a band of leather."""
    m.cloth([ring(0.180, 0.106, 0.126, front=0.026), ring(0.204, 0.109, 0.129, front=0.020)], "leather_dark", 0, True)
    m.cloth([ring(0.202, 0.108, 0.128, front=0.020), ring(0.246, 0.146, 0.150, front=0.012, x=-0.022, lean=-lean), ring(0.272, 0.138, 0.142, x=-0.028, lean=-lean * 1.3), ring(0.290, 0.080, 0.090, x=-0.020, lean=-lean), ring(0.292, 0.004, 0.005, x=-0.016)], cloth, 0.007, True)
    badge_of_side(m, [0.052, 0.244, 0.128], 0.024)


def pakol(m, cloth):
    """A flat round cap of wool whose edge is rolled up."""
    t = np.linspace(0, 2 * np.pi, 15)[:-1]
    m.cloth([ring(0.214, 0.108, 0.128, front=0.010), ring(0.270, 0.112, 0.130), ring(0.288, 0.104, 0.122), ring(0.292, 0.004, 0.005)], cloth, 0.005, True)
    loop = [[0.120 * np.sin(u), 0.204 + 0.012 * max(0, np.cos(u)), -0.010 + 0.140 * np.cos(u)] for u in t]
    m.skin([*loop, loop[0]], [0.026] * 15, cloth, 7, folds=0.006, toward=(0, 1, 0), far=range(0, 15, 2))
    badge_of_side(m, [0, 0.250, 0.127])


def boonie(m, cloth):
    """A soft hat with a wide brim that hangs a little."""
    m.cloth([ring(0.196, 0.106, 0.126, front=0.010), ring(0.262, 0.110, 0.128), ring(0.296, 0.096, 0.112), ring(0.304, 0.004, 0.005)], cloth, 0.007, True)
    with m.whole():
        rim = lambda y, more: [[(0.106 + more) * np.sin(u), y - 0.012 * np.cos(2 * u) * (more > 0.02), -0.010 + (0.126 + more) * np.cos(u)] for u in np.linspace(0, 2 * np.pi, 14, endpoint=False)]
        m.cloth([rim(0.176, 0.062), rim(0.200, 0.0)], cloth, 0.006, True)
        m.cloth([rim(0.194, 0.0), rim(0.170, 0.062)], "dark", 0, True, inside=True)
    m.cloth([ring(0.206, 0.110, 0.130), ring(0.230, 0.112, 0.132)], "team", 0, True)


def round_cap(m, cloth, band):
    """Wide and flat on top, stiff, with a shining peak."""
    m.cloth([ring(0.180, 0.107, 0.127, front=0.020), ring(0.222, 0.110, 0.130, front=0.014)], band, 0, True)
    m.cloth([ring(0.222, 0.110, 0.130, front=0.014), ring(0.268, 0.152, 0.168, front=0.026), ring(0.290, 0.148, 0.162, front=0.026), ring(0.298, 0.080, 0.090, front=0.010), ring(0.300, 0.004, 0.005)], cloth, 0.004, True)
    peak(m, 0.196, 0.058, "boots_black", drop=0.030)
    badge_of_side(m, [0, 0.246, 0.150])


def cap_with_scarf(m, cloth, scarf):
    """A field cap, and a cloth that falls over neck and shoulders."""
    field_cap(m, cloth, 0.288, 0.060, "team")
    rows = [[[w * np.sin(u), y, z + d * np.cos(u)] for u in np.linspace(1.15, 2 * np.pi - 1.15, 9)] for y, w, d, z in ((0.205, 0.112, 0.130, -0.010), (0.110, 0.122, 0.138, -0.014), (0.020, 0.142, 0.142, -0.022), (-0.040, 0.176, 0.150, -0.026))]
    m.ribbon(rows, scarf, 0.012, thick=0.010)


def of_nato(m):
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)), m.only(0, 1):
        for country, wears in ((USA, lambda: field_cap(m, "coat", 0.290, 0.085)), (FRANCE, lambda: beret(m, "navy")), (GERMANY, lambda: field_cap(m, "coat_dark", 0.318, 0.066, "team")), (PAKISTAN, lambda: pakol(m, "sewn_brown")), (UKRAINE, lambda: boonie(m, "coat"))):
            with m.worn_in(country):
                wears()


def of_the_union(m):
    """That of Russia, of fur, is made in soviet.py."""
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)), m.only(0, 1):
        for country, wears in ((CHINA, lambda: field_cap(m, "olive", 0.296, 0.062, "coat_dark")), (EGYPT, lambda: beret(m, "wine")), (NORTH_KOREA, lambda: round_cap(m, "khaki", "sewn_red")), (IRAN, lambda: cap_with_scarf(m, "coat", "cream"))):
            with m.worn_in(country):
                wears()
