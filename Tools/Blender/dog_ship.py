# The dogs' ship: the base in battle, the play button in the lobby. Its design is the mockup, Docs/ui-mockups/
# ship-model.js, made of blocks; this makes the same blocks in Blender (ship_dump.html builds the mockup in headless
# Chrome and lists them), so the ship is changed in one place, the mockup, and rebuilt here.
# Built in hold widths (the keep's square is 1) and exported at the battle's width, 3.6 units (1.8 tiles); DogShip
# scales it for any other. Moving parts: Ramp (the plank, laid down; it turns up about its heel); Mast0-3, each with Mast<i>_Yard<k>L/R, Mast<i>_Sail0/1 and
# Mast<i>_Pennant under it; Keep (the base the cats attack, the only part that flashes when hit) with Throne<i>/Table<i>,
# their Hole and DoorL/R under it; KeepStairs (the steps down its front; they fall with it); Mast<i>_Hole (shown while its hatch is open) and Mast<i>_DoorL/R; Anchor0-1; Ensign (the
# flag's picture is hung on it in Unity, as on the sails). Attach points: Guard0-1 (the raised bow corners, defenders' slots), Admiral0-2 (the admirals' seats),
# Fish0-3 (the fishing row's slots along the -x side, on the deck where a fisher's seat goes, facing out to -x). The dogs,
# the rigging, the chains, the flag and a fisher's kit are left out: Unity adds them. Faces the mockup leaves out (no
# camera sees them: see cullUnseen in ship-model.js) are not built.

import base64
import html
import json
import os
import re
import subprocess
from mathutils import Matrix, Vector
from lib import *

Width = 3.6
WaterY = -0.2
Chrome = r"C:\Program Files\Google\Chrome\Application\chrome.exe"
# The mockup's colours are three.js linear numbers, shown sRGB-encoded; Unity's figure shaders take vertex colours as
# sRGB. So each is written as its sRGB value, to look in Unity as it does in the mockup.
def srgb(c): return c * 12.92 if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055


BandU = 4 / 128   # across the hull's picture, the middle of its bands (SheetCells in ship-model.js)

# A block's faces, as lib.box makes them: -x, +x, -y, +y, -z, +z (corner i at x = i >> 2, y = i >> 1 & 1, z = i & 1).
Quads = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]


def open_box(fr, color, hide, picture=0, takes=False, bands=None):
    """lib.box for the unit block under fr, without the faces in hide (bits in Quads' order). Each face is wound
    outward from the block's centre; finish() keeps that (wound).
    picture: 1 both faces across z take ClothNoShadows (the ensign), 2 only the -z one (a sail's front, toward the
    bow; its back stays plain cloth). bands: (v at its foot, v at its top) on the hull's bands: all its faces
    take HullBands, v up its height."""
    o, m = fr.obj, fr.m
    centre = o.local(m @ Vector((0, 0, 0)))
    vs = {}

    def vert(i):
        if i not in vs:
            vs[i] = o.bm.verts.new(o.local(m @ Vector(((i >> 2) - 0.5, (i >> 1 & 1) - 0.5, (i & 1) - 0.5))))
        return vs[i]
    for k, q in enumerate(Quads):
        if hide >> k & 1:
            continue
        pts = [vert(i) for i in q]
        n = (pts[1].co - pts[0].co).cross(pts[2].co - pts[0].co)
        if n.dot(sum((p.co for p in pts), Vector()) / 4 - centre) < 0:
            q, pts = q[::-1], pts[::-1]
        try:
            f = o.bm.faces.new(pts)
        except ValueError:
            continue
        for loop in f.loops:
            loop[o.col] = color
        if takes:
            f.material_index = o.slot("Figure")
        if bands:
            f.material_index = o.slot("HullBands")
            for loop, i in zip(f.loops, q):
                loop[o.uv].uv = (BandU, bands[0] + (i >> 1 & 1) * (bands[1] - bands[0]))
        if picture == 1 and k >= 4 or picture == 2 and k == 4:
            f.material_index = o.slot("ClothNoShadows")
            for loop, i in zip(f.loops, q):
                loop[o.uv].uv = ((i >> 2) & 1, (i >> 1) & 1)


def sheet(o, p):
    """A flat painted sheet: its outline, each corner's place in the hull's picture, and the way it faces."""
    pts, uvs = [o.local(q) for q in p["pts"]], p["uvs"]
    if (pts[1] - pts[0]).cross(pts[2] - pts[0]).dot(o.fig.u2b(p["n"])) < 0:
        pts, uvs = pts[::-1], uvs[::-1]
    f = o.bm.faces.new([o.bm.verts.new(q) for q in pts])
    f.material_index = o.slot("HullBands")
    for loop, uv in zip(f.loops, uvs):
        loop[o.col] = (1, 1, 1, 1)
        loop[o.uv].uv = uv


def dump():
    page = "file:///" + os.path.join(ROOT, "ship_dump.html").replace("\\", "/")
    out = subprocess.run([Chrome, "--headless=new", "--virtual-time-budget=20000", "--dump-dom", page],
                         capture_output=True, text=True, encoding="utf-8", timeout=180).stdout
    found = re.search(r'<pre id="out">(.*?)</pre>', out, re.S)
    if not found or not found.group(1).strip():
        raise RuntimeError("ship_dump.html wrote nothing (is three.js reachable on unpkg?)")
    return json.loads(html.unescape(found.group(1)))


# The pictures the dump paints (data URLs): where each goes in the project.
Textures = {"hullBands": ("Assets", "_Project", "Art", "Textures", "HullBands.png"),
            "flag": ("Assets", "_Project", "Resources", "Flags", "default.png")}


def save_textures(data):
    for key, path in Textures.items():
        with open(os.path.join(PROJECT, *path), "wb") as f:
            f.write(base64.b64decode(data["textures"][key].split(",", 1)[1]))


def build():
    data = dump()
    save_textures(data)
    fig = Figure("DogShip", Width, base="FigureNoShadows")   # only its floors and big walls take shadows
    frames = {None: fig.root}
    for m in data["movers"]:
        parent = frames[m["parent"]]
        frames[m["name"]] = fig.mover(Frame(Matrix.Identity(4), parent.obj), m["name"], m["at"])
    for p in data["parts"]:
        e = p["m"]
        m = Matrix([[e[0], e[4], e[8], e[12]], [e[1], e[5], e[9], e[13]], [e[2], e[6], e[10], e[14]], [0, 0, 0, 1]])
        if p.get("h", 0) == 63:
            continue
        open_box(Frame(m, frames[p["mover"]].obj), rgb(*(srgb(v) for v in p["c"][:3])), p.get("h", 0),
                 picture=p.get("p", 0), takes=bool(p.get("t")), bands=p.get("u") or None)
    for p in data["sheets"]:
        sheet(frames[p["mover"]].obj, p)
    for s in data["spots"]:
        fig.spot(s["name"], s["at"])
    finish(fig, [("stern", (-2.6, 2.4, 4.6), (0, 0.25, 0.1)), ("bow", (3.4, 2.0, -3.6), (0, 0.2, -0.3)),
                 ("side", (-5.5, 0.6, 0.0), (0, 0.0, 0.0))], water=WaterY, wound=True,
           glb_js=os.path.join(PROJECT, "Docs", "ui-mockups", "dog-ship-glb.js"))
