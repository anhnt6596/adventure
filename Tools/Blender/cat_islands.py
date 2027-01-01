"""Export the cat islands' parts for Unity.
Run from the repo root: python Tools/Blender/cat_islands.py [Three r160 directory]
Offline directory must contain three.module.js and OrbitControls.js.

Every island is one file: the parts that never change, its trees of each kind and its houses of each style. Unity
(CatIslandMix) puts one of each together, in the chosen soil, paint and water, so nothing is baked per combination.
The forts and the bridge, the same on every island, are files of their own.
A colour is kept as a swatch: the one palette it follows and its value under each choice of that palette.
"""
import gzip
import html as markup
import json
import re
import struct
import subprocess
import sys
import tempfile
import threading
import uuid
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from urllib.request import urlopen

from model_paths import model_path

SOURCE = Path("Docs/ui-mockups")
TOOLS = Path(__file__).parent
CHROME = Path(r"C:\Program Files\Google\Chrome\Application\chrome.exe")


def palettes(*counts):
    """The first palette, then one palette (soil, paint, water) moved at a time; and each palette's runs in that list."""
    runs, follows = [(0, 0, 0)], [None]
    for part, count in enumerate(counts):
        follows.append((len(runs), len(runs) + count - 1))
        runs += [tuple(i if k == part else 0 for k in range(3)) for i in range(1, count)]
    return runs, follows


def swap(text, old, new):
    if text.count(old) != 1:
        raise RuntimeError(f"{text.count(old)} of {old!r} in the mockup")
    return text.replace(old, new)


def page(bake="bakeParts()", parts=True):
    """The island's page, ending in that call. parts: with every kind of trees and houses on it, not only the recipe's."""
    html = (SOURCE / "cat-island.html").read_text("utf8")
    html = html[:html.index("const clock = new THREE.Clock()")]
    html = html.replace("https://unpkg.com/three@0.160.0/build/", "./")
    html = html.replace("https://unpkg.com/three@0.160.0/examples/jsm/", "./")
    html = html.replace("three/addons/controls/OrbitControls.js", "./OrbitControls.js")
    # The ship is a model of her own in the game (dog_ship.py): she and who sails her stay out.
    html = swap(html, "import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';", "")
    html = swap(html, "const newShip = Tiled &&", "const newShip = false &&")
    html = html.replace("<head>", """<head><script>
onerror=(msg,file,n)=>document.body.textContent=msg+" at "+file+":"+n;
</script>""")
    if parts:
        html = swap(html, "const sea = DepthSea(THREE, {", "const seaOf = {}, sea = DepthSea(THREE, seaOf.told = {")
        # Every style of house on each plot, and the trees' whole pass once per kind from the same random seed.
        html = swap(html, "CatKit.home.build(kitContext,pivot(dressing,at,[0,yaw,0]),homeIndex++);", """
  Object.values(CatHomes).forEach((style,i)=>{
    const p=pivot(dressing,at,[0,yaw,0]);
    p.userData.layer='home'+i;
    style.build(kitContext,p,homeIndex);
  });
  homeIndex++;""")
        html = swap(html, "// Trees on the terraces and coast;", """
const seedBefore=seed;
Object.values(CatFlora).forEach((kind,index)=>{
seed=seedBefore; CatKit.flora=kind;
const before=dressing.children.length;
//""")
        html = swap(html, "// Keep scenery in separate sectors", """
for(const o of dressing.children.slice(before)) o.userData.layer='tree'+index;
});
//""")
        html = swap(html, "for(const node of [top,dressing,...moving]) if(node)", "if(false) for(const node of [])")
    html += (TOOLS / "cat_islands_dump.js").read_text("utf-8-sig")
    return html + """
document.body.innerHTML='<pre id="out"></pre>';
""" + bake + ";\n</script></body></html>"


def prepare(folder):
    for name in re.findall(r'<script src="([\w.-]+\.js)"', (SOURCE / "cat-island.html").read_text("utf8")):
        code = (SOURCE / name).read_text("utf-8-sig")
        if name == "cat-kit.js":
            code = swap(code, "return {boss,", """return {bake:{
    shapes:Object.values(shapes).map(s=>[s.label,s===CatShapes.boss,[CatDream,CatMagic,CatCube].includes(s)]),
    trees:Object.values(CatFlora).map(s=>s.label),homes:Object.values(CatHomes).map(s=>s.label),
    soils:Object.values(soils).map(s=>s[0]),paints:Object.values(paints),waters:Object.values(waters),
    presets:presets.map(row=>[row[0],...fields.map((_,i)=>Object.keys(sets[i]).indexOf(row[i+1])),row[7]||0]),
    keys:sets.map(s=>Object.keys(s))},boss,""")
        (folder / name).write_text(code, encoding="utf8")
    for name, path in [("three.module.js", "build/"), ("OrbitControls.js", "examples/jsm/controls/")]:
        (folder / name).write_bytes((Path(sys.argv[1]) / name).read_bytes() if len(sys.argv) > 1 else urlopen(
            "https://unpkg.com/three@0.160.0/" + path + name).read())
    (folder / "parts.html").write_text(page(), encoding="utf8")


def run(folder, name, url):
    # Now and then a Chrome never ends: it is stopped, with its children, and the page asked for again.
    for profile in range(3):
        dom = page_of(folder, url, f"{threading.current_thread().name}-{profile}")
        if dom:
            break
    else:
        raise RuntimeError(name + ": Chrome never finished")
    raw = re.search(rb'<pre id="out">(.{1000,}?)</pre>', dom, re.S)
    if not raw:
        raise RuntimeError(name + " " + dom.split(b"<body")[-1][-650:].decode("utf8", "replace"))
    return raw[1]


def page_of(folder, url, profile, seconds=40):
    chrome = subprocess.Popen([str(CHROME), "--headless=new", "--no-first-run", "--disable-background-networking",
        "--enable-unsafe-swiftshader", "--allow-file-access-from-files", "--user-data-dir=" + str(folder / profile),
        "--dump-dom", (folder / url.split("?")[0]).as_uri() + "?" + url.split("?")[1]], stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
    try:
        return chrome.communicate(timeout=seconds)[0]
    except subprocess.TimeoutExpired:
        subprocess.run(["taskkill", "/F", "/T", "/PID", str(chrome.pid)], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        chrome.communicate()


class Swatches:
    follows = None   # each palette's runs, from palettes()

    def __init__(self):
        self.ids = {}

    def add(self, seen):
        """seen: the colour (24 bits) in each run of palettes()."""
        if seen not in self.ids:
            moved = [k for k in (1, 2, 3) if any(c != seen[0] for c in seen[slice(*self.follows[k])])]
            if len(moved) > 1:
                raise RuntimeError(f"A colour follows two palettes: {seen}")
            self.ids[seen] = (len(self.ids), moved[0] if moved else 0)
        return self.ids[seen][0]

    def write(self):
        if len(self.ids) > 65535:
            raise RuntimeError("Too many colours")
        out = bytearray(struct.pack("<H", len(self.ids)))
        for seen, (_, follows) in self.ids.items():
            out.append(follows)
            for v in [seen[0]] + (list(seen[slice(*self.follows[follows])]) if follows else []):
                out += v.to_bytes(3, "big")
        return bytes(out)


def colours(runs):
    """Per vertex, its colour in every run."""
    packed = [[c[i] << 16 | c[i + 1] << 8 | c[i + 2] for i in range(0, len(c), 3)] for c in runs]
    return list(zip(*packed))


def same(a, b):
    """Two runs differ in colours only."""
    if isinstance(a, dict):
        return a.keys() == b.keys() and all(k == "c" or same(a[k], b[k]) for k in a)
    if isinstance(a, list) and a and isinstance(a[0], (dict, list)):
        return len(a) == len(b) and all(map(same, a, b))
    return a == b


def quat(q):
    return struct.pack("<4h", *(round(v * 32767) for v in q))


def layers(runs, names, swatches, texture):
    """The blocks and meshes of each named layer, one layer after the other."""
    body = bytearray()
    for name in names:
        found = [r["layers"].get(name, {"boxes": [], "meshes": []}) for r in runs]
        body += struct.pack("<H", len(found[0]["boxes"]))
        for boxes in zip(*(layer["boxes"] for layer in found)):
            b = boxes[0]
            swatch = swatches.add(colours([x["c"] for x in boxes])[0])
            body += struct.pack("<BB3f", b["node"], b["mask"] | b["cast"] << 6 | b["receive"] << 7, *b["p"])
            body += quat(b["q"]) + struct.pack("<3fH", *b["s"], swatch)
        body += struct.pack("<H", len(found[0]["meshes"]))
        for meshes in zip(*(layer["meshes"] for layer in found)):
            m, count = meshes[0], len(meshes[0]["p"]) // 3
            image = texture[m["map"]] + 1 if m["map"] >= 0 else 0
            body += struct.pack("<BBBH", m["node"], m["cast"] | m["receive"] << 1 | m["two"] << 2, image, count)
            body += struct.pack(f"<{count*3}f", *m["p"]) + struct.pack(f"<{count*3}f", *m["n"])
            if image:
                body += struct.pack(f"<{count*2}f", *m["uv"])
            else:
                body += struct.pack(f"<{count}H", *(swatches.add(c) for c in colours([x["c"] for x in meshes])))
            body += struct.pack("<I", len(m["ix"])) + struct.pack(f"<{len(m['ix'])}H", *m["ix"])
    return bytes(body)


def island(runs, texture):
    """One island's file. texture: page texture index -> index in the kit."""
    names = ["base"] + [f"{part}{i}" for part, list_ in (("tree", "trees"), ("home", "homes")) for i in range(len(runs[0]["kit"][list_]))]
    first = runs[0]
    for other in runs[1:]:
        if not all(same(first[k], other[k]) for k in ("nodes", "layers", "depth", "sea", "sides")):
            raise RuntimeError("The palette moved the geometry")
    swatches, body = Swatches(), bytearray()
    body.append(len(first["nodes"]))
    for n in first["nodes"]:
        body += struct.pack("<14fB", *n["p"], *n["q"], *n["s"], n["period"], n["bob"], n["pitch"], n["roll"], n["spin"])
    body += bytes(first["depth"])
    # Its sea, as CatIslandMix.ReadBed takes it; an island whose shape is not broken has no squares.
    body += struct.pack("<8f?H", *first["sea"], first["sides"], swatches.add(colours([r["earth"] for r in runs])[0]))
    body += layers(runs, names, swatches, texture)
    return swatches.write() + bytes(body)


def text(s):
    raw = s.encode("utf8")
    if len(raw) > 127:
        raise RuntimeError("Label too long")
    return bytes([len(raw)]) + raw


def kit(data, textures):
    """The choices and their names, the water's colours, the presets, and the pictures the islands share."""
    out = bytearray()
    out.append(len(data["shapes"]))
    for key, (label, boss, rare) in zip(data["keys"][0], data["shapes"]):
        out += text(key) + text(label) + bytes([boss | rare << 1])
    for names in (data["trees"], data["homes"], data["soils"], data["forts"]):
        out.append(len(names))
        out += b"".join(map(text, names))
    out.append(len(data["paints"]))
    out += b"".join(text(row[0]) for row in data["paints"])
    out.append(len(data["waters"]))
    for label, *rgb in data["waters"]:
        out += text(label) + b"".join(c.to_bytes(3, "big") for c in rgb)
    out.append(len(data["presets"]))
    for label, *choice in data["presets"]:
        out += text(label.split(" · ")[-1]) + bytes(choice)
    out.append(len(textures))
    for t, pixels in textures:
        swatches = Swatches()
        ids = [swatches.add(p) for p in pixels]
        out += struct.pack("<HHB", t["w"], t["h"], t["repeat"]) + swatches.write() + struct.pack(f"<{len(ids)}H", *ids)
    return bytes(out)


def bake():
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as tmp:
        folder = Path(tmp)
        prepare(folder)
        first = json.loads(markup.unescape(run(folder, "kit", "parts.html?blocks=2&shape=bay").decode("utf8")))["kit"]["keys"]
        shapes, _, _, *lists = first
        moves, Swatches.follows = palettes(*map(len, lists))
        jobs = {(shape, p): f"parts.html?blocks=2&shape={shape}&soil={lists[0][s]}&paint={lists[1][c]}&water={lists[2][w]}{'#shared' if shape == shapes[0] else ''}"
                for shape in shapes for p, (s, c, w) in enumerate(moves)}
        with ThreadPoolExecutor(4) as pool:
            done = dict(zip(jobs, pool.map(lambda j: run(folder, f"{j[0]}{j[1]}", jobs[j]), jobs)))
    files, textures, known = {}, [], {}
    choices = None
    for shape in shapes:
        runs = [json.loads(markup.unescape(done.pop((shape, p)).decode("utf8"))) for p in range(len(moves))]
        choices = dict(runs[0]["kit"], forts=runs[0]["forts"])
        local = {}
        for i, t in enumerate(runs[0]["textures"]):
            key = tuple(r["textures"][i]["hash"] for r in runs)
            if key not in known:
                known[key] = len(textures)
                textures.append((t, list(zip(*(r["textures"][i]["px"] for r in runs)))))
            local[t["id"]] = known[key]
        files["CatIsland_" + shape] = island(runs, local)
        if shape == shapes[0]:
            swatches = Swatches()
            forts = layers(runs, [f"fort{i}" for i in range(len(runs[0]["forts"]))], swatches, local)
            files["CatIslandForts"] = swatches.write() + forts
            swatches = Swatches()
            bridge = layers(runs, ["bridge"], swatches, local)
            files["CatIslandBridge"] = swatches.write() + bridge
    files["CatIslandKit"] = kit(choices, textures)
    return files


if __name__ == "__main__":
    for name, raw in bake().items():
        blob = gzip.compress(raw, mtime=0)
        file = Path(model_path(name + ".bytes"))
        if not file.exists() or gzip.decompress(file.read_bytes()) != raw:   # Pythons pack the same data differently
            file.write_bytes(blob)
        meta = file.with_suffix(".bytes.meta")
        if not meta.exists():
            meta.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n", encoding="utf8")
        print(name, len(raw), len(blob), flush=True)
