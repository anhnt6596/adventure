// Shared Unity island stream. All node transforms are in unmirrored hold or map space.
function writeIsland(T,world,surface,depths,beam,animations){
const buf=new ArrayBuffer(16<<20), view=new DataView(buf);
let cursor=0, triangles=0;
function byte(v){view.setUint8(cursor++,v)}
function word(v){view.setUint16(cursor,v,true);cursor+=2}
function num(v){if(!Number.isFinite(v))throw Error('Invalid float');view.setFloat32(cursor,v,true);cursor+=4}
function vec(v){num(v.x);num(v.y);num(v.z)}
function pose(o){
  vec(o.position);
  for(const n of o.quaternion.toArray())word(Math.round(n*32767));
}
const scaleTemp=new T.Vector3();const objects=[],joints=[],textures=new Map();
world.traverse(o=>objects.push(o));
const id=o=>objects.indexOf(o);
word(1);word(objects.length);
for(const o of objects){
  word(id(o.parent)+1);pose(o);vec(o.scale);
  if(o===surface){   // no mesh: the sea is drawn from its depths, 0 to 6 units
    byte(5);
    for(const rgb of o.userData.palette){byte(rgb>>16);byte(rgb>>8);byte(rgb)}
    if(depths.length!==65536) throw Error("Expected a 256 x 256 depth map");
    for(const v of depths)byte(v);
    continue;
  }
  if(o.userData.flagship){byte(8);continue}   // no mesh: the game stands its own ship here
  if(!o.isMesh){byte(0);continue}
  const g=o.geometry,a=g.attributes,m=o.material,map=m.map;
  const kind=o===beam?3:map?4:o.userData.running?6:o.userData.land?7:1;
  byte(kind);byte(o.castShadow);byte(o.receiveShadow);
  if(kind===4){
    if(textures.has(map)) byte(textures.get(map));
    else {
      byte(0);textures.set(map,textures.size+1);
      const {width:w,height:h}=map.image;
      word(w);word(h);
      const rgba=map.image.data||map.image.getContext('2d').getImageData(0,0,w,h).data;
      for(let y=0;y<h;y++)for(let x=0;x<w*4;x++)byte(rgba[(map.flipY?h-1-y:y)*w*4+x]);
    }
  }
  const bones=o.skeleton?.bones||[];
  word(bones.length);
  bones.forEach((b,i)=>{
    joints.push(b);
    const inv=o.skeleton.boneInverses[i];
    inv.elements.forEach(num);
    b.matrixWorld.decompose(b.position.clone(),b.quaternion.clone(),scaleTemp);
    vec(scaleTemp);
  });
  if(a.position.count>65535)throw Error('Mesh too large');
  word(a.position.count);
  for(let i=0;i<a.position.count;i++){
    for(const attr of [a.position,a.normal]){num(attr.getX(i));num(attr.getY(i));num(attr.getZ(i))}
    if(map){num(a.uv.getX(i));num(a.uv.getY(i))}
    else if(kind===1 || kind===6 || kind===7)for(const n of a.color?[a.color.getX(i),a.color.getY(i),a.color.getZ(i)]:m.color.toArray())byte(Math.min(255,Math.max(0,Math.round(n*255))));
    if(bones.length)word(a.skinIndex.getX(i));
  }
  const idx=g.index.array;
  const copies=m.side===T.DoubleSide?2:1;
  word(idx.length/3*copies);triangles+=idx.length/3*copies;
  for(let k=0;k<copies;k++)for(let i=0;i<idx.length;i+=3){
    word(idx[i]);word(idx[i+(k?2:1)]);word(idx[i+(k?1:2)]);
  }
}
if(triangles>65535) throw Error("Triangle count exceeds scene format");
word(triangles);
const pos=new T.Vector3(),rot=new T.Quaternion(),scale=new T.Vector3();
const sample=b=>{b.matrixWorld.decompose(pos,rot,scale);pose({position:pos,quaternion:rot})};
// A clip plays round and round, so it must end where it begins, or it jerks each time it comes round.
function round(nodes,bones,duration,fn){
  const taken=t=>{
    fn(t);
    return [...nodes.map(o=>[o.position.clone(),o.quaternion.clone()]),
      ...bones.map(b=>{b.matrixWorld.decompose(pos,rot,scale);return [pos.clone(),rot.clone()]})];
  };
  const first=taken(0),last=taken(duration);
  first.forEach(([p,q],i)=>{
    const off=p.distanceTo(last[i][0]),turned=1-Math.abs(q.dot(last[i][1]));
    if(off>.002 || turned>1e-7)throw Error(`The ${duration.toFixed(1)}s loop jerks: part ${i} of ${first.length} is off by ${off.toFixed(3)}, turn ${turned.toExponential(1)}`);
  });
}
function clip(nodes,bones,duration,fn){
  round(nodes,bones,duration,fn);
  const steps=Math.ceil(duration*12);
  num(duration);word(steps);word(nodes.length+bones.length);
  nodes.forEach(o=>word(id(o)));bones.forEach(b=>word(objects.length+joints.indexOf(b)));
  for(let i=0;i<steps;i++){
    fn(i*duration/steps);
    for(const o of nodes){byte(o.visible);pose(o)}
    for(const b of bones){byte(1);sample(b)}
  }
}
animations({word,num,id,clip,joints});
const chunks=[];
for(let i=0;i<cursor;i+=8192)chunks.push(String.fromCharCode(...new Uint8Array(buf,i,Math.min(cursor-i,8192))));
document.getElementById('out').textContent=btoa(chunks.join(''));
}
