# The dogs' ship as she lies at the home island's pier, seen from far off: the battle's ship told in few triangles. Her design
# is the mockup, Docs/ui-mockups/island-ship.js; ship_far_dump.html builds it in headless Chrome and this makes the same mesh.
# One mesh in hold widths, one picture (Art/Textures/ShipFar.png) on Look/ShipFarNoShadows; she casts no shadow either.
# DogIsland puts her on her node in the island's file.

import base64
import os
from mathutils import Vector
from lib import *
from dog_ship import dump, WaterY

Picture = os.path.join(PROJECT, "Assets", "_Project", "Art", "Textures", "ShipFar.png")


def build():
    data = dump("ship_far_dump.html")
    with open(Picture, "wb") as f:
        f.write(base64.b64decode(data["picture"].split(",", 1)[1]))
    fig = Figure("DogShipFar", base="ShipFarNoShadows")
    o = fig.root.obj
    o.casts = False
    points, normals = ([fig.u2b(data[k][i:i + 3]) for i in range(0, len(data[k]), 3)] for k in ("p", "n"))
    for i in range(0, len(data["ix"]), 3):
        ids = data["ix"][i:i + 3]
        a, b, c = (points[k] for k in ids)
        if (b - a).cross(c - a).dot(normals[ids[0]]) < 0:
            ids = ids[::-1]
        f = o.bm.faces.new([o.bm.verts.new(points[k]) for k in ids])
        for loop, k in zip(f.loops, ids):
            loop[o.col] = (1, 1, 1, 1)
            loop[o.uv].uv = data["uv"][2 * k:2 * k + 2]
    print("PART", o.name, len(o.bm.faces), flush=True)
    finish(fig, [("stern", (-2.6, 2.4, 4.6), (0, 0.25, 0.1)), ("bow", (2.4, 1.7, -2.8), (0, 0.2, -0.3))],
           water=WaterY, wound=True, picture=Picture)
