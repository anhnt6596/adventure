"""Bake the approved three.js island for DogIsland.cs. Run from the repo root.
python Tools/Blender/dog_island.py [path to three.module.js r160]
Like ship_dump.html, evaluate the real mockup in Chrome. The island already has
merged meshes and rigid skin weights. Keep its Unity-space coordinates, before
the viewer's one Z mirror, and only sample the joints, not the vertices.
"""
import base64
import gzip
import re
import subprocess
import sys
import tempfile
from pathlib import Path
from urllib.request import urlopen

from model_paths import model_path

source = Path("Docs/ui-mockups")
tools = Path(__file__).parent
chrome = Path(r"C:\Program Files\Google\Chrome\Application\chrome.exe")
three = Path(sys.argv[1]).read_text("utf8") if len(sys.argv)>1 else urlopen(
    "https://unpkg.com/three@0.160.0/build/three.module.js").read().decode()
# Inline the module so the exporter can run offline without a file:// module server.
three = three[:three.rindex("export {")] + "return {Vector3,Matrix4,Group,BoxGeometry,Color,SkinnedMesh,Bone,BufferAttribute,Float32BufferAttribute,Skeleton,Mesh,MeshLambertMaterial,MeshBasicMaterial,BufferGeometry,CanvasTexture,DataTexture,DoubleSide,SRGBColorSpace,ShaderMaterial,CylinderGeometry,LinearFilter,NearestFilter,RedFormat,AdditiveBlending,CurvePath,LineCurve3,Vector2,Quaternion};"
code = (source/"island.js").read_text("utf8")
places = re.search(r"updateGems,(\{.*?\})\);", code, re.S).group(1)
motion = code[code.index("    balloon.position.set(-24+"):code.index("    seaTime.value=time")]
code = code[code.index("  let seed="):code.index("  const SeaBeams=")]
code = code.replace("    return t=>{\n      const cycle=", "    routes.push([carrier,leg*2]);return t=>{\n      const cycle=")
js = "const T=(()=>{"+three+"})();\n"
for name in ["fleet-paint.js", "island-ship.js", "sea-bed.js"]:
    js += (source/name).read_text("utf-8-sig") + "\n"
js += "const world=new T.Group(),routes=[], $=()=>({value:0});\n"+code
js += "const places="+places+";\n"
js += "function ocean(time){const dt=1/12;"+motion+"}\n"
js += (tools/"island_stream.js").read_text("utf-8-sig") + "\n"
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
    target=Path(model_path("DogIsland.bytes"))
    target.write_bytes(gzip.compress(base64.b64decode(raw),mtime=0))
    print(target, target.stat().st_size)
