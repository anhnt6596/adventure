// Preview only. Coordinates here are Three world coordinates (the island mirrors Z).
function startDragon({THREE:T,M,scene,renderer,camera,controls,slots,rig,seatedRig,pose,tick,battleView,exportPieces}) {
  const v=(...a)=>new T.Vector3(...a), smooth=(a,b,t)=>T.MathUtils.smoothstep(t,a,b);
  const $=id=>document.getElementById(id), params=new URLSearchParams(location.search);
  const bang=slots.find(slot=>slot.key==='bang'), target=v(40,.07,-42);
  const seat=bang.s.getWorldPosition(v()), origin=seat.clone().add(v(0,.296,-.573));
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
      ready:aim(.46,-.78,.47),wind:aim(.52,-.45,.72),push:aim(-.44,.08,1)};
  });
  function cast(t) {
    const swap=.55*.4, lift=smooth(0,swap,t), wind=smooth(swap,launch-.12,t);
    const push=smooth(launch-.12,launch+.05,t), relax=smooth(launch+.32,launch+.93,t);
    bang.k=Math.min(1,t/.55,Math.max(0,(launch+1.61-t)/.55));
    pose(bang);
    const pitch=(-.18*wind+.5*push)*(1-relax);
    rig.torso.rotation.x=pitch;
    rig.neck.rotation.x=-pitch*.85;
    rig.torso.rotation.y=Math.atan2(origin.x-target.x,origin.z-target.z)*wind*(1-relax);
    for(const a of arms){
      // Both bodies meet in the same raised-arm pose at the chair swap.
      a.seated.quaternion.copy(a.seatRest).slerp(a.ready,lift*(1-relax));
      a.arm.quaternion.copy(a.ready).slerp(a.wind,wind).slerp(a.push,push).slerp(a.rest,relax);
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
  const launch=.60, flightSpeed=1.12, mainScale=.8;
  function flight(){
    const d=origin.distanceTo(target), h=2.2+.24*d;
    const side=v().subVectors(target,origin).cross(v(0,1,0)).normalize();
    const point=(u,y,x)=>origin.clone().lerp(target,u).setY(y).addScaledVector(side,x);
    return new T.CatmullRomCurve3([origin,point(.19,h*.81,.045*d),point(.51,h,-.045*d),point(.86,h*.77,-.045*d),target]);
  }
  const flick=new T.Quaternion().setFromUnitVectors(down,v(.14,-.16,1).normalize());
  if(exportPieces){
    exportPieces((glb,out)=>{
      // Keep each rotating part in its own local frame. In particular the arm inherits the
      // torso's non-uniform scale, so decomposing its world matrix would skew the sleeve.
      function piece(name,node,exclude=[]){
        const copy=o=>{
          const c=o.clone(false);
          for(const child of o.children)if(!exclude.includes(child))c.add(copy(child));
          return c;
        };
        const mesh=copy(node);
        mesh.visible=true;mesh.position.setScalar(0);mesh.quaternion.identity();mesh.scale.setScalar(1);
        const root=new T.Group();root.add(mesh);root.updateMatrixWorld(true);glb(root,name);
      }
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
      const times=Array.from({length:134},(_,i)=>i/60);
      times.push(.21999,.22,.22001,1.98999,1.99,1.99001,2.21);
      track.standing=[];
      // The island scene mirrors Z for display. Store offsets in the admiral's own frame.
      const curve=flight();
      track.flight=[];
      track.duration=(1.05+origin.distanceTo(target)*.06)/flightSpeed;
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
  // Independent of the seekable cast. Damage, HP and respawns are demo values.
  function lanePreview(){
    const toggle=$('lane'), info=$('laneInfo'), interval=3, damage=1;
    const parts=smallDragon(), speed=6.1, gate=48.2;
    const source=v();
    const flash=ball.clone(), shock=ring(0xffd05a,true);
    scene.add(flash);
    const debris=Array.from({length:16},(_,i)=>block(scene,i%2?gold:ivory,0,0,0,1,1,1));
    // Stationary cat targets. The first row falls in one hit, the rear row can stop a dragon.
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
    length=path.getLength(); hit=launch+(1.05+origin.distanceTo(target)*.06)/flightSpeed;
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
    const charge=smooth(.2,launch-.04,t)*(1-smooth(launch-.04,launch+.14,t));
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
    ball.visible=charge+burst>0;ball.position.copy(burst?target:origin);
    ball.scale.setScalar(.105*charge+burst*.87);
    halo.position.copy(origin);halo.quaternion.copy(camera.quaternion);
    halo.material.opacity=charge;halo.scale.setScalar(.42-.22*charge);
    light.position.copy(charge?origin:p);light.intensity=charge*.52+burst*10+(head.visible?2:0);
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
      else m.position.copy(path.getPointAt(Math.max(0,(travel-i*.095)/length))).add(v(Math.cos(angle)*radius,Math.sin(angle)*radius,0));
      m.rotation.set(a,t*7,a);
      m.scale.setScalar(impact ? .11*(1-q) : .028*(charge||scale));m.scale.y*=2;
    });
    return p;
  }
  const view=$('view'),seek=$('seek');
  let t=Number(params.get('t'))||0,playing=false,manual=false,aiming=false;
  view.value=params.get('view')||'battle';
  camera.near=.05;
  function shot(p){
    if(manual)return;
    if(showPair){
      controls.target.set(40,.32,-34.56);
      camera.position.copy(controls.target).add(v(.89,1.08,-2.86).multiplyScalar(Math.max(1,1.4/camera.aspect)));
      camera.fov=33;camera.updateProjectionMatrix();return;
    }
    if(view.value==='battle'){battleView();return}
    if(view.value==='deck'){
      controls.target.copy(M.ship.localToWorld(v(0,M.Deck+.16,-.69)));
      camera.position.copy(controls.target).add(v(6,7,-6).multiplyScalar(Math.max(1,1.3/camera.aspect)));
      camera.fov=36;camera.updateProjectionMatrix();return;
    }
    const wide=view.value==='wide', close=view.value==='close';
    const f=wide?1:close?0:smooth(launch-.08,launch+.73,t)*(1-smooth(+seek.max-.63,+seek.max,t));
    const focus=seat.clone().add(v(0,.02,.04));
    const look=wide?origin.clone().lerp(target,.54).setY(1.85):p.clone().lerp(target,.14).setY(Math.max(.6,p.y-.68));
    controls.target.copy(focus.lerp(look,f));
    const offset=v(.46,2.25,-3.75).lerp(wide?v(22,15,12):v(12,6,4),f);
    offset.multiplyScalar(Math.max(1,1.48/camera.aspect));
    camera.position.copy(controls.target).add(offset);
    camera.fov=34;camera.updateProjectionMatrix();
  }
  function playback(run){
    aiming=false;playing=run;
    $('play').disabled=!run && (t===0 || t>=+seek.max);
    $('play').textContent=run||$('play').disabled?'Dừng':'Tiếp tục';
  }
  $('aim').onclick=()=>{t=0;playback(false);manual=true;aiming=true};
  function restart(){hintUntil=0;t=0;scatter();playback(true)}
  $('cast').onclick=()=>{manual=false;restart()};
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
  const commander=$('commander');
  const places=slots.map(s=>({chair:s.s,table:s.kit.parent}));
  const houndScale=.558;
  const packSize=$('packSize');
  packSize.value=params.get('dogs')==='3'?'3':'2';
  function arrangeHounds(){
    const upgraded=packSize.value==='3';
    dogs.forEach(({root},i)=>{
      root.visible=upgraded||i<2;
      root.scale.setScalar(houndScale);
      if(upgraded)root.position.set([.84,-.84,0][i],0,[.1,.1,-.25][i]);
      else root.position.set(i?-.48:.48,0,i?.05:-.05);
      root.rotation.y=Math.PI+[.14,-.28,.04][i];
    });
    $('soloHounds').href='chief-hounds.html?view='+(upgraded?'all':'both');
  }
  let resetPack;
  packSize.onchange=()=>{arrangeHounds();resetPack(true)};
  let pack,dogs,showPair=false,trot=false,previousView=view.value,previousLane=false;
  function show(viewName){
    manual=false;
    showPair=viewName==='pair';
    view.value=showPair?'deck':viewName;
  }
  function selectCommander(){
    const key=commander.value,chief=key==='chief',isBang=key==='bang';
    if(!$('palmTools').hidden){
      previousView=view.value;previousLane=$('lane').checked;
      t=0;playback(false);frame(0);
      $('lane').checked=false;$('lane').onchange();
    }
    // Move the complete rig and personal table kit together, retaining the chair mounts.
    const first=slots.findIndex(s=>s.key===key);
    slots.forEach((s,i)=>{
      const mount=places[i===first?0:i===0?first:i];
      mount.chair.add(s.seat,s.stand);
      mount.table.add(s.kit);
      s.s=mount.chair;
    });
    $('palmTools').hidden=!isBang;$('crewTools').hidden=isBang;$('houndTools').hidden=!chief;
    marker.visible=edge.visible=isBang;
    if(isBang){
      $('lane').checked=previousLane;$('lane').onchange();
    }
    if(chief && !pack){
      pack=new T.Group();scene.add(pack);
      pack.position.set(40,0,-34.56);
      const hounds=buildHounds(T,pack);
      dogs=hounds.dogs;
      resetPack=hounds.bindActions($('bite'),$('summon'),()=>{});
      arrangeHounds();
    }
    if(pack){pack.visible=chief;resetPack(chief)}
    show(isBang?previousView:chief?'deck':'close');
    document.title=commander.selectedOptions[0].textContent+' · '+(isBang?'Chưởng Rồng':chief?'Đàn chó săn':'Đô đốc');
  }
  commander.onchange=selectCommander;
  $('portrait').onclick=()=>show('close');
  $('deckView').onclick=()=>show('deck');
  $('pair').onclick=()=>show('pair');
  $('trot').onclick=()=>{trot=!trot;$('trot').textContent=trot?'Đứng nghỉ':'Chạy'};
  commander.value='bang';
  if(['chief','frost'].includes(params.get('commander'))){
    commander.value=params.get('commander');selectCommander();
  }
  const clock=new T.Clock();
  renderer.setAnimationLoop(()=>{
    const delta=clock.getDelta(),dt=Math.min(.09,delta);
    if(playing){
      t+=dt*parseFloat($('rate').value);
      if(t>=+seek.max){t=0;playback(false)}
    }
    tick(dt,clock.elapsedTime);
    if(commander.value!=='bang'){
      if(pack?.visible)dogs.forEach((dog,i)=>dog.update(clock.elapsedTime+i*.7,trot,dt));
      shot(origin);controls.update();renderer.render(scene,camera);return;
    }
    const p=frame(t);shot(p);controls.update();
    advanceLane(Math.min(delta,3)*parseFloat($('rate').value));
    seek.value=t;$('time').value=t.toFixed(2)+' s';
    $('phase').textContent=aiming||performance.now()<hintUntil?'Chọn boong, cầu hoặc sân mèo':
      !playing && t===0?'Sẵn sàng':t<launch?'Đứng dậy · Tụ khí':t<hit-.55?'Xuất chưởng':t<hit?'Bổ xuống':
      t>=hit+1?'Kết thúc':count?count+' rồng con':'Chấn động';
    renderer.render(scene,camera);
  });
}
