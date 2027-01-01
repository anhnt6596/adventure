// What swims and drifts round an island, in blocks. Nothing is always there: each comes up out of the deep, does what its kind does,
// and goes down again. Small fish graze on the reef and start at nothing; a turtle comes up for air; flying fish leap when the shark is
// after them; a crate or a barrel bobs up, drifts, draws small fish under it, then the shark, and sinks at last.
//   sea: the height of its surface; bed(x, z): how deep its floor is; far: how far off the middle deep water is all round.
//   reefs: {at, reach: a round that is clear of rock, out: two places in deep water, colour}; turtles: the same.
//   Every one looks toward -z at no turn. call(kind) has one come now; spot() is where it is.
function SeaLife(T,{sea,bed=()=>5,far=60,reefs=[],turtles=[]}) {
  const {sin,cos,PI,hypot,atan2,max,min,floor,abs,exp,random}=Math,root=new T.Group();
  const ease=k=>(k=min(1,max(0,k)))*k*(3-2*k),between=(a,b)=>a+random()*(b-a),near=(k,dt)=>1-exp(-k*dt);
  const turned=(from,to)=>atan2(sin(to-from),cos(to-from));
  const DEEP=4.8;                                                               // down there the water hides them
  const material=new T.MeshLambertMaterial({vertexColors:true});
  // boxes: [x, y, z, width, height, length, colour], each by its middle.
  function shape(boxes){
    const at=[],colours=[],index=[],cube=new T.BoxGeometry(),p=cube.attributes.position,c=new T.Color();
    for(const [x,y,z,w,h,d,colour] of boxes){
      const n=at.length/3;c.set(colour);
      for(let i=0;i<24;i++){at.push(x+p.getX(i)*w,y+p.getY(i)*h,z+p.getZ(i)*d);colours.push(c.r,c.g,c.b)}
      for(const k of cube.index.array) index.push(n+k);
    }
    const g=new T.BufferGeometry();
    g.setAttribute('position',new T.Float32BufferAttribute(at,3));
    g.setAttribute('color',new T.Float32BufferAttribute(colours,3));
    g.setIndex(index);g.computeVertexNormals();
    return g;
  }
  function part(parent,boxes,x=0,y=0,z=0){
    const mesh=new T.Mesh(shape(boxes),material);
    mesh.position.set(x,y,z);mesh.castShadow=true;parent.add(mesh);
    return mesh;
  }
  // Small ones: all of a kind are two draws, the bodies and the tails.
  const dummy=new T.Object3D(),joint=new T.Object3D();dummy.add(joint);
  function shoal(count,body,tail,at,colours,more){
    const make=boxes=>{const m=new T.InstancedMesh(shape(boxes),material,count);m.castShadow=true;m.frustumCulled=false;root.add(m);return m};
    const one=make(body),two=make(tail),three=more&&make(more);
    const paint=(from,many,colours)=>{for(let i=0;i<many;i++) for(const m of [one,two]){m.setColorAt(from+i,new T.Color(colours[i%colours.length]));m.instanceColor.needsUpdate=true}};
    paint(0,count,colours);
    const put=(i,x,y,z,yaw,pitch,size,wag,spread)=>{
      dummy.position.set(x,y,z);dummy.rotation.set(pitch,yaw,0,'YXZ');dummy.scale.setScalar(size);
      joint.position.set(0,0,at);joint.rotation.set(0,wag,0);joint.scale.set(1,1,1);dummy.updateMatrixWorld(true);
      one.setMatrixAt(i,dummy.matrixWorld);two.setMatrixAt(i,joint.matrixWorld);
      one.instanceMatrix.needsUpdate=two.instanceMatrix.needsUpdate=true;
      if(three){
        joint.position.set(0,0,0);joint.rotation.set(0,0,0);joint.scale.set(.25+.75*spread,1,1);joint.updateMatrixWorld(true);
        three.setMatrixAt(i,joint.matrixWorld);three.instanceMatrix.needsUpdate=true;
      }
    };
    return Object.assign(put,{paint,hide:i=>put(i,0,-50,0,0,0,0,0,0)});
  }
  const dark=0x1d2a33,white=0xffffff;

  // A smooth way through these places, told by the units gone along it.
  function track(points){
    const spots=[],long=[0],P=i=>points[min(points.length-1,max(0,i))];
    for(let i=0;i<points.length-1;i++) for(let k=0;k<12;k++){
      const t=k/12,a=P(i-1),b=P(i),c=P(i+1),d=P(i+2);
      spots.push([0,1].map(n=>.5*(2*b[n]+(c[n]-a[n])*t+(2*a[n]-5*b[n]+4*c[n]-d[n])*t*t+(3*b[n]-a[n]-3*c[n]+d[n])*t*t*t)));
    }
    spots.push(P(points.length));
    for(let i=1;i<spots.length;i++) long.push(long[i-1]+hypot(spots[i][0]-spots[i-1][0],spots[i][1]-spots[i-1][1]));
    const all=long[long.length-1];
    return {long:all,spots,at(way){
      way=min(all-.001,max(0,way));
      let i=1;while(long[i]<way) i++;
      const [x,z]=spots[i-1],[u,v]=spots[i],k=(way-long[i-1])/(long[i]-long[i-1]);
      return {x:x+(u-x)*k,z:z+(v-z)*k,yaw:atan2(x-u,z-v)};
    }};
  }
  // In from the deep, round the reef so many times, and out.
  function visit({at:[x,z],reach:[a,b],out:[from,to]},rounds){
    const way=random()<.5?1:-1,first=atan2((from[1]-z)/b,(from[0]-x)/a),last=atan2((to[1]-z)/b,(to[0]-x)/a);
    const turn=rounds*2*PI+((way*(last-first))%(2*PI)+2*PI)%(2*PI),n=Math.ceil(turn/.7),points=[from];
    for(let i=0;i<=n;i++){const k=first+way*turn*i/n;points.push([x+a*cos(k),z+b*sin(k)])}
    return track([...points,to]);
  }
  // Round the island out at sea.
  function offshore(turn,reach){
    const a=random()*2*PI,way=random()<.5?1:-1,points=[];
    for(let i=0;i<=8;i++){const k=a+way*turn*i/8,r=reach+2.5*sin(i*1.7+a);points.push([r*cos(k),r*sin(k)])}
    return track(points);
  }
  // How deep it is at this point of its way: up out of the deep on a slant, and down again.
  const sunk=(way,long,own,slant)=>own+(DEEP-own)*(1-ease(min(way,long-way)/slant));

  // No deeper than the floor lets it here and a little ahead, with so much room under it.
  const over=(x,z,yaw,deep,room)=>max(.35,min(deep,min(bed(x,z),bed(x-sin(yaw)*1.1,z-cos(yaw)*1.1))-room));

  // Water thrown up, wherever something breaks the surface.
  const MOST=70,drops=[],dummyDrop=new T.Object3D(),water=new T.InstancedMesh(shape([[0,0,0,1,1,1,0xf4fcff]]),material,MOST);
  water.frustumCulled=false;root.add(water);
  function splash(x,z,size=1,count=7){
    for(let i=0;i<count;i++){
      if(drops.length>=MOST) drops.shift();
      const a=(i+random())/count*2*PI,v=between(.6,1.3)*size;
      drops.push({x:x+cos(a)*.2*size,y:0,z:z+sin(a)*.2*size,vx:cos(a)*v,vz:sin(a)*v,vy:between(1.8,3.4)*Math.sqrt(size),size:between(.13,.24)*size,age:0});
    }
  }
  function rain(dt){
    for(let i=drops.length-1;i>=0;i--){
      const d=drops[i];d.age+=dt;d.vy-=7*dt;d.x+=d.vx*dt;d.y+=d.vy*dt;d.z+=d.vz*dt;
      if(d.y<-.2) drops.splice(i,1);
    }
    for(let i=0;i<MOST;i++){
      const d=drops[i];
      dummyDrop.scale.setScalar(d?d.size:0);
      if(d){dummyDrop.position.set(d.x,sea+d.y,d.z);dummyDrop.rotation.set(d.age*6,i,0)}
      dummyDrop.updateMatrix();water.setMatrixAt(i,dummyDrop.matrix);
    }
    water.instanceMatrix.needsUpdate=true;
  }

  // ---- Small fish: a school follows its way; each keeps its place in it as well as it can. `under`: what they swim under, the way is then round it.
  const SCHOOLS=3,EACH=7,putFish=shoal(SCHOOLS*EACH,
      [[0,0,-.02,.2,.34,.5,white],[0,0,-.32,.16,.24,.14,white],[0,.21,.04,.05,.12,.26,0xe8e8e8],[0,-.11,-.1,.21,.12,.36,0xfff4dc],[0,.05,-.27,.22,.09,.09,dark]],
      [[0,0,.06,.1,.18,.14,white],[0,.1,.19,.05,.2,.16,0xe8e8e8],[0,-.1,.19,.05,.2,.16,0xe8e8e8]],.23,[white]);
  const schools=Array(SCHOOLS).fill(null);
  function school(way,colour,{under=null,reef=null}={}){
    const n=schools.indexOf(null);if(n<0) return null;
    const first=way.at(0),s=schools[n]={way,under,reef,deep:2,rest:0,gone:0,pace:.9,dart:0,start:between(5,10),graze:0,at:{x:0,z:0},
      fish:Array.from({length:EACH},(_,i)=>({x:first.x+(under?.at.x??0),z:first.z+(under?.at.z??0),y:-DEEP,high:between(-.5,.5),yaw:first.yaw,lag:.42*i,side:.8*sin(i*2.4*3.1),size:between(.85,1.2),own:i*2.4,kick:[0,0]}))};
    putFish.paint(n*EACH,EACH,colour);
    return s;
  }
  // They burst apart and find each other again.
  function startle(s,x,z){
    s.dart=1.6;s.graze=0;
    for(const f of s.fish){const a=atan2(f.z-z,f.x-x)+between(-.6,.6),v=between(1.6,3.2);f.kick=[cos(a)*v,sin(a)*v]}
  }
  // Off for good, away from there.
  function scatter(s,x,z){
    const h=s.at,a=atan2(h.z-z,h.x-x)+between(-.3,.3);
    s.under=null;s.reef=null;s.way=track([[h.x,h.z],[h.x+cos(a)*8,h.z+sin(a)*8],[h.x+cos(a+.3)*22,h.z+sin(a+.3)*22]]);s.gone=0;s.leaving=true;
    startle(s,x,z);s.dart=6;
  }
  function swimSchool(s,n,dt,time){
    s.dart=max(0,s.dart-dt);s.start-=dt;s.graze=max(0,s.graze-dt);
    const inside=s.gone>14&&s.gone<s.way.long-14;
    if(s.start<0){
      s.start=between(5,12);
      // Mostly they stop to graze; now and then something startles them, or nothing at all.
      if(inside&&!s.leaving) random()<.65?s.graze=between(3,6):startle(s,s.at.x+between(-1,1),s.at.z+between(-1,1));
    }
    // Now over the rock, now half way up, seldom near the surface.
    if((s.rest-=dt)<0){s.rest=between(6,13);s.deep=s.under?between(1.1,3):random()<.2?between(.6,1):between(1.5,3.6)}
    const want=s.dart>0?3:s.graze>0?.12:.9;
    s.pace+=(want-s.pace)*near(s.dart>0?6:1.6,dt);s.gone+=s.pace*dt;
    const ox=s.under?s.under.at.x:0,oz=s.under?s.under.at.z:0,head=s.way.at(s.gone);
    s.at.x=head.x+ox;s.at.z=head.z+oz;
    s.fish.forEach((f,i)=>{
      const p=s.way.at(s.gone-f.lag),wide=1+.5*ease(s.graze),side=f.side*wide+.25*sin(time*.9+f.own),on=.35*s.graze*sin(time*.5+f.own*2)*.3;
      const x=p.x+ox+cos(p.yaw)*side-sin(p.yaw)*on,z=p.z+oz-sin(p.yaw)*side-cos(p.yaw)*on;
      const k=near(f.kick[0]||f.kick[1]?1.6:3.2,dt),px=f.x,pz=f.z;
      f.x+=(x-f.x)*k+f.kick[0]*dt;f.z+=(z-f.z)*k+f.kick[1]*dt;
      f.kick=f.kick.map(v=>abs(v)<.05?0:v*exp(-2.2*dt));
      const vx=f.x-px,vz=f.z-pz,v=hypot(vx,vz)/max(dt,.001);
      if(v>.25) f.yaw+=turned(f.yaw,atan2(-vx,-vz))*near(7,dt);
      // Grazing, each dips its head to the rock.
      const nibble=s.graze>0?max(0,sin(time*1.7+f.own*3)):0,own=s.graze>0?DEEP:s.deep+f.high;
      const down=over(f.x,f.z,f.yaw,s.leaving?own+(DEEP-own)*ease(s.gone/18):sunk(s.gone-f.lag,s.way.long,own,10),.32);
      f.y+=(-down-.1*sin(time*.8+f.own)-.12*nibble-f.y)*near(s.dart>0?3:1.5,dt);
      putFish(n*EACH+i,f.x,sea+f.y,f.z,f.yaw,-.7*nibble,f.size,.55*sin(time*(6+4*min(2,v))+f.own));
    });
    return s.gone<s.way.long-.1;
  }

  // ---- Flying fish: they swim deep enough to be left alone; only what hunts them drives them out of the water.
  const FLIERS=7,putFlier=shoal(FLIERS,
      [[0,0,0,.24,.24,.86,0x3f86d8],[0,-.07,-.02,.25,.12,.8,0xeaf4fb],[0,.01,-.5,.18,.18,.16,0x3f86d8],[0,.05,-.44,.25,.1,.1,dark]],
      [[0,0,.08,.1,.12,.18,0x3f86d8],[0,.12,.24,.05,.26,.16,0x2b62a8],[0,-.12,.24,.05,.3,.16,0x2b62a8]],.42,[white],
      [[-.5,.07,-.06,.8,.04,.34,0x9fd3f5],[.5,.07,-.06,.8,.04,.34,0x9fd3f5],[-.78,.07,.06,.26,.04,.3,0x6fb4ea],[.78,.07,.06,.26,.04,.3,0x6fb4ea]]);
  let fliers=null;
  function fly(way){
    fliers={way,gone:20,pace:3,alarm:0,fish:Array.from({length:FLIERS},(_,i)=>({lag:1.25*i+between(0,.5),side:1.5*sin(i*2.7),wait:0,air:0,time:1.3,high:1.6,wag:i}))};
  }
  function swimFliers(s,dt,time){
    s.alarm=max(0,s.alarm-dt);
    s.pace+=((s.alarm>0?5.2:3)-s.pace)*near(1.5,dt);s.gone+=s.pace*dt;
    s.fish.forEach((f,i)=>{
      const gone=s.gone-f.lag,p=s.way.at(gone),x=p.x+cos(p.yaw)*f.side,z=p.z-sin(p.yaw)*f.side;
      const calm=-sunk(gone,s.way.long,s.alarm>0?.35:2.3,12);
      f.y=f.y??calm;
      let pitch=0,wings=0;
      if(f.air>0){
        const k=1-(f.air-=dt)/f.time;
        if(k>=1){f.air=0;f.y=-.1;f.wait=between(.5,1.6);splash(x,z,.8)}
        else{f.y=-.1+f.high*(1-(2*k-1)**2);pitch=.75*(1-2*k);wings=ease(4*min(k,1-k))}
      }else{
        f.y+=(calm-f.y)*near(3,dt);f.wait-=dt;
        // The hindmost feel it first.
        if(s.alarm>0&&f.wait<0&&f.y>-.7){f.air=f.time=between(1.1,1.5);f.high=between(1.3,2.3);splash(x,z,.7)}
      }
      putFlier(i,x,sea+f.y,z,p.yaw,pitch,1.05,(wings?.12:.5)*sin(time*16+f.wag),wings);
    });
    return s.gone-s.fish[FLIERS-1].lag<s.way.long-.1;
  }

  // ---- The turtle.
  const turtle=(()=>{
    const body=new T.Group(),skin=0x8cc152,shell=0x4f7a34,plate=0x6d9a3f;root.add(body);body.visible=false;
    part(body,[[0,-.12,0,1.14,.14,1.44,0xf2dfa4],[0,.04,0,1.3,.2,1.6,shell],[0,.2,.02,1,.16,1.24,plate],[0,.32,.04,.6,.12,.76,0x8bb653],
      [0,.02,.88,.14,.1,.22,skin]]);
    const head=part(body,[[0,0,-.1,.24,.2,.3,skin],[0,.05,-.38,.4,.34,.42,skin],[-.17,.12,-.46,.1,.1,.12,dark],[.17,.12,-.46,.1,.1,.12,dark],[0,-.05,-.6,.24,.12,.06,0x6fa33d]],0,0,-.78);
    const fore=[-1,1].map(k=>part(body,[[k*.34,0,.04,.7,.09,.36,skin],[k*.74,0,.18,.34,.08,.28,0x6fa33d]],k*.52,-.04,-.5));
    const hind=[-1,1].map(k=>part(body,[[k*.18,0,.1,.38,.08,.32,skin]],k*.44,-.05,.66));
    return {body,head,fore,hind,on:null};
  })();
  function come(reef){turtle.on={way:visit(reef,1),gone:0,pace:.8,deep:DEEP,own:2.4,breath:between(6,10),up:0,beat:0};turtle.body.visible=true}
  function swimTurtle(s,dt,time){
    const inside=s.gone>12&&s.gone<s.way.long-14;
    if(s.up>0) s.up-=dt;
    else if(inside&&(s.breath-=dt)<0){s.up=between(6,8);s.breath=between(16,24);s.own=between(1.7,3.2)}
    const air=s.up>0;
    // A stroke of both fore flippers, then a long glide on it; for air it only hangs there.
    s.beat=(s.beat+dt*(air?.22:.42))%1;
    const b=s.beat,stroke=b<.62?sin(2*PI*b/.62):0,pull=ease(b/.3)-ease((b-.3)/.7);
    s.pace+=((air?.22:.65+.5*pull)-s.pace)*near(1.4,dt);s.gone+=s.pace*dt;
    const p=s.way.at(s.gone),was=s.deep;
    s.deep+=((air?.12:over(p.x,p.z,p.yaw,sunk(s.gone,s.way.long,s.own,13),.55))-s.deep)*near(.9,dt);
    const climb=(was-s.deep)/max(dt,.001);
    turtle.body.position.set(p.x,sea-s.deep+.04*sin(time*1.3),p.z);
    turtle.body.rotation.set(max(-.35,min(.35,climb*.6))+.05*stroke,p.yaw,.05*sin(time*.5),'YXZ');
    turtle.fore.forEach((m,i)=>m.rotation.set(.25*stroke,(i?-1:1)*(.15-.75*pull),(i?1:-1)*.6*stroke));
    turtle.hind.forEach((m,i)=>m.rotation.y=(i?1:-1)*.25*sin(time*1.3));
    turtle.head.rotation.set((air?.45:0)+.06*sin(time*.9),.22*sin(time*.37),0);
    return s.gone<s.way.long-.1;
  }

  // ---- The shark: after the flying fish, round a crate, or only passing with its fin out.
  const shark=(()=>{
    const body=new T.Group(),back=0x587080,side=0x6f8896,belly=0xe3ecea,fin=0x48606f;root.add(body);body.scale.setScalar(1.15);body.visible=false;
    const head=part(body,[[0,.1,-.75,1.02,.66,1.5,back],[0,-.24,-.7,1,.3,1.4,belly],[0,.06,-1.72,.82,.46,.5,side],[0,-.22,-1.62,.76,.2,.5,belly],
      [0,-.13,-1.84,.7,.07,.3,0x7b3040],[-.45,.14,-1.55,.1,.13,.13,dark],[.45,.14,-1.55,.1,.13,.13,dark],
      [0,.6,-.28,.13,.4,.74,fin],[0,.9,-.14,.12,.28,.5,fin],[0,1.13,-.02,.11,.22,.3,fin],
      ...[0,1,2].flatMap(i=>[-1,1].map(k=>[k*.52,.02,-.98+i*.17,.03,.34,.06,fin]))]);
    const fins=[-1,1].map(k=>part(body,[[k*.36,0,.1,.74,.1,.5,fin],[k*.82,0,.28,.34,.09,.32,fin]],k*.46,-.22,-.66));
    const mid=part(body,[[0,.1,.5,.8,.54,1.1,back],[0,-.18,.46,.78,.22,1,belly],[0,.44,.72,.1,.2,.3,fin]],0,0,-.04);
    const rear=part(mid,[[0,.1,.36,.46,.36,.84,side],[0,-.06,.34,.44,.16,.74,belly]],0,0,1);
    const tail=part(rear,[[0,.3,.14,.13,.44,.36,fin],[0,.66,.32,.12,.42,.32,fin],[0,.98,.48,.11,.3,.24,fin],[0,-.12,.18,.12,.34,.3,fin],[0,-.34,.3,.1,.2,.22,fin]],0,.1,.72);
    return {body,fins,mid,rear,tail,on:null,x:0,z:0};
  })();
  function prowl(way,job,gone=0){shark.on={way,job,gone,pace:2.4,deep:DEEP,fin:between(3,8),burst:0,beat:0,tired:false,bumped:false};shark.body.visible=true}
  function swimShark(s,dt){
    const o=s.job==='crate'&&crate.on?crate.at:{x:0,z:0},left=s.way.long-s.gone;
    // Mostly a shade down there; for a while its fin cuts the water.
    if((s.fin-=dt)<-9) s.fin=between(9,16);
    let pace=2.4,own=s.fin<0?.72:2.7;
    if(s.job==='hunt'){
      const gap=fliers?fliers.gone-fliers.fish[FLIERS-1].lag-s.gone:99;
      if(!s.tired){
        pace=4.5;own=2.6;
        if(gap<5){fliers.alarm=2.5;s.burst+=dt;pace=5.1;own=.6}
        // It never lasts: they are in the air, and it has run itself out.
        if(s.burst>7||gap>40){s.tired=true;s.dive=s.gone}
      }else{pace=1.7;own=.6+(DEEP-.6)*ease((s.gone-s.dive)/14);if(own>DEEP-.05) return false}
    }else if(s.job==='crate'){
      pace=left<26&&!s.bumped?3.4:2.1;own=s.gone>s.way.long*.45&&!s.bumped?.75:2.2;
      if(!crate.on||crate.on.sinking) pace=3;
      const dist=hypot(shark.x-crate.at.x,shark.z-crate.at.z);
      for(const f of schools) if(f&&f.under===crate&&hypot(shark.x-f.at.x,shark.z-f.at.z)<6.5) scatter(f,shark.x,shark.z);
      if(!s.bumped&&dist<2.9&&s.gone>s.way.long*.5){s.bumped=true;crate.knock(shark.x,shark.z)}
    }
    s.pace+=(pace-s.pace)*near(1.2,dt);s.gone+=s.pace*dt;s.beat+=dt*(1.1+.62*s.pace);
    const p=s.way.at(s.gone),was=s.deep,b=s.beat;
    s.deep+=(sunk(s.gone,s.way.long,own,16)-s.deep)*near(1.3,dt);
    shark.x=p.x+o.x;shark.z=p.z+o.z;
    shark.body.position.set(shark.x,sea-s.deep,shark.z);
    shark.body.rotation.set(max(-.3,min(.3,(was-s.deep)/max(dt,.001)*.3)),p.yaw+.05*sin(b),.03*sin(b),'YXZ');
    shark.mid.rotation.y=.16*sin(b-.9);shark.rear.rotation.y=.24*sin(b-1.7);shark.tail.rotation.y=.3*sin(b-2.4);
    shark.fins.forEach((m,i)=>m.rotation.z=(i?-1:1)*(.3+.05*sin(b*.3)));
    return left>.1;
  }

  // ---- A crate or a barrel off some ship.
  const crate=(()=>{
    const pivot=new T.Group(),wood=0xb97a3d,edge=0x8a5229,end=0xa86b33,hoop=0x5d6670;root.add(pivot);pivot.visible=false;
    const box=part(pivot,[[0,0,0,1.2,1.2,1.2,wood],
      ...[-1,1].flatMap(i=>[-1,1].flatMap(k=>[[i*.58,0,k*.58,.22,1.36,.22,edge],[i*.58,k*.58,0,.21,.21,.94,edge],[0,i*.58,k*.58,.94,.21,.21,edge]]))]);
    const barrel=part(pivot,[[0,0,0,.8,1.5,1.12,wood],[0,0,0,1.12,1.49,.8,wood],[0,0,0,.98,1.48,.98,wood],
      ...[-.42,.42].flatMap(y=>[[0,y,0,.84,.13,1.2,hoop],[0,y,0,1.2,.12,.84,hoop],[0,y,0,1.05,.11,1.05,hoop]]),[0,0,0,.72,1.56,.72,end]]);
    const me={at:{x:0,z:0},pivot,on:null,
      begin(){
        const a=random()*2*PI,round=random()<.4,way=random()<.5?1:-1;
        me.at.x=far*cos(a);me.at.z=far*sin(a);box.visible=!round;barrel.visible=round;pivot.visible=true;
        // Along the shore, as the current sets.
        me.on={round,age:0,y:-DEEP,vy:0,vx:-sin(a)*.38*way,vz:cos(a)*.38*way,turn:random()*6,spin:.12*way,tip:.5,tipping:0,life:between(75,95),wet:false,sinking:false,fish:between(9,14),hunter:random()<.75?between(30,40):Infinity};
      },
      knock(x,z){
        const s=me.on;if(!s) return;
        const a=atan2(me.at.z-z,me.at.x-x);s.px=cos(a)*2;s.pz=sin(a)*2;s.spin=1.6;s.tipping+=2.6;s.vy-=1.6;splash(me.at.x,me.at.z,1.3,10);
      }};
    return me;
  })();
  function drift(s,dt,time){
    s.age+=dt;s.sinking=s.age>s.life;
    const c=crate.at,heavy=ease((s.age-s.life+14)/14),down=s.sinking?DEEP*ease((s.age-s.life)/9):0;
    s.px=(s.px??0)*exp(-.8*dt);s.pz=(s.pz??0)*exp(-.8*dt);
    c.x+=(s.vx+s.px)*dt;c.z+=(s.vz+s.pz)*dt;
    // The water bears it up: out of the deep it shoots past the surface, falls back and settles.
    const rest=.16+.09*sin(time*1.5)+.05*sin(time*2.3)-.42*heavy-down;
    s.vy+=((rest-s.y)*(s.wet?16:3)-s.vy*(s.wet?2.6:.7))*dt;s.y+=s.vy*dt;
    if(!s.wet&&s.y>-.1){s.wet=true;s.vy=min(s.vy,3.6);splash(c.x,c.z,1.5,12)}
    s.spin+=(.12*Math.sign(s.spin)-s.spin)*near(.7,dt);s.turn+=s.spin*dt;
    // A barrel lies on its side and rolls; a crate rides on a slant.
    s.tipping+=(-(s.tip-(s.round?PI/2:.16)-.5*heavy)*6-s.tipping*1.5)*dt;s.tip+=s.tipping*dt;
    crate.pivot.position.set(c.x,sea+s.y,c.z);
    crate.pivot.rotation.set(s.tip+.09*sin(time*1.25),s.turn,.1*sin(time*1.6+1),'YXZ');
    // What floats draws small fish into its shade, and they draw the shark.
    if(s.age>s.fish&&!s.sinking){
      s.fish=Infinity;
      const a=random()*6,points=[[18*cos(a),18*sin(a)]];
      for(let i=0;i<46;i++){const r=1.5+.5*sin(i*1.3);points.push([r*cos(a+i*.8),r*sin(a+i*.8)])}
      s.school=school(track(points),[0xcfdde6,0x9fc4dc],{under:crate});
    }
    if(s.age>s.hunter&&!shark.on&&!s.sinking){
      s.hunter=Infinity;
      const a=random()*6,points=[[26*cos(a),26*sin(a)]];
      // Round and round, closer each time; then it has to know what the thing is, and off.
      for(let i=0;i<14;i++){const k=i/13,r=8-3.4*k;points.push([r*cos(a+.5+i*.75),r*sin(a+.5+i*.75)])}
      const e=a+.5+14*.75;
      points.push([2.1*cos(e+.5),2.1*sin(e+.5)],[9*cos(e+2.6),9*sin(e+2.6)],[28*cos(e+2.9),28*sin(e+2.9)]);
      prowl(track(points),'crate');
    }
    if(s.sinking&&s.school&&s.school.under===crate) scatter(s.school,c.x,c.z);
    return s.age<s.life+9;
  }

  // ---- When each of them comes.
  let time=0,nextReef=3,nextTurtle=9,nextSea=15,last='';
  function graze(reef){return school(visit(reef,random()<.5?1:2),[reef.colour],{reef})}
  const seas={
    hunt(){const way=offshore(1.9,far);fly(way);prowl(way,'hunt',2)},
    crate(){crate.begin()},
    pass(){prowl(offshore(1.1,far+5),'pass')}
  };
  const busy=()=>fliers||shark.on||crate.on;
  function clear(){
    fliers=null;shark.on=crate.on=turtle.on=null;schools.fill(null);
    for(const o of [shark.body,crate.pivot,turtle.body]) o.visible=false;
  }
  let called=null;
  function update(dt){
    time+=dt;
    const free=reefs.filter(r=>!schools.some(s=>s&&s.reef===r));
    if(!called&&time>nextReef&&free.length&&schools.filter(s=>s).length<2){graze(free[floor(random()*free.length)]);nextReef=time+between(12,30)}
    if(!called&&time>nextTurtle&&!turtle.on&&turtles.length){come(turtles[floor(random()*turtles.length)]);nextTurtle=time+between(80,130)}
    if(!called&&time>nextSea&&!busy()){
      const kinds=Object.keys(seas).filter(k=>k!==last);last=kinds[floor(random()*kinds.length)];seas[last]();
    }
    const was=busy();
    if(crate.on&&!drift(crate.on,dt,time)){crate.on=null;crate.pivot.visible=false}
    if(fliers&&!swimFliers(fliers,dt,time)) fliers=null;
    if(shark.on&&!swimShark(shark.on,dt)){shark.on=null;shark.body.visible=false}
    if(was&&!busy()) nextSea=time+between(25,55);
    if(turtle.on&&!swimTurtle(turtle.on,dt,time)){turtle.on=null;turtle.body.visible=false}
    schools.forEach((s,n)=>{if(s&&!swimSchool(s,n,dt,time)) schools[n]=null});
    for(let n=0;n<SCHOOLS;n++) if(!schools[n]) for(let i=0;i<EACH;i++) putFish.hide(n*EACH+i);
    if(!fliers) for(let i=0;i<FLIERS;i++) putFlier.hide(i);
    rain(dt);
    if(called&&!spot()) called=null;
  }
  function call(kind){
    clear();called=kind;
    if(kind==='fish') graze(reefs[0]);
    else if(kind==='turtle') come(turtles[0]);
    else seas[last=kind]();
  }
  function spot(){
    const s=called==='fish'?schools.find(s=>s)?.at:called==='turtle'?turtle.on&&turtle.body.position:called==='crate'?crate.on&&crate.at:
      called==='pass'?shark.on&&shark:called==='hunt'&&fliers?fliers.way.at(fliers.gone-5):null;
    return s?{x:s.x,z:s.z}:null;
  }
  return {root,update,call,spot,visit,sharkAt:shark,turtle,crate,schools};
}
