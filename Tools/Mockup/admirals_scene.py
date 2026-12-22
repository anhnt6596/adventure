"""Bake the three starting admirals of admirals.html, standing, with their idles sampled, into a script that another
mockup's scene can load. Run from the repo root: python Tools/Mockup/admirals_scene.py
Run it again after an admiral changes. Output: Docs/ui-mockups/admirals-standing.js
"""
import re
import tempfile
from pathlib import Path
from urllib.request import urlopen

import island_scene
from island_scene import HERE, cat_islands

BAKE = r"""
function bakeStanding(){
  const T=THREE,B=sceneBaker(T,4000),Rate=12,Frames=Rate*14,out=[],nodes=[];
  for(const [key,build] of Adms){
    const root=new T.Group(),from=idles.length;lastProp=null;build(root,true,0);
    const run=idles.splice(from),all=[];root.traverse(o=>all.push({o,first:null,moves:false,track:[],fade:[]}));
    for(let f=0;f<Frames;f++){
      for(const idle of run)idle(f/Rate);
      for(const n of all){
        const now=[...n.o.position.toArray(),...n.o.quaternion.toArray(),...n.o.scale.toArray()];
        n.first??=now;n.moves||=now.some((v,i)=>Math.abs(v-n.first[i])>1e-5);n.track.push(...now);
        if(n.o.isMesh&&n.o.material.transparent)n.fade.push(n.o.material.opacity);
      }
    }
    for(const idle of run)idle(0);
    root.updateMatrixWorld(true);
    // A moving part hangs under the nearest moving part above it; what stands still between them is baked in.
    const moving=all.filter(n=>n.moves),index=new Map(),first=nodes.length;
    moving.forEach((n,i)=>index.set(n.o,first+i));
    const above=o=>{for(let p=o.parent;p;p=p.parent)if(index.has(p))return p;return root};
    const inside=(o,holder)=>new T.Matrix4().copy(holder.matrixWorld).invert().multiply(o.matrixWorld);
    for(const {o,track,fade} of moving){
      const holder=above(o),still=inside(o.parent,holder);
      nodes.push({who:key,under:index.get(holder)??-1,still:still.toArray(),track:B.put(new Float32Array(track)),fade:fade.length?B.put(new Float32Array(fade)):-1});
    }
    root.traverse(o=>{
      if(!o.isMesh)return;
      const holder=index.has(o)?o:above(o),node=index.get(holder)??-1,matrix=inside(o,holder),g=o.geometry;
      const all=[...(g.index?.array??Array.from({length:g.attributes.position.count},(_,i)=>i))];
      const groups=Array.isArray(o.material)?g.groups.map(s=>[o.material[s.materialIndex],all.slice(s.start,s.start+s.count)]):[[o.material,all]];
      for(const [m,ix] of groups)B.add(o,matrix,node,m,ix,key);
    });
    const box=new T.Box3().setFromObject(root);
    out.push({key,height:box.max.y,low:box.min.y});
  }
  B.finish({admirals:out,nodes,rate:Rate,frames:Frames,scale:figScale});
}
"""


def main():
    html = (cat_islands.SOURCE / "admirals.html").read_text("utf-8-sig")
    html = html[:html.index("const Floor = -0.21")]
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as tmp:
        folder = Path(tmp)
        for name in re.findall(r'<script src="([\w.-]+\.js)"', html):
            (folder / name).write_bytes((cat_islands.SOURCE / name).read_bytes())
        parts = {"three.module.js": "build/", "controls/OrbitControls.js": "examples/jsm/", "loaders/GLTFLoader.js": "examples/jsm/",
                 "exporters/GLTFExporter.js": "examples/jsm/", "utils/BufferGeometryUtils.js": "examples/jsm/", "utils/TextureUtils.js": "examples/jsm/"}
        for name, path in parts.items():
            to = folder / "jsm" / name
            to.parent.mkdir(parents=True, exist_ok=True)
            to.write_bytes(urlopen("https://unpkg.com/three@0.160.0/" + path + name).read())
        html = html.replace("https://unpkg.com/three@0.160.0/build/", "./jsm/").replace("https://unpkg.com/three@0.160.0/examples/jsm/", "./jsm/")
        html = html.replace("<head>", """<head><script>onerror=(msg,file,n)=>document.body.textContent=msg+" at "+file+":"+n;</script>""")
        html += (HERE / "scene_bake.js").read_text("utf8") + BAKE
        html += """document.body.innerHTML='<pre id="out"></pre>';bakeStanding();\n</script></body></html>"""
        island_scene.write(folder, html, "stand", cat_islands.SOURCE / "admirals-standing.js", "BakedAdmirals")


if __name__ == "__main__":
    main()
