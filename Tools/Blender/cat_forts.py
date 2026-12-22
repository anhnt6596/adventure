"""blender -b -P Tools/Blender/build.py -- CatForts"""
import json
import os
import subprocess
from mathutils import Matrix
import lib
from dog_ship import open_box


def build():
    raw = subprocess.check_output(["node", os.path.join(lib.ROOT, "cat_forts_dump.mjs")])
    models = json.loads(raw)
    previous = lib.PREVIEW_SIDE
    try:
        for model in models.values():
            export(model)
    finally:
        lib.PREVIEW_SIDE = previous


def export(data):
    fig = lib.Figure(data["name"], base="FigureNoShadows")
    frames = {None: fig.root}
    for mover in data["movers"]:
        parent = frames[mover["parent"]]
        frames[mover["name"]] = fig.mover(lib.Frame(Matrix.Identity(4), parent.obj), mover["name"], mover["at"])
    for spot in data["spots"]:
        fig.spot(spot["name"], spot["at"])
    for part in data["parts"]:
        e = part["m"]
        matrix = Matrix([e[i:i+4] for i in range(0, 16, 4)]).transposed()
        if part["side"]:
            lib.PREVIEW_SIDE = part["c"]
        color = lib.SIDE if part["side"] else lib.rgb(*part["c"])
        open_box(lib.Frame(matrix, frames[part["mover"]].obj), color, part["h"], takes=part["t"])
    view = ((2, 2, -4), (0, .6, 0)) if fig.name == "CatFortShield" else ((6, 7, -12), (0, 2, 0))
    lib.finish(fig, [("front", *view)])
