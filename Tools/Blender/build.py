# Builds figure models: blender -b -P Tools/Blender/build.py -- <Figure|blocks|all> [...]
# A figure is either a script in this folder whose name is the figure's in snake case (DogShip -> dog_ship.py) with a
# build() that makes and finishes it (see lib.py and Docs/MODELS.md), or one dumped from its Unity code into
# blocks/<Figure>.json (blocks.py).

import importlib
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import nature

# Figures with a script of their own, and the battle map's scenery (nature.py, one script for all of it).
FIGURES = ["DogShip", "DogShipFar", "DogIsland", "CatForts"] + list(nature.FIGURES)


def module_of(figure):
    return re.sub(r'(?<!^)(?=[A-Z])', '_', figure).lower()


args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
# "blocks": every figure dumped from its code (blocks.py); a dumped figure can also be named on its own.
import blocks
dumped = blocks.names()
wanted = FIGURES + dumped if not args or "all" in args else [f for a in args for f in (dumped if a == "blocks" else [a])]
for figure in wanted:
    if figure in dumped:
        blocks.build(figure)
    elif figure in nature.FIGURES:
        nature.build(figure)
    else:
        importlib.import_module(module_of(figure)).build()
