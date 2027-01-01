# The dogs' ship: the base in battle, in the opening and on the pages that show her. Her design is the mockup,
# Docs/ui-mockups/ship-tile.js; ship_dump.html builds it in headless Chrome and lists her parts, and this makes the same
# meshes in Blender, so she is changed in one place, the mockup, and rebuilt here.
# Built in hold widths (five squares of the deck) and exported at the battle's width, 3.6 units; DogShip scales her for any
# other. Moving parts: Plank, lying out over the sea, its PlankHead under it, turning about its hinge; Hatch0-3, the masts'
# lids; Mast0-3, each with Mast<i>_Yard0/1 and Mast<i>_Sail0/1 under it (a sail is its flat sheet: DogShip bends it); Keep,
# the dais the admiral sits on, the only part that flashes when she is hit; Door, Wheel, Rudder, Anchor0-1. Attach points:
# Guard0-1 (the raised bow corners, defenders' slots), Admiral, Helm, Lookout. The crew and the chains are Unity's.
# All of her is painted in one picture, ShipPaint: what takes shadows on that material, the rest on ShipPaintNoShadows.

import base64
import html
import json
import os
import re
import subprocess
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from lib import *

Width = 3.6
WaterY = -0.2
Chrome = r"C:\Program Files\Google\Chrome\Application\chrome.exe"
Picture = ("Assets", "_Project", "Art", "Textures", "ShipPaint.png")
Keep = ((-0.31, 0.02, -0.255), (0.31, 0.25, 0.322))   # the dais with its steps and rails, cut out of the hull
DeckUnder = ((-0.3, -0.25), (0.3, 0.3), -0.003)        # the deck closed where it stood, seen only once it has gone down
Seen = 0.04      # a face this much of whose outlook is open on both sides is seen from both


def dump(name="ship_dump.html"):
    page = "file:///" + os.path.join(ROOT, name).replace("\\", "/").replace(" ", "%20")
    out = subprocess.run([Chrome, "--headless=new", "--allow-file-access-from-files", "--virtual-time-budget=20000", "--dump-dom", page],
                         capture_output=True, text=True, encoding="utf-8", timeout=180).stdout
    found = re.search(r'<pre id="out">(.*?)</pre>', out, re.S)
    if not found or not found.group(1).strip():
        raise RuntimeError(name + " wrote nothing (is three.js reachable on unpkg?)")
    return json.loads(html.unescape(found.group(1)))


def ways(n):
    """Directions spread evenly over the whole ball."""
    for i in range(n):
        y, a = 1 - (2 * i + 1) / n, i * math.pi * (3 - math.sqrt(5))
        r = math.sqrt(1 - y * y)
        yield Vector((math.cos(a) * r, y, math.sin(a) * r))


Ways = list(ways(160))


Places = [(1/3, 1/3, 1/3), (.8, .1, .1), (.1, .8, .1), (.1, .1, .8), (.45, .45, .1), (.45, .1, .45), (.1, .45, .45)]   # over a triangle


def facing(points, triangles, still):
    """Which sides of each triangle are seen from outside the part: the mockup draws both sides of every face, Unity only
    the front. Gives back (as it is wound, turned over) for each. still: a part that never turns, which nobody looks at
    from under the sea."""
    tree = BVHTree.FromPolygons(points, triangles)
    ways = [w for w in Ways if w.z > -0.1] if still else Ways
    for a, b, c in triangles:
        n = (points[b] - points[a]).cross(points[c] - points[a]).normalized()
        share = []
        for side in (n, -n):
            out = [w for w in ways if w.dot(side) > 0.05]
            share.append(max(sum(tree.ray_cast(points[a] * u + points[b] * v + points[c] * t + side * 1e-4, w)[0] is None for w in out) / max(1, len(out))
                             for u, v, t in Places))
        front = share[0] >= share[1]
        yield (front or share[0] > Seen), (not front or share[1] > Seen)


def add(o, part, chosen):
    """The chosen triangles of a part, its corners from the object's own pivot."""
    points = [Vector(part["p"][i:i + 3]) for i in range(0, len(part["p"]), 3)]
    here = [o.fig.u2b(p + Vector(part["at"]) - part["from"]) for p in points]
    triangles = [tuple(part["ix"][i:i + 3]) for i in range(0, len(part["ix"]), 3)]
    sides = list(facing(here, triangles, not re.match("Plank|Mast|Wheel", part["name"])))
    for k in chosen(points, triangles):
        front, back = sides[k]
        for shown, ids in ((front, triangles[k]), (back, triangles[k][::-1])):
            if not shown:
                continue
            f = o.bm.faces.new([o.bm.verts.new(here[i]) for i in ids])
            f.material_index = o.slot("ShipPaint" if part["takes"][k] else "ShipPaintNoShadows")
            for loop, i in zip(f.loops, ids):
                loop[o.col] = (1, 1, 1, 1)
                loop[o.uv].uv = part["uv"][2 * i:2 * i + 2]


def on_keep(part):
    lo, hi = Keep

    def test(p):
        p = p + Vector(part["at"])
        return all(a - 1e-4 <= v <= b + 1e-4 for v, a, b in zip(p, (lo[0], -1, lo[2]), hi))

    def chosen(points, t):
        return all(test(points[i]) for i in t) and max(points[i].y for i in t) > lo[1]
    return chosen


def build():
    data = dump()
    with open(os.path.join(PROJECT, *Picture), "wb") as f:
        f.write(base64.b64decode(data["picture"].split(",", 1)[1]))
    fig = Figure("DogShip", Width, base="ShipPaintNoShadows")
    frames = {None: fig.root}
    for part in data["parts"]:
        part["from"] = Vector(part["at"])
        if part["name"] != "Hull":
            frames[part["name"]] = fig.mover(Frame(frames[part["parent"]].m.copy(), frames[part["parent"]].obj), part["name"], part["at"], casts=part["casts"], joined=not part["name"].startswith("Mast"))
            add(frames[part["name"]].obj, part, lambda points, t: range(len(t)))
            continue
        keep, part["from"] = on_keep(part), Vector((0, 0, 0))
        add(fig.root.obj, part, lambda points, t: [k for k in range(len(t)) if not keep(points, t[k])])
        frames["Keep"] = fig.mover(fig.root, "Keep", (0, 0, 0))
        add(frames["Keep"].obj, part, lambda points, t: [k for k in range(len(t)) if keep(points, t[k])])
        # The deck beneath it, in the colour of the steps' own boards.
        (x0, z0), (x1, z1), y = DeckUnder
        plain = part["uv"][0:2]
        points = [Vector(part["p"][i:i + 3]) + Vector(part["at"]) for i in range(0, len(part["p"]), 3)]
        for i, p in enumerate(points):   # a corner of the dais' plain floor
            if abs(p.y - 0.12) < 1e-4 and 0.11 < abs(p.x) < 0.26 and p.z > -0.05:
                plain = part["uv"][2 * i:2 * i + 2]
                break
        o = fig.root.obj
        f = o.bm.faces.new([o.bm.verts.new(fig.u2b((x, y, z))) for x, z in ((x0, z0), (x1, z0), (x1, z1), (x0, z1))])
        f.normal_update()
        if f.normal.z < 0:
            f.normal_flip()
        f.material_index = o.slot("ShipPaint")
        for loop in f.loops:
            loop[o.col] = (1, 1, 1, 1)
            loop[o.uv].uv = plain
    for s in data["spots"]:
        fig.spot(s["name"], s["at"])
    for o in fig.objects:
        print("PART", o.name, len(o.bm.faces), flush=True)
    finish(fig, [("stern", (-2.6, 2.4, 4.6), (0, 0.25, 0.1)), ("bow", (2.4, 1.7, -2.8), (0, 0.2, -0.3)), ("deck", (-0.9, 1.6, -1.9), (0, 0.1, 0.1)),
                 ("side", (-5.5, 0.6, 0.0), (0, 0.0, 0.0))], water=WaterY, wound=True,
           picture=os.path.join(PROJECT, *Picture))
