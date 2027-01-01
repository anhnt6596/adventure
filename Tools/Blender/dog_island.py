# The dogs' island and all that stands on it: `blender -b -P Tools/Blender/build.py -- DogIsland`, from the repo root. The design
# is the mockup, Docs/ui-mockups/island.js, evaluated in headless Chrome (dog_island_dump.js writes it out).
# What could stand in another scene is a model of its own, with its own name: the land with its houses (DogIsland), each building,
# the boat, the gull, the balloon (Village*), the villager. DogIsland.bytes holds no shape: which model stands where, who the
# villagers are, the loop of what floats and flies, the tap boxes, the sea's depths. DogIsland.cs reads it in the same order.
import gzip
import json
import re
import struct
import subprocess
import tempfile
from pathlib import Path
from urllib.request import urlopen

from mathutils import Vector

from lib import *
from model_paths import model_path

source = Path(PROJECT)/"Docs/ui-mockups"
tools = Path(__file__).parent
chrome = Path(r"C:\Program Files\Google\Chrome\Application\chrome.exe")
Crowds = ("Villager", "VillageBoat", "VillageGull")   # drawn many as one (ModelCrowd)


def evaluate():
    """The mockup's models and where they stand, as dog_island_dump.js writes them."""
    three = urlopen("https://unpkg.com/three@0.160.0/build/three.module.js").read().decode()
    # Inline the module so the exporter can run offline without a file:// module server.
    three = three[:three.rindex("export {")] + "return {Vector3,Matrix4,Group,BoxGeometry,Color,SkinnedMesh,Bone,BufferAttribute,Float32BufferAttribute,Skeleton,Mesh,MeshLambertMaterial,MeshBasicMaterial,BufferGeometry,CanvasTexture,DataTexture,DoubleSide,SRGBColorSpace,ShaderMaterial,CylinderGeometry,LinearFilter,NearestFilter,RedFormat,AdditiveBlending,CurvePath,LineCurve3,Vector2,Quaternion};"
    code = (source/"island.js").read_text("utf8")
    places = re.search(r"updateGems,(\{.*?\})\);", code, re.S).group(1)
    motion = code[code.index("    balloon.position.set(-24+"):code.index("    seaTime.value=time")]
    code = code[code.index("  let seed="):code.index("  const SeaBeams=")]
    js = "const T=(()=>{"+three+"})();\n"
    for name in ["fleet-paint.js", "ship-tile.js", "island-ship.js", "sea-bed.js"]:
        js += (source/name).read_text("utf-8-sig") + "\n"
    js += "const world=new T.Group(), $=()=>({value:0});\n"+code
    js += "const places="+places+";\n"
    js += "function ocean(time){const dt=1/12;"+motion+"}\n"
    js += (tools/"dog_island_dump.js").read_text("utf-8-sig")
    with tempfile.TemporaryDirectory() as tmp:
        folder = Path(tmp)

        page = folder/"bake.html"
        page.write_text('<body><pre id="out"></pre><script>onerror=(msg,src,n,error)=>out.textContent=error?.stack||msg+" line "+n</script><script>(()=>{'+js.replace("</script", "<\\/script") + '})();</script>',encoding="utf8")
        # The floor of its sea in squares.
        data = subprocess.check_output([str(chrome),"--headless=new","--no-first-run","--user-data-dir="+str(folder/"profile"),"--dump-dom",page.as_uri()+"?blocks=2"],stderr=subprocess.DEVNULL)
        raw = re.search(rb'<pre id="out">(.*?)</pre>',data).group(1)
        if len(raw)<10000:
            print("BAKE_ERROR:",raw.decode("utf8","replace"),flush=True)
            raise RuntimeError(raw)
        return json.loads(raw)


def make(name, parts):
    """One model, every part an object of its own."""
    fig = Figure(name, base="FigureNoShadows")
    made, size, low, high = {}, 0, Vector((1e9,) * 3), Vector((-1e9,) * 3)
    for part in parts:
        if not part["looks"]:
            if part["name"] != "Body":
                raise RuntimeError(f"{name}: {part['name']} is empty")
            continue
        o = Obj(fig, part["name"], part["at"], made[part["parent"]] if part["parent"] else fig.root.obj)
        fig.objects.append(o)
        made[part["name"]] = o
        o.casts, o.crowd, o.joined = part["casts"], name in Crowds, name == "VillageScout"
        o.slots = list(part["looks"])
        at = Vector(part["at"])
        for slot, mesh in enumerate(part["looks"].values()):
            p, n, c, ids = mesh["p"], mesh["n"], mesh["c"], mesh["i"]
            points = [fig.u2b(Vector(p[i:i + 3])) for i in range(0, len(p), 3)]
            for i in range(0, len(p), 3):
                v = Vector(p[i:i + 3]) + at
                low, high = Vector(map(min, low, v)), Vector(map(max, high, v))
            for t in range(0, len(ids), 3):
                corners = ids[t:t + 3]
                a, b, d = (points[i] for i in corners)
                across = (b - a).cross(d - a)
                if across.length < 1e-9:
                    continue
                # Unity's space is the other hand: a face wound outward there is wound inward here.
                if across.dot(fig.u2b(Vector(n[3 * corners[0]:3 * corners[0] + 3]))) < 0:
                    corners = corners[::-1]
                f = o.bm.faces.new([o.bm.verts.new(points[i]) for i in corners])
                f.material_index, f.smooth = slot, o.slots[slot] == "Beam"
                for loop, i in zip(f.loops, corners):
                    loop[o.col] = [v / 255 for v in c[4 * i:4 * i + 4]]
                size += 1
    middle, far = (low + high) / 2, (high - low).length
    finish(fig, [("", middle + Vector((-.45, .5, -1)) * far, middle)], wound=True)
    print("MODEL", name, "parts", len(made), "triangles", size, flush=True)


def text(s): return bytes([len(s)]) + s.encode("ascii")
def rgb3(c): return struct.pack("<3B", c >> 16, c >> 8 & 255, c & 255)
def pose(v): return struct.pack("<3f4h", *v[:3], *(round(k * 32767) for k in v[3:]))


def places(data):
    out = bytearray(struct.pack("<H", 3))
    sea = data["sea"]
    out += struct.pack("<f", sea["level"]) + b"".join(map(rgb3, sea["palette"])) + bytes(sea["depths"])
    out += struct.pack("<H", len(data["things"]))
    for t in data["things"]:
        out += text(t["model"]) + struct.pack("<h", t["parent"]) + pose(t["at"] + t["turn"]) + struct.pack("<3f", t["scale"], t["inner"], t["size"])
        out += bytes([len(t["parts"])]) + b"".join(map(text, t["parts"])) + rgb3(t["paint"])
    for spot in data["spots"]:
        out += struct.pack("<H3f", *spot)
    out += struct.pack("<3H", data["berth"], data["scout"], data["elder"])
    out += struct.pack("<H", len(data["folk"]))
    for f in data["folk"]:
        out += text(f["role"]) + rgb3(f["colour"]) + struct.pack("<h", f["on"]) + pose(f["at"] + f["turn"]) + struct.pack("<2f", f["scale"], f["phase"])
    out += struct.pack("<H", len(data["runs"]))
    for r in data["runs"]:
        out += text(r["load"]) + rgb3(r["colour"]) + struct.pack("<3fH", r["phase"], r["speed"], r["pause"], len(r["way"]))
        out += b"".join(struct.pack("<3f", *p) for p in r["way"])
    loop = data["loop"]
    out += struct.pack("<fHH", loop["duration"], loop["steps"], len(loop["things"]))
    out += struct.pack(f"<{len(loop['things'])}H", *loop["things"])
    for i in range(0, len(loop["poses"]), 7):
        out += pose(loop["poses"][i:i + 7])
    return bytes(out)


def build():
    data = evaluate()
    for name, parts in data["models"].items():
        make(name, parts)
    file = places(data)
    Path(model_path("DogIsland.bytes")).write_bytes(gzip.compress(file, mtime=0))
    print("ISLAND things", len(data["things"]), "villagers", len(data["folk"]) + len(data["runs"]), "file", len(file), flush=True)
