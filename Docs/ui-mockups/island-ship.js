// The dogs' ship at the home island's pier: the battle's ship (ship-tile.js) at sea, all sail set, told in few triangles for she
// stands still and is seen from far off. Every shape has the measures she has there, in the same squares (quay in +Z, bow at -1,
// stern at -10); what only lies on a surface or stands out of it by a hair (bands, rims, windows, the bone, the dogs' faces,
// the layers of a mast's foot) is painted on it, with her own pictures where she has one. In hold widths, bow toward -Z, the
// middle of her deck at the origin, the sea at -.2; the caller sets the scale and mirrors Z.
function LobbyDogShip(T,parent) {
  const Square=.2, Middle=-5.5, ship=new T.Group();
  parent.add(ship);
  const oak='#ac5a30', beam='#653521', railWood='#834127', trim='#1856ae', paint='#143871', brass='#ffbd39', deck='#e2a65e',
    field='#eec284', keel='#733126', ink='#28212b', cream='#fff0ca', iron='#324669', red='#c7332e';
  const sides=[-1,1], high=.6, aft=1.4;

  // ---------- the picture ----------
  const own=ShipTile(T,new T.Group()), sheet=document.createElement('canvas'), c=sheet.getContext('2d');
  sheet.width=1024;sheet.height=512;
  const pictures=new Map();
  let col=0,row=0,tall=0;
  function picture(name,w,h,draw) {
    if(col+w+4>sheet.width) {col=0;row+=tall;tall=0}
    if(row+h+4>sheet.height) throw Error('The island ship\'s picture is full');
    const x=col+2,y=row+2;
    c.save();c.translate(x,y);c.beginPath();c.rect(0,0,w,h);c.clip();draw(w,h);c.restore();
    for(const d of [-2,w]) c.drawImage(sheet,x+(d<0?0:w-1),y,1,h,x+d,y,2,h);
    for(const d of [-2,h]) c.drawImage(sheet,x-2,y+(d<0?0:h-1),w+4,1,x-2,y+d,w+4,2);
    pictures.set(name,[x,y,w,h]);
    col+=w+4;tall=Math.max(tall,h+4);
  }
  const fill=(colour,x,y,w,h)=>{c.fillStyle=colour;c.fillRect(x,y,w,h)};
  const copy=(name,x,y,w,h)=>c.drawImage(own.material.map.image,...own.pictures.get(name),x,y,w,h);
  // Bands from the foot up: [to, colour], in the units of its height.
  const bands=(all,from=0)=>(w,h)=>{const top=all.at(-1)[0];let a=from;for(const [b,colour] of all) {fill(colour,0,h*(top-b)/(top-from),w,Math.ceil(h*(b-a)/(top-from))+1);a=b}};
  picture('boards',224,288,(w,h)=>copy('strakes',0,0,w,h));
  const unit=56;
  picture('stern',6*unit,2.75*unit,(w,h)=>{   // x -3 to 3, y -.95 to 1.8
    bands([[-.67,oak],[-.56,brass],[-.1,paint],[.1,brass],[.34,railWood],[1.12,oak],[1.28,trim],[1.39,brass],[1.705,paint],[1.8,brass]],-.95)(w,h);
    const at=(colour,x,y,X,Y)=>fill(colour,(x+3)*unit,(1.8-Y)*unit,(X-x)*unit,(Y-y)*unit);
    for(const s of sides) {
      const span=(a,b)=>s<0?[-b,-a]:[a,b], [l,r]=span(1.18,2.19),[L,R]=span(1.1,2.27),[f,t]=span(.75,2.25);
      at(ink,l,.59,r,.99);at(railWood,L,.985,R,1.12);
      at(paint,f,1.575,t,1.8);at(brass,f,1.575,t,1.67);
    }
  });
  picture('house',5.25*unit,1.4*unit,(w,h)=>{   // the quarterdeck's front, x -2.625 to 2.625
    bands([[.34,railWood],[1.12,oak],[1.3,paint],[1.4,paint]])(w,h);
    const at=(colour,x,y,X,Y)=>fill(colour,(x+2.625)*unit,(1.4-Y)*unit,(X-x)*unit,(Y-y)*unit);
    for(const s of sides) {
      const span=(a,b)=>s<0?[-b,-a]:[a,b], [l,r]=span(1.16,1.98),[L,R]=span(1.08,2.06);
      at(ink,l,.59,r,.99);at(railWood,L,.985,R,1.12);
    }
    at(beam,-.5,0,.5,1.4);
    copy('door',(2.625-.4)*unit,.14*unit,.8*unit,1.26*unit);
    at(brass,.22,.52,.31,.61);
  });
  picture('cloth',140,85,(w,h)=>copy('cloth',0,0,w,h));
  picture('cheek',2.05*unit,1.5*unit,(w,h)=>{   // under the stairs' rail, z -9.25 to -7.2: the gallery's bands run out, and the bone
    fill(paint,0,0,w,h);
    const shape=(colour,all)=>{c.fillStyle=colour;c.beginPath();for(const [z,y] of all) c.lineTo((z+9.25)*unit,(1.5-y)*unit);c.fill()};
    shape(brass,[[-9.25,0],[-7.58,0],[-7.58,.1],[-9.25,.1]]);
    shape(railWood,[[-9.25,.1],[-7.58,.1],[-7.91,.34],[-9.25,.34]]);
    const bone=all=>shape(cream,all.map(([u,v])=>[-8.7+.9165*u+.4*v,.72-.4*u+.9165*v]));
    bone([[-.3,-.075],[.3,-.075],[.3,.075],[-.3,.075]]);
    for(const k of sides) for(const l of sides) bone([[.27,0],[.27,.075],[.305,.155],[.395,.17],[.46,.115],[.46,.05],[.42,0]].map(([u,v])=>[u*k,v*l]));
  });
  picture('top',48,25,(w,h)=>copy('top',0,0,w,h));
  picture('badge',62,71,(w,h)=>{fill(brass,0,0,w,h);copy('badge',5,5,52,49)});   // x -.55 to .55, y -.02 to 1.25
  picture('dog',40,61,(w,h)=>{   // the post at a bow corner, y -.55 to .4: a dog's head under the gold cap
    fill(paint,0,0,w,h);fill(brass,0,0,w,6);
    fill(railWood,0,15,w,26);fill(oak,5,15,30,38);
    copy('face',5,15,30,33);
  });
  picture('snout',16,12,(w,h)=>{fill(cream,0,0,w,h);fill(ink,4,0,8,5)});
  picture('dais',96,56,(w,h)=>{fill(deck,0,0,w,h);fill(red,32,0,32,h);for(const x of [33,61]) fill(brass,x,0,2,h)});
  picture('step',80,8,(w,h)=>{fill(deck,0,0,w,h);fill(red,24,0,32,h);for(const x of [25,53]) fill(brass,x,0,2,h)});
  picture('rise',80,8,(w,h)=>{fill(railWood,0,0,w,h);fill(red,24,0,32,h);for(const x of [25,53]) fill(brass,x,0,2,h)});
  picture('plinth',24,24,(w,h)=>{fill(paint,0,0,w,h);fill(brass,2,2,20,20);fill(beam,6,6,12,12)});
  picture('yard',96,6,(w,h)=>{fill(beam,0,0,w,h);fill(railWood,40,0,16,h);for(const x of [0,38,55,92]) fill(brass,x,0,x%92?3:4,h)});
  picture('quarter',6,2.75*unit,bands([[.1,brass],[.34,railWood],[1.12,paint],[1.28,trim],[1.39,brass],[1.705,paint],[1.8,brass]]));
  picture('wall',6,unit,bands([[.9,paint],[1,brass]]));   // a low wall under its cap, hung from the top
  picture('inside',6,unit,bands([[.9,railWood],[1,brass]]));
  picture('daisSide',6,33,bands([[.105,beam],[.46,paint],[.59,brass]]));
  picture('stem',6,40,bands([[-.55,beam],[-.35,oak],[0,beam]],-.75));
  picture('foot',6,8,bands([[.065,paint],[.13,brass]]));
  picture('mast',6,128,bands([[.045,beam],[.06,brass],[.58,railWood],[.6,brass],[1,beam]]));
  for(const colour of [oak,beam,railWood,trim,paint,brass,deck,field,keel,ink,cream,iron,red]) picture(colour,4,4,(w,h)=>fill(colour,0,0,w,h));
  picture('side',448,42,(w,h)=>{   // z -1.5 to -9.5, from under the rail to the keel
    bands([[-.65,keel],[-.58,oak],[-.5,brass],[-.21,paint],[-.19,trim],[-.095,paint],[0,brass]],-.75)(w,h);
    for(const z of [-4.5,-6.5]) for(const [k,colour] of [[1,brass],[.68,ink]]) {
      c.fillStyle=colour;c.beginPath();
      for(const [a,b] of [[-.17,0],[-.1,.11],[.1,.11],[.17,0],[.1,-.11],[-.1,-.11]]) c.lineTo((-1.5-z+a*k)*56,(.35+b*k)*56);
      c.fill();
    }
  });
  picture('prow',260,21,(w,h)=>copy('prow',0,0,w,h));

  // ---------- the shapes ----------
  const at=[],normal=[],uv=[],index=[];   // one mesh: she neither casts a shadow nor takes one
  const a=new T.Vector3(),b=new T.Vector3();
  // A flat face, its corners in order, looking out toward out. where: each corner's place in the picture, from its lower left.
  function face(name,corners,out,where=[[0,0],[1,0],[1,1],[0,1]]) {
    const [x,y,w,h]=pictures.get(name),n=at.length/3;
    const spots=corners.map(([x,y,z])=>new T.Vector3(x*Square,y*Square,(Middle-z)*Square));
    a.subVectors(spots[1],spots[0]).cross(b.subVectors(spots[2],spots[0])).normalize();
    const turned=a.x*out[0]+a.y*out[1]-a.z*out[2]<0;
    if(turned) a.negate();
    corners.forEach((_,i)=>{
      at.push(...spots[i].toArray());normal.push(...a.toArray());
      const [u,v]=name[0]==='#'?[.5,.5]:where[i];
      uv.push((x+u*w)/sheet.width,1-(y+(1-v)*h)/sheet.height);
    });
    for(let i=2;i<corners.length;i++) index.push(n,...(turned?[n+i,n+i-1]:[n+i-1,n+i]));
  }
  // A block: a picture on its four sides, one on its top; but: the faces nobody sees.
  function block([x,y,z],[X,Y,Z],side,top=side,but='') {
    const all={
      x:[[[x,y,z],[x,y,Z],[x,Y,Z],[x,Y,z]],[-1,0,0]],X:[[[X,y,Z],[X,y,z],[X,Y,z],[X,Y,Z]],[1,0,0]],
      z:[[[X,y,z],[x,y,z],[x,Y,z],[X,Y,z]],[0,0,-1]],Z:[[[x,y,Z],[X,y,Z],[X,Y,Z],[x,Y,Z]],[0,0,1]]};
    for(const k in all) if(!but.includes(k)) face(side,...all[k]);
    if(!but.includes('Y')) face(top,[[x,Y,Z],[X,Y,Z],[X,Y,z],[x,Y,z]],[0,1,0]);
  }
  const up=[0,1,0], mirror=(s,all)=>all.map(([x,y,z])=>[s*x,y,z]);
  const floor=(y,all)=>face('boards',all.map(([x,z])=>[x,y,z]),up,all.map(([x,z])=>[(x+3.5)/7,1-(z+10)/9]));

  // Decks.
  floor(0,[[-3.34,-1],[3.34,-1],[3.34,-7.5],[-3.34,-7.5]]);
  floor(0,[[-2.625,-7.5],[2.625,-7.5],[2.625,-8],[-2.625,-8]]);
  floor(aft,[[-2.625,-8],[2.625,-8],[2.625,-9.25],[-2.625,-9.25]]);
  floor(aft,[[-3.5,-9.25],[3.5,-9.25],[3.5,-9.5],[3,-10],[-3,-10],[-3.5,-9.5]]);
  for(const s of sides) {
    // The lookout at a bow corner: one square, one step up.
    floor(.25,[[2.5,-1],[3.25,-1],[3.34,-2],[2.5,-2]].map(([x,z])=>[s*x,z]));
    face(paint,mirror(s,[[2.5,0,-1],[2.5,0,-2],[2.5,.25,-2],[2.5,.25,-1]]),[-s,0,0]);
    face(railWood,mirror(s,[[2.5,0,-2],[3.34,0,-2],[3.34,.25,-2],[2.5,.25,-2]]),[0,0,-1]);
  }

  // Hull: one flat side under the rail, the keel drawn in below it.
  const outline=[[3.25,-1],[3.5,-1.5],[3.5,-9.5],[3,-10]];
  for(const s of sides) for(let i=1;i<outline.length;i++) {
    const [x,z]=outline[i-1],[X,Z]=outline[i],out=[s,0,i===1?1:i===3?-1:0],part=i===2?[0,1]:[.0,.02];
    face('side',mirror(s,[[x-.1,-.75,z],[X-.1,-.75,Z],[X+.03,0,Z],[x+.03,0,z]]),out,[[part[0],0],[part[1],0],[part[1],1],[part[0],1]]);
    face(keel,mirror(s,[[x-.5,-1.5,Math.min(-2,z)],[X-.5,-1.5,Math.min(-2,Z)],[X-.1,-.75,Z],[x-.1,-.75,z]]),out);
  }
  face(keel,[[-2.75,-1.5,-2],[2.75,-1.5,-2],[3.15,-.75,-1],[-3.15,-.75,-1]],[0,0,1]);
  face(keel,[[-2.5,-1.5,-10],[2.5,-1.5,-10],[2.9,-.75,-10],[-2.9,-.75,-10]],[0,0,-1]);

  // Bow: the plank folded up for a rail, and a dog's head at each end of it.
  face('stem',[[-2.625,-.75,-.95],[2.625,-.75,-.95],[2.625,0,-.95],[-2.625,0,-.95]],[0,0,1]);
  face('prow',[[-2.625,-.07,-.94],[2.625,-.07,-.94],[2.625,.4,-.94],[-2.625,.4,-.94]],[0,0,1]);
  face(oak,[[-2.625,0,-1],[2.625,0,-1],[2.625,.4,-1],[-2.625,.4,-1]],[0,0,-1]);
  block([-2.625,.4,-1.01],[2.625,.475,-.93],brass,brass,'xX');
  for(const s of sides) {
    const x=s*2.9375;
    block([x-.3125,-.55,-1],[x+.3125,.4,-.74],'dog',brass,'zxX');
    for(const k of sides) face(k===s?paint:oak,[[x+k*.3125,-.55,-1],[x+k*.3125,-.55,-.74],[x+k*.3125,.4,-.74],[x+k*.3125,.4,-1]],[k,0,0]);
    face(beam,[[x-.3125,-.55,-1],[x+.3125,-.55,-1],[x+.3125,-.55,-.74],[x-.3125,-.55,-.74]],[0,-1,0]);
    face(beam,[[x-.3125,-.75,-.95],[x+.2,-.75,-.95],[x+.3125,-.55,-.95],[x-.3125,-.55,-.95]],[0,0,1]);
    block([x-.138,-.296,-.74],[x+.138,-.08,-.6],'snout',cream,'z');
  }

  // The low wall along her sides and round her stern: outer face, cap, inner face. [outer x, z, inner x, z, foot, top]
  function wall(path,outer,inner) {
    for(const s of sides) for(let i=1;i<path.length;i++) {
      const [p,q]=[path[i-1],path[i]],out=[s*(Math.abs(p[1]-q[1])+.01),0,(q[0]-p[0])*Math.sign(p[1]-q[1]||1)*(p[1]===q[1]?0:1)-(p[1]===q[1]?1:0)];
      const hang=(k)=>[[0,1-(p[5]-p[4])],[1,1-(q[5]-q[4])],[1,1],[0,1]].map(([u,v])=>[u,Math.max(0,v)]);
      if(outer) face(outer,mirror(s,[[p[0],p[4],p[1]],[q[0],q[4],q[1]],[q[0],q[5],q[1]],[p[0],p[5],p[1]]]),out,hang());
      if(inner) face(inner,mirror(s,[[p[2],p[4],p[3]],[q[2],q[4],q[3]],[q[2],q[5],q[3]],[p[2],p[5],p[3]]]),out.map(v=>-v),hang());
      face(brass,mirror(s,[[p[0],p[5],p[1]],[q[0],q[5],q[1]],[q[2],q[5],q[3]],[p[2],p[5],p[3]]]),up);
    }
  }
  const along=(z,top,foot=0)=>[3.53,z,3.34,z,foot,top], stairs=z=>.4+(-7.208-z)*.6857;
  wall([[3.25,-1,3.14,-1.18,0,.4],[3.53,-1.5,3.34,-1.5,0,.4],along(-2.25,.4),along(-2.625,.24),along(-6.5,.24),along(-6.875,.4),along(-7.208,.4)],'wall','inside');
  wall([along(-7.208,.4,.24),along(-9.25,1.8,1.64)],'#834127','#834127');   // the stairs' rail, on its posts
  wall([[3.53,-9.25,3.34,-9.25,aft,1.8],[3.53,-9.5,3.34,-9.5,aft,1.8],[3.03,-10,2.93,-9.81,aft,1.8],[2.5,-10,2.5,-9.81,aft,1.8],[2.25,-10,2.25,-9.81,aft,1.67],
    [.75,-10,.75,-9.81,aft,1.67],[.5,-10,.5,-9.81,aft,1.8],[0,-10,0,-9.81,aft,1.8]],null,'inside');

  // Stairs up both sides.
  const pitch=1.75/6, tread=aft/7;
  for(const s of sides) {
    for(let i=0;i<7;i++) {
      const z=-7.5-i*pitch,y=i*tread;
      face(i%2?railWood:oak,mirror(s,[[2.625,y,z],[3.34,y,z],[3.34,y+tread,z],[2.625,y+tread,z]]),[0,0,1]);
      if(i<6) face(i%2?field:deck,mirror(s,[[2.625,y+tread,z],[3.34,y+tread,z],[3.34,y+tread,z-pitch],[2.625,y+tread,z-pitch]]),up);
    }
    face(railWood,mirror(s,[[2.625,0,-8],[2.625,2*tread,-8],[2.625,2*tread,-7.5-pitch],[2.625,tread,-7.5-pitch],[2.625,tread,-7.5],[2.625,0,-7.5]]),[-s,0,0]);
    face(paint,mirror(s,[[2.625,0,-8],[2.625,0,-9.25],[2.625,1.4,-9.25],[2.625,1.4,-8]]),[s,0,0]);
    // Their wall outside, with the bone, its sill, and the posts of the rail.
    const sill=z=>stairs(z)-.36,ends=[[-9.25,0],[-7.208,0],[-7.208,sill(-7.208)],[-9.25,sill(-9.25)]];
    face('cheek',ends.map(([z,y])=>[s*3.53,y,z]),[s,0,0],ends.map(([z,y])=>[(z+9.25)/2.05,y/1.5]));
    face(paint,ends.map(([z,y])=>[s*3.34,y,z]),[-s,0,0]);
    face(trim,mirror(s,[[3.34,sill(-7.208),-7.208],[3.53,sill(-7.208),-7.208],[3.53,sill(-9.25),-9.25],[3.34,sill(-9.25),-9.25]]),up);
    for(const k of [0,2,4,6]) {
      const z=-7.208-(k+.5)*pitch;
      for(const [x,out] of [[3.5,s],[3.37,-s]]) face(beam,mirror(s,[[x,sill(z-.05),z-.05],[x,sill(z+.05),z+.05],[x,stairs(z+.05)-.16,z+.05],[x,stairs(z-.05)-.16,z-.05]]),[out,0,0]);
    }
    // The stern's corners.
    for(const [p,q,out] of [[[3.53,-9.25],[3.53,-9.5],[s,0,0]],[[3.53,-9.5],[3.03,-10],[s,0,-1]]])
      face('quarter',mirror(s,[[p[0],0,p[1]],[q[0],0,q[1]],[q[0],1.8,q[1]],[p[0],1.8,p[1]]]),out);
    block([s*2.625-.15,.08,-10.24],[s*2.625+.15,1.39,-10],beam,brass,'Z');
  }
  // Stern: all its bands and windows in one picture, the coat of arms before it.
  const astern=(all)=>face('stern',all.map(([x,y])=>[x,y,-10]),[0,0,-1],all.map(([x,y])=>[.5+x/6,(y+.95)/2.75]));
  astern([[-3.03,-.75],[3.03,-.75],[3.03,1.67],[-3.03,1.67]]);
  astern([[-.75,1.67],[.75,1.67],[.5,1.8],[-.5,1.8]]);
  for(const s of sides) astern([[s*2.25,1.67],[s*3.03,1.67],[s*3.03,1.8],[s*2.5,1.8]]);
  const arms=[[-.55,1.25],[.55,1.25],[.55,.28],[0,-.02],[-.55,.28]];
  face('badge',arms.map(([x,y])=>[x,y,-10.17]),[0,0,-1],arms.map(([x,y])=>[.5-x/1.1,(y+.02)/1.27]));
  arms.forEach(([x,y],i)=>{const [X,Y]=arms[(i+1)%5];face(brass,[[x,y,-10],[X,Y,-10],[X,Y,-10.17],[x,y,-10.17]],[x+X,y+Y-1.3,0])});

  // The quarterdeck's front, and the admiral's place before it.
  face('house',[[-2.625,0,-8],[2.625,0,-8],[2.625,aft,-8],[-2.625,aft,-8]],[0,0,1]);
  face('dais',[[-1.5,high,-5.25],[1.5,high,-5.25],[1.5,high,-7],[-1.5,high,-7]],up);
  face(paint,[[-1.5,0,-7],[1.5,0,-7],[1.5,high,-7],[-1.5,high,-7]],[0,0,-1]);
  for(const s of sides) {
    face('daisSide',mirror(s,[[1.5,0,-7],[1.5,0,-5],[1.5,high,-5],[1.5,high,-7]]),[s,0,0]);
    face('daisSide',mirror(s,[[1.25,0,-5],[1.5,0,-5],[1.5,high,-5],[1.25,high,-5]]),[0,0,1]);
    face('daisSide',mirror(s,[[1.25,0,-5.25],[1.25,0,-5],[1.25,high,-5],[1.25,high,-5.25]]),[-s,0,0]);
    face(brass,mirror(s,[[1.25,high,-5.25],[1.5,high,-5.25],[1.5,high,-5],[1.25,high,-5]]),up);
  }
  for(let i=0;i<5;i++) {
    const z=-4.25-i*.25,y=i*.12;
    face('rise',[[-1.25,y,z],[1.25,y,z],[1.25,y+.12,z],[-1.25,y+.12,z]],[0,0,1]);
    if(i===4) continue;
    face('step',[[-1.25,y+.12,z],[1.25,y+.12,z],[1.25,y+.12,z-.25],[-1.25,y+.12,z-.25]],up);
    if(i<3) for(const s of sides) face(railWood,mirror(s,[[1.25,0,z],[1.25,0,z-.25],[1.25,y+.12,z-.25],[1.25,y+.12,z]]),[s,0,0]);
  }
  // Rails: posts, a gold bar on them, a thin one below. Three runs: up one side, across, down the other.
  function rail(y,x,front,back,posts) {
    for(const s of sides) {
      block([s*x-.045,y+.32,Math.min(front,back)-.07],[s*x+.045,y+.4,Math.max(front,back)+.07],brass);
      for(const k of sides) face(paint,[[s*x+k*.03,y+.055,front],[s*x+k*.03,y+.055,back],[s*x+k*.03,y+.13,back],[s*x+k*.03,y+.13,front]],[k,0,0]);
    }
    block([.045-x,y+.32,back-.045],[x-.045,y+.4,back+.045],brass,brass,'xX');
    for(const k of sides) face(paint,[[-x,y+.055,back+k*.03],[x,y+.055,back+k*.03],[x,y+.13,back+k*.03],[-x,y+.13,back+k*.03]],[0,0,k]);
    for(const [px,pz,t] of posts) block([px-t,y,pz-t],[px+t,y+.32,pz+t],t>.06?beam:paint,beam,'Y');
  }
  rail(high,1.42,-5.08,-6.92,sides.flatMap(s=>[[s*1.42,-5.08,.07],[s*1.42,-6,.046],[s*1.42,-6.92,.07],[s*.5,-6.92,.046]]));
  rail(aft,2.54,-9.2,-8.08,sides.flatMap(s=>[[s*2.54,-9.2,.07],[s*2.54,-8.08,.07],[s*1.5,-8.08,.046],[s*.5,-8.08,.046]]));

  // The wheel on its post: a ring of eight, four bars across it.
  block([-.1,aft,-8.4],[.1,2.1,-8.2],beam,beam,'');
  const round=(r,i)=>[r*Math.cos((i+.5)*Math.PI/4),2.05+r*Math.sin((i+.5)*Math.PI/4)];
  for(const k of sides) {
    const at=(p,d=0)=>[...p,-8.47+k*(.04+d)];
    for(let i=0;i<8;i++) face(oak,[at(round(.3,i)),at(round(.4,i)),at(round(.4,i+1)),at(round(.3,i+1))],[0,0,k]);
    for(let i=0;i<4;i++) {
      const u=Math.cos(i*Math.PI/4),v=Math.sin(i*Math.PI/4),p=(l,t)=>at([u*l-v*t,2.05+v*l+u*t],-.02*(i+1));
      face(i%2?beam:brass,[p(-.5,-.03),p(.5,-.03),p(.5,.03),p(-.5,.03)],[0,0,k]);
    }
  }

  // Masts: a foot, a pole and a knob, each one block; a yard is one too.
  for(const [x,z,h] of [[-2,-3,5],[2,-3,5],[-2.5,-7,6.25],[2.5,-7,6.25]]) {
    const scale=h/6.25;
    block([x-.36,0,z-.36],[x+.36,.13,z+.36],'foot','plinth');
    for(const [u,v] of [[1,0],[-1,0],[0,1],[0,-1]]) {
      const edge=(r,y,k)=>[x+u*r-v*r*k,y,z+v*r+u*r*k];
      face('mast',[edge(.13,.13,-1),edge(.13,.13,1),edge(.085,h-.18,1),edge(.085,h-.18,-1)],[u,0,v]);
    }
    block([x-.115,h-.18,z-.115],[x+.115,h,z+.115],brass);
    for(const [at,wide,deep,name,rows,rise] of [[.66,1.4,1.7,'cloth',4,.42],[.93,.95,1,'top',2,h*.07-.08]]) {
      const w=wide*scale,d=deep*scale,y=h*at,Z=z+.18,end=w+.11;
      block([x-end,y-.075,Z-.075],[x+end,y+.075,Z+.07],'yard');
      for(const s of sides) for(const k of sides)
        face(oak,[[x+s*.02,y+rise-.04,Z-.01],[x+s*(w-.22),y+.07,Z-.01],[x+s*(w-.1),y+.07,Z-.01],[x+s*.02,y+rise,Z-.01]],[0,0,k]);
      const low=name==='top';
      const spot=(s,v)=>[x+s*w*(1+(low?-.28:.065)*v),y-.07-d*(low?1:.88)*v,Z+Math.sin(Math.PI*v)*d*.2+.045*v];
      const mid=v=>[x,y-.07-d*(low?.68:1)*v,Z+Math.sin(Math.PI*v)*d*.2+.045*v];
      for(let r=0;r<rows;r++) for(const s of sides) for(const k of sides) {
        const p=r/rows,q=(r+1)/rows,edge=.5+s*.5;
        face(name,[mid(q),spot(s,q),spot(s,p),mid(p)],[0,0,k],[[.5,1-q],[edge,1-q],[edge,1-p],[.5,1-p]]);
      }
    }
  }

  // Anchors hanging at the bow: a bone across the foot of each.
  for(const s of sides) {
    const x=s*3.71;
    block([x-.13,-.34,-3.17],[x+.1,-.09,-2.83],brass,brass,s>0?'x':'X');
    block([x-.055,-1,-3.055],[x+.055,-.34,-2.945],iron,iron,'Y');
    block([x-.08,-.57,-3.34],[x+.08,-.47,-2.66],cream);
    for(const k of sides) block([x+k*.28-.1,-.96,-3.075],[x+k*.28+.1,-.68,-2.925],cream);
    block([x-.3,-1.07,-3.065],[x+.3,-.94,-2.935],iron);
  }

  const map=new T.CanvasTexture(sheet);
  map.colorSpace=T.SRGBColorSpace;map.anisotropy=4;
  const g=new T.BufferGeometry();
  g.setAttribute('position',new T.Float32BufferAttribute(at,3));
  g.setAttribute('normal',new T.Float32BufferAttribute(normal,3));
  g.setAttribute('uv',new T.Float32BufferAttribute(uv,2));
  g.setIndex(index);
  const mesh=new T.Mesh(g,new T.MeshLambertMaterial({map}));
  mesh.userData.farShip=true;   // the game has a model of this (Tools/Blender/dog_ship_far.py): the island's bake keeps her place only
  ship.add(mesh);

  // Rates in whole multiples of .31: the bake loops the island's idle motion over 2 pi / .31 seconds.
  return {ship,update(dt,time,rocking){
    ship.rotation.z=rocking ? .014*Math.sin(time*.93) : 0;
    ship.position.y=rocking ? .038*Math.sin(time*1.24) : 0;
  }};
}
