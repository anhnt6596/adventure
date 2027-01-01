// The royal cutter. Coordinates are battle tiles, with the quay in +Z.
function ShipTile(THREE, parent, {sail = 'royal', anchor = 'bone', ledge = -.0725} = {}) {
  const T = THREE;
  const oak='#ac5a30', beam='#653521', railWood='#834127', trim='#1856ae',
    paint='#143871', brass='#ffbd39', deck='#e2a65e', field='#eec284',
    keel='#733126', ink='#28212b', cream='#fff0ca', iron='#324669', red='#c7332e';
  const rigs = [[-2,-3,5],[2,-3,5],[-2.5,-7,6.25],[2.5,-7,6.25]];
  const high = .6, aft = 1.4, signs = [-1,1];
  const root = new T.Group();
  parent.add(root);
  function point(name,x,y,z) {
    const g = new T.Group(); g.name = name; g.position.set(x,y,z); root.add(g); return g;
  }
  const grid=[];
  const troops = Array.from({length:15},(_,i)=>point('Troop_'+Math.floor(i/5)+'_'+i%5,i%5-2,0,-1.5-Math.floor(i/5)));
  const admiral = point('Admiral',0,high,-5.95), helm = point('Helm',0,aft,-8.92);
  const lookout = point('Lookout',-3.02,.25,-1.52);
  signs.forEach((s,i)=>point('Guard'+i,s*3.025,.25,-1.5));

  // The padded atlas holds flat colours, crests, windows and hatch hardware.
  const sheet = document.createElement('canvas'), ctx = sheet.getContext('2d');
  sheet.width = sheet.height = 1024;
  const pictures = new Map();
  let col = 0, row = 0, height = 0;
  function patch(key,w,h,draw) {
    if (col+w+8>1024) { col=0; row+=height; height=0; }
    if (row+h+8>1024) throw Error('Atlas overflow');
    const x=col+4,y=row+4;
    ctx.save(); ctx.translate(x,y); ctx.beginPath(); ctx.rect(0,0,w,h); ctx.clip();
    draw(w,h); ctx.restore();
    for (const d of [-4,w]) ctx.drawImage(sheet,x+(d<0?0:w-1),y,1,h,x+d,y,4,h);
    for (const d of [-4,h]) ctx.drawImage(sheet,x-4,y+(d<0?0:h-1),w+8,1,x-4,y+d,w+8,4);
    pictures.set(key,[x,y,w,h]); col+=w+8; height=Math.max(height,h+8);
    return key;
  }
  function fill(c,x,y,w,h) { ctx.fillStyle=c; ctx.fillRect(x,y,w,h); }
  function poly(c,...points) {
    ctx.fillStyle=c; ctx.beginPath();
    points.forEach(([x,y],i)=>i?ctx.lineTo(x,y):ctx.moveTo(x,y)); ctx.closePath(); ctx.fill();
  }

  function emblem(x,y,scale,color) {
    ctx.save();ctx.translate(x,y);ctx.scale(scale,scale);
    // Stepped paw and the three turrets of the royal castle.
    fill(color,-23,2,46,18);fill(color,-14,-7,28,16);
    for(const s of signs){
      fill(color,s*27-6,-16,12,14);
      fill(color,s*9-6,-26,12,14);
    }
    fill(brass,-20,-40,40,6);
    for(const s of [-1,0,1])fill(brass,s*16-4,-50,8,12);
    ctx.restore();
  }
  patch('cloth',280,170,(w,h)=>{
    const blue=sail==='blue', base=blue?trim:cream, edge=blue?cream:paint;
    fill(base,0,0,w,h);
    for(const x of [0,264])fill(edge,x,0,16,h);
    fill(edge,0,145,w,25);fill(brass,0,145,w,5);
    for(const x of [15,260])fill(brass,x,0,5,h);
    emblem(140,94,1.48,edge);
  });
  patch('top',190,100,(w,h)=>{
    fill(sail==='blue'?cream:trim,0,0,w,h);
    fill(brass,0,89,w,11);
  });
  patch('badge',96,96,()=>{
    fill(paint,0,0,96,96);emblem(48,60,1,cream);
  });
  // Her front rail from outboard: the royal paw between two bones, in framed panels.
  patch('prow',520,42,(w,h)=>{
    fill(paint,0,0,w,h);fill(brass,0,h-4,w,4);
    const panel=(x,l)=>{fill(brass,x-l,5,2*l,h-14);fill(trim,x-l+2,7,2*l-4,h-18);};
    for(const s of signs){
      const x=w/2+s*145;
      panel(x,98);
      fill(cream,x-30,17,60,8);
      for(const k of signs){fill(cream,x+k*32-6,12,12,8);fill(cream,x+k*32-6,22,12,8);}
      for(const k of signs)fill(brass,x+k*78-3,18,6,6);
    }
    poly(brass,[w/2-34,0],[w/2+34,0],[w/2+34,h-12],[w/2+22,h],[w/2-22,h],[w/2-34,h-12]);
    poly(paint,[w/2-31,0],[w/2+31,0],[w/2+31,h-13],[w/2+21,h-3],[w/2-21,h-3],[w/2-31,h-13]);
    emblem(w/2,27,.5,cream);
  });
  patch('door',80,126,()=>{
    fill(oak,0,0,80,126);
    for(const x of [20,40,60]) fill('#894229',x,0,2,126);
    for(const y of [26,38,50])fill(beam,20,y,40,5);
    for(const y of [6,107])fill(beam,0,y,26,7);
  });
  patch('runner',96,36,(w,h)=>{
    fill(red,0,0,w,h);
    for(const x of [4,88])fill(brass,x,0,4,h);
  });
  // Tawny wood, a stepped blaze and two dark inset eyes. The muzzle
  // and folded ears are carved in relief beneath the end of the gunwale.
  patch('face',56,58,()=>{
    fill('#dc872e',0,0,56,58);
    fill('#f3ab45',0,0,56,32);
    fill(cream,24,0,8,34);fill(cream,20,25,16,18);
    for(const x of [9,39]){
      fill(ink,x,17,8,10);fill(cream,x+1,18,2,2);
      fill('#a55524',x-1,11,10,3);
    }
  });
  // The planks and all four lids share the same deck-space UVs.
  const walkway='#d69b5a';
  patch('strakes',448,576,()=>{
    const unit=64,tones=['#d59a59','#daa05e','#dfa563','#e2a867'];
    function board(x,z,w,h,color){
      const u=x*unit,v=z*unit;
      fill(color,u,v,w*unit,h*unit);
      if(x)fill('#76381042',u,v,1,h*unit);
      if(z)fill('#76381042',u,v,w*unit,1);
    }
    // Transverse quarterdeck boards, with staggered butt joints.
    board(0,0,3,1,'#c88950');board(3,0,4,1,'#ce9055');
    board(0,1,4,1,'#d29456');board(4,1,3,1,'#ca8d50');
    for(let i=0;i<7;i++){
      const edge=i===0||i===6;
      const split=edge?5:4;
      board(i,2,1,split-2,tones[(i+1)%3]);
      board(i,split,1,edge?3:2,tones[(i+2)%3]);
    }
    // Each row spans five tiles across the ship: [length, timber shade].
    const formation=[
      [[2,1],[3,2]],
      [[1,2],[3,0],[1,1]],
      [[3,1],[2,3]]
    ];
    formation.forEach((planks,row)=>{
      let column=1;
      for(const [length,shade] of planks){
        board(column,row+6,length,1,tones[shade]);
        column+=length;
      }
    });
    fill('#76381042',384,384,1,128);
    // Each lookout uses the same local bevel, mirrored at the centreline.
    for(const x of [0,384]){
      fill('#ebb978',x,512,64,64);
      ctx.beginPath();ctx.moveTo(x+4,576);ctx.lineTo(x+4,541);
      ctx.lineTo(x+16,529);ctx.lineTo(x+54,529);
      ctx.strokeStyle='#c78647';ctx.lineWidth=2;ctx.stroke();
    }
    for(const [x,z] of rigs){
      const u=(x+3.5)*64,v=(z+10)*64;
      ctx.strokeStyle='#96592585';ctx.lineWidth=1;ctx.strokeRect(u-28,v-28,56,56);
      for(const s of signs)for(const k of signs)fill(brass,u+s*24-2,v+k*15-3,4,6);
    }
  });
  patch('gangway',416,160,(w,h)=>{
    fill('#d99752',0,0,w,h/2);
    fill('#d49655',0,h/2,w,h/2);
    fill('#aa6938',0,h/2,w,1);
    for(const x of [5,w-13])fill('#986033',x,0,8,h);
  });
  const map=new T.CanvasTexture(sheet);map.colorSpace=T.SRGBColorSpace;map.anisotropy=4;
  const material=new T.MeshLambertMaterial({map,side:T.DoubleSide});
  // Keep the thin rails out of received shadows without splitting the hull.
  const prepare=material.onBeforeCompile;
  material.onBeforeCompile=function(shader,renderer) {
    prepare.call(this,shader,renderer);
    const varying='varying float vDeckShadow;\n';
    shader.vertexShader='attribute float deckShadow;\n'+varying+shader.vertexShader
      .replace('#include <begin_vertex>','#include <begin_vertex>\nvDeckShadow=deckShadow;');
    shader.fragmentShader=varying+shader.fragmentShader.replace('#include <lights_fragment_begin>',
      T.ShaderChunk.lights_fragment_begin.replaceAll('receiveShadow','(receiveShadow && vDeckShadow > 0.5)'));
  };
  // What lies flat on her, under her or close against her casts no shadow: it would hardly show. The game's model has it from here.
  const shadowless=/^(Hatch|Door|Wheel|Rudder|Plank|Anchor|Chain)/;
  // Emit the exterior of each assembly. Clip contact rectangles before triangulation.
  function part(name,parent=root,x=0,y=0,z=0,takes=false) {
    const boxes=[], positions=[],uv=[],indices=[],shadows=[];
    let receive=takes;
    const mesh=new T.Mesh(new T.BufferGeometry(),material);
    mesh.name=name;mesh.position.set(x,y,z);mesh.castShadow=!shadowless.test(name);mesh.receiveShadow=takes;parent.add(mesh);
    const vertices=new Map();
    function face(c,points,coords=[[0,1],[1,1],[1,0],[0,0]]) {
      if(!pictures.has(c)) patch(c,4,4,()=>fill(c,0,0,4,4));
      const [u,v,w,h]=pictures.get(c);
      // A solid swatch has one UV. Weld only matching flat normals in
      // this mesh, at the same precision as the uploaded position buffer.
      const solid=c[0]==='#';
      const axis=points[0].findIndex((v,d)=>points.every(p=>p[d]===v));
      let normal=0;
      if(axis>=0){
        const a=(axis+1)%3,b=(axis+2)%3;
        const area=points.reduce((sum,p,i)=>{
          const q=points[(i+1)%points.length];
          return sum+p[a]*q[b]-p[b]*q[a];
        },0);
        normal=(axis+1)*Math.sign(area);
      }
      const ids=points.map((p,i)=>{
        const U=(u+w*(solid ? .5:coords[i][0]))/1024,V=1-(v+h*(solid ? .5:coords[i][1]))/1024;
        const key=normal&&[...p.map(Math.fround),U,V,normal,receive].join(',');
        if(key&&vertices.has(key))return vertices.get(key);
        const id=positions.length/3;
        positions.push(...p);uv.push(U,V);shadows.push(receive?1:0);
        if(key)vertices.set(key,id);
        return id;
      });
      for(let i=2;i<ids.length;i++)indices.push(ids[0],ids[i-1],ids[i]);
    }
    function box(a,b,c,skip='',top=c) {
      const lo=a.map((q,i)=>Math.min(q,b[i])),hi=a.map((q,i)=>Math.max(q,b[i]));
      boxes.push({lo,hi,c,skip,top,receive});
    }
    function finish() {
      for(const block of boxes) for(let d=0;d<3;d++) for(const s of signs) {
        const {lo,hi,c,skip,top}=block, key='xXyYzZ'[2*d+(s>0)];
        if(skip.includes(key))continue;
        receive=block.receive;
        const a=d===0?2:0,b=d===1?2:1,k=s<0?lo[d]:hi[d];
        let spans=[[lo[a],lo[b],hi[a],hi[b]]];
        for(const other of boxes) {
          if(other===block)continue;
          const {lo:l,hi:r}=other;
          if((s>0?l[d]>k+1e-7||r[d]<=k+1e-7:r[d]<k-1e-7||l[d]>=k-1e-7)||
            l[a]>=hi[a]||r[a]<=lo[a]||l[b]>=hi[b]||r[b]<=lo[b])continue;
          const next=[];
          for(const [i,j,m,n] of spans) {
            const L=Math.max(l[a],i),R=Math.min(r[a],m),B=Math.max(l[b],j),U=Math.min(r[b],n);
            if(L>=R||B>=U){next.push([i,j,m,n]);continue;}
            if(L>i)next.push([i,j,L,n]);if(R<m)next.push([R,j,m,n]);
            if(B>j)next.push([L,j,R,B]);if(U<n)next.push([L,U,R,n]);
          }
          spans=next;
        }
        for(const [i,j,m,n] of spans) {
          if(m-i<1e-6||n-j<1e-6)continue;
          const corners=[[i,j],[m,j],[m,n],[i,n]];
          if((d===2?1:-1)!==s)corners.reverse();
          face(key==='Y'?top:c,corners.map(([u,v])=>{const p=[];p[d]=k;p[a]=u;p[b]=v;return p;}),
            corners.map(([u,v])=>[(u-lo[a])/(hi[a]-lo[a]),(hi[b]-v)/(hi[b]-lo[b])]));
        }
      }
      const geo=mesh.geometry;
      geo.setAttribute('position',new T.Float32BufferAttribute(positions,3));
      geo.setAttribute('deckShadow',new T.Float32BufferAttribute(shadows,1));
      geo.setAttribute('uv',new T.Float32BufferAttribute(uv,2));geo.setIndex(indices);geo.computeVertexNormals();
      return mesh;
    }
    return {mesh,box,face,finish,receive:value=>receive=value};
  }
  const hull=part('Hull',root,0,0,0,true), {box,face}=hull;
  const hatches=rigs.map(([x,z],i)=>part('Hatch'+i,root,x,0,z,true));
  // Perimeter stations form a clipped bow, a long waist and a tucked transom.
  const stations=[[-1,3.25],[-1.5,3.5],[-2,3.5],[-3,3.5],[-4,3.5],[-5,3.5],
    [-6,3.5],[-7,3.5],[-8,3.5],[-9,3.5],[-9.5,3.5],[-10,3]];
  const stairs={start:-7.5,run:1.75,count:6};
  const {start,run,count}=stairs,innerRail=3.34,outerRail=3.5;
  const keepStep=-5.25;   // the keep's steps start one step inside it, clear of the troops' squares
  const pitch=run/count, rise=aft/(count+1), end=start-run;
  const baseZ=start+pitch, atRail=z=>.4+(baseZ-z)*rise/pitch;
  const atSill=z=>atRail(z)-.36;
  function tile(x,j,y,color,l=x-.5,r=x+.5,a=-j-1,b=-j,out=hull) {
    const cuts=y===0?rigs.filter(([u,v])=>u+.45>l&&u-.45<r&&v+.45>a&&v-.45<b):[];
    const edges=(lo,hi,d)=>[lo,...cuts.flatMap(p=>[p[d]-.45,p[d]+.45])
      .filter(k=>k>lo&&k<hi),hi];
    const X=edges(l,r,0),Z=edges(a,b,1);
    for(let i=1;i<X.length;i++)for(let k=1;k<Z.length;k++) {
      const L=X[i-1],R=X[i],A=Z[k-1],B=Z[k];
      const id=cuts.length?rigs.findIndex(([u,v])=>Math.abs((L+R)/2-u)<.45&&Math.abs((A+B)/2-v)<.45):-1;
      const [ox,oz]=id<0?[0,0]:rigs[id], target=id<0?out:hatches[id];
      let p=[[L,A],[L,B],[R,B],[R,A]];
      if(Math.abs(x)===3&&j===9){
        const gap=([u,v])=>(13+v)-Math.abs(u);
        const clipped=[];
        p.forEach((q,m)=>{
          const next=p[(m+1)%4],d=gap(q),e=gap(next);
          if(d>=0)clipped.push(q);
          if(d*e<0)clipped.push(q.map((n,h)=>n+(next[h]-n)*d/(d-e)));
        });
        p=clipped;
      }
      if(p.length<3)continue;
      const skin=color;
      target.face(skin,p.map(([u,v])=>[u-ox,y,v-oz]),
        p.map(([u,v])=>{
          if(skin==='strakes')return [(u+3.5)/7,(v+10)/9];
          if(id>=0)return [.5+(u-ox)/.9,.5+(v-oz)/.9];
          return [(u-l)/(r-l),(v-a)/(b-a)];
        }));
      p.forEach(([u,v],m)=>{
        const [U,V]=p[(m+1)%p.length];
        const rim=Math.abs(u)===3.5&&u===U||v===V&&(v===-10||v===-1)
            ||u!==U&&v!==V||y>0&&(u===U&&Math.abs(u)===(y===high?1.5:y===aft?2.625:2.5)
            ||y===high&&u===U&&Math.abs(u)===1.25
            ||v===V&&([-2,-5,-7,-8].includes(v)||v===-9.25&&Math.abs(u+U)>5.25));
        if(!rim)return;
        target.face(y===0&&Math.abs(u)===outerRail&&u===U?paint:oak,[[u-ox,y,v-oz],[U-ox,y,V-oz],[U-ox,y-.01,V-oz],[u-ox,y-.01,v-oz]]);
      });
    }
  }
  // The blue cheek runs uninterrupted to the cap. Stop the boards at
  // the inside of the rail, with a clipped step on the approach side.
  const bowPath=[[2.625,-1,2.625,-1.18],[stations[0][1],stations[0][0],3.14,-1.18],
    ...stations.slice(1,3).map(([z,x])=>[x,z,3.34,z])];
  function lookoutDeck(s){
    const [a,b,c,d]=bowPath.map(([,,x,z])=>[x,z]);
    const front=[2.5,-1],heel=[2.5,-1.58],corner=[2.72,-1.8],end=[d[0],corner[1]],back=[2.5,-2];
    const top=(h,p,color)=>{
      if(s<0)p.reverse();
      face(color,p.map(([x,z])=>[s*x,h,z]),
        p.map(([x,z])=>color==='strakes'?[(x-2.5+(s>0?6:0))/7,(z+10)/9]:[.5,.5]));
    };
    const wall=(p,q,y,h,color)=>{
      const at=([x,z],v)=>[s*x,v,z];
      face(color,[at(p,y),at(q,y),at(q,h),at(p,h)]);
    };
    const cut=[heel[0],heel[1]-.2],toe=[corner[0],back[1]];
    top(.25,[front,[a[0],-1],a,[front[0],a[1]]],'strakes');
    top(.25,[[front[0],a[1]],b,c,end,corner,heel],'strakes');
    top(.125,[heel,corner,toe,cut],deck);
    top(.125,[corner,end,d,toe],deck);
    top(0,[cut,toe,back],walkway);
    wall(front,[a[0],-1],-.01,.25,paint);
    for(const [p,q,y] of [[front,heel,0],[heel,corner,.125],[corner,end,.125]]){
      wall(p,q,y,.2,paint);
      wall(p,q,.2,.25,oak);
    }
    for(const [p,q] of [[heel,cut],[cut,toe],[toe,d]]){
      wall(p,q,0,.085,railWood);
      wall(p,q,.085,.125,oak);
    }
    wall(end,d,.125,.25,railWood);
  }
  for(let x=-3;x<=3;x++)for(let j=1;j<=9;j++){
    const z=-j-.5,e=Math.sign(x),n=Math.abs(x);
    const level=j>=8?aft:j===1&&n===3 ? .25:j>=5&&j<=6&&n<=1?high:0;
    for(const s of signs)grid.push(x-.5,level,z+s*.5,x+.5,level,z+s*.5,
      x+s*.5,level,z-.5,x+s*.5,level,z+.5);
    const tone='strakes';
    if(n===3&&j===1) {
      lookoutDeck(e);
    } else if(n===3&&j>=7) {
      if(j===7) {
        tile(x,j,0,tone,Math.min(e*2.5,e*2.625),Math.max(e*2.5,e*2.625),-8,-7.5);
        tile(x,j,0,tone,Math.min(e*2.5,e*innerRail),Math.max(e*2.5,e*innerRail),start,baseZ);
        tile(x,j,0,tone,x-.5,x+.5,baseZ,-7);
      }
      if(j===9) {
        tile(x,j,aft,tone,x-.5,x+.5,-10,-9.25);
        tile(x,j,aft,tone,Math.min(e*2.5,e*2.625),Math.max(e*2.5,e*2.625),-9.25,-9);
      }
    } else if(j>=8)tile(x,j,aft,tone,x-.5-(j===8&&x===-2 ? .125:0),x+.5+(j===8&&x===2 ? .125:0));
    else if(j===4&&n<=1) {
      if(n)tile(x,j,0,tone,Math.min(e*1.25,e*1.5),Math.max(e*1.25,e*1.5));
      tile(x,j,0,n?tone:'runner',n?Math.min(e*.5,e*1.25):-.5,n?Math.max(e*.5,e*1.25):.5,keepStep+1,-4);
    } else if(j===5&&n<=1) {
      tile(x,j,high,x===0?'runner':deck,x-.5,x+.5,-6,keepStep);
      if(n)tile(x,j,high,deck,Math.min(e*1.25,e*1.5),Math.max(e*1.25,e*1.5),keepStep,-5);
    } else if(j===6&&n<=1)tile(x,j,high,x===0?'runner':deck);
    else tile(x,j,0,tone);
  }
  const wellFloor=-.05;
  const lids=hatches.map((p,i)=>{
    const [x,z]=rigs[i];
    // Join the deck opening to its floor, including the four inner walls.
    const rim=[[-.45,-.45],[-.45,.45],[.45,.45],[.45,-.45]];
    const at=([u,v],h)=>[x+u,h,z+v];
    face(beam,rim.map(q=>at(q,wellFloor)));
    rim.forEach((a,k)=>{
      const b=rim[(k+1)%4];
      face(beam,[at(a,0),at(b,0),at(b,wellFloor),at(a,wellFloor)]);
    });
    return p.finish();
  });
  // A continuous sheer rail over a blue wale and a hard chine. The lower
  // strakes turn inward progressively, ending flush at the stern.
  const profile=[[-.01,0,oak],[-.095,.07,brass],[-.19,.07,paint],[-.21,0,trim],
    [-.5,-.04,paint],[-.58,-.04,brass],[-.65,-.06,oak],[-.75,-.125,keel],[-1.5,-.5,keel]];
  for(const s of signs) {
    for(let i=1;i<stations.length;i++){
      const [z,w]=stations[i-1],[v,u]=stations[i];
      const at=(k,b,h,d)=>[s*(b+d*Math.min(1,k+10)),h,h===-1.5?Math.min(-2,k):k];
      for(let k=1;k<profile.length;k++){
        const [a,da]=profile[k-1],[b,db,c]=profile[k];
        if(i===1&&b>=-.55)face(c,[[s*3.25,a,-1],[s*(3.25+da),a,-1],[s*(3.25+db),b,-1],[s*3.25,b,-1]]);
        face(c,[at(z,w,a,da),at(v,u,a,da),at(v,u,b,db),at(z,w,b,db)]);
      }
    }
    // The shield cheeks leave an actual recess for the folded ramp.
    box([s*2.625,-.55,-1.12],[s*3.25,-.01,-1],paint,'yxXYz');
    box([s*2.625,-.35,-3.06],[s*2.64,-.01,-1],beam,'yYzZ'+(s>0?'X':'x'));
    // Built into the bow post, centred between the ramp cheek and
    // the outer chine. The cap and cheek share a continuous top edge.
    const x=s*2.9375;
    const post=(half,b,t,back,front,c,skip='')=>
      box([x-half,b,back],[x+half,t,front],c,skip);
    post(.3125,-.55,.305,-1,-.915,paint,'z');
    post(.3125,.17,.305,-.915,-.765,paint,'zy');
    post(.3125,.305,.4,-1,-.745,brass,'z');
    post(.238,-.34,.17,-.915,-.74,oak,'zZy');
    const panel=(l,r,a,b)=>{
      const p=[[l,a],[r,a],[r,b],[l,b]];
      face('face',p.map(([u,v])=>[x+u,v,-.74]),p.map(([u,v])=>[.5+u/.476,(.17-v)/.51]));
    };
    panel(-.238,.238,-.08,.17);panel(-.238,.238,-.34,-.296);
    panel(-.238,-.138,-.296,-.08);panel(.138,.238,-.296,-.08);
    // Fold the two pendant ears back towards the hull at their tips.
    for(const k of signs){
      const at=(a,h,z)=>[x+k*a,h,z];
      const outline=[[.238,.17],[.3125,.17],[.3125,-.15],[.27,-.232],[.238,-.232]];
      const front=outline.map(([a,h])=>at(a,h,h<0?-.81:-.72));
      const back=outline.map(([a,h])=>at(a,h,-.915));
      face(railWood,front,front.map(()=>[.5,.5]));
      for(const i of [0,1,2,3]){
        const j=i+1;
        face(i===0?oak:beam,[back[i],back[j],front[j],front[i]]);
      }
    }
    // A short snout and cut lower corners flow into the rubbing beam.
    post(.138,-.296,-.08,-.74,-.619,cream,'z');
    post(.065,-.157,-.08,-.619,-.578,ink,'z');
    const chin=[[-.915,-.34],[-.74,-.34],[-.84,-.435],[-.915,-.435]];
    extrude(hull,oak,chin,x-.238,x+.238,true,[0,3]);
  }
  box([-3.25,-.75,-1.12],[3.25,-.55,-.94],beam,'yz');
  box([-2.625,-.55,-1.12],[2.625,-.35,-1],oak,'yzxX');
  box([-2.625,-.36,-3.07],[2.625,-.35,-1.12],ink,'yxXzZ');
  box([-2.625,-.35,-3.07],[2.625,wellFloor,-3.06],ink,'yxXzY');
  box([-2.625,-.015,-1.12],[2.625,-.01,-1],oak,'YzxX');
  face(keel,[[-3.125,-.75,-1],[3.125,-.75,-1],[3,-1.5,-2],[-3,-1.5,-2]]);
  function extrude(p,c,outline,back,front,side=false,skip=-1,closed=true) {
    const end=d=>outline.map(([a,b])=>side?[d,b,a]:[a,b,d]);
    const A=end(back),B=end(front);
    if(closed)p.face(c,A,A.map(()=>[.5,.5]));p.face(c,B,B.map(()=>[.5,.5]));
    A.forEach((v,i)=>{if(i===skip||Array.isArray(skip)&&skip.includes(i))return;const j=(i+1)%A.length;p.face(c,[v,A[j],B[j],B[i]]);});
  }
  // Stern gallery, open vents, central coat of arms and cut corners.
  for(const s of signs) {
    box([s*.34,-1.5,-10],[s*3,-.95,-9.5],keel,'yYZ'+(s>0?'X':'x'));
    for(const [a,b,c] of [[-.01,.1,brass],[.1,.34,railWood],[.34,1.12,paint],[1.12,1.28,trim],[1.28,1.39,brass]]) {
      face(c,[[s*3,a,-10],[s*3.5,a,-9.5],[s*3.5,b,-9.5],[s*3,b,-10]]);
      face(c,[[s*3.5,a,-9.5],[s*3.5,a,-9.25],[s*3.5,b,-9.25],[s*3.5,b,-9.5]]);
    }
  }
  box([-.34,-1.5,-9.5],[.34,-.95,-9.45],keel,'xXyYZ');
  for(const [a,b,c] of [[-.95,-.67,oak],[-.67,-.56,brass],[-.56,-.1,paint],[-.1,.1,brass],[.1,.34,railWood],[1.12,1.28,trim],[1.28,1.39,brass]])
    box([-3,a,-10],[3,b,-9.875],c,'yxXYZ');
  for(const s of signs) {
    // Deep shadow pockets beneath the eaves, one per side of the shield.
    function vent(z,dir,width,left,right){
      const panel=(l,r,b,t,c,depth=0)=>box([s*l,b,z-dir*.16],[s*r,t,z-dir*depth],c,'yY'+(dir>0?'z':'Z')+(r===width?(s>0?'X':'x'):''));
      panel(.5,width,.34,.59,oak);
      panel(.5,left,.59,.99,oak);
      panel(right,width,.59,.99,oak);
      panel(left,right,.59,.99,ink,.14);
      panel(.5,width,.99,1.12,oak);
      for(const y of [.59,.99])face(beam,[[s*left,y,z],[s*right,y,z],[s*right,y,z-dir*.14],[s*left,y,z-dir*.14]]);
      box([s*(left-.075),.985,z],[s*(right+.075),1.12,z+dir*.13],railWood,dir>0?'z':'Z');
    }
    vent(-10,-1,3,1.18,2.19);
    vent(-8,1,2.625,1.16,1.98);
    box([s*.5,-.01,-8.16],[s*2.625,.34,-8],railWood,'yxXYz');
    box([s*.5,1.12,-8.16],[s*2.625,1.39,-8],paint,'yxXYz');
    // Knees carry the projecting corners of the stern.
    const knee=[[-10,.08],[-10,1.28],[-10.24,1.28],[-10.24,.64]];
    extrude(hull,beam,knee,s*2.5,s*2.75,true,[0,1]);
    box([s*2.42,1.28,-10.28],[s*2.83,1.39,-10],brass,'Z');
  }
  box([-.5,.34,-10],[.5,1.12,-9.875],paint,'xXyYZ');
  extrude(hull,brass,[[-.55,1.25],[.55,1.25],[.55,.28],[0,-.02],[-.55,.28]],-10,-10.16,false,-1,false);
  box([-.46,.29,-10.19],[.46,1.16,-10.16],'badge','Z');
  box([-.5,1.26,-8.125],[.5,1.39,-7.95],beam,'Y');
  for(const s of signs)box([s*.4,-.01,-8.125],[s*.5,1.26,-7.95],beam,'yY');
  box([-.5,-.01,-9],[.5,0,-8],beam,'yxXzZ');
  box([-.5,0,-9],[.5,1.26,-8.99],ink,'xXyYz');
  const doorPart=part('Door',root,-.4,0,-8.03,true);
  doorPart.box([0,0,-.06],[.8,1.26,0],'door','yY');
  doorPart.box([.62,.52,0],[.71,.61,.065],brass);
  const door=doorPart.finish();
  function flight(l,r,z,h,run,count,runner=false) {
    const tread=run/count;
    for(let i=0;i<count;i++) {
      const a=z+i*tread,b=a+tread,y=h*(count-i)/(count+1);
      const step=(u,v,c,top)=>box([u,-.01,a],[v,y,b],c,runner?'yz':'yz'+(v>0?'X':'x'),top);
      if(runner){
        step(l,-.5,railWood,deck);step(-.5,.5,'runner','runner');step(.5,r,railWood,deck);
      } else step(l,r,railWood,i%2?deck:field);
    }
    const riser=(u,v,c)=>box([u,-.01,z-.125],[v,h-(runner?0:.01),z],c,'yxXzY');
    if(runner){riser(l,-.5,railWood);riser(-.5,.5,'runner');riser(.5,r,railWood);}
    else riser(l,r,paint);
  }
  flight(-1.25,1.25,keepStep,high,1,4,true);
  for(const s of signs) {
    flight(2.625*s,innerRail*s,end,aft,run,count);
    box([s*2.5,-.01,-9.25],[s*2.625,1.39,-8],paint,'yzZY'+(s>0?'x':'X'));
    box([s*2.5,-.01,-9.375],[s*2.625,1.39,-9.25],paint,'yxXzY');
    for(const [a,b,c] of [[-.01,.105,beam],[.105,.46,paint],[.46,.59,brass]]) {
      box([s*1.25,a,keepStep],[s*1.5,b,-5],c,'yYz');
      box([s*1.375,a,-7],[s*1.5,b,keepStep],c,'yY'+(s>0?'x':'X'));
    }
  }
  box([-1.375,-.01,-7],[1.375,.59,-6.875],paint,'yYxXZ');
  hull.receive(false);
  // Connected rails with a broad cap only at a change in direction.
  function rail(y,path) {
    path.forEach(([x,z],i)=>{
      const corner=!i||i===path.length-1||path[i-1][0]!==path[i+1][0]&&path[i-1][1]!==path[i+1][1];
      const t=corner ? .073:.046,base=y;
      box([x-t,base,z-t],[x+t,y+.32,z+t],corner?beam:paint,'yY');
      box([x-t,y+.32,z-t],[x+t,y+.4,z+t],brass,'y');
      if(!i)return;
      const [u,v]=path[i-1],dx=x-u,dz=z-v;
      const prev=i===1||path[i-2][0]!==x&&path[i-2][1]!==z ? .073:.046;
      {
        const bar=(a,b,d,c)=>box([u+Math.sign(dx)*prev-(dx?0:d),y+a,v+Math.sign(dz)*prev-(dz?0:d)],
          [x-Math.sign(dx)*t+(dx?0:d),y+b,z-Math.sign(dz)*t+(dz?0:d)],c);
        bar(.32,.4,.045,brass);
        if(z<-2||v<-2)bar(.055,.13,.045,paint);
      }
    });
  }
  // Profile rings meet at each station. Run the same cap through the bow
  // cheeks, low gunwale, handrail and gallery without offset end posts.
  function gunwale(s,path,bow=false) {
    // Outer and inner corners are paired explicitly for mitred joints.
    const ring=([x,z,u,v,base,top],i)=>{
      const flush=bow||z>=end;
      const outer=flush?0:.08,inner=flush?1:.92;
      const p=(h,k)=>[s*(x+(u-x)*k),h,z+(v-z)*k];
      return [p(bow?(i===0 ? .25 : -.01):base,outer),p(top-.095,outer),p(top-.095,0),p(top,0),
              p(top,1),p(top-.095,1),p(top-.095,inner),p(base,inner)];
    };
    const rings=path.map(ring);
    for(let i=1;i<rings.length;i++){
      const a=rings[i-1],b=rings[i];
      const stair=path[i][1]===end&&path[i-1][1]===baseZ;
      const colors=[stair?beam:paint,brass,brass,brass,brass,brass,stair?beam:railWood,beam];
      for(let k=0;k<(stair?8:7);k++){
        const flushA=path[i-1][1]>=end,flushB=path[i][1]>=end;
        if(flushA&&flushB&&(k===1||k===5))continue;
        if(bow&&i===1&&k===0)continue;
        const n=(k+1)%8;
        if(flushA&&!flushB&&(k===1||k===5)){
          face(colors[k],[a[k],b[n],b[k]]);
        }else face(colors[k],[a[k],a[n],b[n],b[k]]);
      }
    }
    function cap(a){
      face(brass,[a[2],a[3],a[4],a[5]]);
      face(beam,[a[0],a[1],a[6],a[7]]);
    }
    if(bow)cap(rings[0]);
  }
  for(const s of signs){
    const side=(z,h,base=0)=>[outerRail,z,innerRail,z,base,h];
    const low=side(baseZ,.4),upper=side(end,atRail(end),aft);
    gunwale(s,bowPath.map(p=>[...p,.25,.4]),true);
    gunwale(s,[[...bowPath[3],0,.4],side(-2.25,.4),side(-2.625,.24),
      side(-6.5,.24),side(-6.875,.4),low]);
    gunwale(s,[side(baseZ,.4,.24),side(end,atRail(end),atRail(end)-.16)]);
    gunwale(s,[upper,side(-9.5,1.8,aft),[3,-10,2.93,-9.81,aft,1.8],
      [2.5,-10,2.5,-9.81,aft,1.8],[2.25,-10,2.25,-9.81,aft,1.67],
      [.75,-10,.75,-9.81,aft,1.67],[.5,-10,.5,-9.81,aft,1.8],[0,-10,0,-9.81,aft,1.8]]);
    // One side beam from the lower rail to the landing. The inner
    // face is cut to the stair profile, leaving no wood behind the wall.
    const inner=s*innerRail,outer=s*outerRail;
    const band=(z,h)=>[[inner,h,z],[outer,h,z]];
    // Continue the gallery bands under a single painted stair cheek.
    const toe=-7.58,heel=-7.91;
    function cheek(color,p){
      face(color,p.map(([z,h])=>[outer,h,z]));
    }
    cheek(brass,[[end,-.01],[toe,-.01],[toe,.1],[end,.1]]);
    cheek(railWood,[[end,.1],[toe,.1],[heel,.34],[end,.34]]);
    cheek(paint,[[end,.34],[heel,.34],[heel,atSill(heel)],[end,atSill(end)]]);
    cheek(paint,[[heel,.34],[toe,.1],[toe,atSill(toe)],[heel,atSill(heel)]]);
    cheek(paint,[[toe,-.01],[baseZ,-.01],[baseZ,atSill(baseZ)],[toe,atSill(toe)]]);
    // One bone in low relief, with paired lobes at each end.
    // Share the face of the stair cheek as its back.
    const bonePoint=(u,v,depth)=>[s*(outerRail+depth),.72-.4*u+.9165*v,-8.7+.9165*u+.4*v];
    const rimBone=(a,b)=>face(cream,[bonePoint(...a,0),bonePoint(...b,0),
      bonePoint(...b,.075),bonePoint(...a,.075)]);
    face(cream,[[-.27,-.075],[.27,-.075],[.27,.075],[-.27,.075]].map(q=>bonePoint(...q,.075)));
    for(const k of signs){
      rimBone([-.27,k*.075],[.27,k*.075]);
      for(const l of signs){
        const lobe=[[.27,0],[.27,.075],[.305,.155],[.395,.17],[.46,.115],[.46,.05],[.42,0]]
          .map(([u,v])=>[u*k,v*l]);
        face(cream,lobe.map(q=>bonePoint(...q,.075)));
        for(let i=1;i<lobe.length-1;i++)rimBone(lobe[i],lobe[i+1]);
      }
    }
    face(trim,[...band(baseZ,atSill(baseZ)),...band(end,atSill(end)).reverse()]);
    for(let k=0;k<=count;k++){
      const a=baseZ-k*pitch,b=baseZ-(k+1)*pitch;
      face(paint,[[inner,k*rise,a],[inner,k*rise,b],
        [inner,atSill(b),b],[inner,atSill(a),a]]);
    }
    for(const z of [baseZ,end])
      face(paint,[...band(z,atSill(z)),...band(z,atRail(z)-.16).reverse()]);
    for(const k of [0,2,4,6]){
      const z=baseZ-(k+.5)*pitch;
      const a=z-.048,b=z+.048;
      extrude(hull,beam,[[a,atSill(a)],[b,atSill(b)],
        [b,atRail(b)-.16],[a,atRail(a)-.16]],s*(innerRail+.025),s*(outerRail-.025),true,[0,2]);
    }
  }
  rail(aft,[[-2.54,-9.2],...[-2.54,-1.5,-.5,.5,1.5,2.54].map(x=>[x,-8.08]),[2.54,-9.2]]);
  rail(high,[[-1.42,-5.08],[-1.42,-6],...[-1.42,-.5,.5,1.42].map(x=>[x,-6.92]),[1.42,-6],[1.42,-5.08]]);
  box([-.2,aft,-8.44],[.2,1.48,-8.14],beam,'y');
  box([-.09,1.48,-8.38],[.09,2.14,-8.2],beam,'y');
  box([-.04,2.01,-8.4],[.04,2.09,-8.38],iron,'z');
  const wheelPart=part('Wheel',root,0,2.05,-8.47);
  // Extrude a continuous octagonal rim and spokes ending at its flats.
  for(let i=0;i<8;i++) {
    const theta=i*Math.PI/4, c=Math.cos(theta),s=Math.sin(theta);
    const local=([a,b,d])=>[a*c-b*s,b*c+a*s,d];
    function spoke(a,b,t,d,color,fan=false) {
      const quad=k=>[[a,-(fan?a*t:t),k],[b,-(fan?b*t:t),k],[b,fan?b*t:t,k],[a,fan?a*t:t,k]].map(local);
      const front=quad(d),back=quad(-d);
      wheelPart.face(color,front);wheelPart.face(color,back.slice().reverse());
      for(const j of fan?[1,3]:a===.08?[0,2]:[0,1,2]){
        const k=(j+1)%4;
        wheelPart.face(color,[front[j],front[k],back[k],back[j]]);
      }
    }
    spoke(.275,.36,Math.tan(Math.PI/8),.05,oak,true);
    spoke(.08,.275,.022,.022,beam);spoke(.36,.5,.034,.034,brass);
  }
  // The hub is octagonal so the diagonal spokes meet its flats too.
  for(let i=0;i<8;i++){
    const at=(j,d)=>[.08/Math.cos(Math.PI/8)*Math.cos(j),.08/Math.cos(Math.PI/8)*Math.sin(j),d];
    const a=(i-.5)*Math.PI/4,b=a+Math.PI/4;
    wheelPart.face(brass,[at(a,-.07),at(b,-.07),at(b,.07),at(a,.07)]);
    for(const s of signs)wheelPart.face(brass,[[0,0,s*.07],at(a,s*.07),at(b,s*.07)]);
  }
  const wheel=wheelPart.finish();
  // A centre pivot keeps both corners inside the half-tile recess at full lock.
  const blade=part('Rudder',root,0,0,-9.75);
  blade.box([-.06,-2,-.24],[.06,-.95,.24],beam,'yY');
  const rudder=blade.finish();
  const ramp=part('Plank',root,0,0,0,true);
  // Its head is a flap: at sea it stands across the bow as her front rail, its underside the blue outboard face and its
  // end the cap; once the plank is out it drops onto the quay. It turns about the middle of its own thickness, on a round
  // joint let into the wood, as flush standing as lying.
  const hinge=.41, long=.98-hinge, half=(-.02-ledge)/2;
  const head=part('PlankHead',ramp.mesh,0,-.02-half,hinge,true);
  const boards=(p,y,z,w,from,l=-2.6,r=2.6)=>p.face('gangway',[[l,y,z],[r,y,z],[r,y,w],[l,y,w]],
    [[l,z],[r,z],[r,w],[l,w]].map(([x,k])=>[(x+2.6)/5.2,(k+from+1)/1.98]));
  boards(ramp,-.02,hinge-half,-1,0);
  ramp.box([-2.6,-.26,-1],[2.6,-.02,hinge-half],beam,'Y');
  // Her underside runs on beneath the bar and a little past it, short of the quay's ledge, its outer edge bevelled.
  const lip=hinge+half+.07, under=-.024-2*half;
  extrude(ramp,beam,[[hinge-half,under],[lip,under],[lip,-.225],[lip-.035,-.26],[hinge-half,-.26]],-2.6,2.6,true,-1,true);
  const reach=2.4875;   // the bar stops halfway across the red lines painted down the plank's sides, where the squares end
  boards(head,half,long-.07,half,hinge);
  head.box([-2.6,-half,half],[2.6,half,long-.07],paint,'Yyz');
  head.face('prow',[[-2.6,-half,half],[2.6,-half,half],[2.6,-half,long-.07],[-2.6,-half,long-.07]]);
  head.face(oak,[[-2.6,-half,half],[-2.6,half,half],[2.6,half,half],[2.6,-half,half]]);
  head.box([-2.6,-half,long-.07],[2.6,half,long],brass);
  const hingeDark='#653c2a', hingePale='#7c4e36', cuts=[[-reach,oak],[-1.87,hingeDark],[-1.77,hingePale],[-1.63,hingeDark],[-1.53,oak],[1.53,hingeDark],[1.63,hingePale],[1.77,hingeDark],[1.87,oak],[reach]];
  for(let i=1;i<cuts.length;i++){
    const [x,color]=cuts[i-1],r=half-(color===oak ? .004:0),k=r*Math.tan(Math.PI/8);
    const ring=[[k,r],[r,k],[r,-k],[k,-r],[-k,-r],[-r,-k],[-r,k],[-k,r]], at=u=>ring.map(([z,y])=>[u,y,z]);
    ring.forEach((q,n)=>{const m=(n+1)%8,A=at(x),B=at(cuts[i][0]);head.face(color,[A[n],A[m],B[m],B[n]]);});
    if(i===1)head.face(oak,at(x));else if(i===cuts.length-1)head.face(oak,at(cuts[i][0]));
  }
  const plank=ramp.finish(), flap=head.finish();
  const anchors=signs.map((s,i)=>{
    // Two small scuppers break the long wale at tile centres.
    for(const z of [-4.5,-6.5]){
      const surround=[[-.17,0],[-.1,.11],[.1,.11],[.17,0],[.1,-.11],[-.1,-.11]];
      const port=(k,c,u,v)=>extrude(hull,c,surround.map(([a,b])=>[z+a*k,b*k-.35]),s*u,s*v,true,-1,false);
      port(1,brass,3.49,3.565);
      port(.68,ink,3.565,3.575);
    }
    const x=s*3.71;
    for(const k of signs)box([s*3.56,-.34,-3+k*.085],[s*3.8,-.09,-3+k*.17],brass);
    box([s*3.56,-.16,-3.085],[s*3.8,-.09,-2.915],brass);
    box([s*3.55,-.34,-3.085],[s*3.62,-.16,-2.915],ink);
    const chain=part('Chain'+i,root,x,-.16,-3);
    // The chain feeds through the hawse. Only the paid-out links are drawn.
    const links=16;
    for(let j=0;j<links;j++) {
      const y=-j*.1;
      chain.box([-.025,y-.1,-.025],[.025,y-.04,.025],iron,'yY');
      chain.box([-.043,y-.04,-.04],[.043,y,.04],j%4?iron:brass,'yY');
    }
    const a=part('Anchor'+i,root,x,0,-3);
    a.box([-.055,-.95,-.054],[.055,-.36,.054],iron,'y');
    a.box([-.065,-1.07,-.09],[.065,-.95,.09],iron);
    for(const k of signs) {
      a.box([-.04,-.56,k*.054],[.04,-.48,k*.26],brass);
      if(anchor==='bone') {
        for(const y of [-.56,-.48])a.box([-.06,y-.04,k*.26],[.06,y+.04,k*.35],cream);
      }
      const fluke=anchor==='bone'?cream:iron;
      extrude(a,iron,[[.09,-1.07],[.33,-.94],[.29,-.84],[.09,-.95]].map(([u,v])=>[u*k,v]),-.065,.065,true,3);
      extrude(a,fluke,[[.2,-.81],[.38,-.68],[.4,-.93],[.31,-.96]].map(([u,v])=>[u*k,v]),-.075,.075,true);
    }
    const cable=chain.finish(), hook=a.finish();
    return {hook,cable,linkIndices:cable.geometry.index.count/links};
  });
  hull.finish();
  const masts=rigs.map(([x,z,h],i)=>{
    const name='Mast'+i, p=part(name,root,x,0,z),scale=h/6.25;
    const section=(r,a,b,c)=>p.box([-r,a,-r],[r,b,r],c,'y');
    section(.36,-.046,.065,paint);section(.31,.065,.13,brass);
    section(.185,.13,.34,beam);section(.2,.34,.42,brass);
    section(.103,.42,h*.59,railWood);section(.13,h*.59,h*.59+.12,brass);
    section(.079,h*.59+.12,h-.18,beam);section(.115,h-.18,h,brass);
    const hinge=.24;
    for(const at of [.66,.93]){
      p.box([-.085,h*at-.08,.079],[.085,h*at+.08,.109],beam,'zZ');
      p.box([-hinge,h*at-.07,.109],[hinge,h*at+.07,.251],railWood);
    }
    const mast=p.finish(), shaft=mast.geometry.attributes.position;
    const raised=shaft.array.slice();
    // The entire rig translates as one. Only vertices which have passed
    // under the deck enter the stowage pocket, above the sliding gangway.
    function stow(localY,origin,drop){
      const y=localY+origin-drop;
      if(y>=-.015||!drop)return localY;
      const packed=Math.max(-.061,-.015+(y+.015)*.22);
      return packed-origin+drop;
    }
    let lastDrop=-1;
    function lower(sink){
      const drop=(h+.24)*sink;
      if(drop!==lastDrop){
        mast.position.y=-drop;
        for(let k=0;k<shaft.count;k++)shaft.setY(k,stow(raised[k*3+1],0,drop));
        shaft.needsUpdate=true;
        mast.geometry.computeBoundingSphere();
        lastDrop=drop;
      }
      return drop;
    }
    const tiers=[[.66,1.4,1.7],[.93,.95,1]].map(([at,w,d],j)=>{
      w*=scale;d*=scale;
      const spar=part(name+'_Yard'+j,mast,0,h*at,.18);

      for(const s of signs){
        spar.box([s*(hinge+.06),-.07,-.065],[s*w,.07,.065],beam,'xX');
        spar.box([s*hinge,-.078,-.098],[s*(hinge+.06),.078,.074],brass);
        spar.box([s*w,-.087,-.082],[s*(w+.11),.087,.082],brass);
        // The two lifts fold together with the yard.
        const rise=j?h*(1-at)-.08:.42;
        const line=[[.02,rise-.04],[.02,rise],[w-.1,.07],[w-.22,.07]];
        extrude(spar,oak,line.map(([u,v])=>[u*s,v]),-.024,.002,false,2);
      }
      // Both halves rotate about the clevis, keeping the length of the yard.
      // A moving strip of cloth wraps round the rising foot. The printed crest
      // disappears into the roll at its real size, even when scrubbing backwards.
      const cloth=part(name+'_Sail'+j,mast,0,h*at,.18);
      const yard=spar.finish().geometry,rest=yard.attributes.position.array.slice();
      const samples=[],rows=10,freeRows=5;
      for(const side of signs)for(let r=0;r<rows;r++){
        const corners=[[0,r+1],[1,r+1],[1,r],[0,r]];
        samples.push(...corners.map(([u,k])=>[side,u,k]));
        cloth.face(j?'top':'cloth',corners.map(([u,k])=>[side*u*w,-d*k/rows,0]));
      }
      const fabric=cloth.finish().geometry;
      const [tx,ty,tw,th]=pictures.get(j?'top':'cloth');
      let previous=-1;
      function articulate(roll,fold,drop){
        if(previous===roll+fold+drop)return;
        previous=roll+fold+drop;
        const angle=fold*Math.PI/2,cos=Math.cos(angle),sin=Math.sin(angle);
        const vertex=(attr,i,s,x,y,z)=>{
          const localY=y*cos-(x-hinge)*sin;
          attr.setXYZ(i,s*(hinge+(x-hinge)*cos+y*sin),stow(localY,h*at,drop),z);
        };
        const pole=yard.attributes.position;
        for(let i=0;i<pole.count;i++){
          const x=rest[i*3],y=rest[i*3+1],z=rest[i*3+2];
          // Lifts stow against the spar before its hinge rotates.
          const lift=y>.088;
          vertex(pole,i,Math.sign(x),lift?Math.abs(x)+roll*(hinge+.09):Math.abs(x),
            lift?y+(.055-y)*roll:y,z);
        }
        const {position,uv}=fabric.attributes;
        const remaining=1-roll,rad=.062*roll;
        samples.forEach(([s,u,k],i)=>{
          const fraction=Math.min(1,k/freeRows),arc=Math.max(0,(k-freeRows)/(rows-freeRows));
          const v=remaining*fraction;
          const tucked=Math.max(0,roll-.9)*10;
          const x=u*w*(1+(j ? -.28 : .065)*v)+(1-u)*hinge*tucked;
          const theta=arc*5.6;
          const height=d*(j ? .68+.32*u : 1-.12*u);
          const y=-.07-height*v-rad*(.85+Math.sin(theta));
          const z=(Math.sin(Math.PI*v)*d*.2+.045*v)*Math.min(1,remaining*3)+rad*(1-Math.cos(theta));
          vertex(position,i,s,x,y,z);
          const seam=(s*u+1)/2,clothV=Math.min(1,v+theta*rad/height);
          uv.setXY(i,(tx+tw*seam)/1024,1-(ty+th*clothV)/1024);
        });
        for(const g of [yard,fabric]){
          g.attributes.position.needsUpdate=true;
          g.computeVertexNormals();
          g.computeBoundingSphere();
        }
        uv.needsUpdate=true;
      }
      return articulate;
    });
    return {mast,tiers,lower};
  });
  // Her plank: how far it is drawn in, and how upright its head stands across the bow, each 1 at sea and 0 landed.
  function bow(kept,stands){
    plank.position.set(0,-.05*T.MathUtils.clamp(kept*5-1,0,1),-(1+hinge-half-.005)*kept);
    flap.rotation.x=-Math.PI/2*stands;
  }
  // It runs out gathering speed and is stopped dead at its end; a beat, its head tips over, falls faster and faster, strikes, and hops
  // twice, lower each time.
  const hop=(t,time,high)=>t<=0||t>=time?0:4*high*t/time*(1-t/time);
  function lowerBow(t){
    const k=T.MathUtils.clamp((t-3.2)/.5,0,1),f=T.MathUtils.clamp((t-3.95)/.4,0,1),since=t-4.35;
    bow(1-k*k,1-f*f+hop(since,.22,.1)+hop(since-.22,.13,.03));
  }
  // leaving: t runs back as she puts to sea; the plank is then drawn in flat and its head folds up last.
  function update(t,moored=false,rigTime=t,leaving=false) {
    const ease=(a,d,time=t)=>{const k=T.MathUtils.clamp((time-a)/d,0,1);return k*k*(3-2*k);};
    root.position.z=moored?0:-16*(1-ease(0,3));
    if(moored)bow(1,1);else if(leaving)bow(1-ease(3.6,1),1-ease(3,.5));else lowerBow(t);
    door.rotation.y=1.57*(ease(3.55,.32)-ease(4.4,.32));
    wheel.rotation.z=rudder.rotation.y=Math.sin(t*1.6)*.5*(1-ease(2,1));
    const roll=ease(2,.7,rigTime),fold=ease(2.7,.4,rigTime),sink=ease(3.1,.8,rigTime);
    masts.forEach(({mast,tiers,lower},i)=>{
      const drop=lower(sink);
      mast.visible=sink<1;
      for(const articulate of tiers)articulate(roll,fold,drop);
      const open=1-ease(3.9,.23,rigTime);
      lids[i].position.set(rigs[i][0]-Math.sign(rigs[i][0])*.91*open,-.022*Math.min(1,open*10),rigs[i][1]);
    });
    for(const {hook,cable,linkIndices} of anchors){
      const drop=moored?0:1.4*ease(3,.7);
      hook.position.y=-drop;
      const length=.2+drop, links=Math.min(16,Math.ceil(length*10));
      cable.geometry.setDrawRange(0,links*linkIndices);cable.scale.y=length/(links*.1);
    }
  }
  function stats(visible=true) {
    let triangles=0,calls=0;
    root[visible?'traverseVisible':'traverse'](o=>{
      if(o.material===material){triangles+=Math.min(o.geometry.drawRange.count,o.geometry.index.count)/3;calls++;}
    });
    return {triangles,calls,materials:1};
  }
  return {root,update,lowerBow,stats,grid,troops,admiral,helm,lookout,material,pictures};
}
