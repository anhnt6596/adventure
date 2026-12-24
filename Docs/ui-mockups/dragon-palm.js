// Preview only. Coordinates here are Three world coordinates (the island mirrors Z).
function startDragon({THREE:T,M,scene,renderer,camera,controls,slots,rig,seatedRig,chiefRig,chiefSeatRig,frostRig,frostSeatRig,pose,tick,battleView,exportPieces}) {
  const v=(...a)=>new T.Vector3(...a), smooth=(a,b,t)=>T.MathUtils.smoothstep(t,a,b);
  const $=id=>document.getElementById(id), params=new URLSearchParams(location.search);
  const bang=slots.find(slot=>slot.key==='bang'), target=v(40,.07,-42);
  // He leaps straight out of his chair, still sitting as he leaves it, and strikes from the top of the leap, so the dragon dives.
  const leap=1.15, up0=.02, top=.4, hang=.57, land=.89, swapAt=.1;
  const height=t=>t<up0||t>land?0:t<top?leap*Math.sin(Math.PI/2*(t-up0)/(top-up0)):t<hang?leap:leap*(1-((t-hang)/(land-hang))**2);
  const seat=bang.s.getWorldPosition(v()), origin=seat.clone().add(v(0,.22+leap,-.66));
  const down=v(0,-1,0);
  // Continuous floor from the inner door to the stone bridge, in ship widths.
  function onDeckOrRamp(at){
    const p=M.ship.worldToLocal(at.clone());
    if(p.z>-.2 || p.z<M.Bow-M.RampLength-1e-6)return false;
    if(p.z>-.52)return Math.abs(p.x)<=.28;
    // Include the lip before the first board. RampWidth is 1.12 in ship-model.js.
    return Math.abs(p.x)<=(p.z<=M.Bow+.08 ? .56 : .4);
  }
  const arms=[-1,1].map(side=>{
    const arm=rig.arms[side], aim=(x,y,z)=>new T.Quaternion().setFromUnitVectors(down,v(side*x,y,z).normalize());
    const seated=seatedRig.arms[side];
    return {arm,seated,seatRest:seated.quaternion.clone(),rest:arm.quaternion.clone(),
      ready:aim(.46,-.78,.47),wind:aim(.52,-.45,.72),push:aim(-.44,-.12,1)};
  });
  // Poses an admiral with his feet this far off the ground. Down again first: the pose hands the head over from one body
  // to the other where it stands.
  function leapPose(slot,h){
    if(slot.raised)slot.raised.body.position.y-=slot.raised.by;
    pose(slot);
    const body=slot.stand.visible?slot.stand:slot.seat;
    slot.raised={body,by:h/body.parent.getWorldScale(v()).y};
    body.position.y+=slot.raised.by;
  }
  function cast(t) {
    const swap=swapAt, lift=smooth(0,swap,t), wind=smooth(swap,launch-.12,t);
    const gather=smooth(0,.24,t);   // his hands close on the ball from the moment he jumps
    const push=smooth(launch-.12,launch+.05,t), relax=smooth(launch+.32,launch+.93,t);
    bang.k=Math.min(1,.4*t/swap,Math.max(0,(launch+1.61-t)/.55));
    leapPose(bang,height(t));
    const over=.3*smooth(launch-.14,launch+.03,t)*(1-smooth(hang,land-.04,t));
    if(bang.stand.visible){
      // Chest first over the edge of the leap, upright again to land.
      bang.stand.rotation.x+=over;
    }
    const pitch=(-.3*wind+.6*push)*(1-relax);
    rig.torso.rotation.x=pitch;
    rig.neck.rotation.x=-pitch*.85-over;
    rig.torso.rotation.y=Math.atan2(origin.x-target.x,origin.z-target.z)*wind*(1-relax);
    for(const a of arms){
      // Both bodies meet in the same raised-arm pose at the chair swap.
      a.seated.quaternion.copy(a.seatRest).slerp(a.ready.clone().slerp(a.wind,gather),lift*(1-relax));
      a.arm.quaternion.copy(a.ready).slerp(a.wind,gather).slerp(a.push,push).slerp(a.rest,relax);
    }
  }

  const group=p=>{const g=new T.Group();p.add(g);return g};
  const cube=new T.BoxGeometry(), mats=new Map();
  function block(parent,c,x,y,z,w,h,d,rx=0,rz=0){
    if(!mats.has(c)) mats.set(c,new T.MeshLambertMaterial({color:c,emissive:c,emissiveIntensity:.38}));
    const m=new T.Mesh(cube,mats.get(c));parent.add(m);
    m.position.set(x,y,z);m.scale.set(w,h,d);m.rotation.set(rx,0,rz);return m;
  }
  const gold=0xffad13, ivory=0xfff9a8, amber=0xef5805, dark=0x441e24;
  const head=group(scene);
  block(head,gold,0,.03,0,.86,.65,.83);
  block(head,amber,0,-.16,.52,.58,.22,.68);
  block(head,gold,0,.03,.58,.62,.24,.73);
  block(head,dark,0,-.13,.7,.53,.11,.43);
  block(head,ivory,0,-.31,.61,.54,.1,.68,.19);
  for(const s of [-1,1]){
    block(head,dark,s*.18,.15,.86,.1,.04,.11);
    block(head,dark,s*.32,.16,.416,.24,.2,.06,0,s*.3);
    block(head,ivory,s*.32,.15,.45,.17,.085,.05,0,s*.3);
    block(head,amber,s*.33,.3,.37,.36,.1,.24,0,s*.4);
    block(head,ivory,s*.235,-.125,.81,.07,.22,.07);
    block(head,ivory,s*.33,.48,-.33,.105,.62,.11,-.85,-s*.35);
    block(head,ivory,s*.44,.73,-.72,.08,.1,.5,.32);
    block(head,ivory,s*.43,.77,-.52,.08,.31,.08,-.25);
    for(let i=0;i<3;i++)block(head,i===1?gold:amber,s*.47,.21-i*.23,-.35,.18,.21,1.08-i*.13,.44-i*.32,s*.4);
    // Swept whiskers.
    const line=new T.CatmullRomCurve3([v(s*.26,0,.83),v(s*.66,.02,.65),v(s*.83,-.22,.15),v(s*.94,-.12,-.51)]);
    head.add(new T.Mesh(new T.TubeGeometry(line,12,.026,4),mats.get(ivory)));
  }
  const body=Array.from({length:34},(_,i)=>{
    const g=group(scene);
    block(g,i%3?gold:0xffce34,0,0,0,.61,.56,.33);
    block(g,ivory,0,-.22,0,.45,.22,.34);
    block(g,amber,0,.34,-.05,.15,.29,.22,-.5);
    return g;
  });
  function ring(color,ground=false){
    const r=new T.Mesh(new T.RingGeometry(.946,1,64),new T.MeshBasicMaterial({color,side:T.DoubleSide,transparent:true,depthWrite:false}));
    if(ground)r.rotation.x=-Math.PI/2;
    scene.add(r);return r;
  }
  const marker=ring(0xffbf12,true), wave=ring(0xfff2ad,true), halo=ring(0xffbf16);
  const edge=ring(0xa04c0a,true);
  function smallDragon(){
    const parts=[head.clone(),...body.slice(0,12).map(g=>g.clone())];
    scene.add(...parts);
    return parts;
  }
  // Reuse the dragon meshes. Only roll the five arcs when a new cast starts.
  const young=Array.from({length:5},()=>{
    const parts=smallDragon();
    return {parts,ripple:ring(0xffcf53,true)};
  });
  let count=+$('passive').querySelector(':checked').value, startAngle;
  function layout(){
    const sector=2*Math.PI/(count||1);
    const landings=[];
    const nearBridge=Math.abs(target.x-40)<=2 && target.z>=-45 && target.z<=-37;
    young.forEach((dragon,i)=>{
      dragon.active=i<count;
      if(!dragon.active){
        dragon.parts.forEach(part=>part.visible=false);
        dragon.ripple.visible=false;
        return;
      }
      const {height}=dragon;
      // Prefer bridge stones for most fragments without clamping them to the rails.
      const preferBridge=nearBridge && i<count-1;
      let end,best=-Infinity;
      for(const {angle,range} of dragon.samples){
        const a=startAngle+sector*i+angle;
        const point=target.clone().add(v(Math.sin(a)*range,0,Math.cos(a)*range));
        const bridge=Math.abs(point.x-40)<1.76 && point.z>=-43.9 && point.z<=-38.1;
        const spacing=Math.min(1.4,...landings.map(other=>other.distanceTo(point)));
        const score=spacing+(bridge && preferBridge?2:0)-.11*Math.abs(angle);
        if(score>best){best=score;end=point}
      }
      landings.push(end);
      const apex=target.clone().lerp(end,.5);
      apex.y+=2*height;
      dragon.arc=new T.QuadraticBezierCurve3(target.clone(),apex,end);
      dragon.length=dragon.arc.getLength();
      dragon.ripple.position.copy(end);
    });
  }
  function scatter(){
    startAngle=Math.random()*2*Math.PI;
    for(const dragon of young){
      dragon.samples=Array.from({length:24},()=>({
        angle:(Math.random()-.5)*Math.PI*2,range:1.22+Math.random()*1.78
      }));
      dragon.height=1.15+Math.random()*.65;
      dragon.duration=.58+.12*Math.random();
    }
    layout();
  }
  $('passive').onchange=e=>{count=+e.target.value;layout()};
  function split(age){
    for(const dragon of young){
      if(!dragon.active)continue;
      const {parts,arc,length,duration,ripple}=dragon;
      let distance=length*age/duration;
      parts.forEach((part,i)=>{
        const size=.33*(1-.76*i/parts.length);
        const u=distance/length;
        part.visible=u>0 && u<1;
        if(part.visible){
          part.position.copy(arc.getPointAt(u));
          orient(part,u,arc);
          part.scale.setScalar(size*smooth(0,.42,distance));
        }
        distance-=size*(i===0?.58:.29);
      });
      const landing=(age-duration)/.28;
      ripple.visible=landing>=0 && landing<1;
      if(ripple.visible){
        ripple.scale.setScalar(.15+.46*landing);
        ripple.material.opacity=1-landing;
      }
    }
  }
  const ball=new T.Mesh(new T.IcosahedronGeometry(1,1),mats.get(ivory));scene.add(ball);
  const sparks=Array.from({length:54},(_,i)=>block(scene,i%2?gold:ivory,0,0,0,1,1,1));
  const light=new T.PointLight(0xffb332,0,4);scene.add(light);
  const launch=.45, mainScale=.8;
  function flight(){
    const sway=.02*origin.distanceTo(target), lift=.12;
    const side=v().subVectors(target,origin).cross(v(0,1,0)).normalize();
    const point=(u,y,x)=>origin.clone().lerp(target,u).add(v(0,y,0)).addScaledVector(side,x);
    return new T.CatmullRomCurve3([origin,point(.19,lift*.6,sway),point(.51,lift,-sway),point(.86,lift*.5,-sway),target]);
  }
  const flick=new T.Quaternion().setFromUnitVectors(down,v(.14,-.16,1).normalize());
  // Keep each rotating part in its own local frame. In particular the arm inherits the
  // torso's non-uniform scale, so decomposing its world matrix would skew the sleeve.
  function exportPiece(glb,name,node,exclude=[]){
    const copy=o=>{
      const c=o.clone(false);
      for(const child of o.children)if(!exclude.includes(child))c.add(copy(child));
      return c;
    };
    const mesh=copy(node);
    mesh.visible=true;mesh.position.setScalar(0);mesh.quaternion.identity();mesh.scale.setScalar(1);
    const root=new T.Group();root.add(mesh);root.updateMatrixWorld(true);glb(root,name);
  }
  if(exportPieces && !params.has('casts')){
    exportPieces((glb,out)=>{
      const piece=(name,node,exclude)=>exportPiece(glb,name,node,exclude);
      if(params.has('hounds')){
        const {dogs}=buildHounds(T,new T.Group());
        dogs.forEach((dog,i)=>dog.exportDog(['HoundEmber','HoundFlint','HoundPatch'][i],piece,out));
        return;
      }
      piece('AdmiralBangCastSeat',bang.seat,[bang.head,...Object.values(seatedRig.arms)]);
      piece('AdmiralBangCastLegs',bang.stand,[rig.torso]);
      piece('AdmiralBangCastTorso',rig.torso,[bang.head,...Object.values(rig.arms)]);
      piece('AdmiralBangCastArm',rig.arms[-1]);
      piece('DragonHead',head);
      piece('DragonSpine',body[0]);
      piece('DragonScale',body[1]);
      const scale=bang.s.getWorldScale(v()).y/M.ship.getWorldScale(v()).y*M.ship.scale.y;
      const base=new T.Matrix4().makeScale(scale,scale,scale).multiply(bang.s.matrixWorld.clone().invert());
      const track={time:[],seat:[],legs:[],shoulders:[],head:[],left:[],right:[],flick:flick.toArray(),launch};
      function sample(values,matrix){
        const p=v(),q=new T.Quaternion(),s=v();
        matrix.decompose(p,q,s);
        values.push(...p.toArray(),...q.toArray(),...s.toArray());
      }
      const times=Array.from({length:Math.ceil((launch+1.61)*60)},(_,i)=>i/60);
      for(const s of [swapAt,launch+1.61-.22])times.push(s-1e-5,s,s+1e-5);
      times.push(launch+1.61);
      track.standing=[];
      // The island scene mirrors Z for display. Store offsets in the admiral's own frame.
      const curve=flight();
      track.flight=[];
      track.duration=.25+origin.distanceTo(target)*.03;
      track.mainScale=mainScale;
      const local=bang.s.matrixWorld.clone().invert();
      for(let i=0;i<=100;i++){
        const p=curve.getPointAt(i/100).applyMatrix4(local).multiplyScalar(scale);
        track.flight.push(...p.toArray());
      }
      for(const time of times.sort((a,b)=>a-b)){
        cast(time);bang.s.updateMatrixWorld(true);
        const standing=bang.stand.visible, torso=standing?rig.torso:seatedRig.body;
        track.standing.push(standing);
        track.time.push(time);
        for(const [key,node] of [['seat',bang.seat],['legs',bang.stand],['shoulders',torso],['head',bang.head]])
          sample(track[key],base.clone().multiply(node.matrixWorld));
        for(const [i,arm] of arms.entries())sample(i?track.right:track.left,(standing?arm.arm:arm.seated).matrix);
      }
      out['AdmiralBangCast.json']=btoa(JSON.stringify(track,(key,n)=>typeof n==='number'?+n.toFixed(7):n));
    });
    return;
  }
  // A cat target at x and Unity z (the island mirrors Z), with an HP bar. Front faces the ship.
  function dummy(x,z,hp){
    const root=group(scene), fur=hp===1?0xe28752:0x727d95;
    root.position.set(x,0,-z);
    block(root,fur,0,.29,0,.43,.54,.37);
    block(root,fur,0,.7,0,.65,.48,.5);
    block(root,0xffebcf,0,.6,.25,.34,.16,.04);
    block(root,0xac3332,0,.44,0,.54,.11,.42);
    for(const s of [-1,1]){
      block(root,fur,.22*s,.98,0,.17,.2,.19,0,-.18*s);
      block(root,dark,.15*s,.74,.26,.07,.1,.04);
      block(root,fur,.13*s,.07,.05,.19,.14,.37);
    }
    const bar=group(root);
    bar.position.y=1.25;
    block(bar,dark,0,0,0,.84,.14,.035);
    const fill=block(bar,0x67e985,0,0,.03,.76,.08,.025);
    return {root,bar,fill,x,z,max:hp,hp};
  }
  // Independent of the seekable cast. Damage, HP and respawns are demo values.
  function lanePreview(){
    const toggle=$('lane'), info=$('laneInfo'), interval=3, damage=1;
    const parts=smallDragon(), speed=6.1, gate=48.2;
    const source=v();
    const flash=ball.clone(), shock=ring(0xffd05a,true);
    scene.add(flash);
    const debris=Array.from({length:16},(_,i)=>block(scene,i%2?gold:ivory,0,0,0,1,1,1));
    // Stationary cat targets. The first row falls in one hit, the rear row can stop a dragon.
    const roofEdge=-M.ship.localToWorld(v(0,M.Deck,-.2)).z;
    const foreDeck=-M.ship.localToWorld(v(0,M.Deck,-.72)).z;
    const targets=[dummy(40,foreDeck,1),
      dummy(38.95,39,1),dummy(40,39.6,1),dummy(41.05,40.2,1),
      dummy(39,42,1),dummy(40,43.4,2),dummy(41,44,2),dummy(39,46.2,1)];
    // The gesture is optional. Only start it from rest, never resume a skipped one mid-cast.
    const hand=arms[0];
    const lead=.16;
    let elapsed,x,z,explosion,active,kills,gesture,distance,length;
    const route=new T.Curve();
    route.arcLengthDivisions=640;
    route.getPoint=(u,out=v())=>lanePoint(-source.z+u*(gate+source.z),out);
    function hideDragon(){for(const part of parts)part.visible=false}
    function reset(){
      elapsed=0;active=false;gesture=false;explosion=1;hideDragon();
      flash.visible=shock.visible=false;
      for(const m of debris)m.visible=false;
      for(const enemy of targets){
        enemy.hp=enemy.max;enemy.respawn=0;enemy.root.visible=toggle.checked;
      }
      info.value=toggle.checked?'Đang chờ rồng':'';
    }
    toggle.onchange=reset;
    reset();
    function explode(at,reason){
      active=false;hideDragon();explosion=0;
      lanePoint(at,flash.position);shock.position.copy(flash.position).y=.09;
      info.value='Xuyên '+kills+' · '+reason;
    }
    function advance(dt){
      if(!toggle.checked)return;
      const free=bang.k===0 && bang.seat.visible && !(playing && t<launch);
      if(!free)gesture=false;
      if(elapsed<interval-lead && elapsed+dt>=interval-lead)gesture=free;
      elapsed+=dt;
      if(gesture){
        const phase=elapsed>=interval-lead ? elapsed-interval : elapsed;
        const weight=smooth(-lead,0,phase)*(1-smooth(.045,.29,phase));
        hand.seated.quaternion.copy(hand.seatRest).slerp(flick,weight);
        if(phase>=.29)gesture=false;
      }
      if(elapsed>=interval){
        elapsed-=interval;
        x=40+(Math.random()-.5)*3;
        if(gesture)seatedRig.paws[-1].getWorldPosition(source);
        else source.copy(seat).add(v(0,.2,-.22));
        route.updateArcLengths();length=route.getLength();distance=0;
        active=true;z=-source.z;kills=0;info.value='Đang bay';
        dt=elapsed;
      }
      if(active){
        const previous=z;
        distance=Math.min(length,distance+speed*dt);
        z=-route.getPointAt(distance/length,contact).z;
        // Sweep the nose through the sorted rows so a frame skip cannot miss or double-hit a target.
        for(const enemy of targets){
          if(!enemy.hp || previous>=enemy.z || z<enemy.z)continue;
          lanePoint(enemy.z,contact);
          if(Math.abs(contact.x-enemy.x)>.5 || contact.y>1.1)continue;
          enemy.hp=Math.max(0,enemy.hp-damage);
          if(enemy.hp){explode(enemy.z,'Nổ tại mục tiêu');break}
          enemy.respawn=5;
          info.value='Xuyên '+(++kills)+' · Bay tiếp';
        }
        if(active && distance>=length)explode(gate,'Chạm nhà mèo');
      }
      if(active){
        let at=distance;
        for(let i=0;i<parts.length;i++){
          const part=parts[i],size=.288*(1-.76*i/parts.length);
          part.visible=at>0;
          if(part.visible){
            route.getPointAt(at/length,part.position);
            route.getPointAt(Math.min(1,(at+.025)/length),ahead);
            part.lookAt(ahead);
            part.scale.setScalar(size*smooth(0,.32,at));
          }
          at-=size*(i===0 ? .6 : .29);
        }
      }
      for(const e of targets){
        if(!e.hp && (e.respawn-=dt)<=0)e.hp=e.max;
        e.root.visible=e.hp>0;
        e.bar.quaternion.copy(camera.quaternion);
        e.fill.scale.x=.76*e.hp/e.max;
        e.fill.position.x=(e.fill.scale.x-.76)/2;
      }
      explosion+=dt;
      const u=Math.min(1,explosion/.5);
      flash.visible=shock.visible=u<1;
      flash.scale.setScalar(.85*Math.sin(Math.PI*Math.sqrt(u)));
      shock.scale.setScalar(1.45*Math.sqrt(u));shock.material.opacity=1-u;
      debris.forEach((m,i)=>{
        m.visible=u<1;
        if(!m.visible)return;
        const a=i*2.4;
        m.position.copy(flash.position);
        m.position.x+=Math.cos(a)*1.4*u;m.position.z+=Math.sin(a)*1.4*u;
        m.position.y+=4*u*(1-u)-.45*u;
        m.rotation.set(a,u*6,a);m.scale.setScalar(.13*(1-u));
      });
    }
    const ahead=v(),contact=v();
    function lanePoint(at,out){
      // Pick the lane at the roof edge and finish turning during the dive.
      const lift=smooth(-source.z,roofEdge-.12,at);
      const dive=smooth(roofEdge,roofEdge+.86,at);
      const low=.5+.06*Math.sin(at*2);
      const height=T.MathUtils.lerp(source.y+.17*lift,low,dive);
      return out.set(T.MathUtils.lerp(source.x,x,dive),height,-at);
    }
    // Simulate the full elapsed time even when the renderer drops frames.
    return dt=>{
      if(!toggle.checked)return;
      do{
        const step=Math.min(dt,.05);
        advance(step);dt-=step;
      }while(dt>0);
    };
  }
  const advanceLane=lanePreview();
  let path,length,hit;
  function aim(){
    path=flight();
    length=path.getLength(); hit=launch+.25+origin.distanceTo(target)*.03;
    marker.position.copy(target);wave.position.copy(target).y+=.02;
    edge.position.copy(target);edge.scale.setScalar(.88);
  }
  aim();
  scatter();
  // Keep the spine on top even when the dragon flies almost along -Z.
  function orient(g,u,curve=path){
    const dir=curve.getTangentAt(u);
    g.rotation.set(-Math.asin(dir.y),Math.atan2(dir.x,dir.z),.19*Math.sin(u*6),'YXZ');
  }
  function frame(t){
    cast(t);
    const u=T.MathUtils.clamp((t-launch)/(hit-launch),0,1);
    const travel=length*(.8*u+.2*u**4)+Math.max(0,t-hit)*length*1.6/(hit-launch);
    const charge=smooth(0,.24,t)*(1-smooth(launch-.04,launch+.14,t));
    const burst=smooth(hit-.05,hit+.09,t)*(1-smooth(hit+.09,hit+.44,t));
    const p=path.getPointAt(Math.min(1,travel/length));
    const scale=smooth(0,1.8,travel);
    head.visible=t>launch && travel<length;
    head.position.copy(p);head.scale.setScalar(scale*.85*mainScale);
    orient(head,Math.min(1,travel/length));
    let dist=travel-.37*mainScale;
    body.forEach((g,i)=>{
      const k=1-i/body.length, size=(.25+.75*k)*.88*mainScale;
      dist-=.28*size;
      g.visible=dist>0 && dist<length;
      if(!g.visible)return;
      g.position.copy(path.getPointAt(dist/length));
      orient(g,dist/length);
      g.scale.setScalar(size*smooth(0,1.3,dist));
    });
    const palms=origin.clone().add(v(0,t<launch?height(t)-leap:0,0));   // where his hands are by now
    ball.visible=charge+burst>0;ball.position.copy(burst?target:palms);
    ball.scale.setScalar(.105*charge+burst*.87);
    halo.position.copy(palms);halo.quaternion.copy(camera.quaternion);
    halo.material.opacity=charge;halo.scale.setScalar(.42-.22*charge);
    light.position.copy(charge?palms:p);light.intensity=charge*.52+burst*10+(head.visible?2:0);
    marker.material.opacity=.85+.14*Math.sin(t*8);marker.scale.setScalar(.83);
    marker.visible=edge.visible=t<hit;
    const age=Math.max(0,t-hit);
    split(age);
    wave.material.opacity=t<hit?0:1-smooth(.1,.68,age);
    wave.scale.setScalar(.22+2.22*(1-(1-Math.min(age/.68,1))**3));
    sparks.forEach((m,i)=>{
      const a=i*2.4,r=.6+.4*Math.cos(i*17),q=age/(.46+r*.32);
      const impact=t>=hit;
      m.visible=impact?q<1:charge>0||head.visible;
      if(!m.visible)return;
      const angle=impact?a:a+t*5, radius=impact?(1+r*2)*q:(charge ? .62-.42*charge : .55)*r;
      if(impact)m.position.copy(target).add(v(Math.cos(a)*radius,6*r*q*(1-q),Math.sin(a)*radius));
      else m.position.copy(path.getPointAt(Math.max(0,(travel-i*.095)/length))).add(v(Math.cos(angle)*radius,Math.sin(angle)*radius,0)).add(v(0,palms.y-origin.y,0));
      m.rotation.set(a,t*7,a);
      m.scale.setScalar(impact ? .11*(1-q) : .028*(charge||scale));m.scale.y*=2;
    });
    return p;
  }
  // The chief's cast: he swings the staff up as he stands and brings it down to point at the deck and its skull shoots a stream of magic smoke
  // to each hound's place; each hound appears in its puff. From then on a hound lives on its own clock, outside the
  // seekable cast: it runs over the ramp and bridge to the cat house, bites it once and vanishes.
  const chiefSlot=slots.find(slot=>slot.key==='chief'), up=v(0,1,0);
  // The hounds come up on the front row of the deck's squares, as in the game: past the plank's one row, half a square in.
  const square=.72, bridgeFoot=M.ship.localToWorld(v(0,0,M.Bow-M.RampLength)).z;
  const houndScale=.558, deckSpot=v(40,0,bridgeFoot+1.5*square), gateZ=-48.2-deckSpot.z;
  const formations={1:[[0,0]],2:[[square,0],[-square,0]],3:[[square,0],[0,0],[-square,0]]}, turns=[.14,-.28,.04];
  const rise=.3, sit=.55, release=.58, stream=.4, stagger=.1, runSpeed=2.4, stride=2, biteZ=gateZ+.9;
  const chiefArm=chiefRig.arms[-1], chiefRest=chiefArm.quaternion.clone(), chiefFree=chiefRig.arms[1], freeRest=chiefFree.quaternion.clone();
  const reach=(x,y,z)=>new T.Quaternion().setFromUnitVectors(down,v(x,y,z).normalize());
  const chiefSeatArm=chiefSeatRig.arms[-1], seatArmRest=chiefSeatArm.quaternion.clone(), beside=reach(-1,.3,.3);
  const freeWind=reach(.6,.35,.8), freeStrike=reach(.75,-.35,-.75);
  const lift=new T.Quaternion().setFromUnitVectors(down,v(-1,.8,.1).normalize());
  const thrust=new T.Quaternion().setFromUnitVectors(down,v(-.3,-.1,1).normalize());
  const smokeMats=[0x58d8c8,0xeefff6,0x1d9aa6].map(c=>new T.MeshLambertMaterial({color:c,emissive:c,emissiveIntensity:.55}));
  const puffGeo=new T.IcosahedronGeometry(1,0), puffsPer=14;
  const streams=[0,1,2].map(()=>({
    puffs:Array.from({length:puffsPer},(_,j)=>{const m=new T.Mesh(puffGeo,smokeMats[j%3]);scene.add(m);return m}),
    orb:block(scene,0xffc94a,0,0,0,1,1,1)}));
  const wisps=Array.from({length:8},(_,i)=>{const m=new T.Mesh(puffGeo,smokeMats[i%2]);scene.add(m);return m});
  const staffLight=new T.PointLight(0x5fe8d6,0,3);scene.add(staffLight);
  let pack,dogs,plan=[],sitAt=0,castEnd=1,hounds=[];
  const skull=()=>chiefSlot.prop.localToWorld(v(0,1.02,0));
  function packCount(){return +$('pack').querySelector(':checked').value}
  function planHounds(){
    const n=packCount(), spots=formations[n];
    plan=spots.map(([x,z],i)=>({i,x,z,start:release+i*stagger,arrive:release+i*stagger+stream}));
    sitAt=plan.at(-1).arrive+.5;
    castEnd=sitAt+sit+.2;
    // The streams leave the skull where it is at the release.
    chiefCast(release);
    const from=skull();
    for(const h of plan){
      const to=deckSpot.clone().add(v(h.x,.32,h.z)), mid=from.clone().lerp(to,.5);
      mid.y+=.7;mid.x+=(h.x||.2)*.9;
      h.curve=new T.QuadraticBezierCurve3(from,mid,to);
    }
  }
  function chiefCast(t){
    chiefSlot.k=Math.min(1,t/rise,Math.max(0,(sitAt+sit-t)/sit));
    // The staff is twirling before he has left the chair: one full turn at his side as he stands, clear of
    // him and his chair, up and back, and on over into the blow with his weight behind it.
    const prop=chiefSlot.prop;
    if(chiefSlot.held)prop.quaternion.copy(chiefSlot.held);   // without the turn: the pose hands it on as it is held
    pose(chiefSlot);
    const u=T.MathUtils.clamp((t-release+.17)/.17,0,1), after=t-release;
    const present=smooth(0,.12,t), raise=smooth(.2,.42,t), point=u*u, relax=smooth(sitAt-.45,sitAt+.05,t), on=1-relax;
    // The blow goes a little too far and comes back.
    const jolt=after>0?Math.exp(-after*9)*Math.sin(after*22):0;
    chiefSeatArm.quaternion.copy(seatArmRest).slerp(beside,present*on);
    chiefArm.quaternion.copy(chiefRest).slerp(beside,present).slerp(lift,raise).slerp(thrust,point).slerp(chiefRest,relax);
    chiefFree.quaternion.copy(freeRest).slerp(freeWind,raise).slerp(freeStrike,point).slerp(freeRest,relax);
    const bend=(-.28*raise*(1-point)+.34*point+.12*jolt)*on, twist=(-.4*raise*(1-point)+.28*point)*on;
    chiefRig.torso.rotation.set(bend,twist,0);
    chiefRig.neck.rotation.set(-.75*bend,-.8*twist,0);
    chiefSlot.s.updateMatrixWorld(true);
    // Directions are turned into the paw's own frame through points: the island mirrors Z.
    const parent=prop.parent, grip=prop.getWorldPosition(v()), base=parent.worldToLocal(grip.clone());
    const toward=d=>new T.Quaternion().setFromUnitVectors(up,parent.worldToLocal(grip.clone().add(d)).sub(base).normalize());
    const ahead=deckSpot.clone().sub(grip).setY(0).normalize();
    const spin=T.MathUtils.clamp(t/.42,0,1), side=v(1,0,0), axis=parent.worldToLocal(grip.clone().add(side)).sub(base).normalize();
    const held=toward(v(.12,1,.75).normalize());
    const aim=toward(deckSpot.clone().add(v(0,.45,0)).sub(grip).normalize());
    // Upright while it turns, whatever his arm does; held by the middle of the shaft for the turn.
    prop.quaternion.slerp(toward(up),present*on).slerp(held,raise).slerp(toward(up),4*point*(1-point)*.6).slerp(aim,point).slerp(new T.Quaternion(),relax);
    chiefSlot.held=prop.quaternion.clone();
    prop.quaternion.premultiply(new T.Quaternion().setFromAxisAngle(axis,2*Math.PI*spin*(1.4-.4*spin)));   // quick off the chair
    prop.position.set(0,-.28*present*(1-smooth(.36,.46,t)),0).applyQuaternion(prop.quaternion);
  }
  function chiefFrame(t){
    chiefCast(t);
    const charge=smooth(0,.3,t)*(1-smooth(release,release+.25,t));
    const tip=chiefSlot.stand.visible?skull():seat;
    wisps.forEach((m,i)=>{
      m.visible=charge>0;
      if(!m.visible)return;
      const a=i*Math.PI/4+t*7, r=.2-.08*charge;
      m.position.copy(tip).add(v(Math.cos(a)*r,.05*Math.sin(a*2+i),Math.sin(a)*r));
      m.scale.setScalar(.055*charge);
    });
    const flash=smooth(release-.05,release+.05,t)*(1-smooth(release+.1,release+.5,t));
    staffLight.position.copy(tip);staffLight.intensity=1.5*charge+6*flash;
    let focus=v(),seen=0;
    streams.forEach((s,i)=>{
      const h=plan[i];
      s.orb.visible=false;
      s.puffs.forEach((m,j)=>{
        if(!h){m.visible=false;return}
        const emitted=h.start+stream*j/puffsPer, age=t-emitted;
        m.visible=age>=0 && age<.6;
        if(!m.visible)return;
        const a=j*1.7+age*6, r=.04+.16*age;
        m.position.copy(h.curve.getPoint(j/puffsPer)).add(v(Math.cos(a)*r,.25*age+Math.sin(a)*r*.6,Math.sin(a)*r));
        m.scale.setScalar(.06*(1+1.6*age)*(1-smooth(.25,.6,age)));
      });
      if(!h)return;
      const u=(t-h.start)/stream;
      s.orb.visible=u>=0 && u<1;
      if(s.orb.visible){
        s.orb.position.copy(h.curve.getPoint(u));
        s.orb.rotation.set(t*9,t*7,0);s.orb.scale.setScalar(.08);
      }
    });
  }
  // One hound on its own: appear, run to the house, one bite, vanish. A new cast takes the same hound over.
  function spawn({i,x,z}){
    const dog=dogs[i];
    dog.root.visible=true;dog.root.position.set(x,0,z);dog.root.rotation.y=Math.PI+turns[i];
    dog.summon(false,false);dog.summon(true,true);
    hounds[i]={dog,i,state:'appear',clock:0,run:0,z,gait:i*.7};
  }
  function advanceHounds(dt){
    for(const h of hounds){
      if(!h||h.state==='off')continue;
      const {dog}=h;
      h.clock+=dt;
      if(h.state==='appear' && h.clock>=.55){h.state='run';h.clock=0}
      if(h.state==='run'){
        h.run+=dt;
        const s=runSpeed*(h.run<.3?h.run*h.run/.6:h.run-.15);
        h.s=s;dog.root.position.z=Math.max(biteZ,h.z-s);
        dog.root.rotation.y=Math.PI+turns[h.i]*(1-smooth(0,.35,h.run));
        if(dog.root.position.z<=biteZ){h.state='bite';h.clock=0;dog.attack()}
      }
      if(h.state==='bite' && h.clock>=.75){h.state='vanish';h.clock=0;dog.summon(false,true)}
      if(h.state==='vanish' && h.clock>=.7){h.state='off';dog.root.visible=false}
      h.gait+=dt*(h.state==='run'?stride:1);
      dog.update(h.gait,h.state==='run',dt);
    }
  }
  function clearHounds(){
    for(const h of hounds)if(h){h.state='off';h.dog.summon(false,false);h.dog.root.visible=false}
  }

  // The chief's passive, independent of the cast. Interval, size, slow, damage and HP are demo values.
  // Now and then the skull on his staff spits a ball of magic smoke at the densest group of cats; it lands as a low
  // cloud that slows the cats inside and takes HP from them every second.
  function fogPreview(){
    const toggle=$('fog'), info=$('fogInfo');
    const interval=6, flight=.8, last=4, radius=1.5, slow=.45, walk=.55, hp=4;
    const fogMats=[0x6fe3d2,0xd9fff6,0x2a9fa8].map(c=>new T.MeshLambertMaterial({color:c,emissive:c,emissiveIntensity:.35,
      transparent:true,opacity:.55,depthWrite:false}));
    // One tight group and a few strays, so the choice is visible.
    const start=[[39.5,44],[40.3,44.4],[40.9,43.8],[40,45.1],[38.9,47.5],[41.2,49],[40,51]];
    const cats=start.map(([x,z])=>({...dummy(x,z,hp),z0:z,dead:0}));
    const ball=block(scene,0x9ff5e6,0,0,0,1,1,1), trail=Array.from({length:10},(_,i)=>{const m=new T.Mesh(puffGeo,fogMats[i%3]);scene.add(m);return m});
    const cloud=Array.from({length:22},(_,i)=>{const m=new T.Mesh(puffGeo,fogMats[i%3]);scene.add(m);return m});
    const edge=ring(0x55e0cc,true), at=v();
    let clock,arc,phase,age,hits,gesture;
    // Seated, he draws the staff back and thrusts it along the ball's launch line; the ball leaves the skull at the end of
    // the thrust.
    const windUp=.18, release=.3, settle=.75;
    const seatArm=chiefSeatRig.arms[-1], seatRest=seatArm.quaternion.clone();
    const drawBack=new T.Quaternion().setFromUnitVectors(down,v(-.25,.7,.5).normalize());
    const lunge=new T.Quaternion().setFromUnitVectors(down,v(-.1,.35,1).normalize());
    function staffGesture(){
      if(gesture===undefined)return;
      const draw=smooth(0,windUp,gesture), push=smooth(windUp,release,gesture), relax=smooth(release+.15,settle,gesture);
      seatArm.quaternion.copy(seatRest).slerp(drawBack,draw).slerp(lunge,push).slerp(seatRest,relax);
      chiefSlot.s.updateMatrixWorld(true);
      const prop=chiefSlot.prop, parent=prop.parent, grip=prop.getWorldPosition(v()), base=parent.worldToLocal(grip.clone());
      const toward=d=>new T.Quaternion().setFromUnitVectors(up,parent.worldToLocal(grip.clone().add(d)).sub(base).normalize());
      prop.quaternion.identity().slerp(toward(v(0,1,.35).normalize()),draw).slerp(toward(grip.clone().lerp(at,.5).setY(at.y+2.6).sub(grip).normalize()),push).slerp(new T.Quaternion(),relax);
      if(gesture>=settle){gesture=undefined;seatArm.quaternion.copy(seatRest);prop.quaternion.identity()}
    }
    function reset(){
      clock=interval-1.5;phase='wait';age=0;
      if(gesture!==undefined){gesture=settle;staffGesture()}
      for(const c of cats){c.z=c.z0;c.hp=c.max;c.dead=0;c.root.visible=toggle.checked}
      ball.visible=edge.visible=false;
      for(const m of [...trail,...cloud])m.visible=false;
      info.value=toggle.checked?'Đang chờ':'';
    }
    toggle.onchange=reset;
    // The cat with the most others within the cloud's radius; ties go to the one nearest the ship.
    function densest(){
      let best=null,score=-1;
      for(const c of cats){
        if(!c.hp)continue;
        const n=cats.filter(o=>o.hp && Math.hypot(o.x-c.x,o.z-c.z)<=radius).length-c.z*1e-3;
        if(n>score){score=n;best=c}
      }
      return best;
    }
    function inCloud(c){return phase==='cloud' && c.hp && Math.hypot(c.x-at.x,-c.z-at.z)<=radius}
    function advance(dt){
      if(!toggle.checked)return;
      clock+=dt;age+=dt;
      if(phase==='wait' && clock>=interval){
        const target=densest();
        if(target){
          at.set(target.x,.05,-target.z);
          // Only from his chair at rest; while the cast has him standing the ball just leaves the skull.
          const seated=chiefSlot.k===0 && chiefSlot.seat.visible;
          gesture=seated?0:undefined;
          phase='aim';age=seated?0:release;clock=0;info.value='Thả mây mù';
        }
      }
      if(gesture!==undefined){gesture+=dt;staffGesture()}
      if(phase==='aim' && age>=release){
        const from=skull(), mid=from.clone().lerp(at,.5);mid.y+=2.6;
        arc=new T.QuadraticBezierCurve3(from,mid,at.clone());
        phase='fly';age=0;
      }
      // The cloud bursts open just before the ball touches down, swallowing it.
      if(phase==='fly' && age>=flight-.12){phase='cloud';age=0;hits=new Set();edge.position.copy(at)}
      if(phase==='cloud' && age>=last){phase='wait';age=0}
      for(const c of cats){
        if(!c.hp){
          if((c.dead-=dt)<=0){c.hp=c.max;c.z=51}
        }else{
          const inside=inCloud(c);
          if(inside){
            hits.add(c);
            // HP goes once per whole second spent inside.
            c.fogTime=(c.fogTime||0)+dt;
            while(c.fogTime>=1 && c.hp){c.fogTime-=1;c.hp--}
            if(!c.hp)c.dead=2;
          }else c.fogTime=0;
          c.z-=walk*(inside?slow:1)*dt;
          if(c.z<38.6)c.z=51;
        }
        c.root.visible=c.hp>0;
        c.root.position.set(c.x,Math.abs(Math.sin(c.z*9))*.05,-c.z);
        c.bar.quaternion.copy(camera.quaternion);
        c.fill.scale.x=.76*c.hp/c.max;c.fill.position.x=(c.fill.scale.x-.76)/2;
      }
      ball.visible=phase==='fly';
      trail.forEach((m,i)=>{
        const u=age/flight-i*.035;
        m.visible=phase==='fly' && u>0;
        if(!m.visible)return;
        m.position.copy(arc.getPoint(Math.min(1,u)));m.scale.setScalar(.09*(1-i/trail.length)+.03);
      });
      if(ball.visible){ball.position.copy(arc.getPoint(age/flight));ball.rotation.set(age*9,age*7,0);ball.scale.setScalar(.16)}
      const show=phase==='cloud', grow=1-(1-Math.min(1,age/.22))**3, fade=1-smooth(last-.6,last,age);
      edge.visible=show;edge.scale.setScalar(radius*grow);edge.material.opacity=.9*fade;
      cloud.forEach((m,i)=>{
        m.visible=show;
        if(!show)return;
        const a=i*2.4+age*.6*(i%2?1:-1), r=radius*(.2+.7*((i*7)%11)/10)*grow;
        m.position.set(at.x+Math.cos(a)*r,.18+.22*((i*5)%3)/2+.05*Math.sin(age*2+i),at.z+Math.sin(a)*r);
        m.scale.setScalar((.32+.14*((i*3)%4)/3)*grow*fade);
      });
      if(show)info.value='Trúng '+hits.size+' mèo';
    }
    reset();
    // The thrust alone, seated, toward point (for the game's export).
    function strike(g,point){at.copy(point);gesture=g;staffGesture()}
    return {advance,reset,strike,settle};
  }
  const fogPassive=fogPreview();
  const alive=()=>hounds.filter(h=>h && h.state!=='off');


  // Lady Frost's cast: she tosses her umbrella up as she stands. It opens out huge over the bow and glides to the cat
  // house with a rain falling under it; every cat the rain touches freezes for the upgrade's seconds. There it shrinks
  // away, pops back into her paw and she sits. The cast is seekable; the cats live on their own clock. Sizes, times and HP are demo values.
  const frostSlot=slots.find(slot=>slot.key==='frost');
  const frostArm=frostRig.arms[-1], frostRest=frostArm.quaternion.clone();
  const frostFree=frostRig.arms[1], frostFreeRest=frostFree.quaternion.clone();
  const tossUp=reach(-.15,1,.2), sweep=reach(-1,-.15,.25), freeSweep=reach(1,.1,-.1), freeUp=reach(.55,1,.15);
  let fist=null;   // where the umbrella's grip is on her arm
  const toss=.4, apex=1, glideEnd=2.7, gone=2.95, back=3.15, frostEnd=3.9, rainOn=toss, rainOff=glideEnd;
  // The rain's front edge stops at the face of the cat house (Unity z 48.2).
  const skyY=4.6, canopyR=2.6, rainFall=.45, glideTo=-48.2+canopyR, thrownFrom=v();
  const flyer=new T.Group();scene.add(flyer);flyer.visible=false;
  let flyerBase=1, flyerTop=1;
  // The umbrella in flight: a copy of the one in her paw, so the pose code keeps the real one.
  function buildFlyer(){
    const copy=frostSlot.prop.clone(true);
    copy.position.set(0,0,0);copy.quaternion.identity();copy.scale.setScalar(1);
    flyer.add(copy);
    const box=new T.Box3().setFromObject(flyer), size=box.getSize(v());
    flyerBase=Math.max(size.x,size.z)/2;flyerTop=box.max.y;
  }
  // Where the umbrella leaves her paw: run the cast to the toss once and read it.
  function measureToss(){
    frostFrame(toss);frostSlot.s.updateMatrixWorld(true);frostSlot.prop.getWorldPosition(thrownFrom);
    frostFrame(0);
  }
  // Sleet: ice needles slanting in a cold wind, each shattering into a flat burst of chips where it lands.
  const rainGeo=new T.OctahedronGeometry(1,0);
  const rainMat=new T.MeshBasicMaterial({color:0xe4f7ff,transparent:true,opacity:.9,blending:T.AdditiveBlending,depthWrite:false});
  const wind=.35, tilt=Math.atan2(wind,4);
  const drops=new T.InstancedMesh(rainGeo,rainMat,320);drops.frustumCulled=false;scene.add(drops);drops.visible=false;
  const dropPose=new T.Object3D();
  const hash=n=>{const x=Math.sin(n*127.1)*43758.5453;return x-Math.floor(x)};
  // One unbroken flight from her paw (thrownFrom): up and forward together from the throw, rising fast and easing into
  // the sky height, moving forward from the first moment and slowing over the cat house, where it shrinks away without lingering.
  const ease=x=>.55*x+.45*Math.sin(x*Math.PI/2);
  function umbrellaAt(t,out=v()){
    const u=T.MathUtils.clamp((t-toss)/(glideEnd-toss),0,1), lift=T.MathUtils.clamp((t-toss)/(apex-toss),0,1);
    return out.set(T.MathUtils.lerp(thrownFrom.x,40,1-(1-lift)**2),0,T.MathUtils.lerp(thrownFrom.z,glideTo,ease(u)));
  }
  function heightAt(t){
    const lift=T.MathUtils.clamp((t-toss)/(apex-toss),0,1);
    return T.MathUtils.lerp(thrownFrom.y,skyY,1-(1-lift)**3);
  }
  const raining=t=>t>=rainOn && t<rainOff;
  // The share of drops falling: a few from the throw, building up as the canopy opens, thinning out before the end.
  const density=t=>smooth(rainOn,apex+.25,t)*(1-smooth(rainOff-.5,rainOff,t));

  // Frost effects, all driven by the cast time like the rain so seeking stays exact: a cold light under the canopy,
  // a sparkle burst from her paw at the throw, a glittering trail behind the umbrella, snowflakes drifting down
  // with the rain and a frosted patch on the ground beneath it.
  const coldLight=new T.PointLight(0x9fe0ff,0,10);scene.add(coldLight);
  const pawLight=new T.PointLight(0xc8f0ff,0,4);scene.add(pawLight);
  const glowTex=(()=>{
    const c=document.createElement('canvas');c.width=c.height=64;
    const g=c.getContext('2d'), r=g.createRadialGradient(32,32,0,32,32,32);
    r.addColorStop(0,'rgba(220,245,255,1)');r.addColorStop(.4,'rgba(140,210,255,.45)');r.addColorStop(1,'rgba(120,200,255,0)');
    g.fillStyle=r;g.fillRect(0,0,64,64);return new T.CanvasTexture(c);
  })();
  const glow=new T.Mesh(new T.PlaneGeometry(1,1),new T.MeshBasicMaterial({map:glowTex,transparent:true,blending:T.AdditiveBlending,depthWrite:false}));
  glow.visible=false;scene.add(glow);
  const sparkMat=new T.MeshBasicMaterial({color:0xdff6ff,transparent:true,blending:T.AdditiveBlending,depthWrite:false});
  const sparkGeo=new T.OctahedronGeometry(1,0);
  const burst=new T.InstancedMesh(sparkGeo,sparkMat,26), trail=new T.InstancedMesh(sparkGeo,sparkMat,70);
  const flakes=new T.InstancedMesh(new T.OctahedronGeometry(1,0),new T.MeshBasicMaterial({color:0xffffff}),140);
  for(const m of [burst,trail,flakes]){m.frustumCulled=false;scene.add(m)}
  const frost=new T.Mesh(new T.CircleGeometry(1,40),new T.MeshBasicMaterial({color:0xd9f4ff,transparent:true,depthWrite:false}));
  frost.rotation.x=-Math.PI/2;scene.add(frost);
  const frostEdge=new T.Mesh(new T.RingGeometry(.988,1,64),new T.MeshBasicMaterial({color:0xeefaff,transparent:true,depthWrite:false}));
  frostEdge.rotation.x=-Math.PI/2;scene.add(frostEdge);
  // Patches of snow and ice left on the ground the rain has crossed, melting away one by one.
  const patches=new T.InstancedMesh(new T.CircleGeometry(1,7),new T.MeshBasicMaterial({color:0xe8f7ff,transparent:true,opacity:.75,depthWrite:false}),48);
  patches.frustumCulled=false;scene.add(patches);
  const fxPose=new T.Object3D();
  function put(mesh,i,x,y,z,size,spin=0){
    fxPose.position.set(x,y,z);fxPose.rotation.set(spin,spin*1.3,0);fxPose.scale.set(size,size*1.6,size);
    fxPose.updateMatrix();mesh.setMatrixAt(i,fxPose.matrix);
  }
  function frostFx(t){
    const open=smooth(toss,apex,t)*(1-smooth(glideEnd-.1,gone,t)), at=umbrellaAt(t);
    // The cold light sits in the hollow of the canopy and travels with it, with a soft glow there.
    const hollow=v(at.x,heightAt(t)+flyerTop*.6*flyer.scale.y,at.z);
    coldLight.intensity=6*open;coldLight.position.copy(hollow);
    glow.visible=open>0;glow.position.copy(hollow);glow.quaternion.copy(camera.quaternion);glow.scale.setScalar(canopyR*1.3*open);glow.material.opacity=.75*open;
    const flash=Math.max(0,1-Math.abs(t-toss-.05)/.35);
    pawLight.intensity=2.2*flash;pawLight.position.copy(thrownFrom);
    // Burst: shards fly out of her paw as the umbrella leaves it.
    const a=(t-toss)/.7;
    for(let i=0;i<burst.count;i++){
      if(a<0||a>=1){put(burst,i,0,0,0,0);continue}
      const th=hash(i+3)*6.283, ph=hash(i+9)*1.3, r=1.3*(1-(1-a)**2);
      put(burst,i,thrownFrom.x+Math.cos(th)*Math.cos(ph)*r,thrownFrom.y+Math.sin(ph)*r-.3*a*a,thrownFrom.z+Math.sin(th)*Math.cos(ph)*r,.07*(1-a),a*9+i);
    }
    burst.instanceMatrix.needsUpdate=true;
    // Trail: glitter left along the flight, each piece drifting down and fading.
    for(let i=0;i<trail.count;i++){
      const born=toss+(i/trail.count)*(glideEnd-toss), age=(t-born)/.7;
      if(age<0||age>=1){put(trail,i,0,0,0,0);continue}
      const c=umbrellaAt(born), j=hash(i*5)-.5, k=hash(i*7)-.5;
      put(trail,i,c.x+j*1.4,heightAt(born)-.2-age*.8,c.z+k*1.4,.06*(1-age),age*7+i);
    }
    trail.instanceMatrix.needsUpdate=true;
    // Snow: slower and wider than the rain, swaying as it falls.
    const fall=1.5;
    for(let i=0;i<flakes.count;i++){
      const phase=hash(i+50)*fall, cycle=Math.floor((t-phase)/fall), born=cycle*fall+phase, age=(t-born)/fall;
      if(!raining(born) || hash(i*13+cycle*7)>.7*density(born)){put(flakes,i,0,0,0,0);continue}
      const c=umbrellaAt(born), th=hash(i*3+cycle*2)*6.283, r=canopyR*1.1*Math.sqrt(hash(i*17+cycle));
      const sway=Math.sin(age*7+i)*.25;
      put(flakes,i,c.x+Math.cos(th)*r+sway,(heightAt(born)-.5)*(1-age),c.z+Math.sin(th)*r+Math.cos(age*6+i)*.2,.045,age*10+i);
    }
    flakes.instanceMatrix.needsUpdate=true;
    for(let i=0;i<patches.count;i++){
      const born=rainOn+.3+(i/patches.count)*(rainOff-rainOn-.3), life=1.6+hash(i*19)*1.6, age=t-born;
      if(age<0||age>=life){fxPose.scale.setScalar(0)}
      else{
        const c=umbrellaAt(born), th=hash(i*23)*6.283, r=canopyR*.9*Math.sqrt(hash(i*29));
        const k=Math.min(1,age/.25)*(1-smooth(life-1,life,age)), size=(.25+hash(i*31)*.45)*k;
        fxPose.position.set(c.x+Math.cos(th)*r,.025+i*1e-4,c.z+Math.sin(th)*r);
        fxPose.rotation.set(-Math.PI/2,0,hash(i*37)*6.283);fxPose.scale.set(size,size*(.6+hash(i*41)*.4),1);
      }
      fxPose.updateMatrix();patches.setMatrixAt(i,fxPose.matrix);
    }
    patches.instanceMatrix.needsUpdate=true;
    // Frost on the ground under the canopy.
    const lay=density(t);
    frost.visible=frostEdge.visible=lay>0;
    frost.position.set(at.x,.03,at.z);frost.scale.setScalar(canopyR*1.05);frost.material.opacity=.22*lay;
    frostEdge.position.set(at.x,.035,at.z);frostEdge.scale.setScalar(canopyR*1.05);frostEdge.material.opacity=.3*lay;
  }
  function frostFrame(t){
    frostSlot.k=Math.min(1,t/rise,Math.max(0,(frostEnd-.15-t)/sit));
    // One turn on her toes as she rises, both arms out, the umbrella sweeping round and up out of her paw at the top;
    // she comes down slowly, her arms after it.
    const hop=t<toss?smooth(.04,toss,t):1-smooth(toss+.12,toss+.6,t);
    leapPose(frostSlot,.2*hop);
    const out=smooth(.1,.24,t), up=smooth(toss-.13,toss+.02,t), down1=smooth(toss+.4,toss+.95,t);
    frostArm.quaternion.copy(frostRest).slerp(sweep,out).slerp(tossUp,up).slerp(frostRest,down1);
    frostFree.quaternion.copy(frostFreeRest).slerp(freeSweep,out).slerp(freeUp,smooth(toss-.1,toss+.12,t)).slerp(frostFreeRest,down1);
    const arch=(.12*out*(1-up)-.24*up)*(1-down1);
    frostRig.torso.rotation.x=arch;frostRig.neck.rotation.x=arch*.8;
    if(frostSlot.stand.visible){
      const s=T.MathUtils.clamp((t-.1)/(toss+.04-.1),0,1), turn=s*s*(3-2*s)*2*Math.PI;
      frostSlot.stand.quaternion.multiply(new T.Quaternion().setFromAxisAngle(v(0,1,0),turn));
      if(t<toss){
        // The umbrella goes with the paw, leaning out as she turns, upright as it leaves.
        const prop=frostSlot.prop, parent=prop.parent;
        const arm=frostArm.quaternion.clone();
        if(!fist){
          frostArm.quaternion.copy(frostRest);frostSlot.s.updateMatrixWorld(true);
          fist=frostArm.worldToLocal(parent.getWorldPosition(v()));
          frostArm.quaternion.copy(arm);
        }
        frostSlot.s.updateMatrixWorld(true);
        const at=frostArm.localToWorld(fist.clone()), outward=at.clone().sub(frostRig.torso.getWorldPosition(v())).setY(0).normalize();
        const base=parent.worldToLocal(at.clone());
        const lean=v(0,1,0).addScaledVector(outward,.7*out*(1-up)).normalize();
        const q=new T.Quaternion().setFromUnitVectors(v(0,1,0),parent.worldToLocal(at.clone().add(lean)).sub(base).normalize());
        prop.position.copy(base);prop.quaternion.slerp(q,out);
      }
    }
    frostSlot.prop.visible=t<toss || t>=back;
    // Back in her paw with a small overshoot.
    if(t>=back){const u=Math.min(1,(t-back)/.28);frostSlot.prop.scale.setScalar(u<1?Math.sin(u*Math.PI/2)*(1+.25*Math.sin(u*Math.PI)):1)}
    flyer.visible=t>=toss && t<gone;
    if(flyer.visible){
      const shrink=smooth(glideEnd-.1,gone,t);
      flyer.position.copy(umbrellaAt(t)).setY(heightAt(t));
      // Out of her paw it opens to full size on the way up; over the cat house it shrinks to nothing, spinning faster.
      const size=T.MathUtils.lerp(1,canopyR/flyerBase,smooth(toss,apex-.1,t))*(1-shrink);
      flyer.scale.setScalar(Math.max(1e-3,size));
      flyer.rotation.set(0,t*3+shrink*shrink*8,0);
    }
    drops.visible=t>=rainOn && t<rainOff+rainFall;
    if(drops.visible){
      for(let i=0;i<drops.count;i++){
        const phase=hash(i)*rainFall, cycle=Math.floor((t-phase)/rainFall), born=cycle*rainFall+phase, age=t-born;
        if(!raining(born) || hash(i*11+cycle*5)>.55*density(born)){dropPose.scale.setScalar(0)}
        else{
          const c=umbrellaAt(born), a=hash(i*3+cycle)*6.283, r=canopyR*Math.sqrt(hash(i*7+cycle*13));
          const u=age/rainFall, land=.86;
          if(u<land){
            const h=u/land;
            dropPose.position.set(c.x+Math.cos(a)*r-wind*h,(heightAt(born)-.3)*(1-h),c.z+Math.sin(a)*r);
            dropPose.rotation.set(0,0,-tilt);dropPose.scale.set(.028,.24,.028);
          }else{
            const k=(u-land)/(1-land);
            dropPose.position.set(c.x+Math.cos(a)*r-wind,.04,c.z+Math.sin(a)*r);
            dropPose.rotation.set(0,a,0);dropPose.scale.set(.03+.12*k,.012*(1-k),.03+.12*k);
          }
        }
        dropPose.updateMatrix();drops.setMatrixAt(i,dropPose.matrix);
      }
      drops.instanceMatrix.needsUpdate=true;
    }
    frostFx(t);
    return flyer.visible?flyer.position:frostSlot.prop.getWorldPosition(v());
  }
  // Cats walking toward the ship; a frozen one stops, turns ice blue and grows crystals.
  const iceMat=new T.MeshLambertMaterial({color:0xc0e8ff,emissive:0x57b4ff,emissiveIntensity:.35});
  const crystalMat=new T.MeshLambertMaterial({color:0xe6f7ff,emissive:0x5ec4ff,emissiveIntensity:.5,flatShading:true,transparent:true,opacity:.7,depthWrite:false});
  const crystalGeo=new T.OctahedronGeometry(1,0);
  const frostCats=[[39.2,44.2],[40.5,43.6],[41.3,45.5],[39.8,46.8],[38.6,48.6],[40.9,49.8],[40,51.2]].map(([x,z],i)=>{
    const c={...dummy(x,z,3),z0:z,frozen:0,castHit:-1};
    c.body=c.root.children.filter(m=>m!==c.bar);
    c.mats=c.body.map(m=>m.material);
    // Shards are placed and sized from the model's own bounds, so any troop size gets a fitting crust:
    // [x,z across the half-width/depth, y up the height, tilt z, tilt x, length as a share of the height].
    const box=new T.Box3();c.root.updateWorldMatrix(true,true);
    for(const m of c.body)box.expandByObject(m,true);
    box.applyMatrix4(c.root.matrixWorld.clone().invert());
    const size=box.getSize(v()), mid=box.getCenter(v());
    c.crystals=[[.8,.6,.3,-.7,.2,.28],[-.85,.5,.15,.8,-.1,.25],[.25,.97,-.15,.2,-.3,.33],[-.45,.92,.3,-.4,.4,.23],
      [.3,.45,-.85,.2,-.9,.27],[-.4,.27,.8,-.3,.8,.2],[.75,.1,.4,-1,.3,.17],[-.75,.08,-.35,1,-.4,.18]].map(([x,y,z,rz,rx,len],i)=>{
      const m=new T.Mesh(crystalGeo,crystalMat);c.root.add(m);
      m.position.set(mid.x+x*size.x/2,box.min.y+y*size.y,mid.z+z*size.z/2);m.rotation.set(rx,0,rz);
      m.userData={len:len*1.6*size.y,wide:.1*size.y,delay:i*.035};m.visible=false;return m;
    });
    c.ice=0;
    c.root.visible=false;
    return c;
  });
  let castId=0;
  function freeze(c,on){
    c.body.forEach((m,i)=>m.material=on?iceMat:c.mats[i]);
  }
  // Shards grow out one after another when frozen and sink back as the ice melts.
  function growIce(c,dt){
    c.ice=c.frozen>0?Math.min(1,c.ice+dt/.3):Math.max(0,c.ice-dt/.2);
    for(const m of c.crystals){
      const u=Math.max(0,Math.min(1,(c.ice-m.userData.delay)/(1-.25))), k=u<1?1-(1-u)**3*(1-1.7*u):1;
      m.visible=u>0;m.scale.set(m.userData.wide*k,m.userData.len*k,m.userData.wide*k);
    }
  }
  function frostCatsAdvance(dt,t){
    const seconds=+$('ice').querySelector(':checked').value, centre=umbrellaAt(t);
    let frozen=0;
    for(const c of frostCats){
      if(playing && raining(t) && c.castHit!==castId && Math.hypot(c.x-centre.x,-c.z-centre.z)<=canopyR){
        c.castHit=castId;c.frozen=seconds;freeze(c,true);
      }
      if(c.frozen>0){
        c.frozen-=dt;
        if(c.frozen<=0)freeze(c,false);
      }else{
        c.z-=.55*dt;
        if(c.z<38.6)c.z=51.5;
      }
      if(c.frozen>0)frozen++;
      growIce(c,dt);
      c.root.position.set(c.x,c.frozen>0?0:Math.abs(Math.sin(c.z*9))*.05,-c.z);
      c.bar.quaternion.copy(camera.quaternion);
    }
    return frozen;
  }
  function frostCatsShow(on){
    for(const c of frostCats){c.root.visible=on;c.frozen=0;c.castHit=-1;c.z=c.z0;freeze(c,false);c.ice=0;growIce(c,0)}
  }

  // Lady Frost's passive, independent of the cast: now and then a beam of ice from the tip of her umbrella freezes the
  // cat nearest the bridge (on it, the one furthest across). Interval and freeze time are demo values.
  function beamPreview(){
    const toggle=$('beam'), info=$('beamInfo'), interval=4, charge=.35, shot=.3, hold=2;
    const ray=new T.Mesh(new T.BoxGeometry(1,1,1),new T.MeshBasicMaterial({color:0xe8fbff,transparent:true,opacity:.9}));
    const core=new T.Mesh(new T.BoxGeometry(1,1,1),new T.MeshBasicMaterial({color:0x7fd6ff,transparent:true,opacity:.55}));
    const spark=new T.Mesh(crystalGeo,crystalMat), splash=ring(0xbfeaff,true);
    scene.add(ray,core,spark);
    let clock,phase,age,target,gesture;
    // Seated, she levels the umbrella like a lance, its tip at the target, holds it through the shot and lifts it back.
    const arm=frostSeatRig.arms[-1], armRest=arm.quaternion.clone(), settle=charge+shot+.45;
    const reach=new T.Quaternion().setFromUnitVectors(down,v(-.12,.3,1).normalize());
    function aimUmbrella(){
      if(gesture===undefined)return;
      const aim=smooth(0,charge-.05,gesture), relax=smooth(charge+shot,settle,gesture);
      arm.quaternion.copy(armRest).slerp(reach,aim*(1-relax));
      frostSlot.s.updateMatrixWorld(true);
      const prop=frostSlot.prop, parent=prop.parent, grip=prop.getWorldPosition(v()), base=parent.worldToLocal(grip.clone());
      const to=target.root.getWorldPosition(v()).setY(.65);
      const point=new T.Quaternion().setFromUnitVectors(up,parent.worldToLocal(grip.clone().add(to.sub(grip).normalize())).sub(base).normalize());
      prop.quaternion.identity().slerp(point,aim*(1-relax));
      if(gesture>=settle){gesture=undefined;arm.quaternion.copy(armRest);prop.quaternion.identity()}
    }
    function hide(){ray.visible=core.visible=spark.visible=splash.visible=false}
    function reset(){
      if(gesture!==undefined && target){gesture=settle;aimUmbrella()}
      clock=interval-1;phase='wait';age=0;target=null;gesture=undefined;hide();info.value=toggle.checked?'Đang chờ':'';
    }
    toggle.onchange=reset;
    // Distance from the bridge (Unity x 38.24..41.76, z 38..44), then how far across it the cat has come.
    function nearestBridge(){
      let best=null,score=Infinity;
      for(const c of frostCats){
        if(c.frozen>0)continue;
        const dx=Math.max(0,Math.abs(c.x-40)-1.76), dz=Math.max(0,38-c.z,c.z-44);
        const d=Math.hypot(dx,dz)*100+c.z;
        if(d<score){score=d;best=c}
      }
      return best;
    }
    const tip=()=>frostSlot.prop.localToWorld(v(0,1.08,0));
    function advance(dt){
      if(!toggle.checked)return;
      clock+=dt;age+=dt;
      if(phase==='wait' && clock>=interval){
        target=nearestBridge();
        // Only from her chair at rest; while the cast has her standing the beam just leaves the tip.
        if(target){phase='charge';age=0;clock=0;gesture=frostSlot.k===0 && frostSlot.seat.visible?0:undefined}
      }
      if(gesture!==undefined){gesture+=dt;aimUmbrella()}
      if(phase==='charge' && age>=charge){phase='shot';age=0;target.frozen=Math.max(target.frozen,hold);freeze(target,true);info.value='Trúng 1 mèo'}
      if(phase==='shot' && age>=shot){phase='wait';age=0;info.value='Đang chờ'}
      hide();
      if(phase==='charge'){
        spark.visible=true;spark.position.copy(tip());
        spark.rotation.set(age*9,age*7,0);spark.scale.set(.05,.12,.05).multiplyScalar(.4+age/charge);
      }
      if(phase==='shot' && target){
        const from=tip(), to=target.root.getWorldPosition(v()).setY(.65), len=from.distanceTo(to), u=age/shot;
        for(const [m,w] of [[ray,.05],[core,.13]]){
          m.visible=true;m.position.copy(from).lerp(to,.5);m.lookAt(to);
          m.scale.set(w*(1-u*.6),w*(1-u*.6),len);
        }
        splash.visible=true;splash.position.copy(to).setY(.05);splash.scale.setScalar(.3+.9*u);splash.material.opacity=1-u;
      }
    }
    reset();
    // The levelled umbrella alone, seated, at a cat standing at point (for the game's export).
    function aim(g,point){target={root:new T.Object3D()};target.root.position.copy(point);gesture=g;aimUmbrella()}
    return {advance,reset,aim,settle,charge,shot};
  }
  const frostBeam=beamPreview();
  if(exportPieces && params.has('casts')){exportCasts();return}

  // Tù trưởng's and Lady Frost's casts and passive gestures into the game (node Tools/Blender/admirals_export.js --casts):
  // each one's body cut where the cast moves it (seat, legs, torso, one arm model for both arms) and every move sampled
  // in his seat's frame, in the ship model's units, as Bang chủ's cast is.
  function exportCasts(){
    exportPieces((glb,out)=>{
      const who=[['Chief',chiefSlot,chiefRig,chiefSeatRig],['Frost',frostSlot,frostRig,frostSeatRig]];
      for(const [name,sl,rig,seatRig] of who){
        const loose=[sl.head,sl.prop];
        exportPiece(glb,`Admiral${name}CastSeat`,sl.seat,[...loose,...Object.values(seatRig.arms)]);
        exportPiece(glb,`Admiral${name}CastLegs`,sl.stand,[...loose,rig.torso]);
        exportPiece(glb,`Admiral${name}CastTorso`,rig.torso,[...loose,...Object.values(rig.arms)]);
        exportPiece(glb,`Admiral${name}CastArm`,rig.arms[-1],loose);
      }
      const sample=(values,matrix)=>{
        const p=v(),q=new T.Quaternion(),s=v();
        matrix.decompose(p,q,s);
        values.push(...p.toArray(),...q.toArray(),...s.toArray());
      };
      // Every 1/60 s, and just either side of each swap between the seated and standing bodies.
      function clip(sl,rig,seatRig,end,run){
        const scale=sl.s.getWorldScale(v()).y/M.ship.getWorldScale(v()).y*M.ship.scale.y;
        const standingAt=time=>{run(time);return sl.stand.visible};
        const times=Array.from({length:Math.ceil(end*60)+1},(_,i)=>Math.min(end,i/60));
        for(let i=1,n=times.length;i<n;i++){
          let a=times[i-1],b=times[i];
          if(standingAt(a)===standingAt(b))continue;
          const was=standingAt(a);
          for(let k=0;k<30;k++){const m=(a+b)/2;if(standingAt(m)===was)a=m;else b=m}
          times.push(a,b);
        }
        const c={time:[],standing:[],shown:[],seat:[],legs:[],shoulders:[],head:[],prop:[],left:[],right:[]};
        for(const time of [...new Set(times)].sort((x,y)=>x-y)){
          run(time);sl.s.updateMatrixWorld(true);
          const base=new T.Matrix4().makeScale(scale,scale,scale).multiply(sl.s.matrixWorld.clone().invert());
          const standing=sl.stand.visible, r=standing?rig:seatRig;
          c.time.push(time);c.standing.push(standing);c.shown.push(sl.prop.visible);
          for(const [key,node] of [['seat',sl.seat],['legs',sl.stand],['shoulders',standing?rig.torso:seatRig.body],['head',sl.head],['prop',sl.prop]])
            sample(c[key],base.clone().multiply(node.matrixWorld));
          sample(c.left,r.arms[-1].matrix);sample(c.right,r.arms[1].matrix);
        }
        run(0);
        return c;
      }
      const json=o=>btoa(unescape(encodeURIComponent(JSON.stringify(o,(key,n)=>typeof n==='number'?+n.toFixed(6):n))));
      // The chief: one cast per pack size, with each hound's timing and place on the deck (x across, z toward the bow,
      // in tiles' units from the deck spot).
      const casts=[1,2,3].map(n=>{
        $('pack').querySelector(`[value="${n}"]`).checked=true;planHounds();
        return {...clip(chiefSlot,chiefRig,chiefSeatRig,castEnd,chiefCast),sitAt,castEnd,
          hounds:plan.map(h=>({start:h.start,arrive:h.arrive,x:h.x,z:-h.z}))};
      });
      $('pack').querySelector('[value="2"]').checked=true;planHounds();
      out['AdmiralChiefCast.json']=json({release,rise,stream,casts});
      // His thrust at a cloud landing on the bridge.
      const cloudAt=v(40,.05,-44);
      const seatedChief=g=>{chiefSlot.k=0;pose(chiefSlot);fogPassive.strike(Math.min(g,fogPassive.settle-1e-4),cloudAt)};
      out['AdmiralChiefFog.json']=json({release:.3,...clip(chiefSlot,chiefRig,chiefSeatRig,fogPassive.settle-1e-4,seatedChief)});
      fogPassive.reset();
      buildFlyer();measureToss();
      out['AdmiralFrostCast.json']=json({toss,apex,glideEnd,gone,back,frostEnd,...clip(frostSlot,frostRig,frostSeatRig,frostEnd,frostFrame)});
      const seatedFrost=g=>{frostSlot.k=0;pose(frostSlot);frostBeam.aim(Math.min(g,frostBeam.settle-1e-4),v(40,0,-42))};
      out['AdmiralFrostBeam.json']=json({charge:frostBeam.charge,shot:frostBeam.shot,...clip(frostSlot,frostRig,frostSeatRig,frostBeam.settle-1e-4,seatedFrost)});
      frostBeam.reset();
    });
  }
  function frostPhase(){
    return t<toss?'Đứng dậy':t<apex?'Tung ô':t<glideEnd?'Mưa băng':t<back?'Ô tan biến':'Ngồi xuống';
  }

  const view=$('view'),seek=$('seek'),commander=$('commander');
  if(params.has('bare'))document.head.append(Object.assign(document.createElement('style'),{textContent:'body>*:not(canvas){visibility:hidden}canvas{visibility:visible}'}));
  let t=Number(params.get('t'))||0,playing=false,manual=false,aiming=false;
  view.value=params.get('view')==='auto'?'auto':'battle';
  camera.near=.05;
  // Each admiral: the cast's own camera or the battle camera.
  function place(target,offset,fov){
    controls.target.copy(target);
    camera.position.copy(target).add(offset.multiplyScalar(Math.max(1,1.48/camera.aspect)));
    camera.fov=fov;camera.updateProjectionMatrix();
  }
  // Low and close, never quite still: it drifts round him from one place to the other until the cut.
  function closeUp(at,focus,from,to,t){
    place(at.clone().add(v(...focus)),v(...from).lerp(v(...to),Math.min(1,t/cutAt())),40);
  }
  // Each is looked at until the skill has left their hands, then it cuts to the battle's view.
  // As in the game, everything runs at half speed until the cut.
  const cutAfter=.09, slow=.5;
  const cutAt=()=>({frost:toss,chief:release}[commander.value]??launch)+cutAfter;
  function shot(){
    if(manual)return;
    const key=commander.value;
    if(view.value==='battle'){battleView();return}
    if(key==='frost'){
      if(t>=cutAt()){battleView();return}
      closeUp(frostSlot.s.getWorldPosition(v()),[0,.42,-.05],[2.1,.35,-2.1],[2.9,.1,-1.5],t);
      return;
    }
    if(key==='chief'){
      if(t>=cutAt()){battleView();return}
      closeUp(chiefSlot.s.getWorldPosition(v()),[.05,.42,-.1],[-1.7,.3,-2.7],[-1.2,.05,-2.7],t);
      return;
    }
    // Looks at him from ahead, rising with his leap, and cuts to the battle's view with a third of the dragon out.
    if(t>=cutAt()){battleView();return}
    closeUp(seat,[0,.35+.7*height(t),-.1],[1.5,.5,-2.9],[.7,-.1,-2.9],t);
  }
  function playback(run){
    aiming=false;playing=run;
    $('play').disabled=!run && (t===0 || t>=+seek.max);
    $('play').textContent=run||$('play').disabled?'Dừng':'Tiếp tục';
  }
  $('aim').onclick=()=>{t=0;playback(false);manual=true;aiming=true};
  function restart(){hintUntil=0;t=0;if(commander.value==='bang')scatter();playback(true)}
  $('cast').onclick=()=>{manual=false;castId++;restart()};
  $('play').onclick=()=>playback(!playing);
  view.onchange=()=>{manual=false;aiming=false};
  seek.oninput=()=>{t=+seek.value;playback(false)};
  playback(playing);
  const canvas=renderer.domElement;
  let start;
  canvas.addEventListener('pointerdown',e=>start=[e.clientX,e.clientY]);
  controls.addEventListener('start',()=>manual=true);
  canvas.onpointerup=e=>{
    if(!aiming||!start||e.button!==0||Math.hypot(e.clientX-start[0],e.clientY-start[1])>5)return;
    const ray=new T.Raycaster();
    ray.setFromCamera({x:e.clientX/innerWidth*2-1,y:1-e.clientY/innerHeight*2},camera);
    const at=ray.ray.intersectPlane(new T.Plane(v(0,1,0),0),v());
    const islandOrBridge=at && -at.z>=38 && -at.z<=54 && Math.abs(at.x-40)<=(-at.z<44?2:6);
    if(!at || (!islandOrBridge && !onDeckOrRamp(at))){
      hintUntil=performance.now()+1500;return;
    }
    const roof=Math.abs(at.x-40)<1.8 && Math.abs(at.z+50)<1.8;
    target.set(at.x,roof?2.3:.07,at.z);aim();restart();
  };
  let hintUntil=0;
  const places=slots.map(s=>({chair:s.s,table:s.kit.parent}));
  const dogsParam=params.get('dogs');
  if(['1','2','3'].includes(dogsParam))$('pack').querySelector(`[value="${dogsParam}"]`).checked=true;
  $('pack').onchange=()=>{t=0;playback(false);planHounds();seek.max=castEnd};
  let previousLane=false;
  function selectCommander(){
    const key=commander.value,chief=key==='chief',isBang=key==='bang';
    if(!$('passive').hidden){previousLane=$('lane').checked;$('lane').checked=false;$('lane').onchange()}
    t=0;playback(false);manual=false;aiming=false;frame(0);
    if(pack){chiefFrame(0);clearHounds()}
    // Move the complete rig and personal table kit together, retaining the chair mounts.
    const first=slots.findIndex(s=>s.key===key);
    slots.forEach((s,i)=>{
      const mount=places[i===first?0:i===0?first:i];
      mount.chair.add(s.seat,s.stand);
      mount.table.add(s.kit);
      s.s=mount.chair;
    });
    const frost=key==='frost';
    for(const id of ['passive','laneBar','aim'])$(id).hidden=!isBang;
    $('fogBar').hidden=!chief;$('beamBar').hidden=!frost;
    if(!frost){$('beam').checked=false;frostBeam.reset()}
    if(!chief){$('fog').checked=false;fogPassive.reset()}
    $('pack').hidden=!chief;$('ice').hidden=!frost;
    $('skillName').textContent=isBang?'Chưởng Rồng':chief?'Gọi chó săn':'Mưa băng';
    marker.visible=edge.visible=isBang;
    if(isBang){$('lane').checked=previousLane;$('lane').onchange()}
    if(chief && !pack){
      pack=new T.Group();scene.add(pack);
      pack.position.copy(deckSpot);
      dogs=buildHounds(T,pack).dogs;
      for(const dog of dogs){dog.root.scale.setScalar(houndScale);dog.summon(false,false);dog.root.visible=false}
    }
    if(pack)pack.visible=chief;
    if(chief){planHounds();chiefFrame(0)}
    if(frost && !flyer.children.length)buildFlyer();
    if(frost)measureToss();
    frostFrame(0);frostCatsShow(frost);
    seek.max=chief?castEnd:frost?frostEnd:4.06;
    document.title=commander.selectedOptions[0].textContent+' · '+$('skillName').textContent;
  }
  commander.onchange=selectCommander;
  commander.value='bang';
  if(['chief','frost'].includes(params.get('commander'))){
    const keep=t;commander.value=params.get('commander');selectCommander();t=keep;
  }
  function chiefPhase(){
    return t<rise?'Đứng dậy':t<release?'Giơ gậy · Tụ khí':t<plan.at(-1).arrive?'Khói ma thuật':t<sitAt?plan.length+' chó săn hiện ra':'Ngồi xuống';
  }
  const clock=new T.Clock();
  renderer.setAnimationLoop(()=>{
    const delta=clock.getDelta(),dt=Math.min(.09,delta);
    const close=playing && !manual && view.value==='auto' && t<cutAt();
    const rate=parseFloat($('rate').value)*(close?slow:1), previous=t;
    if(playing){
      t+=dt*rate;
      // The chief's cast stops on its last frame so its shot holds; Bang chủ's rewinds.
      if(t>=+seek.max){t=commander.value==='chief'?+seek.max:0;playback(false)}
    }
    tick(dt,clock.elapsedTime);
    const key=commander.value;
    if(key==='frost'){
      shot(frostFrame(t));
      frostBeam.advance(dt*rate);
      const frozen=frostCatsAdvance(dt*rate,t);
      $('iceInfo').value=frozen?'Đóng băng '+frozen+' mèo':'';
    }
    else if(key==='chief'){
      chiefFrame(t);
      if(playing)for(const h of plan)if(previous<h.arrive && t>=h.arrive)spawn(h);
      advanceHounds(dt*rate);
      fogPassive.advance(dt*rate);
      shot();
    }
    else{
      shot(frame(t));
      advanceLane(Math.min(delta,3)*parseFloat($('rate').value));
    }
    controls.update();
    seek.value=t;$('time').value=t.toFixed(2)+' s';
    $('phase').textContent=aiming||performance.now()<hintUntil?'Chọn boong, cầu hoặc sân mèo':
      key==='chief' && !playing && t>=+seek.max?(alive().length?'Chó săn tới nhà chính':'Kết thúc'):
      !playing && t===0?'Sẵn sàng':key==='chief'?chiefPhase():key==='frost'?frostPhase():t<launch?'Nhảy lên + Tụ khí':t<hit-.55?'Xuất chưởng':t<hit?'Bổ xuống':
      t>=hit+1?'Kết thúc':count?count+' rồng con':'Chấn động';
    renderer.render(scene,camera);
  });
}
