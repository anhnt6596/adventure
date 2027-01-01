// Runs inside cat-island.html, cut off before its clock (cat_islands.py): writes one island's parts, what stays the same, each
// kind of trees and each style of houses.
// Colours leave as bytes of the page's own numbers. cat_islands.py runs one page per palette and finds which of soil,
// paint and water each colour follows. The ship is a model of its own.
function bakeParts(){
  const T=THREE, near=v=>Math.round(v*1e5)/1e5, tone=c=>c.map(v=>Math.min(255,Math.max(0,Math.round(v*255))));
  world.scale.set(1,1,1);
  current.root.visible=false;
  const shared=location.hash==='#shared';   // the page that also sends what every island shares
  if(shared)CatForts.names.forEach((_,i)=>{
    const {root}=CatForts.build({...kitContext,kitten,box},top,FortAt,i);
    root.scale.multiplyScalar(Grown);
    root.userData.layer='fort'+i;
  });
  world.updateMatrixWorld(true);
  const nodes=[], pivots=new Map(), layers={}, textures={};
  function move(node,period,motion){
    if(!node)return;
    const p=new T.Vector3(),q=new T.Quaternion(),s=new T.Vector3();
    node.matrixWorld.decompose(p,q,s);
    pivots.set(node,nodes.length+1);
    nodes.push({p:p.toArray(),q:q.toArray(),s:s.toArray(),period,bob:0,pitch:0,roll:0,spin:0,...motion});
  }
  move(whale,2*Math.PI/.84,{bob:.57,roll:.064});
  move(shards,2*Math.PI/1.2,{bob:.6});
  move(halo,2*Math.PI/.22,{spin:1});
  move(lampShade,2*Math.PI/1.2,{spin:1});
  move(boat,2*Math.PI/1.5,{bob:.04,pitch:.04});
  function texture(map){
    if(textures[map.uuid])return textures[map.uuid].id;
    const {width:w,height:h}=map.image;
    const rgba=map.image.data||map.image.getContext('2d').getImageData(0,0,w,h).data;
    const px=[];
    let hash=0;
    for(let y=0;y<h;y++)for(let x=0;x<w;x++){
      const i=((map.flipY?h-1-y:y)*w+x)*4;
      const c=rgba[i]<<16|rgba[i+1]<<8|rgba[i+2];
      px.push(c);
      hash=Math.imul(hash^c,16777619)+x|0;
    }
    const id=Object.keys(textures).length;
    textures[map.uuid]={id,w,h,repeat:map.wrapT===T.RepeatWrapping,hash,
      px:shared||px.length<4096?px:null};
    return id;
  }
  const cube=box.attributes.position.array;
  world.traverseVisible(o=>{
    if(!o.isMesh)return;
    let layer='base',node=0,ship=false;
    for(let p=o;p;p=p.parent){
      if(p===M.ship)ship=true;
      if(!node&&pivots.has(p))node=pivots.get(p);
      if(p.userData.layer)layer=p.userData.layer;
    }
    if(ship||layer==='bridge'&&!shared)return;   // the bridge is the same on every island
    const m=o.material, g=o.geometry, a=g.attributes, map=m.map;
    if(Array.isArray(m))throw Error('Several materials on one mesh');
    if(!m.visible||m.opacity===0)return;
    const matrix=o.matrixWorld.clone();
    if(node){const n=nodes[node-1];matrix.premultiply(new T.Matrix4().compose(
      new T.Vector3(...n.p),new T.Quaternion(...n.q),new T.Vector3(...n.s)).invert())}
    if(matrix.determinant()<=0)throw Error('Mirrored mesh');
    const list=layers[layer]??={boxes:[],meshes:[]}, flags={node,cast:!!o.castShadow,receive:!!o.receiveShadow};
    if(!map && !m.vertexColors && a.position.count===24 && a.position.array.every((v,i)=>v===cube[i])){
      const p=new T.Vector3(),q=new T.Quaternion(),s=new T.Vector3();
      matrix.decompose(p,q,s);
      const again=new T.Matrix4().compose(p,q,s).elements;
      if(again.every((v,i)=>Math.abs(v-matrix.elements[i])<1e-4)){
        let mask=0;
        for(const i of g.index.array)mask|=1<<Math.floor(i/4);
        list.boxes.push({...flags,mask,p:p.toArray().map(near),q:q.toArray(),s:s.toArray().map(near),c:tone(m.color.toArray())});
        return;
      }
    }
    const baked=g.clone().applyMatrix4(matrix).attributes, n=a.position.count, c=[];
    if(!map)for(let i=0;i<n;i++)c.push(...tone(m.vertexColors?[a.color.getX(i),a.color.getY(i),a.color.getZ(i)]:m.color.toArray()));
    list.meshes.push({...flags,two:!!map&&m.side===T.DoubleSide,map:map?texture(map):-1,
      p:[...baked.position.array].map(near),n:[...baked.normal.array].map(near),uv:map?[...a.uv.array]:null,c,
      ix:[...(g.index?.array??Array.from({length:n},(_,i)=>i))]});
  });
  const o=seaOf.told, depth=[...depthTex.image.data];   // the sea's own picture of it: 0 to 6 units
  document.getElementById('out').textContent=JSON.stringify({kit:CatKit.bake,forts:CatForts.names,nodes,layers,textures:Object.values(textures),depth,
    sea:[o.open,o.relief??0,o.falls??.12,o.fallsFrom??55,o.murk??1,o.rock??0,o.blocks??0,o.rise??0],sides:!!o.sides,earth:tone(new T.Color(o.earth??0xa8683c).toArray())});
}
