// Serializer paired with DogIsland.ReadScene. Bake the template, never the orbit camera.
if(routes.length!==2) throw Error('Missing market routes');
poseResidents(0);
const depthPixels=Uint8Array.from(depths,v=>Math.min(255,Math.max(0,Math.round((sea+8-v/30)*255/6))));
writeIsland(T,world,surface,depthPixels,beam,({word,num,id,clip,joints})=>{
const moving=[balloon,lantern,...boats,...gulls,ship.ship,...ship.sails];

// Market couriers have their own loop. Their skin and carried crate use the same clock.
const runners=new Set();
word(4);
routes.forEach(([parent,duration],i)=>{
  const nodes=[],bones=[];
  parent.traverse(o=>{nodes.push(o);for(const b of o.skeleton?.bones||[]){runners.add(b);bones.push(b)}});
  clip(nodes,bones,duration,t=>{(i?fruitRun:fishRun)(t);poseResidents(t)});
});
clip([],joints.filter(b=>!runners.has(b)),8,poseResidents);
clip(moving,[],Math.PI*2/.31,ocean);

// The buildings the player taps, in the order of DogIsland.Building, with the size of each tap box.
for(const key of ['castle','wheel','chests','lookout','balloon']){
  word(id(landmarks[key]));places[key].forEach(num);
}
});
