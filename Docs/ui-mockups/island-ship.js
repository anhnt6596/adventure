// Moored flagship for the island only. Same hold-width units as DogShipModel:
// bow toward -Z, deck at .02, sea at -.2; the caller sets the scale and mirrors Z.
function LobbyDogShip(T,parent) {
  const ship=new T.Group();
  parent.add(ship);
  const {Wood:wood,WoodDark:oak,Plank:plank,Gold:gold,SideDark:navy,Side:blue,Cream:cream,Iron:iron}=FleetPaint;
  const coal=0x192333, css=c=>'#'+new T.Color(c).getHexString();
  const solid=new T.BoxGeometry(),v=new T.Vector3();
  const batches=new Map();
  // Merge in ship space. Only floors, hull, walls and roofs receive shadows.
  function block(x,y,z,w,h,d,c,large=false,top=true,yaw=0){
    const cY=Math.cos(yaw*Math.PI/180),sY=Math.sin(yaw*Math.PI/180);
    if(!batches.has(large)) batches.set(large,{points:[],colors:[],indices:[]});
    const {points,colors,indices}=batches.get(large),rgb=new T.Color(c);
    for(let i=0;i<24;i+=4){
      if(i===12 || (!top && i===8)) continue;
      const n=points.length/3;
      for(let j=0;j<4;j++){
        v.fromBufferAttribute(solid.attributes.position,i+j);
        points.push(x+w*v.x*cY+d*v.z*sY,y+h*(v.y+.5),z+d*v.z*cY-w*v.x*sY);
        colors.push(rgb.r,rgb.g,rgb.b);
      }
      indices.push(n,n+2,n+1,n+2,n+3,n+1);
    }
  }
  // Follow the battle ship's beam and stations, retaining a flat approach for the ramp.
  const stations=[[-1.2,-1.14,1.42],[-1.14,-1.04,1.63],[-1.04,-.91,1.8],
    [-.91,-.72,1.9],[-.72,.86,2],[.86,1.03,1.91],[1.03,1.16,1.78],
    [1.16,1.25,1.59],[1.25,1.3,1.28]];
  for(const [start,end,w] of stations){
    const z=(start+end)/2,d=end-start;
    block(0,-.52,z,w-.28,.29,d,oak,true,false);
    block(0,-.23,z,w-.08,.158,d,wood,true,false);
    block(0,-.072,z,w,.03,d,gold,true,false);
    block(0,-.042,z,w,.062,d,plank,true,false);
    floor(0,.02,z,w,d);
  }
  // One deck atlas for planks, the three closed chair hatches and the stern deck.
  const canvas=document.createElement('canvas');
  canvas.width=canvas.height=256;
  const ctx=canvas.getContext('2d');
  ctx.fillStyle=css(plank);ctx.fillRect(0,0,256,256);
  for(let j=0;j<15;j++){
    ctx.fillStyle=css(j%2?plank:FleetPaint.PlankLight);ctx.fillRect(0,j*18,256,17);
    ctx.fillStyle=css(wood);ctx.fillRect(0,j*18+17,256,1);
  }
  ctx.fillStyle=css(gold);ctx.fillRect(0,0,120,90);
  ctx.fillStyle=css(FleetPaint.Red);ctx.fillRect(5,5,110,80);
  for(const [x,z] of [[60,23],[28,64],[92,64]]){
    ctx.lineWidth=3;ctx.strokeStyle=css(gold);ctx.strokeRect(x-14,z-11,28,22);
    ctx.fillStyle='#f3a94a';ctx.fillRect(x-1,z-11,2,22);
  }
  function floor(x,y,z,w,d,carpet=false){
    if(!batches.has('deck')) batches.set('deck',{points:[],colors:[],indices:[],uv:[]});
    const b=batches.get('deck'),i=b.points.length/3;
    for(const k of [-1,1]) for(const s of [-1,1]){
      const u=x+s*w/2,v=z-k*d/2;
      b.points.push(u,y,v);
      b.colors.push(1,1,1);
      if(carpet) b.uv.push((60+59*s)/256,1-(45-44*k)/256);
      // Longitudinal seams at 0.2 hold-width intervals, continuous across stations.
      else b.uv.push(.75+v*.17,(130.5-u*90)/256);
    }
    b.indices.push(i,i+1,i+2,i+2,i+1,i+3);
  }
  const deckTexture=new T.CanvasTexture(canvas);
  deckTexture.colorSpace=T.SRGBColorSpace;

  function stairs(x,z,length,w,h,count){
    for(let i=0;i<count;i++) block(x,.02,z+length*(i+.5)/count,w,h*(i+1)/count,
      length/count-.001,i%2?cream:plank,true);
  }
  function rail(x,y,z,width,depth){
    block(x,y+.065,z,width,.026,depth,gold);
    const wide=width>depth;
    for(const k of [-1,0,1]) block(x+(wide?k*(width/2-.018):0),y,z+(wide?0:k*(depth/2-.018)),
      .024,.065,.024,navy);
  }
  // An open rail from one ramp post around the stern to the other post.
  // Each station shares the exact section of its neighbours, including corners.
  function gunwale(){
    const side=[[.635,-1.19,.148],[.709,-1.14,.148],[.811,-1.04,.148],
      [.893,-.91,.148],[.944,-.72,.148],[.99,-.5,.148],[.99,.62,.148],
      [.944,.94,.435],[.878,1.095,.435],[.776,1.21,.435],[.62,1.287,.435]];
    const outline=side.concat(side.map(([x,z,h])=>[-x,z,h]).reverse());
    const section=outline.map(([x,z,h],i)=>{
      const normal=([u,v],[a,b])=>new T.Vector2(v-b,a-u).normalize();
      const prev=normal(outline[(i+outline.length-1)%outline.length],outline[i]);
      const next=normal(outline[i],outline[(i+1)%outline.length]);
      const inset=prev.clone().add(next).multiplyScalar(.059/(1+prev.dot(next)));
      return [x,z,x+inset.x,z+inset.y,h];
    });
    const b=batches.get(false);
    function face(a,p,c,d,color){
      const i=b.points.length/3,rgb=new T.Color(color);
      for(const vertex of [a,p,c,d]){
        b.points.push(...vertex);b.colors.push(rgb.r,rgb.g,rgb.b);
      }
      b.indices.push(i,i+1,i+2,i+2,i+1,i+3);
    }
    function point(s,inner,layer){
      return [s[inner],layer===0?.02:s[4]-(layer===1?.039:0),s[inner+1]];
    }
    section.forEach((s,i)=>{
      if(i===section.length-1) return; // keep the ramp clear
      const t=section[i+1];
      for(const j of [0,1]){
        const color=j?gold:navy;
        face(point(s,0,j),point(s,0,j+1),point(t,0,j),point(t,0,j+1),color);
        face(point(s,2,j),point(t,2,j),point(s,2,j+1),point(t,2,j+1),color);
      }
      face(point(s,0,2),point(s,2,2),point(t,0,2),point(t,2,2),gold);
    });
  }
  // Compact bow stations sit fully inside the rail.
  function drum(x,y,z,r,h,c){
    const b=batches.get(false);
    for(let i=0;i<8;i++){
      const a=(i+.5)*Math.PI/4,t=a+Math.PI/4,j=b.points.length/3;
      for(const angle of [a,t]) for(const dy of [0,h]){
        b.points.push(x+r*Math.cos(angle),y+dy,z+r*Math.sin(angle));
        b.colors.push(...new T.Color(c).toArray());
      }
      b.indices.push(j,j+1,j+2,j+2,j+1,j+3);
      b.points.push(x,y+h,z);b.colors.push(...new T.Color(c).toArray());
      b.indices.push(j+4,j+3,j+1);
    }
  }
  for(const k of [-1,1]){
    for(const z of [-.46,.01,.48]){
      block(k*.976,-.198,z,.09,.11,.17,coal);
      block(k*1.025,-.172,z,.09,.063,.095,iron);
    }
    const x=k*.694;
    drum(x,.02,-.836,.098,.14,navy);
    drum(x,.16,-.836,.12,.023,gold);
    drum(x,.183,-.836,.122,.021,blue);
    drum(x,.204,-.836,.098,.011,plank);
    block(x,.204,-.927,.115,.051,.033,navy);
    block(x,.255,-.927,.126,.014,.04,gold);
    for(const a of [-1,1]){
      block(x+.094*a,.204,-.847,.031,.051,.111,navy);
      block(x+.094*a,.255,-.847,.04,.014,.116,gold);
    }
    block(k*.606,.02,-1.157,.09,.137,.093,oak);
    block(k*.606,.157,-1.157,.104,.038,.104,gold);
  }
  block(0,.02,-1.156,1.12,.009,.089,wood,true);
  gunwale();

  // Walled keep at midships. Its court opens forward to the landing lane.
  block(0,.02,.125,.9,.3,.65,wood,true);
  block(0,.02,-.208,.344,.255,.023,coal,true);
  block(0,.275,-.221,.41,.031,.035,gold);
  for(const k of [-1,1]){
    block(k*.19,.02,-.222,.036,.255,.034,gold);

    block(k*.424,.02,-.355,.05,.071,.3,oak,true);
    block(k*.424,.091,-.355,.056,.022,.3,gold);
    block(k*.347,.02,-.48,.087,.076,.052,wood);
    block(k*.283,.02,-.5,.067,.16,.068,oak);
    block(k*.283,.18,-.5,.086,.026,.084,gold);
  }
  fleetCabin((x,y,z,w,h,d,c,a)=>block(x,y-h/2,z,w,h,d,FleetPaint[c],false,true,a),true);
  block(0,.32,.125,.96,.035,.704,blue,true);
  block(0,.355,.125,.988,.024,.731,gold,true,false);
  floor(0,.379,.125,.988,.731,true);
  rail(0,.379,-.22,.953,.025);
  rail(0,.379,.47,.953,.025);
  rail(-.472,.379,.125,.024,.654);
  rail(.472,.379,-.007,.024,.39);
  stairs(.541,-.354,.653,.154,.35,6);

  // A visible run of bare deck separates the keep's back wall (+.45)
  // from the raised quarterdeck (+.78). The wheel stands on the open roof.
  block(0,.02,1.005,1.35,.269,.45,wood,true);
  block(0,.289,1.001,1.396,.031,.463,plank,true,false);
  block(0,.112,1.292,.98,.135,.026,navy);
  for(let j=-2;j<=2;j++) block(j*.18,.134,1.31,.1,.09,.018,FleetPaint.Glass);
  block(0,.091,1.295,.99,.021,.03,gold);
  floor(0,.32,1.001,1.396,.463);
  block(0,.02,.77,.162,.235,.028,oak);
  for(const k of [-1,1]){
    stairs(k*.769,.62,.32,.174,.3,5);
    block(k*.754,.02,1.037,.153,.3,.194,plank,true);
    block(k*.536,.32,1.178,.036,.19,.044,oak);
    block(k*.536,.51,1.178,.078,.092,.076,cream);
    for(const x of [.216,.436]) block(k*x,.12,.774,.135,.105,.026,cream);
  }
  rail(0,.32,.794,1.276,.027);
  block(0,.32,.974,.045,.193,.049,oak);
  block(0,.459,.94,.214,.038,.031,gold);
  block(0,.398,.911,.062,.158,.054,gold);
  block(-.218,.32,1.171,.037,.517,.037,oak);
  block(-.056,.595,1.171,.294,.205,.018,blue);

  // The eight sails share a single paw texture. It shows on their fronts, toward the bow; the backs are plain cloth:
  // every corner there reads one spot of bare sheet.
  const map=fleetSail(T);
  const cloth=new T.MeshLambertMaterial({map}),bare=[20/128,1-20/80];
  const sails=[];
  // Two sail levels on each of four side masts; a paired yard shares one pivot.
  for(const [z,top] of [[-.58,1.1],[.5,1.25]]){
    for(const k of [-1,1]){
      const x=k*.74;
      block(x,.02,z,.04,top,.04,oak);
      block(x,.02+top,z,.063,.04,.063,gold);
      block(x+.136,top-.04,z,.249,.055,.014,blue);
    }
    for(const [level,w,drop] of [[.66,.56,.34],[.93,.38,.2]]){
      const y=.02+top*level;
      const geo=new T.BufferGeometry(),positions=[],uv=[],indices=[];
      for(const k of [-1,1]){
        const x=k*.74;
        block(x,y-.014,z,w+.067,.028,.026,oak);
        for(const front of [true,false]){
          const j=positions.length/3;
          for(const t of [0,1]) for(const s of [-1,1]){
            positions.push(x+s*w/2,-drop*t,0);
            uv.push(...front ? [(1+s)/2,1-t] : bare);
          }
          indices.push(...(front ? [0,1,2,2,1,3] : [0,2,1,2,3,1]).map(i=>j+i));
        }
      }
      geo.setAttribute('position',new T.Float32BufferAttribute(positions,3));
      geo.setAttribute('uv',new T.Float32BufferAttribute(uv,2));
      geo.setIndex(indices);geo.computeVertexNormals();
      const sail=new T.Mesh(geo,cloth);
      sail.position.set(0,y-.009,z-.034);
      sail.castShadow=true;
      ship.add(sail);sails.push(sail);
    }
  }

  for(const [large,b] of batches){
    const g=new T.BufferGeometry();
    g.setAttribute('position',new T.Float32BufferAttribute(b.points,3));
    g.setAttribute('color',new T.Float32BufferAttribute(b.colors,3));
    g.setIndex(b.indices);
    g.computeVertexNormals();
    if(b.uv) g.setAttribute('uv',new T.Float32BufferAttribute(b.uv,2));
    const m=new T.Mesh(g,new T.MeshLambertMaterial({vertexColors:true,map:b.uv?deckTexture:null,shadowSide:T.DoubleSide}));
    m.castShadow=true;
    m.receiveShadow=!!large;
    ship.add(m);
  }
  // Rates in whole multiples of .31: the bake loops the island's idle motion over 2 pi / .31 seconds.
  return {ship,sails,update(dt,time,rocking){
    ship.rotation.z=rocking ? .014*Math.sin(time*.93) : 0;
    ship.position.y=rocking ? .038*Math.sin(time*1.24) : 0;
    for(let i=0;i<sails.length;i++) sails[i].rotation.x=.11+.057*Math.sin(time*1.55+i);
  }};
}
