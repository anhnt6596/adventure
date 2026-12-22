"""Bake one cat island of cat-island.html, its base included, into a script that another mockup's scene can load.
Run from the repo root: python Tools/Mockup/island_scene.py [Three r160 directory]
Run it again after the island changes. Output: Docs/ui-mockups/island-<shape>.js
"""
import base64
import gzip
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).parent
sys.path.insert(0, str(HERE.parent / "Blender"))
import cat_islands

SHAPE = "bay"

BAKE = r"""
function bakeScene(){
  const T=THREE,B=sceneBaker(T,200);
  world.scale.z=1;world.updateMatrixWorld(true);
  const moving=[...flags.map(o=>['flag',o]),['lamp',lampShade],['boat',boat]].filter(([,o])=>o);
  const nodes=moving.map(([kind,o])=>{
    const p=new T.Vector3(),q=new T.Quaternion();o.matrixWorld.decompose(p,q,new T.Vector3());
    return {kind,p:p.toArray(),q:q.toArray()};
  });
  world.traverseVisible(o=>{
    if(!o.isMesh||o===water)return;
    let node=-1;
    for(let p=o;p;p=p.parent){if(p===M.ship)return;const i=moving.findIndex(([,m])=>m===p);if(node<0)node=i}
    const m=o.material,g=o.geometry,a=g.attributes,matrix=o.matrixWorld.clone();
    if(m.opacity===0||!m.visible)return;
    if(node>=0)matrix.premultiply(new T.Matrix4().compose(new T.Vector3(...nodes[node].p),new T.Quaternion(...nodes[node].q),new T.Vector3(1,1,1)).invert());
    let ix=[...(g.index?.array??Array.from({length:a.position.count},(_,i)=>i))];
    if(a.aDepth){   // the seabed, only as far as the water lets it show
      const keep=[];
      for(let i=0;i<ix.length;i+=3)if([0,1,2].some(k=>a.aDepth.getX(ix[i+k])<4.2))keep.push(...ix.slice(i,i+3));
      ix=keep;
    }
    B.add(o,matrix,node,m,ix);
  });
  const N=256,depth=new Uint8Array(N*N);
  for(let i=0;i<N*N;i++)depth[i]=Math.round(255/6*Math.max(0,depthAt(SeaArea.x0+(i%N+.5)*SeaArea.size/N,SeaArea.z0+((i>>8)+.5)*SeaArea.size/N)));
  B.finish({nodes,waterY:WaterY,colors:CatKit.water,depth:{at:B.put(depth),n:N,x:SeaArea.x0,z:SeaArea.z0,size:SeaArea.size}});
}
"""


def write(folder, page, url, target, name):
    """Run the page's bake and write what it gives as a script holding const <name>."""
    (folder / "scene.html").write_text(page, encoding="utf8")
    head, blob = (base64.b64decode(part, validate=True) for part in cat_islands.run(folder, "scene", "scene.html?" + url).split(b"|"))
    raw = len(head).to_bytes(4, "little") + head + b" " * (-len(head) % 4) + blob
    packed = base64.b64encode(gzip.compress(raw, mtime=0)).decode()
    target.write_text(f"// Baked by {Path(sys.argv[0]).as_posix()}; do not edit.\nconst {name}='{packed}';\n", encoding="utf8")
    print(target, len(raw), target.stat().st_size)


def main():
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as tmp:
        folder = Path(tmp)
        cat_islands.prepare(folder)
        out = """document.body.innerHTML='<pre id="out"></pre>';"""
        page = cat_islands.swap(cat_islands.page(False), "bakeShip(location.hash==='#dock')", "bakeScene()")
        page = cat_islands.swap(page, out, (HERE / "scene_bake.js").read_text("utf8") + BAKE + out)
        write(folder, page, "preset=" + SHAPE, cat_islands.SOURCE / f"island-{SHAPE}.js", "BakedIsland")


if __name__ == "__main__":
    main()
