// Who sails the new ship (ship-tile.js) with her: the admiral on his throne, the helmsman, the lookout who goes below as she lands.
//   boat: what ShipTile gave; sailor: of DogShipModel, for the helmsman; Loader: three's GLTFLoader. Sizes are in tiles.
//   empty: nobody on the throne yet.
//   field: one dog and the admiral on foot, standing where the troops do.
//   Gives update(t), t the ship's own time (2.2 to 4.4: the lookout runs for the door).
// Big: the admiral's size, seated and on foot, as the game has it (ModelScales).
function ShipCrew(T,boat,sailor,Loader,field=false,empty=false) {
  const Tile=.72,Big=1,{root,admiral,helm,lookout}=boat;
  const wear=(glb,on)=>new Loader().parse(Uint8Array.from(atob(glb),c=>c.charCodeAt(0)).buffer,'',({scene})=>{
    scene.traverse(o=>{if(o.isMesh){o.castShadow=true;const {color,map,vertexColors,side}=o.material;o.material=new T.MeshLambertMaterial({color,map,vertexColors,side})}});
    on.add(scene);
  });
  const put=(o,at,k=1)=>{o.position.set(at[0],at[1],at[2]).multiplyScalar(k);o.quaternion.set(at[3],at[4],at[5],at[6]);o.scale.set(at[7],at[8],at[9]).multiplyScalar(k);return o};
  {
    const seat=new T.Group(),k=1/Tile;root.add(seat);
    seat.scale.set(-k,k,k);seat.position.copy(admiral.position);seat.position.y+=.3042*k-.034*3.6*k;
    for(const [name,{at,glb}] of Object.entries(AdmiralBang)){
      if(empty&&name!=='chair') continue;
      const him=name==='seated'||name==='head'?Big:1,spot=put(new T.Group(),at,him);
      if(him!==1) spot.position.y+=.21*.6175*(him-1);
      seat.add(spot);wear(glb,spot);
    }
  }
  {
    const post=new T.Group(),k=3.6/Tile;post.scale.set(k,k,-k);post.position.copy(helm.position);root.add(post);
    for(const arm of sailor(post,[0,0,0],.68).arms){arm.rotation.set(-Math.PI/2,Math.sign(arm.position.x)*.22,0,'YXZ');arm.scale.y=1.68}
  }
  // A troop as the game's code recorded it, scale: its size in the world. Gives show(seconds).
  function recorded(id,scale){
    const troop=recordings.find(r=>r.id===id),bin=new Int16Array(Uint8Array.from(atob(troop.data),c=>c.charCodeAt(0)).buffer);
    const {unit}=troop,clip=troop.clips[0],cube=new T.BoxGeometry(),q=new T.Quaternion(),body=new T.Group(),parts=[];
    body.scale.setScalar(scale/Tile);root.add(body);
    for(const n of troop.nodes){
      let o=new T.Group();
      if(n.k){const m=new T.MeshLambertMaterial();m.color.setRGB((n.c>>16)/255,(n.c>>8&255)/255,(n.c&255)/255);o=new T.Mesh(cube,m);o.castShadow=true}
      parts.push(o);(n.p<0?body:parts[n.p]).add(o);
    }
    const mix=(a,b,k)=>(bin[a]+(bin[b]-bin[a])*k)/unit;
    return {body,part:name=>parts[troop.nodes.findIndex(n=>n.n===name)],show(seconds){
      const f=seconds%(clip.n/clip.fps)*clip.fps,i=Math.min(Math.floor(f),clip.n-1),k=f-i;
      parts.forEach((o,j)=>{
        const seen=clip.v[j];o.visible=true;if(o.isMesh&&seen) for(let e=0;e<seen.length&&seen[e]<=i;e+=2) o.visible=!!seen[e+1];
        const m=clip.m[j],pick=(e,w)=>[m[e]+Math.min(i,m[e+1]-1)*w,m[e]+Math.min(i+1,m[e+1]-1)*w];
        let [a,b]=pick(0,3);o.position.set(mix(a,b,k),mix(a+1,b+1,k),mix(a+2,b+2,k));
        [a,b]=pick(2,4);o.quaternion.set(bin[a],bin[a+1],bin[a+2],bin[a+3]).normalize().slerp(q.set(bin[b],bin[b+1],bin[b+2],bin[b+3]).normalize(),k);
        [a,b]=pick(4,3);o.scale.set(mix(a,b,k),mix(a+1,b+1,k),mix(a+2,b+2,k)).clampScalar(1e-4,1e4);
      });
    }};
  }
  const {body:her,show:pose,part}=recorded('AnnouncerDog',.68);
  let drawn=null;
  if(field){
    const {troops}=boat,foot=new T.Group(),on={};
    drawn=recorded('BoneDog',1);   // its recording has its size in it
    drawn.body.position.copy(troops[3].position);drawn.body.rotation.y=Math.PI;
    foot.scale.set(-Big/Tile,Big/Tile,Big/Tile);foot.position.copy(troops[2].position);root.add(foot);
    for(const [name,{at,on:under,glb}] of Object.entries(AdmiralBangFoot)){
      on[name]=put(new T.Group(),at);(on[under]||foot).add(on[name]);
      if(glb) wear(glb,on[name]);
    }
  }
  const way=[lookout.position.toArray(),[-3.03,0,-2.3],[-3.03,0,-7.32],[-2.65,0,-7.46],[0,0,-7.5],[0,0,-8.4]];
  const legs=way.slice(1).map((p,i)=>Math.hypot(p[0]-way[i][0],p[2]-way[i][2])),all=legs.reduce((a,b)=>a+b);
  const ease=k=>(k=Math.min(1,Math.max(0,k)))*k*(3-2*k);
  // lookout, arms: for a page that has her act, after update.
  return {lookout:her,arms:[part('ArmL'),part('ArmR')],update(t,clock){
    her.visible=t<4.4;
    if(drawn) drawn.show(clock);
    if(!her.visible) return;
    pose(clock);
    let far=ease((t-2.2)/2.2)*all,i=0;while(i<legs.length-1&&far>legs[i]) far-=legs[i++];
    const k=Math.min(1,far/legs[i]),a=way[i],b=way[i+1],going=t>2.2;
    her.position.set(...a.map((v,c)=>v+(b[c]-v)*k));
    if(going) her.position.y+=Math.abs(Math.sin(t*14))*.08;
    her.rotation.y=going?Math.atan2(b[0]-a[0],b[2]-a[2])+Math.PI:Math.PI;
  }};
}
