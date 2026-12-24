// Runs inside cat-island.html, cut off before its clock (cat_islands.py). bakeShip writes a ship as an island stream;
// bakeParts writes one island's parts: what stays the same, each kind of trees and each style of houses.
function bakeShip(docked){
  const T=THREE, buckets=new Map(), output=new T.Group();
  world.scale.z=1;
  M.landed=docked;
  M.snap();
  if(!docked) new T.Group().add(M.ship);   // on its own origin
  (docked?world:M.ship.parent).updateMatrixWorld(true);
  M.ship.traverseVisible(o=>{
    if(!o.isMesh)return;
    const matrix=o.matrixWorld, g=o.geometry.clone().applyMatrix4(matrix), a=g.attributes;
    const receive=!!o.userData.takes;
    const groups=Array.isArray(o.material)?g.groups:[{start:0,count:g.index?.count??a.position.count}];
    for(const group of groups){
      const m=Array.isArray(o.material)?o.material[group.materialIndex]:o.material;
      if(!m.visible||m.opacity===0)continue;
      const map=m.map;
      // Only thin, textured sheets have an exposed back.
      const two=!!map && m.side===T.DoubleSide;
      const k=[!!o.castShadow,receive,map?.uuid,two].join('/');
      if(!buckets.has(k))buckets.set(k,{map,cast:o.castShadow,receive,two,p:[],n:[],uv:[],c:[],ix:[]});
      const b=buckets.get(k), remap=new Map();
      const rev=(matrix.determinant()<0)!==(m.side===T.BackSide);
      for(let j=group.start;j<group.start+group.count;j++){
        const index=rev?[0,2,1][j%3]+j-j%3:j;
        const i=g.index?g.index.getX(index):index;
        if(!remap.has(i)){
          remap.set(i,b.p.length/3);
          for(const [to,v] of [[b.p,a.position],[b.n,a.normal]])to.push(v.getX(i),v.getY(i),v.getZ(i));
          if(map)b.uv.push(a.uv.getX(i),a.uv.getY(i));
          else if(m.vertexColors && a.color)b.c.push(a.color.getX(i),a.color.getY(i),a.color.getZ(i));
          else b.c.push(...m.color.toArray());
        }
        b.ix.push(remap.get(i));
      }
    }
  });
  for(const b of buckets.values()){
    const g=new T.BufferGeometry();
    for(const [name,v,n] of [['position',b.p,3],['normal',b.n,3],['color',b.c,3],['uv',b.uv,2]])
      if(v.length)g.setAttribute(name,new T.Float32BufferAttribute(v,n));
    g.setIndex(b.ix);
    const mesh=new T.Mesh(g,new T.MeshBasicMaterial({map:b.map||null,side:b.two?T.DoubleSide:T.FrontSide}));
    mesh.receiveShadow=b.receive;mesh.castShadow=b.cast;
    output.add(mesh);
  }
  writeIsland(T,output,null,null,null,({word})=>word(0));
}

// Colours leave as bytes of the page's own numbers. cat_islands.py runs one page per palette and finds which of soil,
// paint and water each colour follows. The ship is a model of its own.
function bakeParts(){
  const T=THREE, near=v=>Math.round(v*1e5)/1e5, tone=c=>c.map(v=>Math.min(255,Math.max(0,Math.round(v*255))));
  world.scale.z=1;
  current.root.visible=false;
  const shared=location.hash==='#shared';   // the page that also sends what every island shares
  if(shared)CatForts.names.forEach((_,i)=>
    CatForts.build({...kitContext,kitten,box},top,[40,.013,50],i).root.userData.layer='fort'+i);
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
    if(!o.isMesh || o===water)return;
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
  const depth=[];
  for(let i=0;i<256*256;i++){
    const x=SeaArea.x0+((i%256)+.5)*SeaArea.size/256;
    const z=SeaArea.z0+((i>>8)+.5)*SeaArea.size/256;
    depth.push(Math.round(Math.max(0,depthAt(x,z))*255/6));
  }
  document.getElementById('out').textContent=JSON.stringify({kit:CatKit.bake,forts:CatForts.names,nodes,layers,textures:Object.values(textures),
    water:{p:[...waterGeo.attributes.position.array],ix:[...waterGeo.index.array]},depth});
}
