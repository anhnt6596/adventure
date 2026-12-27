// Preview only: Bang chủ fighting on foot. Three world coordinates (the island mirrors Z), the enemy at -z.
// One timeline: down from his chair, blows with the palm wind while his mana fills, then the dragon. Everything is a
// function of its time, so it can be sought anywhere.
async function startFight({THREE:T,M,scene,renderer,camera,controls,slots,rig,pose,tick,battlePose,dragonParts,troopParts,exportPieces,exportPiece}) {
  const v=(...a)=>new T.Vector3(...a), $=id=>document.getElementById(id), params=new URLSearchParams(location.search);
  const {smoothstep,lerp,clamp}=T.MathUtils, smooth=(a,b,t)=>smoothstep(t,a,b), D=Math.PI/180;
  const bump=(a,b,c,d,t)=>smooth(a,b,t)*(1-smooth(c,d,t));
  const Side=.72, bang=slots.find(s=>s.key==='bang');
  scene.updateMatrixWorld(true);

  // ---------- where ----------
  const foot=M.ship.localToWorld(v(0,0,M.Bow-M.RampLength)).z;   // the bridge's end at sea
  bang.k=1;pose(bang);
  const sideX=40, rise=v(), startAt=bang.stand.getWorldPosition(v());
  const place=v(sideX,0,foot-1.5*Side), reach=3*Side;
  // The ground under his way, the ship's and the bridge's own.
  const ground=(()=>{
    const ray=new T.Raycaster(), own=new Set();
    for(const s of slots)s.s.traverse(o=>own.add(o));
    const n=90, at=[];
    for(let i=0;i<=n;i++){
      const u=i/n, x=lerp(startAt.x,place.x,smooth(0,.35,u)), z=lerp(startAt.z,place.z,u);
      ray.set(v(x,startAt.y+.5,z),v(0,-1,0));ray.far=3;
      const hit=ray.intersectObjects(scene.children,true).find(h=>!own.has(h.object)&&h.object.material?.opacity!==.8);
      at.push(hit?hit.point.y:(at.at(-1)??0));
    }
    // From one step to the next over the length of a stride.
    const soft=at.map((_,i)=>{let s=0,k=0;for(let j=-2;j<=2;j++){const y=at[clamp(i+j,0,n)];s+=y;k++}return s/k});
    return u=>{const f=clamp(u,0,1)*n,i=Math.min(n-1,Math.floor(f));return lerp(soft[i],soft[i+1],f-i)};
  })();
  place.y=ground(1);

  // ---------- when ----------
  const Stand=.55, Pace=1.5, way=Math.abs(place.z-startAt.z), Walk=way/Pace;
  const Down=Stand+.12+Walk+.35, Blow=1.25, Blows=3, Skill=3.1;
  const strike=.42;                       // into a blow, the palm goes out
  const parts=[{id:'down',name:'Xuống trận',from:0,to:Down},{id:'blow',name:'Đánh thường',from:Down,to:Down+Blow*Blows},
    {id:'skill',name:'Chưởng Rồng',from:Down+Blow*Blows,to:Down+Blow*Blows+Skill}];
  // Beaten: a blow too many throws him back, he drops on his knees, his head sinks, and there he stays.
  const Beaten=parts[2].to, Struck=.55, Knees=Struck+.95;
  parts.push({id:'fall',name:'Gục xuống',from:Beaten,to:Beaten+4.2});
  const End=parts[3].to;

  // ---------- his body ----------
  const down=v(0,-1,0), body=rig.torso.parent, legs=body.children.filter(c=>c!==rig.torso);
  const aim=(side,x,y,z)=>new T.Quaternion().setFromUnitVectors(down,v(side*x,y,z).normalize());
  const arms=[-1,1].map(side=>({side,arm:rig.arms[side],rest:rig.arms[side].quaternion.clone(),
    guard:aim(side,.12,-.55,.8), back:aim(side,.42,-.62,-.72), out:aim(side,-.1,.24,1), swingOut:aim(side,.5,-.8,-.25),
    // As the skill cast from the chair has them (dragon-palm.js).
    ready:aim(side,.46,-.78,.47), wind:aim(side,.52,-.45,.72), high:aim(side,.55,.35,-.75),
    flung:aim(side,.85,.12,.5), hurt:aim(side,-.45,-.5,.72), slack:aim(side,.16,-1,.3)}));
  const legRest=legs.map(l=>l.position.clone());
  // The robe's two white halves below the waist are what one sees as his trouser legs: each goes with its own leg.
  const wide=rig.torso.scale.x, hip=rig.hip;
  for(const half of rig.torso.children.filter(c=>c.isMesh && Math.abs(c.position.y+.14)<1e-3)){
    const leg=legs.find(l=>l.position.x*half.position.x>0);
    half.position.x=half.position.x*wide-leg.position.x;half.scale.x*=wide;half.scale.z*=.8;leg.add(half);   // clear of the shawl's inside
  }
  // The shawl hangs from his shoulders: its hem stays upright under him however he turns, and gives way to his legs.
  const shawl=rig.torso.children.find(c=>c.isMesh && Array.isArray(c.material) && c.geometry.groups.length===2 && c.geometry.type==='BufferGeometry');
  // It bends at the waist, where his legs do: every wall of it cut in two there.
  (()=>{
    const g=shawl.geometry,P=g.attributes.position,U=g.attributes.uv,walls=g.groups[0].count/6*4,p=[],u=[],index=[];
    const put=(i,j,t)=>{p.push(...[0,1,2].map(c=>lerp(P.array[i*3+c],P.array[j*3+c],t)));u.push(...[0,1].map(c=>lerp(U.array[i*2+c],U.array[j*2+c],t)))};
    for(let n=0;n<walls;n+=4){                       // low, low, high, high
      const t=-P.getY(n)/(P.getY(n+3)-P.getY(n)), k=p.length/3;
      for(const [i,j,s] of [[n,n,0],[n+1,n+1,0],[n+1,n+2,t],[n,n+3,t],[n,n+3,t],[n+1,n+2,t],[n+2,n+2,0],[n+3,n+3,0]])put(i,j,s);
      for(const o of [0,4])index.push(k+o,k+o+1,k+o+2,k+o,k+o+2,k+o+3);
    }
    const cut=index.length, k=p.length/3;
    for(let i=walls;i<P.count;i++)put(i,i,0);
    for(let i=g.groups[1].start;i<g.index.count;i++)index.push(g.index.getX(i)-walls+k);
    const made=new T.BufferGeometry();
    made.setAttribute('position',new T.Float32BufferAttribute(p,3));made.setAttribute('uv',new T.Float32BufferAttribute(u,2));
    made.setIndex(index);made.addGroup(0,cut,0);made.addGroup(cut,index.length-cut,1);made.computeVertexNormals();shawl.geometry=made;
  })();
  const cloth=shawl.geometry.attributes.position, hung=cloth.array.slice(), hem=Math.min(...hung.filter((_,i)=>i%3===1));
  const hang_=v(), ring_=v(), undo=new T.Matrix4();
  const Loose=1.12;
  let kneel=0, floor=0;                    // on his knees the hem lies on the ground instead of hanging
  function drape(){
    rig.torso.updateMatrix();undo.copy(rig.torso.matrix).invert();
    for(let i=0;i<cloth.count;i++){
      const x=hung[i*3],y=hung[i*3+1],z=hung[i*3+2]*Loose;
      if(y>1e-3)continue;
      // In front each panel goes with its own leg stepping out; the back is one sheet, and goes whole with the leg
      // furthest back. Else it hangs.
      const l=z>0?legs.find(l=>l.position.x*x>0):legs[0].rotation.x>legs[1].rotation.x?legs[0]:legs[1], a=l.rotation.x, with_=z>0?a<0:a>0, c=with_?Math.cos(a):1, s=with_?Math.sin(a):0;
      const by=z>0?Math.max(0,l.position.z):Math.min(0,l.position.z);
      // The waist goes along with a leg set ahead or back, but does not turn with it.
      if(y>hem+1e-3)hang_.set(x*wide,rig.torso.position.y,by+z);
      else hang_.set(x*wide,rig.torso.position.y+hem*c-z*s,by+hem*s+z*c);
      if(kneel>0 && y<=hem+1e-3){
        // Round him in a ring, over his folded legs.
        hang_.lerp(ring_.set(x*wide*1.16,floor,z>0?z+.1:z-.17),kneel);
      }
      hang_.applyMatrix4(undo);
      cloth.setXYZ(i,hang_.x,hang_.y,hang_.z);
    }
    cloth.needsUpdate=true;shawl.geometry.computeVertexNormals();shawl.frustumCulled=false;
  }
  const Tall=rig.torso.getWorldScale(v()).y;   // his units in the world's
  const Hand=arms[1];                     // the one he strikes with
  const swing=new T.Quaternion(), across=v(1,0,0);
  // Leap: off the ground, bent low first; at the top one palm is already out and the dragon with it.
  const crouch=.2, top=.66, hang=1.08, land=1.44, launch=.64, leap=1.75;
  const height=t=>t<crouch||t>land?0:t<top?leap*Math.sin(Math.PI/2*(t-crouch)/(top-crouch)):t<hang?leap:leap*(1-((t-hang)/(land-hang))**2);

  const at=v(), stood=v();                 // where he is, and the ground under him there
  function hero(t){
    const chair=t<Stand;
    bang.k=clamp(t/Stand,0,1);pose(bang);
    rig.torso.rotation.set(0,0,0);rig.neck.rotation.set(0,0,0);rig.torso.scale.y=1;rig.torso.position.x=0;
    for(const a of arms)a.arm.quaternion.copy(a.rest);
    legs.forEach((l,i)=>{l.rotation.set(0,0,0);l.scale.set(1,1,1);l.position.copy(legRest[i])});
    kneel=0;
    if(chair){drape();return}
    const breath=Math.sin(t*2.4);
    // --- walking down
    const w=clamp((t-Stand-.12)/Walk,0,1), moving=smooth(0,.05,w)*(1-smooth(.95,1,w));
    const u=w, stepped=u*way;
    at.set(lerp(startAt.x,place.x,smooth(0,.35,u)),0,lerp(startAt.z,place.z,u));
    at.y=lerp(startAt.y,ground(u),smooth(0,.03,u));
    stood.set(at.x,ground(u),at.z);
    const open=.58, stride=2*hip*Math.sin(open)*Tall*1.12, ph=stepped/stride*Math.PI, s=Math.sin(ph);
    let bob=0, lean=.07*moving, yaw=-.1*s*moving, roll=.035*Math.cos(ph)*moving, sink=0, turn=0;
    legs.forEach((l,i)=>l.rotation.x=(i?1:-1)*open*s*moving);
    arms.forEach(a=>a.arm.quaternion.premultiply(swing.setFromAxisAngle(across,a.side*.55*s*moving)));
    let pushed=0, settle=0;
    let pitch=lean, head=-lean*.6, breathe=1+.012*breath;
    // --- his stance once there: one foot ahead, the palms up
    const fight=smooth(Down-.4,Down-.05,t);
    if(fight>0){
      legs[0].position.z=legRest[0].z+.05*fight;legs[1].position.z=legRest[1].z-.05*fight;
      legs[0].rotation.x-=.18*fight;legs[1].rotation.x+=.2*fight;
      sink+=.012*fight;
      arms[0].arm.quaternion.slerp(arms[0].guard,fight);
      arms[1].arm.quaternion.slerp(arms[1].ready,fight);
    }
    // --- the blow: turned away with the palm drawn back, then all of him goes into it
    const b=t-Down;
    if(b>=0 && b<Blow*Blows){
      const p=b%Blow, draw=smooth(.04,strike-.12,p), go=smooth(strike-.09,strike+.02,p), home=smooth(strike+.3,strike+.7,p);
      const back=draw*(1-go), out=go*(1-home);
      yaw+=.72*back-.62*out;                              // the right shoulder back, then forward
      pitch+=-.09*back+.24*out;sink+=.02*back+.035*out;
      at.z-=.24*out-.06*back;                             // the front foot takes a step into it
      legs[0].rotation.x-=.2*out;legs[1].rotation.x+=.24*out;
      Hand.arm.quaternion.slerp(Hand.back,draw).slerp(Hand.out,go).slerp(Hand.ready,home);
      arms[0].arm.quaternion.slerp(arms[0].out,back*.75).slerp(arms[0].swingOut,out*.9);
      head-=yaw*.0;rig.neck.rotation.y=-yaw*.8;
    }
    // --- the dragon
    const k=t<Beaten?t-parts[2].from:-1;
    if(k>=0){
      const bend=bump(0,crouch-.03,crouch,crouch+.1,k)+.8*bump(land-.03,land+.04,land+.12,land+.42,k), h=height(k), air=smooth(crouch,crouch+.12,k)*(1-smooth(land-.1,land,k));
      const gather=smooth(.05,.4,k), windUp=smooth(crouch,launch-.12,k), push=smooth(launch-.15,launch,k), relax=.5*smooth(hang,land+.05,k)+.5*smooth(land-.08,land+.5,k);   // the arms and the turn come half back as he falls, the rest once he is down
      const tilt=smooth(crouch+.05,launch,k)*(1-smooth(hang,land-.04,k));
      at.y+=h;sink+=.075*bend;
      // He comes down still leaning, from the hips up so that his feet are flat, and straightens once he is down.
      const lean=smooth(hang,land,k)*(1-smooth(land+.1,land+.6,k));
      pitch+=.2*lean;roll-=.32*lean;
      // Side on: the striking shoulder ahead and low, the other arm flung up behind.
      pitch+=.16*push*(1-relax)+.3*bend;
      yaw+=(.55*windUp*(1-push)-.75*push)*(1-relax);
      head+=.2*tilt-.1*lean;rig.neck.rotation.y=-yaw*.8;rig.neck.rotation.z=.3*tilt+.16*lean;
      bang.stand.rotation.set(.38*tilt,0,-.5*tilt);
      legs.forEach((l,i)=>{l.rotation.x+=air*(i?.4:-.45)});
      for(const a of arms)a.arm.quaternion.slerp(a.ready,smooth(0,.12,k)).slerp(a.side>0?Hand.back:a.wind,gather);
      pushed=push*(1-relax);settle=relax;
    }
    // --- beaten
    const f=t-Beaten-Struck;
    if(f>=0){
      const hit=smooth(0,.09,f)*(1-smooth(.3,.62,f)), step=smooth(.05,.4,f), drop=smooth(.55,.55+.4,f)**1.6, sag=smooth(1.05,2,f), give=bump(.95,1.02,1.02,1.22,f);
      const slow=Math.sin((f-1)*1.5)*sag;                 // what breath he has left
      at.z+=.2*step;
      pitch+=-.34*hit+.1*drop+.12*give+.16*sag+.018*slow;yaw+=.3*hit*(1-drop)-.12*sag;roll+=.09*hit-.07*sag;
      head+=-.3*hit+.06*drop+.13*sag+.02*slow;rig.neck.rotation.z=-.12*sag;
      legs[0].rotation.x=lerp(legs[0].rotation.x-.25*step*(1-drop),1.42,drop);
      legs[1].rotation.x=lerp(legs[1].rotation.x+.3*step*(1-drop),1.42,drop);
      legs.forEach((l,i)=>{l.position.z=lerp(l.position.z,legRest[i].z+.06,drop);l.position.x=legRest[i].x*(1+.12*drop)});
      sink*=1-drop;at.y+=.065*Tall*drop-.025*give;          // on the front of his legs
      kneel=drop;floor=hip*(1-Math.cos(1.42))-.065+.012;
      // Flung out by the blow, then one palm to where it hurt, then both hang.
      arms[0].arm.quaternion.slerp(arms[0].flung,hit).slerp(arms[0].slack,smooth(.5,1.1,f));
      Hand.arm.quaternion.slerp(Hand.flung,hit).slerp(Hand.hurt,smooth(.3,.55,f)).slerp(Hand.slack,smooth(1.1,1.75,f));
    }
    // His hips turn with him, his chest the rest of the way.
    const hips=yaw*(k>=0?1:b>=0?.9:0);
    rig.torso.rotation.set(pitch,yaw-hips,roll);
    rig.neck.rotation.x=head;
    rig.torso.scale.y=breathe;
    // His feet on the ground: the wider the legs are apart, the lower he is.
    at.y+=bob-hip*Tall*(1-Math.cos(Math.min(...legs.map(l=>Math.abs(l.rotation.x)))))*(1-(k>=0?smooth(0,.15,height(k)):0));
    const p=bang.stand.parent.worldToLocal(at.clone());
    bang.stand.position.copy(p);
    if(k<0)bang.stand.rotation.set(0,hips,0);
    else{
      // The palm goes out straight at where the dragon is to strike.
      bang.stand.rotation.y=hips;bang.s.updateMatrixWorld(true);
      const way=rig.torso.worldToLocal(target.clone()).sub(Hand.arm.position).normalize();
      Hand.arm.quaternion.slerp(swing.setFromUnitVectors(down,way),pushed).slerp(Hand.ready,settle);
      arms[0].arm.quaternion.slerp(arms[0].high,pushed).slerp(arms[0].guard,settle);
    }
    // The knees give: his body comes down onto his legs, the feet stay.
    rig.torso.position.y=rig.hip-sink*1.6;
    legs.forEach(l=>{l.scale.y=1-sink*1.6/rig.hip;l.position.y=rig.hip-sink*1.6});
    if(kneel>0)legs.forEach(l=>l.scale.set(1,lerp(l.scale.y,.72,kneel),lerp(1,.6,kneel)));
    drape();
  }

  // ---------- the cats, as the game has them ----------
  const cats=[];
  async function cat(id,x,ahead,hp,scale=1){
    const troop=await troopParts.load(id), a=troopParts.actor(troop);
    a.root.rotation.y=Math.PI;a.root.scale.setScalar(scale);scene.add(a.root);
    const c={...a,x:sideX+x,z:place.z-ahead,hp,clip:n=>troop.clips.findIndex(k=>k.name===n)};
    cats.push(c);return c;
  }
  // The middle of the pack is where the dragon comes down.
  const first=await cat('StickCat',0,reach,1);
  await cat('ShieldSteelCat',-Side,reach+.35*Side,1);await cat('CrossbowCat',Side,reach+1.4*Side,1);await cat('StickCat',-.1*Side,reach+1.35*Side,1);
  const target=v(sideX,place.y+.03,place.z-reach-.5*Side), Radius=1.3;   // the skill's own reach in the game
  const flightTime=.33, hit=parts[2].from+launch+flightTime;
  const hits=[...Array(Blows)].map((_,i)=>Down+Blow*i+strike+.17);
  const StickHit=.62;                     // into its attack, the stick lands
  function catsAt(t){
    cats.forEach((c,i)=>{
      const arrive=Down+.1+.12*i, walk=1.05, left=Math.max(0,arrive-t);
      let z=c.z-left*walk, clip=left>0?c.clip('Đi'):c.clip('Đứng yên'), s=left>0?t:t+i, hurt=0;
      if(i===0)for(const h of hits)if(t>=h && t<h+1.05){clip=c.clip('Trúng đòn');s=t-h;hurt=smooth(0,.12,s)*(1-smooth(.3,.8,s))}
      if(t>=hit){clip=c.clip('Chết');s=Math.min(t-hit,1.95)}
      // For his fall the first of them is back, to strike the last blow.
      const last=t>=Beaten && i===0;
      if(last){const p=t-Beaten;clip=c.clip(p<1.3?'Đánh':'Đứng yên');s=p<1.3?p+StickHit-Struck:p;z=place.z-.72;hurt=0}
      c.root.position.set(c.x,place.y,z-.09*hurt);
      c.show(clip,s);
      c.root.visible=last || !(t>=hit+1.95);
      c.hp=last?.6:t>=hit?0:i===0?1-.2*hits.filter(h=>t>=h).length:1;
    });
  }

  // Him on foot into the game (node Tools/Blender/admirals_export.js --fight): his body cut where he moves it, and his moves
  // sampled over the ground under him, in his seat's frame and the ship model's units, as his cast from the chair is. The
  // shawl's own hang is worked out there as drape() does it.
  function sendOut(){
    exportPieces((glb,out)=>{
      hero(Down-.001);
      const [left,right]=legs[0].position.x<0?legs:[legs[1],legs[0]];
      exportPiece(glb,'AdmiralBangFightLegL',left);exportPiece(glb,'AdmiralBangFightLegR',right);
      exportPiece(glb,'AdmiralBangFightTorso',rig.torso,[bang.head,shawl,...Object.values(rig.arms)]);
      cloth.array.set(hung);
      exportPiece(glb,'AdmiralBangFightShawl',shawl);
      const scale=bang.s.getWorldScale(v()).y/M.ship.getWorldScale(v()).y*M.ship.scale.y;
      const world=bang.s.matrixWorld.clone(), base=new T.Matrix4().makeScale(scale,scale,scale).multiply(world.invert());
      const put=(list,m)=>{const p=v(),q=new T.Quaternion(),s=v();m.decompose(p,q,s);list.push(...p.toArray(),...q.toArray(),...s.toArray())};
      const Fps=30;
      const clip=(times)=>{
        const c={fps:Fps,body:[],torso:[],legL:[],legR:[],head:[],armL:[],armR:[],kneel:[]};
        for(const t of times){
          hero(t);bang.s.updateMatrixWorld(true);
          const from=stood.clone().applyMatrix4(base), over=new T.Matrix4().makeTranslation(-from.x,-from.y,-from.z).multiply(base);
          put(c.body,over.clone().multiply(body.matrixWorld));put(c.head,over.clone().multiply(bang.head.matrixWorld));
          for(const [k,o] of [['torso',rig.torso],['legL',left],['legR',right],['armL',rig.arms[-1]],['armR',rig.arms[1]]]){o.updateMatrix();put(c[k],o.matrix)}
          c.kneel.push(kneel);
        }
        return c;
      };
      const span=(a,b)=>Array.from({length:Math.round((b-a)*Fps)+1},(_,i)=>a+i/Fps);
      // One double step in the middle of his way down, by how far he has come.
      const cycle=2*2*hip*Math.sin(.58)*Tall*1.12, steps=24, from=Math.ceil(way*.4/cycle)*cycle;
      const walk=clip(Array.from({length:steps+1},(_,i)=>Stand+.12+Walk*(from+cycle*i/steps)/way));
      const skill=parts[2].from;
      const o={walk,stand:clip([Down-.001]),blow:clip(span(Down+Blow,Down+2*Blow-.001)),leap:clip(span(skill,skill+2.1)),fall:clip(span(Beaten+Struck,End-.01)),
        cycle:cycle*scale/bang.s.getWorldScale(v()).y,strike,launch,wide,palm:palmOut.clone().sub(place).applyMatrix3(new T.Matrix3().setFromMatrix4(base)).toArray(),hip,hem,loose:Loose,floor:hip*(1-Math.cos(1.42))-.065+.012};
      out['AdmiralBangFight.json']=btoa(JSON.stringify(o,(k,n)=>typeof n==='number'?+n.toFixed(4):n));
    });
  }

  // ---------- health bars, as HealthBar.cs draws them ----------
  const Plain=.36, Big=.62;               // a plain troop's width; an admiral's and the boss's
  function bar(width,color,mana){
    const g=new T.Group();scene.add(g);
    const h=clamp(width*.1,.035,.08), quad=(c,w,hh,y,o,a=1)=>{
      const m=new T.Mesh(new T.PlaneGeometry(1,1),new T.MeshBasicMaterial({color:c,transparent:true,opacity:a,depthTest:false,fog:false}));
      m.scale.set(w,hh,1);m.position.y=y;m.renderOrder=100+o;g.add(m);return m};
    quad(0x141414,width+h*.4,h*1.4,0,0,.85);
    const fill=quad(color,width,h,0,2);
    let blue;
    if(mana){const thin=h*.6,y=-(h*1.4+thin)*.5;quad(0x141414,width+h*.4,thin+h*.4,y,0,.85);blue=quad(0x409eff,width,thin,y,2)}
    const span=(m,s)=>{m.scale.x=Math.max(1e-4,width*s);m.position.x=(s-1)*width/2};
    return {g,set(at,hp,mp=0){g.position.copy(at);g.quaternion.copy(camera.quaternion);span(fill,hp);if(blue)span(blue,mp)}};
  }
  const Green=0x4de659, Red=0xf24033;
  const his=bar(Big,Green,true);
  for(const c of cats)c.bar=bar(Plain,Red,false);
  const headAt=v();
  function barsAt(t){
    bang.head.getWorldPosition(headAt);headAt.y+=.42*bang.head.getWorldScale(v()).y+.17;
    const done=hits.filter(h=>t>=h-.17).length, k=t-parts[2].from, end=t-Beaten-Struck;
    his.g.visible=t>Stand && end<.45;
    his.set(headAt,t>=Beaten?.12*(1-smooth(0,.12,end)):1-.09*smooth(Down+.6,Down+.7,t)-.08*smooth(Down+2.1,Down+2.2,t),k>=0?1-smooth(0,.12,k):.4+.2*done);
    for(const c of cats){
      c.bar.g.visible=c.root.visible && (t<hit+.25 || t>=Beaten) && c.hp>0;
      c.bar.set(v(c.root.position.x,place.y+c.tall+.1,c.root.position.z),c.hp);
    }
  }

  // ---------- the palm wind ----------
  // The shape of a palm pressed out of the air, growing as it goes, three rings of wind drawn after it, streaks beside it.
  const air=(c,o)=>new T.MeshBasicMaterial({color:c,transparent:true,opacity:o,depthWrite:false,side:T.DoubleSide});
  const wind=new T.Group();scene.add(wind);
  const palmMat=air(0xffffff,.8), glowMat=air(0xbdeef5,.4), cube=new T.BoxGeometry();
  const palm=new T.Group();wind.add(palm);
  const chunk=(m,x,y,z,w,h,d,rz=0)=>{const b=new T.Mesh(cube,m);b.position.set(x,y,z);b.scale.set(w,h,d);b.rotation.z=rz;palm.add(b);return b};
  chunk(palmMat,0,0,0,.52,.46,.12);
  [[-.2,.4,.3,.07],[-.067,.45,.4,.02],[.067,.44,.38,-.02],[.2,.38,.28,-.07]].forEach(([x,y,h,r])=>chunk(palmMat,x,y,0,.115,h,.11,r));
  chunk(palmMat,-.35,.02,0,.13,.32,.11,.75);
  const rings=[0,1,2].map(i=>{const m=new T.Mesh(new T.TorusGeometry(1,.1,4,28),glowMat.clone());wind.add(m);return m});
  const streaks=[...Array(14)].map((_,i)=>{const m=new T.Mesh(cube,palmMat.clone());wind.add(m);return m});
  const puffs=[...Array(10)].map(()=>{const m=new T.Mesh(cube,air(0xf2ead6,.8));scene.add(m);return m});
  const pawAt=v();
  function windAt(t){
    const b=t-Down, i=Math.floor(b/Blow), p=b-i*Blow-strike, on=b>=0 && i<Blows && p>=-.02;
    const flight=.28, life=.5, u=clamp(p/flight,0,1), far=reach*(1-(1-u)**1.6);
    wind.visible=on && p<life;
    if(wind.visible){
      const from=v(sideX+.06,place.y+pawHeight,place.z-.5), fade=1-smooth(flight,life,p), size=lerp(.2,.62,smooth(0,flight,p))+.12*smooth(flight,life,p);
      wind.position.set(from.x,from.y,from.z);
      palm.position.set(0,0,-far+.32);palm.scale.set(size,size,size);palm.material=palmMat;palmMat.opacity=.82*fade;
      rings.forEach((m,j)=>{
        const lag=far-.2-j*.2, r=size*(.62-.1*j);
        m.visible=lag>.12;m.position.set(0,.03,-lag+.32);m.scale.setScalar(r);m.material.opacity=(.62-.14*j)*fade;
      });
      streaks.forEach((m,j)=>{
        const a=j*2.4, r=size*(.45+.35*((j*.37)%1)), lag=far-((j*.29)%1)*.7;
        m.visible=lag>.2;m.position.set(Math.cos(a)*r,Math.sin(a)*r*.9+.04,-lag+.3);
        m.scale.set(.02,.02,.16+.22*((j*.61)%1));m.material.opacity=.7*fade;
      });
    }
    // Dust the wind raises off the ground where it strikes.
    puffs.forEach((m,j)=>{
      const q=p-.15, age=q/.45;m.visible=on && q>0 && age<1;
      if(!m.visible)return;
      const a=j/puffs.length*Math.PI*2, r=.12+.42*(1-(1-age)**2);
      m.position.set(sideX+Math.cos(a)*r,place.y+.05+.1*Math.sin(age*Math.PI),first.z-Math.sin(a)*r*.8);
      m.scale.setScalar(.085*(1-age));m.rotation.set(a,age*3,a);m.material.opacity=.85*(1-age);
    });
  }

  // ---------- the dragon, the one he casts from his chair ----------
  const {head:dragon,body:spine,ring,ball,sparks,halo,wave}=dragonParts;
  const light=new T.PointLight(0xffb332,0,5);scene.add(light);
  const scar=new T.Group();scene.add(scar);
  (()=>{
    // The ground pressed in, broken round the rim of what it hurt.
    const flat=(shape,c,o,y)=>{const m=new T.Mesh(new T.ShapeGeometry(shape),new T.MeshBasicMaterial({color:c,transparent:true,opacity:o,depthWrite:false}));m.rotation.x=-Math.PI/2;m.position.y=y;m.userData.o=o;scar.add(m)};
    let seed=7;const rnd=()=>(seed=seed*16807%2147483647)/2147483647;
    const blob=r=>new T.Shape([...Array(26)].map((_,i)=>{const a=i/26*Math.PI*2,q=r*(.93+.12*rnd());return new T.Vector2(Math.cos(a)*q,Math.sin(a)*q)}));
    flat(blob(Radius*.62),0x5b5148,.38,.004);flat(blob(Radius*.4),0x4a423b,.4,.006);
    for(let i=0;i<13;i++){
      const a=i/13*Math.PI*2+rnd()*.3;let r=Radius*(.42+.12*rnd()),b=a;const line=[[r,b]];
      while(r<Radius*(.86+.16*rnd())){r+=.13+.1*rnd();b+=(rnd()-.5)*.3;line.push([r,b])}
      const w=.034+.018*rnd(),pt=(q,c,o)=>new T.Vector2(Math.cos(c+o/q)*q,Math.sin(c+o/q)*q);
      flat(new T.Shape([...line.map(([q,c],j)=>pt(q,c,w*(1-j/line.length))),...line.map(([q,c],j)=>pt(q,c,-w*(1-j/line.length))).reverse()]),0x3a332d,.75,.008);
    }
  })();
  let path,length;
  function route(){
    // Out of the palm and straight down into the ground among them.
    path=new T.LineCurve3(palmOut,target);length=path.getLength();
  }
  const orient=(g,u)=>{const d=path.getTangentAt(clamp(u,0,1));g.rotation.set(-Math.asin(d.y),Math.atan2(d.x,d.z),.19*Math.sin(u*6),'YXZ')};
  const mainScale=.62;
  function dragonAt(t){
    const k=t-parts[2].from, on=k>=0, age=t-hit;
    const u=clamp((k-launch)/flightTime,0,1), travel=length*(.8*u+.2*u**4)+Math.max(0,age)*length*1.25/flightTime;
    const charge=on?smooth(.05,.4,k)*(1-smooth(launch-.02,launch+.14,k)):0, burst=on?smooth(-.05,.09,age)*(1-smooth(.09,.5,age)):0;
    dragon.visible=on && k>launch && travel<length;
    dragon.position.copy(path.getPointAt(Math.min(1,travel/length)));dragon.scale.setScalar(smooth(0,.7,travel)*.85*mainScale);orient(dragon,travel/length);
    let dist=travel-.37*mainScale;
    spine.forEach((g,i)=>{
      const n=1-i/spine.length,size=(.25+.75*n)*.88*mainScale;dist-=.28*size;
      g.visible=on && dist>0 && dist<length;if(!g.visible)return;
      g.position.copy(path.getPointAt(dist/length));orient(g,dist/length);g.scale.setScalar(size*smooth(-.1,.3,dist));
    });
    const hands=paw();
    ball.visible=charge+burst>.001;ball.position.copy(burst>0?target:hands);ball.scale.setScalar(Math.max(1e-3,.11*charge+burst*.8));
    halo.visible=charge>0;halo.position.copy(hands);halo.quaternion.copy(camera.quaternion);halo.material.opacity=charge;halo.scale.setScalar(.42-.22*charge);
    light.position.copy(burst>0?target.clone().add(v(0,.5,0)):hands);light.intensity=charge*.6+burst*10+(dragon.visible?2:0);
    wave.visible=on && age>0 && age<.7;wave.position.copy(target).y+=.03;wave.material.opacity=1-smooth(.1,.68,age);wave.scale.setScalar(.2+(Radius*1.15-.2)*(1-(1-clamp(age/.68,0,1))**3));
    scar.visible=on && age>=0;scar.position.copy(target);scar.position.y=place.y+.012;
    const open=1-.7*(1-clamp(age/.12,0,1))**2;scar.scale.set(open,1,open);
    for(const m of scar.children)m.material.opacity=m.userData.o*(1-smooth(1.3,2,age));
    sparks.forEach((m,i)=>{
      const a=i*2.4,r=.6+.4*Math.cos(i*17),q=age/(.46+r*.32),boom=age>=0;
      m.visible=on && (boom?q<1:charge>0);if(!m.visible)return;
      const turn=boom?a:a+k*5,R=boom?(.6+r*1.1)*q:(.62-.42*charge)*r;
      if(boom)m.position.copy(target).add(v(Math.cos(a)*R,4.6*r*q*(1-q),Math.sin(a)*R));
      else m.position.copy(hands).add(v(Math.cos(turn)*R,Math.sin(turn)*R,0));
      m.rotation.set(a,k*7,a);m.scale.setScalar(boom?.1*(1-q):.028*charge);m.scale.y*=2;
    });
  }

  // How high his palms are, measured on him once.
  let pawHeight=.5, palmOut;
  const paw=()=>{bang.s.updateMatrixWorld(true);return rig.paws[1].getWorldPosition(v())};
  hero(Down+strike+.05);pawHeight=paw().y-place.y;
  hero(parts[2].from+launch);palmOut=paw();route();

  if(exportPieces){sendOut();return}

  // ---------- the bars side by side ----------
  const row=v(sideX,place.y,place.z);
  const dog=troopParts.actor(await troopParts.load('BoneDog')), boss=troopParts.actor(await troopParts.load('PersianCat')), plainCat=troopParts.actor(await troopParts.load('StickCat'));
  const line=[[dog,-.85,Plain,Green],[plainCat,.85,Plain,Red],[boss,2.1,Big,Red]].map(([a,x,w,c])=>{scene.add(a.root);a.root.position.set(row.x+x,row.y,row.z);const b=bar(w,c,true);return {a,b}});
  function lineup(on,t){
    for(const {a,b} of line){a.root.visible=b.g.visible=on;if(on){a.show(0,t);b.set(a.root.position.clone().add(v(0,a.tall+.1,0)),.8,.5)}}
  }

  // ---------- the camera, the clock ----------
  let part=params.get('part')||'all', t=+params.get('t')||0, playing=!params.has('t'), view=params.get('view')||'near', rate=1;
  const span=()=>part==='all'||part==='bars'?{from:0,to:End}:parts.find(p=>p.id===part);
  const look=v(), was=v();let fresh=true;
  function focus(){
    if(part==='bars')return v(sideX+.6,place.y+.6,place.z);
    if(t<Down)return (t<Stand?startAt:at).clone().add(v(0,.5,0));
    return v(sideX,place.y+.55+(t>=Beaten?-.1:t>parts[2].from?.95*smooth(0,.4,t-parts[2].from):0),place.z-(t>=Beaten?.15:.75));
  }
  function see(){
    look.copy(focus());
    if(fresh){
      const wide=Math.max(1,(part==='bars'?1.7:1.1)/camera.aspect);
      if(part==='bars'){camera.fov=20;camera.position.copy(look).add(v(0,1.9,-9.5).multiplyScalar(wide))}
      else if(view==='battle'){
        // The game's fight camera.
        const p=36*D,y=-45*D,far=13.8*wide,mid=v(40.18,0,foot-2.5*Side+.84);camera.fov=20;look.copy(mid);
        camera.position.copy(mid).add(v(-Math.cos(p)*Math.sin(y)*far,Math.sin(p)*far,Math.cos(p)*Math.cos(y)*far));
      }else{camera.fov=26;camera.position.copy(look).add(v(5,2.3,-3.3).multiplyScalar(wide*(part==='down'?.85:part==='blow'?.95:part==='fall'?.7:1.5)))}
      // The middle of the picture is above the panel.
      camera.setViewOffset(innerWidth,innerHeight,0,view==='battle'&&part!=='bars'?0:Math.round(innerHeight*.1),innerWidth,innerHeight);
      camera.updateProjectionMatrix();controls.target.copy(look);fresh=false;
    }else if(view!=='battle'||part==='bars'){
      const move=look.clone().sub(was);controls.target.add(move);camera.position.add(move);
    }
    was.copy(look);
  }
  const press=()=>{
    document.querySelectorAll('[data-part]').forEach(b=>b.setAttribute('aria-pressed',b.dataset.part===part));
    document.querySelectorAll('[data-view]').forEach(b=>b.setAttribute('aria-pressed',b.dataset.view===view));
    document.querySelectorAll('[data-rate]').forEach(b=>b.setAttribute('aria-pressed',+b.dataset.rate===rate));
    $('play').textContent=playing?'Dừng':'Chạy';const s=span();$('seek').min=s.from;$('seek').max=s.to;
  };
  document.querySelectorAll('[data-part]').forEach(b=>b.onclick=()=>{part=b.dataset.part;t=span().from;playing=true;fresh=true;press()});
  document.querySelectorAll('[data-view]').forEach(b=>b.onclick=()=>{view=b.dataset.view;fresh=true;press()});
  document.querySelectorAll('[data-rate]').forEach(b=>b.onclick=()=>{rate=+b.dataset.rate;press()});
  $('play').onclick=()=>{playing=!playing;press()};
  $('seek').oninput=()=>{t=+$('seek').value;playing=false;press()};
  addEventListener('resize',()=>fresh=true);
  camera.near=.05;controls.minDistance=1;controls.maxDistance=60;press();
  const clock=new T.Clock();
  function draw(dt){
    tick(dt,clock.elapsedTime);
    const bars=part==='bars', shown=bars?Down+.0001-.01:t;
    hero(shown);catsAt(bars?0:t);windAt(bars?0:t);dragonAt(bars?0:t);
    if(bars)for(const c of cats)c.root.visible=false;
    barsAt(shown);if(bars)for(const c of cats)c.bar.g.visible=false;
    lineup(bars,clock.elapsedTime);
    see();controls.update();
    // Bars turn with the camera as it is now.
    $('seek').value=t;
    const now=parts.find(p=>t<p.to)||parts[3];$('phase').textContent=bars?'So với quân thường':now.name;
    renderer.render(scene,camera);
  }
  window.fight={orbit(deg,far){const a=deg*D;camera.position.copy(controls.target).add(v(Math.sin(a)*far,far*.15,Math.cos(a)*far));controls.target.copy(bang.head.getWorldPosition(v())).y-=.45;},seek(x){t=x;playing=false;press()},part(p){part=p;fresh=true;t=span().from;press()},view(w){view=w;fresh=true},times:{Stand,Down,Blow,strike,skill:parts[2].from,launch,hit,Beaten,Struck,End},draw:()=>draw(0),
    info:()=>({startAt:startAt.toArray(),place:place.toArray(),ground:[0,.05,.1,.2,.3,.5,.8,1].map(ground),pawHeight,palmOut:palmOut.toArray(),tall:cats.map(c=>c.tall),boss:boss.tall,head:bang.head.getWorldPosition(v()).y})};
  renderer.setAnimationLoop(()=>{
    const dt=Math.min(.05,clock.getDelta()),s=span();
    if(playing){t+=dt*rate;if(t>=s.to)t=s.from}
    draw(dt);
  });
}
