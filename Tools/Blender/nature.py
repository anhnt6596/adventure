# Battle-map scenery in the figures' block style: trees and rocks, a few of each, one FBX each, in Unity units with
# the pivot at the foot (ground level, the middle). Vertex colours as the figures', sRGB. No side colour, no moving
# parts. Kept clear of z-fighting (Docs/MODELS.md): no two boxes share a face plane where they overlap.

from lib import *

Trunk = rgb(0.45, 0.3, 0.18)
TrunkDark = rgb(0.36, 0.23, 0.14)
Leaf = rgb(0.36, 0.62, 0.28)
LeafDark = rgb(0.27, 0.5, 0.22)
LeafLight = rgb(0.47, 0.71, 0.32)
Pine = rgb(0.2, 0.46, 0.3)
PineDark = rgb(0.15, 0.37, 0.25)
Stone = rgb(0.58, 0.58, 0.6)
StoneDark = rgb(0.45, 0.46, 0.5)
StoneLight = rgb(0.7, 0.7, 0.72)
Moss = rgb(0.42, 0.6, 0.3)


def oak(fr):
    """A broad round tree: a stout trunk with two roots, a crown of five overlapping leaf clumps."""
    box(fr, (0, 0.55, 0), (0.32, 1.1, 0.32), Trunk)
    box(fr, (0.17, 0.09, 0.03), (0.2, 0.18, 0.16), TrunkDark, (0, 20, 0))
    box(fr, (-0.12, 0.08, -0.14), (0.17, 0.16, 0.19), TrunkDark, (0, -35, 0))
    box(fr, (0, 1.55, 0), (1.5, 0.95, 1.45), Leaf)
    box(fr, (0.42, 1.38, 0.3), (0.86, 0.7, 0.82), LeafDark, (0, 25, 0))
    box(fr, (-0.45, 1.42, -0.22), (0.8, 0.74, 0.9), LeafDark, (0, -18, 0))
    box(fr, (0.1, 2.08, -0.06), (1.04, 0.62, 0.98), LeafLight, (0, 12, 0))
    box(fr, (-0.2, 1.75, 0.46), (0.7, 0.66, 0.64), Leaf, (0, 40, 0))


def pine(fr):
    """A tall pine: a thin trunk under four tiers, each smaller and turned against the one below."""
    box(fr, (0, 0.4, 0), (0.22, 0.8, 0.22), Trunk)
    for i, (y, w, h) in enumerate([(0.95, 1.3, 0.55), (1.45, 1.02, 0.5), (1.9, 0.74, 0.46), (2.3, 0.46, 0.42)]):
        box(fr, (0, y, 0), (w, h, w), Pine if i % 2 == 0 else PineDark, (0, 45 * (i % 2), 0))
    box(fr, (0, 2.6, 0), (0.16, 0.26, 0.16), PineDark, (0, 20, 0))


def poplar(fr):
    """A slim tall tree: a trunk and a narrow upright crown of three stacked clumps."""
    box(fr, (0, 0.45, 0), (0.24, 0.9, 0.24), Trunk)
    box(fr, (0, 1.35, 0), (0.86, 1.1, 0.82), LeafDark)
    box(fr, (0.04, 2.1, -0.03), (0.7, 0.9, 0.66), Leaf, (0, 30, 0))
    box(fr, (-0.03, 2.72, 0.02), (0.42, 0.56, 0.44), LeafLight, (0, 10, 0))


def rock_small(fr):
    box(fr, (0, 0.14, 0), (0.5, 0.3, 0.42), Stone, (4, 15, -6))
    box(fr, (0.2, 0.08, 0.14), (0.26, 0.18, 0.24), StoneDark, (0, -30, 8))


def rock_mid(fr):
    box(fr, (0, 0.26, 0), (0.86, 0.56, 0.72), Stone, (3, 20, -4))
    box(fr, (-0.34, 0.16, 0.22), (0.46, 0.34, 0.42), StoneDark, (0, -25, 6))
    box(fr, (0.1, 0.55, -0.06), (0.5, 0.16, 0.44), StoneLight, (0, 32, -3))
    box(fr, (-0.05, 0.63, 0.12), (0.3, 0.06, 0.28), Moss, (0, 10, 0))


def rock_big(fr):
    box(fr, (0, 0.42, 0), (1.3, 0.88, 1.1), Stone, (2, 12, -3))
    box(fr, (0.58, 0.3, 0.3), (0.7, 0.62, 0.66), StoneDark, (0, 34, 5))
    box(fr, (-0.55, 0.22, -0.32), (0.62, 0.46, 0.58), StoneDark, (0, -22, -4))
    box(fr, (0.08, 0.92, -0.1), (0.8, 0.3, 0.7), StoneLight, (0, 25, 2))
    box(fr, (0.1, 1.1, -0.04), (0.5, 0.08, 0.46), Moss, (0, 18, 0))
    box(fr, (-0.25, 0.08, 0.52), (0.34, 0.18, 0.3), Stone, (0, 50, 0))


FIGURES = {"TreeOak": oak, "TreePine": pine, "TreePoplar": poplar,
           "RockSmall": rock_small, "RockMid": rock_mid, "RockBig": rock_big}


def build(name):
    fig = Figure(name, 1.0)
    FIGURES[name](fig.root)
    height = 3.0 if name.startswith("Tree") else 1.2
    finish(fig, [("", (2.6 * height, 1.8 * height, 3.2 * height), (0, height * 0.45, 0))])
