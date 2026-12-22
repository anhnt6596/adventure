"""Export all nine cat presets and the full-sail flagship to Unity Gallery.
Run from the repo root: python Tools/Blender/cat_islands.py [Three r160 directory]
Offline directory must contain three.module.js and OrbitControls.js.
"""
import base64
import gzip
import re
import subprocess
import sys
import tempfile
import uuid
from pathlib import Path
from urllib.request import urlopen

source = Path("Docs/ui-mockups")
tools = Path(__file__).parent
chrome = Path(r"C:\Program Files\Google\Chrome\Application\chrome.exe")
target = Path("Assets/_Project/Resources/Models")
html = (source/"cat-island.html").read_text("utf8")
html = html[:html.index("const clock = new THREE.Clock()")]
html = html.replace("https://unpkg.com/three@0.160.0/build/", "./")
html = html.replace("https://unpkg.com/three@0.160.0/examples/jsm/", "./")
html = html.replace("<head>", """<head><script>
onerror=(msg,file,n)=>document.body.textContent=msg+" at "+file+":"+n;
</script>""")
html += (tools/"island_stream.js").read_text("utf-8-sig")
html += (tools/"cat_islands_dump.js").read_text("utf-8-sig")
html += """
document.body.innerHTML='<pre id="out"></pre>';
bakeGallery(location.hash==='#ship');
</script></body></html>"""
with tempfile.TemporaryDirectory() as tmp:
    folder = Path(tmp)
    for name in re.findall(r'<script src="([\w.-]+\.js)"',html):
        code = (source/name).read_text("utf-8-sig")
        (folder/name).write_text(code,encoding="utf8")
    for name,path in [("three.module.js","build/"),("OrbitControls.js","examples/jsm/controls/")]:
        binary = (Path(sys.argv[1])/name).read_bytes() if len(sys.argv)>1 else urlopen(
            "https://unpkg.com/three@0.160.0/"+path+name).read()
        (folder/name).write_bytes(binary)
    page = folder/"bake.html"
    page.write_text(html.replace("three/addons/controls/OrbitControls.js","./OrbitControls.js"),encoding="utf8")
    keys = ["bay","cove","ridge","chain","boss","dream","magic","cube","karst"]
    jobs = [(f"CatMap{i+1:02}","preset="+k) for i,k in enumerate(keys)]+[("DogShipPaint","preset=bay#ship")]
    results = {}
    for name,preset in jobs:
        data = subprocess.check_output([str(chrome),"--headless=new","--no-first-run","--disable-background-networking",
             "--enable-unsafe-swiftshader","--allow-file-access-from-files","--user-data-dir="+str(folder/"profile"),
             "--dump-dom",page.as_uri()+"?"+preset],stderr=subprocess.DEVNULL,timeout=60)
        raw = re.search(rb'<pre id="out">([A-Za-z0-9+/=]{10000,})</pre>',data)
        if not raw:
            raise RuntimeError(name+" "+data.split(b"<body")[-1][-650:].decode("utf8","replace"))
        results[name] = gzip.compress(base64.b64decode(raw[1],validate=True),mtime=0)
        print(name,len(results[name]),flush=True)
    for name,blob in results.items():
        file=target/(name+".bytes")
        file.write_bytes(blob)
        meta=file.with_suffix(".bytes.meta")
        if not meta.exists():
            meta.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n",encoding="utf8")
