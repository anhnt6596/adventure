# The dogs' ship: the base in battle, the play button in the lobby. Its design is the mockup, Docs/ui-mockups/
# ship-model.js, made of blocks; this makes the same blocks in Blender (ship_dump.html builds the mockup in headless
# Chrome and lists them), so the ship is changed in one place, the mockup, and rebuilt here.
# Built in hold widths (the keep's square is 1) and exported at the battle's width, 3.6 units (1.8 tiles); DogShip
# scales it for any other. Moving parts: Ramp; Mast0-3, each with Mast<i>_Yard<k>L/R, Mast<i>_Sail0/1 and
# Mast<i>_Pennant under it; Keep (the base the cats attack, the only part that flashes when hit) with Throne<i>/Table<i>,
# their Hole and DoorL/R under it; Mast<i>_Hole (shown while its hatch is open) and Mast<i>_DoorL/R; Anchor0-1; Ensign (the
# flag's picture is hung on it in Unity). Attach points: Guard0-1 (the bow turrets' tops, slots to build on), Admiral0-2 (the admirals' seats). The dogs,
# the rigging, the chains and the flag are left out: Unity adds them.

import html
import json
import os
import re
import subprocess
from mathutils import Matrix
from lib import *

Width = 3.6
WaterY = -0.2
Chrome = r"C:\Program Files\Google\Chrome\Application\chrome.exe"
# The mockup's colours are three.js linear numbers, shown sRGB-encoded; Unity's figure shaders take vertex colours as
# sRGB. So each is written as its sRGB value, to look in Unity as it does in the mockup.
def srgb(c): return c * 12.92 if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055


# The side's colour and its darker band, keyed by the mockup's numbers; the band's shade is their ratio as shown (sRGB).
SideColors = {(0.25, 0.5, 0.88): SIDE, (0.16, 0.33, 0.62): (0.84, 0.84, 0.84, 0.0)}


def dump():
    page = "file:///" + os.path.join(ROOT, "ship_dump.html").replace("\\", "/")
    out = subprocess.run([Chrome, "--headless=new", "--virtual-time-budget=20000", "--dump-dom", page],
                         capture_output=True, text=True, encoding="utf-8", timeout=180).stdout
    found = re.search(r'<pre id="out">(.*?)</pre>', out, re.S)
    if not found or not found.group(1).strip():
        raise RuntimeError("ship_dump.html wrote nothing (is three.js reachable on unpkg?)")
    return json.loads(html.unescape(found.group(1)))


def build():
    data = dump()
    fig = Figure("DogShip", Width, base="FigureNoShadows")   # only its floors and big walls take shadows
    frames = {None: fig.root}
    for m in data["movers"]:
        parent = frames[m["parent"]]
        frames[m["name"]] = fig.mover(Frame(Matrix.Identity(4), parent.obj), m["name"], m["at"])
    for p in data["parts"]:
        e = p["m"]
        m = Matrix([[e[0], e[4], e[8], e[12]], [e[1], e[5], e[9], e[13]], [e[2], e[6], e[10], e[14]], [0, 0, 0, 1]])
        c = tuple(round(v, 2) for v in p["c"])
        box(Frame(m, frames[p["mover"]].obj), (0, 0, 0), (1, 1, 1), SideColors.get(c) or rgb(*(srgb(v) for v in p["c"][:3])),
            picture=bool(p.get("p")), takes=bool(p.get("t")))
    for s in data["spots"]:
        fig.spot(s["name"], s["at"])
    finish(fig, [("stern", (-2.6, 2.4, 4.6), (0, 0.25, 0.1)), ("bow", (3.4, 2.0, -3.6), (0, 0.2, -0.3)),
                 ("side", (-5.5, 0.6, 0.0), (0, 0.0, 0.0))], water=WaterY,
           glb_js=os.path.join(PROJECT, "Docs", "ui-mockups", "dog-ship-glb.js"))
