// Reads what Tools/Mockup/scene_bake.js wrote: the head, its arrays, and its meshes ready to hang.
async function openBaked(T,packed){
  const bytes=Uint8Array.from(atob(packed),c=>c.charCodeAt(0));
  const raw=await new Response(new Blob([bytes]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
  const size=new DataView(raw).getUint32(0,true),head=JSON.parse(new TextDecoder().decode(new Uint8Array(raw,4,size))),blob=4+Math.ceil(size/4)*4;
  const view=(type,at,n)=>new type(raw,blob+at,n);
  const pictures=head.maps.map(m=>{
    const t=new T.TextureLoader().load(m.src);
    t.flipY=m.flip;[t.wrapS,t.wrapT]=m.wrap;[t.magFilter,t.minFilter]=m.filter;t.colorSpace=m.space;return t;
  });
  // Several plain-coloured pieces of one look come as one mesh.
  function mesh(...pieces){
    const m=pieces[0],n=pieces.reduce((s,p)=>s+p.n,0),g=new T.BufferGeometry();
    const p=new Float32Array(n*3),normal=new Int8Array(n*4),c=new Uint16Array(n*4),ix=[];
    let at=0;
    for(const q of pieces){
      view(Int16Array,q.p,q.n*3).forEach((v,i)=>p[at*3+i]=v/head.step);
      normal.set(view(Int8Array,q.normal,q.n*4),at*4);c.set(view(Uint16Array,q.c,q.n*4),at*4);
      for(const i of view(Uint32Array,q.ix,q.count))ix.push(i+at);
      at+=q.n;
    }
    g.setAttribute('position',new T.BufferAttribute(p,3));g.setAttribute('normal',new T.BufferAttribute(normal,4,true));
    g.setAttribute('color',new T.BufferAttribute(c,4,true));g.setIndex(ix);
    if(m.uv>=0)g.setAttribute('uv',new T.BufferAttribute(view(Float32Array,m.uv,m.n*2),2));
    const look={vertexColors:true,map:pictures[m.map]??null,side:m.two?T.DoubleSide:T.FrontSide,transparent:m.opacity<1,opacity:m.opacity};
    const made=new T.Mesh(g,m.lit?new T.MeshLambertMaterial({...look,emissive:new T.Color(...m.glow)}):new T.MeshBasicMaterial(look));
    made.material.shadowSide=T.DoubleSide;made.castShadow=m.cast;made.receiveShadow=m.take;return made;
  }
  return {head,view,mesh};
}
