// Bake the visible preset before the viewer's Z mirror. Group by texture and
// shadow flags in the local frame of each independently animated object.
function bakeGallery(shipOnly){
  const T=THREE, root=new T.Group(), buckets=new Map(), pivots=new Map(), clips=[];
  world.scale.z=1;
  M.landed=!shipOnly;
  M.snap();
  if(shipOnly) root.add(M.ship);
  const source=shipOnly?root:world;
  source.updateMatrixWorld(true);
  const output=new T.Group();
  function motion(node,period,apply){
    if(!node || shipOnly)return;
    const group=new T.Group();
    node.matrixWorld.decompose(group.position,group.quaternion,group.scale);
    pivots.set(node,group);output.add(group);
    clips.push([group,period,apply]);
  }
  motion(whale,2*Math.PI/.84,(o,a)=>{
    o.position.y=restingY+.57*Math.sin(a);o.rotation.z=pitch+.064*Math.cos(a);
  });
  motion(shards,2*Math.PI/1.2,(o,a)=>o.position.y=10+.6*Math.sin(a));
  motion(halo,2*Math.PI/.22,(o,a)=>o.rotation.y=a);
  motion(lampShade,2*Math.PI/1.2,(o,a)=>o.rotation.y=a);
  motion(boat,2*Math.PI/1.5,(o,a)=>{o.position.y=WaterY+.04*Math.sin(a);o.rotation.x=.04*Math.cos(a)});
  output.updateMatrixWorld(true);
  let surface;
  source.traverseVisible(o=>{
    if(!o.isMesh)return;
    let parent=output,onShip=false;
    for(let p=o;p;p=p.parent){
      if(p===M.ship)onShip=true;
      if(pivots.has(p)){parent=pivots.get(p);break}
    }
    const matrix=parent.matrixWorld.clone().invert().multiply(o.matrixWorld);
    const g=o.geometry.clone().applyMatrix4(matrix),a=g.attributes;
    if(o===water){
      surface=new T.Mesh(g,new T.MeshBasicMaterial());
      surface.userData.palette=CatKit.water;
      output.add(surface);
      return;
    }
    const receive=onShip?!!o.userData.takes:o.receiveShadow;
    const groups=Array.isArray(o.material)?g.groups:[{start:0,count:g.index?.count??a.position.count}];
    for(const group of groups){
      const m=Array.isArray(o.material)?o.material[group.materialIndex]:o.material;
      if(!m.visible||m.opacity===0)continue;
      const map=m.map;
      // Only thin, textured sheets have an exposed back. Closed boxes and the
      // ocean floor use one outward winding even when the web material is two-sided.
      const two=!!map && m.side===T.DoubleSide;
      const k=[parent.id,!!o.castShadow,receive,map?.uuid,two].join('/');
      if(!buckets.has(k))buckets.set(k,{parent,map,cast:o.castShadow,receive,two,p:[],n:[],uv:[],c:[],ix:[]});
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
    b.parent.add(mesh);
  }
  const depth=new Uint8Array(256*256);
  for(let i=0;i<depth.length;i++){
    const x=SeaArea.x0+((i%256)+.5)*SeaArea.size/256;
    const z=SeaArea.z0+((i>>8)+.5)*SeaArea.size/256;
    depth[i]=Math.round(Math.max(0,depthAt(x,z))*255/6);
  }
  writeIsland(T,output,surface,depth,null,({word,clip})=>{
    word(clips.length);
    for(const [node,duration,apply] of clips)clip([node],[],duration,t=>apply(node,t*2*Math.PI/duration));
  });
}
