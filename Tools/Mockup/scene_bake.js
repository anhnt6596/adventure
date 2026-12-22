// Runs inside a mockup's page, added by the *_scene.py bakers next to it: meshes, their pictures and any other arrays
// go into one block of bytes with a JSON head. A scene reads it back with scene-baked.js.
function sceneBaker(T,Step){
  const blob=[],meshes=[],maps=[],seen=new Map();
  const put=array=>{while(blob.length%4)blob.push(0);const at=blob.length;for(const b of new Uint8Array(array.buffer))blob.push(b);return at};
  function picture(map){
    if(!seen.has(map)){
      let c=map.image;
      if(!c.toDataURL){
        const d=c;c=document.createElement('canvas');c.width=d.width;c.height=d.height;
        c.getContext('2d').putImageData(new ImageData(new Uint8ClampedArray(d.data),d.width,d.height),0,0);
      }
      seen.set(map,maps.length);
      maps.push({src:c.toDataURL(),flip:map.flipY,wrap:[map.wrapS,map.wrapT],filter:[map.magFilter,map.minFilter],space:map.colorSpace});
    }
    return seen.get(map);
  }
  // The mesh o, placed by matrix in the frame of the moving node (-1: none); m: its material; ix: the corners to take; who: whose it is.
  function add(o,matrix,node,m,ix,who){
    const a=o.geometry.attributes;
    const used=[...new Set(ix)],to=new Map(used.map((v,i)=>[v,i])),turn=new T.Matrix3().getNormalMatrix(matrix),v=new T.Vector3();
    const p=new Int16Array(used.length*3),normal=new Int8Array(used.length*4),c=new Uint16Array(used.length*4);
    used.forEach((j,i)=>{
      v.fromBufferAttribute(a.position,j).applyMatrix4(matrix).multiplyScalar(Step).round();
      if(v.toArray().some(x=>Math.abs(x)>32767))throw Error('Too far out '+v.toArray());
      v.toArray(p,i*3);
      v.fromBufferAttribute(a.normal,j).applyMatrix3(turn).normalize().multiplyScalar(127).round().toArray(normal,i*4);
      const tone=m.vertexColors?[a.color.getX(j),a.color.getY(j),a.color.getZ(j)]:m.color.toArray();
      tone.forEach((x,k)=>c[i*4+k]=Math.round(Math.min(1,x)*65535));c[i*4+3]=65535;
    });
    const uv=m.map&&new Float32Array(used.flatMap(j=>[a.uv.getX(j),a.uv.getY(j)]));
    meshes.push({node,n:used.length,count:ix.length,p:put(p),normal:put(normal),c:put(c),uv:uv?put(uv):-1,ix:put(new Uint32Array(ix.map(j=>to.get(j)))),
      map:m.map?picture(m.map):-1,cast:o.castShadow,take:o.receiveShadow,two:m.side===T.DoubleSide,lit:!!m.isMeshLambertMaterial,
      glow:m.emissive?m.emissive.toArray():[0,0,0],opacity:m.transparent?m.opacity:1,who});
  }
  function finish(head){
    let text='';for(const b of blob)text+=String.fromCharCode(b);
    document.getElementById('out').textContent=btoa(JSON.stringify({meshes,maps,step:Step,...head}))+'|'+btoa(text);
  }
  return {put,add,finish};
}
