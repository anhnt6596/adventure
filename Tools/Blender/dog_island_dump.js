// Runs after the island of the mockup (island.js) is built, in its scope, and writes out for dog_island.py: every model by
// itself, in its own space (unturned, full size, its foot or middle at zero), and where each stands on the island.
// What may stand in another scene is a model of its own; what is alike is one model; a colour that varies is the side colour.
const Painted=0xff00ff;   // stands for the side colour while a model is taken down
const Roles=['idle','sword','harvest','teacher','pupil','pick','vendor','wave','customer','elder','carry','bail','peek','sort'];
const M=()=>new T.Matrix4(),models={},point3=new T.Vector3();
const lookOf=m=>m===beam?'Beam':m.userData.running?'Stream':m.userData.land?'Land':m.receiveShadow?'Figure':'FigureNoShadows';
const capital=word=>word[0].toUpperCase()+word.slice(1);

// A mesh's triangles into a part, seen from frame; of a skinned mesh only those on one joint (0: what stands still).
function pour(part,mesh,frame,joint=0){
  if(mesh.material.side===T.DoubleSide) throw Error('A mesh seen from both sides');
  const {position,normal,color,skinIndex}=mesh.geometry.attributes,idx=mesh.geometry.index.array;
  const to=M().copy(frame).invert().multiply(mesh.matrixWorld),out=part.looks[lookOf(mesh)]??={p:[],n:[],c:[],i:[]},taken=new Map();
  for(let k=0;k<idx.length;k+=3){
    if(skinIndex && skinIndex.getX(idx[k])!==joint) continue;
    for(const i of [idx[k],idx[k+1],idx[k+2]]){
      if(!taken.has(i)){
        taken.set(i,out.p.length/3);
        out.p.push(...point3.fromBufferAttribute(position,i).applyMatrix4(to).toArray());
        out.n.push(...point3.fromBufferAttribute(normal,i).transformDirection(to).toArray());
        const c=color?[0,1,2].map(j=>Math.round(255*Math.min(1,Math.max(0,color.getComponent(i,j))))):mesh.material.color?.toArray().map(v=>Math.round(255*v))||[255,255,255];
        out.c.push(...(c[0]===255&&c[1]===0&&c[2]===255?[255,255,255,0]:[...c,255]));
      }
      out.i.push(taken.get(i));
    }
  }
  if(!out.i.length) delete part.looks[lookOf(mesh)];
}
function part(model,name,{at=[0,0,0],parent='',casts=false}={}){
  const made={name,at,parent,casts,looks:{}};
  (models[model]??=[]).push(made);
  return made;
}

// A model from a group of the island. movers: {name: [object, where its pivot is (an object), the part it hangs on]}; a pivot
// of null leaves the part in the model's own space.
function model(name,group,movers={}){
  world.updateMatrixWorld(true);
  const {turn=0,size=1}=group.userData;
  const own=M().copy(group.matrixWorld).multiply(M().makeRotationY(turn)).scale(new T.Vector3(size,size,size));
  const body=part(name,"Body"),parts=new Map();
  for(const [key,[object,pivot,parent]] of Object.entries(movers)){
    const at=pivot?point3.setFromMatrixPosition(pivot.matrixWorld).applyMatrix4(M().copy(own).invert()).toArray():[0,0,0];
    parts.set(object,{made:part(name,key,{at,parent}),frame:pivot?pivot.matrixWorld:own});
  }
  group.traverse(mesh=>{
    if(!mesh.isMesh) return;
    let o=mesh;
    while(o!==group&&!parts.has(o)) o=o.parent;
    const {made,frame}=parts.get(o)||{made:body,frame:own};
    made.casts||=mesh.castShadow;
    pour(made,mesh,frame);
  });
}

// The land and all that is built on it for good. The rest hangs on groups of its own.
for(const mesh of world.children.filter(o=>o.isMesh)){
  const name=mesh.userData.running?'Stream':mesh.castShadow?'Built':'Ground';
  const made=models.DogIsland?.find(p=>p.name===name)||part('DogIsland',name,{casts:mesh.castShadow});
  world.updateMatrixWorld(true);
  pour(made,mesh,M());
}
model('VillageCastle',landmarks.castle);
model('VillageWheel',landmarks.wheel,{Up:[wheel.up,null,''],Footing:[wheel.footing,null,'']});
model('VillageChestShop',landmarks.chests);
model('VillageMarket',landmarks.market);
model('VillageLookout',landmarks.lookout);
model('VillageLighthouse',landmarks.lighthouse,{Lantern:[lantern,lantern,''],Beam:[beam,lantern,'Lantern']});
model('VillageBalloon',balloon);
model('VillageGull',gulls[0]);
for(const wing of scoutWings) wing.rotation.set(0,0,0);
model('VillageScout',scout,{WingL:[scoutWings[0],scoutWings[0],''],TipL:[scoutWings[1],scoutWings[1],'WingL'],
  WingR:[scoutWings[2],scoutWings[2],''],TipR:[scoutWings[3],scoutWings[3],'WingR']});
function drawn(draw){
  const group=new T.Group();
  draw();
  flush(group);
  group.updateMatrixWorld(true);
  return group.children;
}
for(const [name,draw] of [['Hull',()=>{hull(Painted);bench()}],['Awning',()=>awning(Painted)],['Haul',haul],['Net',net]]){
  const made=part('VillageBoat',name);
  for(const mesh of drawn(draw)) pour(made,mesh,M());
}

// The villager: one body, and for each thing he does (role) only the parts that differ, <Part><Role>. Each part's pivot is his joint.
const real=residents.slice();
for(const role of Roles){
  const meshes=drawn(()=>dog(0,0,0,0,Painted,role)),him=residents.pop();
  if(meshes.length!==1) throw Error('A villager of several meshes');
  const {bones}=meshes[0].skeleton;
  const joints=[['Torso',him.torso],['Head',him.head,'Torso'],['Tail',him.tail,'Torso'],['ArmL',him.arms[0],'Torso'],['ArmR',him.arms[1],'Torso'],
    ...him.pail?[['Pail',him.pail,'ArmR']]:[],...(him.drops||[]).map((drop,i)=>['Drop'+i,drop]),
    ...bones.slice(1).filter(b=>![him.torso,him.head,him.tail,...him.arms,him.pail,...him.drops||[]].includes(b)).map(b=>['Feet',b])];
  for(const [name,bone,parent=''] of joints){
    const pivot=M().setPosition(point3.setFromMatrixPosition(bone.matrixWorld)),at=point3.toArray();
    const made={name,at,parent,casts:true,looks:{}};
    pour(made,meshes[0],pivot,bones.indexOf(bone));
    const base=(models.Villager??=[]).find(p=>p.name===name);
    if(base && JSON.stringify(base.looks)===JSON.stringify(made.looks)) continue;
    if(base) made.name+=capital(role);
    models.Villager.push(made);
  }
}
for(const {cargo,feet,produce} of couriers){
  const load=part('Villager',produce?'LoadFruit':'LoadFish',{casts:true});
  cargo.parent.updateWorldMatrix(true,true);
  for(const mesh of cargo.children) pour(load,mesh,cargo.matrixWorld);
  if(!produce) feet.forEach((foot,i)=>{
    foot.updateWorldMatrix(true,true);
    const made=part('Villager',i?'FootR':'FootL',{at:[0,foot.position.y,0],casts:true});
    for(const mesh of foot.children) pour(made,mesh,foot.matrixWorld);
  });
}

// Where everything stands. parts: of the model, only these; paint: its side colour.
const things=[],places3=new Map();
function thing(o,model='',{parent=null,parts=[],paint=0xffffff}={}){
  if(Math.max(...o.scale.toArray())-Math.min(...o.scale.toArray())>1e-5) throw Error('Stretched: '+model);
  places3.set(o,things.length);
  things.push({model,parent:parent?places3.get(parent):-1,at:o.position.toArray(),turn:o.quaternion.toArray(),scale:o.scale.x,
    inner:o.userData.turn||0,size:o.userData.size||1,parts,paint});
}
const spot={castle:'VillageCastle',wheel:'VillageWheel',chests:'VillageChestShop',ship:'',balloon:'VillageBalloon',lighthouse:'VillageLighthouse',
  fishing:'VillageBoat',market:'VillageMarket',lookout:'VillageLookout'};
for(const [key,model] of Object.entries(spot)) thing(landmarks[key],model,key==='fishing'?{parts:['Hull','Awning','Net'],paint:blue}:{});
thing(ship.ship,'DogShipFar',{parent:mooring});
thing(boats[0],'VillageBoat',{parts:['Hull','Haul'],paint:0x119d9b});
thing(boats[1],'VillageBoat',{parts:['Hull','Awning'],paint:red});
for(const bird of gulls) thing(bird,'VillageGull');
thing(scout,'VillageScout');
thing(landmarks.elder);

const skins=new Map();
world.traverse(o=>{for(const b of o.skeleton?.bones||[]) skins.set(b,o.parent)});
const colourOf=c=>new T.Color(c).getHex();
const folk=[],walkers=new Set(couriers.map(c=>c.walker));
for(const him of real){
  if(walkers.has(him)) continue;
  const on=skins.get(him.torso),{root}=him;
  if(!on||on!==world&&!places3.has(on)) throw Error('A villager stands nowhere: '+him.role);
  folk.push({role:capital(him.role),colour:colourOf(him.colour),on:on===world?-1:places3.get(on),at:root.position.toArray(),turn:root.quaternion.toArray(),
    scale:root.scale.x,phase:him.phase});
}
const runs=couriers.map(c=>({load:c.produce?'LoadFruit':'LoadFish',colour:colourOf(c.walker.colour),phase:c.walker.phase,speed:c.speed,pause:c.pause,
  way:c.points.map(([x,z])=>[x,plaza,z])}));

// The loop of what floats and flies. It plays round and round, so it must end where it begins.
const moving=[balloon,...boats,...gulls,ship.ship,lantern],duration=Math.PI*2/.31,steps=Math.ceil(duration*12),poses=[];
const taken=t=>{ocean(t);return moving.flatMap(o=>[...o.position.toArray(),...o.quaternion.toArray()])};
const first=taken(0),last=taken(duration);
for(let i=0;i<first.length;i+=7){
  const off=Math.hypot(...[0,1,2].map(k=>first[i+k]-last[i+k])),turned=1-Math.abs([3,4,5,6].reduce((s,k)=>s+first[i+k]*last[i+k],0));
  if(off>.002||turned>1e-7) throw Error(`The loop jerks: ${i/7} is off by ${off.toFixed(3)}, turn ${turned.toExponential(1)}`);
}
for(let i=0;i<steps;i++) poses.push(...taken(i*duration/steps));

if(depths.length!==65536) throw Error('Expected a 256 x 256 depth map');
document.getElementById('out').textContent=JSON.stringify({models,things,folk,runs,
  spots:Object.keys(spot).map(key=>[places3.get(landmarks[key]),...places[key]]),berth:places3.get(mooring),scout:places3.get(scout),elder:places3.get(landmarks.elder),
  loop:{duration,steps,things:moving.slice(0,-1).map(o=>places3.get(o)),poses:poses.map(v=>+v.toFixed(5))},   // the lantern, a part of the lighthouse, comes last
  sea:{level:sea,palette:surface.userData.palette,depths:Array.from(depths)}},(key,v)=>typeof v==='number'?+v.toFixed(6):v);
