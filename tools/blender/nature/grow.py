#!/usr/bin/env python3
"""
Grows all plants of the game: tools/blender/nature/grow.py [KIND ...]. Without a kind it makes all of them and their pictures.
Needs numpy and pillow. Each kind becomes game/assets/nature/KIND.plant with some shapes, each in three levels of detail.
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import crowns  # noqa: E402
import others  # noqa: E402
import palms  # noqa: E402
import shape  # noqa: E402
import tiles  # noqa: E402

T = tiles.tile
tree, bush, column = crowns.tree, crowns.bush, crowns.column
palm, tuft = palms.palm, palms.tuft
conifer, blades = others.conifer, others.blades


def jungle(n):
    """The tall wood of the tropics: even crowns, crowns like umbrellas, and leaning ones with two heads."""
    return [
        tree(3, n, T("jungle"), T("bark"), 4.6, 6.3, 2.7, 0.72, 9, 600, 0.90, 0.42, outline="small", top=0.54, spread=0.70, heap=(0.36, 0.50)),
        tree(12, n, T("jungle-dark"), T("bark-grey"), 5.2, 7.4, 1.5, 0.50, 10, 620, 0.92, 0.46, outline="small", top=0.48, spread=0.76, ragged=0.35, heap=(0.34, 0.48)),
        tree(21, n, T("jungle"), T("bark"), 4.3, 5.8, 3.0, 0.80, 8, 560, 0.88, 0.38, outline="small", lean=(0.10, 0.05), top=0.50, spread=0.78, ragged=0.6, heap=(0.36, 0.50)),
    ]


def oak(n):
    """Oaks and beeches of the Channel: broad, heavy, with boughs that part low."""
    return [
        tree(5, n, T("oak"), T("bark"), 4.9, 4.6, 3.4, 0.74, 10, 360, 1.20, 0.50, outline="small", top=0.54, spread=0.72, fork=0.38, heap=(0.36, 0.50), ragged=0.45),
        tree(16, n, T("oak"), T("bark-grey"), 4.4, 5.4, 3.9, 0.86, 8, 340, 1.20, 0.44, outline="small", top=0.60, spread=0.60, fork=0.45),
        tree(27, n, T("poplar"), T("bark-grey"), 4.6, 5.0, 3.0, 0.70, 9, 340, 1.20, 0.42, lean=(0.16, 0.04), outline="small", top=0.48, spread=0.80, ragged=0.7, fork=0.4),
    ]


def plane(n):
    return [
        tree(8, n, T("poplar"), T("bark-white"), 5.0, 5.6, 3.6, 0.80, 9, 480, 1.02, 0.52, outline="small", top=0.58, spread=0.68, fork=0.45),
        tree(9, n, T("oak"), T("bark-white"), 4.6, 5.2, 3.2, 0.84, 8, 460, 1.02, 0.48, outline="small", top=0.62, spread=0.64, fork=0.45),
    ]


def poplar(n):
    return [column(4, n, T("poplar"), T("bark-grey"), 1.75, 1.6, 12.4, 6, 280, 1.15, 0.30), column(6, n, T("oak"), T("bark-grey"), 2.0, 1.4, 11.0, 5, 270, 1.15, 0.32)]


def birch(n, leaf="poplar"):
    more = dict(outline="small", top=0.50, spread=0.70, ragged=0.75, droop=0.05, fork=0.50, bend=0.4, heap=(0.34, 0.50))
    return [
        tree(31, n, T(leaf), T("bark-white"), 2.9, 4.6, 5.0, 1.10, 8, 270, 1.00, 0.20, **more),
        tree(34, n, T(leaf), T("bark-white"), 2.5, 4.2, 5.8, 1.25, 7, 250, 0.95, 0.17, lean=(0.08, 0), **more),
    ]


def pine(n):
    """Pines of the coast: a bare red stem and flat clouds of needles on top."""
    more = dict(outline="needle", droop=-0.05, fork=0.62)
    return [
        tree(41, n, T("pine"), T("bark-red"), 3.5, 7.0, 2.7, 0.56, 7, 420, 1.00, 0.30, top=0.52, spread=0.80, ragged=0.7, **more),
        tree(43, n, T("pine"), T("bark-red"), 3.1, 5.6, 4.4, 0.62, 8, 430, 1.00, 0.27, lean=(0.06, 0.05), top=0.46, spread=0.76, ragged=0.9, **more),
    ]


def spruce(n):
    return [
        conifer(51, n, T("spruce"), T("bark"), 11.4, 2.7, 19, 10, 0.9, hang=0.62),
        conifer(52, n, T("spruce"), T("bark"), 9.6, 2.5, 17, 10, 0.9, hang=0.72, ragged=0.2),
        conifer(53, n, T("spruce"), T("bark"), 12.4, 2.3, 21, 9, 0.85, hang=0.80, ragged=0.22, start=0.16),
    ]


def larch(n):
    return [
        conifer(61, n, T("larch"), T("bark-red"), 11.4, 2.3, 19, 9, 0.8, hang=0.50, ragged=0.24, start=0.16, core=0.62, teeth=8, gaps=0.08),
        conifer(62, n, T("larch"), T("bark-red"), 9.8, 2.4, 17, 9, 0.8, hang=0.44, ragged=0.30, start=0.18, core=0.62, teeth=8, gaps=0.10),
    ]


def coconut(n):
    more = dict(dry=T("frond-dry"), dry_count=3, fruit=(T("jungle-dark"), 0.7, 0.17, 1.1), rise=(1.25, -0.10), droop=(1.75, 1.95), teeth=15, belly=0.42)
    return [
        palm(71, n, T("coconut"), T("bark-ring"), 7.4, 0.20, 18, 3.6, 1.05, lean=0.16, **more),
        palm(72, n, T("coconut"), T("bark-ring"), 6.2, 0.19, 16, 3.5, 1.05, lean=0.34, bow=1.6, **more),
        palm(73, n, T("coconut"), T("bark-ring"), 8.2, 0.19, 17, 3.4, 1.00, lean=0.06, **more),
    ]


def date(n):
    more = dict(rise=(1.35, -0.75), droop=(0.75, 1.25), dry=T("frond-dry"), dry_count=5, fruit=(T("larch"), 0.9, 0.20, 1.9), teeth=13, belly=0.40, lift=0.12)
    return [
        palm(81, n, T("date"), T("bark-ring"), 6.9, 0.29, 27, 3.1, 0.80, lean=0.05, **more),
        palm(82, n, T("date"), T("bark-ring"), 5.4, 0.31, 25, 3.2, 0.84, lean=0.12, **more),
        palm(83, n, T("date"), T("bark-ring"), 8.0, 0.27, 25, 2.9, 0.78, lean=0.09, bow=1.8, **more),
    ]


def oil_palm(n):
    more = dict(rise=(1.30, -0.25), droop=(1.0, 1.5), fruit=(T("tundra-red"), 0.8, 0.26, 1.0), teeth=13, belly=0.45)
    return [palm(91, n, T("coconut"), T("bark"), 4.6, 0.36, 24, 4.1, 1.10, lean=0.02, **more), palm(92, n, T("coconut"), T("bark"), 5.4, 0.34, 22, 3.9, 1.10, lean=0.04, **more)]


def banana(n):
    return [
        tuft(101, n, T("banana"), 10, 3.3, 1.15, rise=(1.45, 0.55), droop=(1.5, 1.9), teeth=4, stem=(2.6, 0.22, T("cane")), lift=0.25),
        tuft(102, n, T("banana"), 11, 2.9, 1.05, rise=(1.45, 0.45), droop=(1.4, 1.8), teeth=4, stem=(1.8, 0.20, T("cane")), lift=0.25),
    ]


def bamboo(n):
    return [others.bamboo(111, n, T("bamboo"), T("cane"), 9.6, 17, 1.0, 13, 1.5), others.bamboo(113, n, T("bamboo"), T("cane"), 7.8, 14, 0.9, 12, 1.45)]


def acacia(n):
    """The umbrella of dry shores."""
    more = dict(outline="small", hull=0.86, droop=-0.1, fork=0.32, crooked=0.35, heap=(0.34, 0.46))
    return [
        tree(121, n, T("acacia"), T("bark"), 4.4, 5.2, 0.7, 0.26, 9, 290, 1.10, 0.26, top=0.44, spread=0.80, ragged=0.22, **more),
        tree(123, n, T("acacia"), T("bark"), 3.9, 4.3, 0.9, 0.30, 7, 260, 1.05, 0.24, lean=(0.14, 0), top=0.44, spread=0.82, ragged=0.30, **more),
    ]


def olive(n):
    more = dict(outline="small", fork=0.30, crooked=0.40)
    return [
        tree(131, n, T("olive"), T("bark-grey"), 3.2, 2.7, 1.9, 0.78, 7, 270, 1.00, 0.42, top=0.52, spread=0.76, ragged=0.5, **more),
        tree(134, n, T("olive"), T("bark-grey"), 2.8, 2.3, 2.1, 0.86, 6, 250, 0.95, 0.38, lean=(0.10, 0), top=0.54, spread=0.72, ragged=0.5, **more),
    ]


def fruit(n):
    """Small round trees in rows and gardens."""
    return [
        tree(141, n, T("jungle-dark"), T("bark"), 4.0, 3.0, 3.2, 0.86, 7, 440, 0.82, 0.34, outline="small", top=0.66, spread=0.56, fork=0.4),
        tree(142, n, T("bloom"), T("bark"), 3.8, 2.8, 3.0, 0.86, 7, 430, 0.82, 0.32, outline="small", top=0.66, spread=0.58, fork=0.4),
    ]


def mangrove(n):
    def on(base, reach, count):
        return lambda plant, level: others.stilts(plant, level, T("bark-grey"), base, reach, count, 0.12)
    more = dict(outline="small", fork=0.35)
    return [
        tree(151, n, T("mangrove"), T("bark-grey"), 3.5, 2.7, 1.3, 0.62, 7, 270, 1.15, 0.20, top=0.52, spread=0.72, ragged=0.35, roots=on(2.2, 1.9, 9), **more),
        tree(152, n, T("mangrove"), T("bark-grey"), 3.1, 3.3, 1.7, 0.72, 6, 260, 1.10, 0.19, lean=(0.10, 0), top=0.54, spread=0.70, ragged=0.45, roots=on(2.5, 1.7, 8), **more),
        tree(153, n, T("jungle-dark"), T("bark-grey"), 3.7, 2.3, 0.9, 0.52, 8, 280, 1.15, 0.20, top=0.46, spread=0.78, ragged=0.30, roots=on(1.9, 2.1, 9), **more),
    ]


def shrub(n, leaves=("bush", "oak"), outline="small", seed=161):
    return [bush(seed, n, T(leaves[0]), 0, 2.0, 1.9, 0.62, 6, 170, 0.80, outline), bush(seed + 1, n, T(leaves[1]), 0, 1.8, 2.2, 0.80, 5, 160, 0.78, outline, ragged=0.5)]


def scorched(n):
    return [others.dead(171, n, T("bark"), 8.4, 0.28, 12, 0.03), others.dead(172, n, T("bark"), 7.2, 0.26, 10, 0.08)]


def snag(n):
    """Dead wood that salt and sun have bleached."""
    return [others.dead(181, n, T("bark-grey"), 5.6, 0.26, 8, 0.14), others.dead(183, n, T("bark-grey"), 4.4, 0.28, 6, 0.25)]


def reeds(n):
    return [
        blades(191, n, T("reed"), 50, 2.5, 1.35, 0.17, lean=0.34, plume=T("plume"), plumes=9),
        blades(192, n, T("reed"), 46, 2.1, 1.45, 0.18, lean=0.45, plume=T("plume"), plumes=4),
    ]


def papyrus(n):
    """High stems with a green mop on top, as in the lagoons of the Nile."""
    return [blades(195, n, T("grass"), 40, 2.7, 1.30, 0.10, lean=0.28, plume=T("bamboo"), plumes=18, curl=2.6), blades(191, n, T("reed"), 46, 2.4, 1.35, 0.13, lean=0.34, plume=T("plume"), plumes=9)]


def marram(n):
    """The grass of dunes."""
    return [blades(201, n, T("grass"), 60, 2.3, 0.90, 0.10, lean=0.75, sky=(0.5, 1.0)), blades(202, n, T("reed"), 54, 2.1, 1.0, 0.10, lean=0.85, sky=(0.5, 1.0))]


def grass(n):
    """Tufts that come with the camera: see game/Undergrowth.cs."""
    return [blades(205, n, T("grass"), 13, 0.80, 0.42, 0.13, lean=0.6, steps=(2, 1, 1), sky=(0.55, 1.0)), blades(206, n, T("grass"), 9, 1.10, 0.32, 0.11, lean=0.5, steps=(2, 1, 1), sky=(0.55, 1.0), plume=T("plume"), plumes=2)]


def fern(n):
    return [tuft(211, n, T("jungle-dark"), 9, 1.1, 0.50, rise=(1.0, 0.45), droop=(1.2, 1.5), teeth=6, sky=(0.95, 0.75)), tuft(212, n, T("jungle"), 8, 1.3, 0.55, rise=(1.1, 0.5), droop=(1.2, 1.6), teeth=6, sky=(0.95, 0.75))]


def drift(n):
    return [others.drift(221, n, T("bark-grey"), 5.0, 0.26), others.drift(224, n, T("bark-grey"), 3.4, 0.20)]


def flowers(n):
    return [others.flowers(231 + c, n, T("grass"), T("petals"), c) for c in range(4)]


def crop(n):
    return [tuft(241, n, T("crop"), 6, 0.62, 0.34, rise=(1.25, 0.7), droop=(1.2, 1.6), sky=(1, .8), spread=.05), blades(243, n, T("grass"), 9, 0.75, 0.16, 0.07, lean=0.25, steps=(2, 1, 1), sky=(0.6, 1))]


def kelp(n):
    return [others.weed(251, n, T("kelp"), 30, 1.7), others.weed(252, n, T("kelp"), 22, 1.3)]


KINDS = {
    "flowers": flowers, "crop": crop, "kelp": kelp,
    "jungle": jungle, "oak": oak, "plane": plane, "poplar": poplar, "birch": birch, "birch-gold": lambda n: birch(n, "birch-gold"), "pine": pine, "spruce": spruce, "larch": larch,
    "coconut": coconut, "date": date, "oil-palm": oil_palm, "banana": banana, "bamboo": bamboo, "acacia": acacia, "olive": olive, "fruit": fruit, "mangrove": mangrove,
    "shrub": shrub, "bloom": lambda n: shrub(n, ("bloom", "jungle")), "heath": lambda n: shrub(n, ("heath", "pine"), seed=163), "gorse": lambda n: shrub(n, ("gorse", "bush"), seed=165),
    "saltbush": lambda n: shrub(n, ("saltbush", "olive"), seed=167), "shrub-red": lambda n: shrub(n, ("tundra-red", "birch-gold"), seed=169),
    "scorched": scorched, "snag": snag, "reeds": reeds, "papyrus": papyrus, "marram": marram, "grass": grass, "fern": fern, "drift": drift,
}

if __name__ == "__main__":
    wanted = sys.argv[1:] or list(KINDS)
    tiles.paint()
    for name in wanted:
        plants = [KINDS[name](level) for level in range(3)]
        shapes = [[plants[level][n].mesh() for level in range(3)] for n in range(len(plants[0]))]
        size = shape.write(tiles.OUT / f"{name}.plant", shapes)
        print(name, [[len(m[5]) for m in levels] for levels in shapes], f"{size / 1024:.0f} KB")
