// Shared by the standalone preview and the commander deck.
function buildHounds(T,scene){
const attachSmoke=smokeBombFactory(T);
const cube=new T.BoxGeometry(),palette=new Map(),v=(...a)=>new T.Vector3(...a);
function group(parent,x=0,y=0,z=0){
 const g=new T.Group();parent.add(g);g.position.set(x,y,z);return g;
}
function mat(color){
 if(!palette.has(color))palette.set(color,new T.MeshLambertMaterial({color}));
 return palette.get(color);
}
function piece(parent,geo,c,x,y,z,w,h,d){
 const m=new T.Mesh(geo,Array.isArray(c)?c:mat(c));
 m.scale.set(w,h,d);m.position.set(x,y,z);m.castShadow=true;parent.add(m);return m;
}
const box=(p,c,...args)=>piece(p,cube,c,...args);
function profile(coords){
 const shape=new T.Shape(coords.map(([x,y])=>new T.Vector2(x,y)));
 return new T.ExtrudeGeometry(shape,{depth:1,bevelEnabled:false}).translate(0,0,-.5);
}
const fang=profile([[-.5,0],[-.38,-.56],[0,-1],[.38,-.56],[.5,0]]);
const ear=profile([[-.5,0],[-.42,.62],[-.18,1],[.15,.98],[.49,.22],[.5,0]]);
const feather=profile([[-.25,0],[-.5,.62],[-.24,.88],[0,1],[.38,.8],[.5,.54],[.22,0]]);
const bone=0xfff3d6,ochre=0xf3af38,clay=0xc4522e,slate=0x456e6c,ink=0x221c24,teal=0x189da6;
function paint(w,h,bg,draw){
 const cv=document.createElement('canvas');cv.width=w;cv.height=h;
 const ctx=cv.getContext('2d');ctx.fillStyle=bg;ctx.fillRect(0,0,w,h);
 function poly(c,pts){ctx.fillStyle=c;ctx.beginPath();for(const [x,y] of pts)ctx.lineTo(x,y);ctx.closePath();ctx.fill()}
 draw(ctx,poly);
 const map=new T.CanvasTexture(cv);map.colorSpace=T.SRGBColorSpace;map.magFilter=T.NearestFilter;map.anisotropy=4;
 return new T.MeshLambertMaterial({map});
}
const collar=paint(256,64,'#406663',(c,poly)=>{
 c.fillStyle='#ffcf65';c.fillRect(0,4,256,5);c.fillRect(0,55,256,5);
 for(let x=0;x<256;x+=32){
  poly('#fff3d6',[[x+1,44],[x+16,15],[x+31,44]]);
  poly('#ce5729',[[x+9,44],[x+16,29],[x+23,44]]);
 }
});
function hound(kind){
 const broad=kind==='flint',patch=kind==='patch';
 const root=group(scene),rig=group(root),body=group(rig),feet=[];
 const smoke=attachSmoke(root,rig,1.42);
 const fur=patch?0xffe4ad:broad?0x474054:0xd96a2b, dark=patch?0x703e2d:broad?0x2c293a:0x83381d;
 const cream=patch?0xfff5db:broad?0xf3d1a0:0xffe3ae,spot=patch?0xae6338:broad?0xd3894d:0x9e421c;
 const W=patch?.45:broad?.53:.39,H=patch?.44:broad?.51:.405,L=patch?.88:broad?.92:.97,hip=patch?.52:broad?.49:.54;
 const headW=patch?.59:broad?.647:.54,headH=patch?.45:broad?.47:.42;
 const baseColor=patch?'#ffe4ad':broad?'#474054':'#d96a2b';
 const flank=paint(256,112,baseColor,(c,poly)=>{
  if(patch){
   poly('#ae6338',[[0,0],[103,0],[112,38],[89,71],[43,71],[0,51]]);
   poly('#703e2d',[[160,0],[209,0],[199,32],[160,25]]);
   return;
  }
  poly(broad?'#2c293a':'#9e421c',[[0,0],[256,0],[256,25],[200,51],[179,35],[95,58],[54,33],[0,46]]);
  poly(broad?'#f3d1a0':'#ffe3ae',[[0,102],[60,85],[127,95],[256,70],[256,112],[0,112]]);
 });
 const back=patch?paint(128,256,baseColor,(c,poly)=>{
  poly('#ae6338',[[0,149],[54,137],[128,195],[128,256],[0,256]]);
  poly('#703e2d',[[0,47],[40,56],[35,96],[0,96]]);
 }):mat(broad?dark:spot);
 const coat=[flank,flank,back,mat(cream),mat(fur),mat(fur)];
 box(body,coat,0,0,0,W,H,L);
 box(body,fur,0,.02,.31,W+.05,H+.06,.39);
 box(body,cream,0,-.045,.46,W*.79,H*.84,.156);
 const neck=group(body,0,.19,.377);neck.rotation.x=.26;
 box(neck,fur,0,.03,.016,W*.94,.36,.35);
 const band=[collar,collar,mat(slate),mat(slate),collar,collar];
 box(neck,band,0,.002,.01,W+.105,.15,.52);
 for(const s of [-1,1]){
  for(let j=0;j<2;j++)piece(neck,fang,bone,s*(W/2+.065),-.042,.15-.155*j,.082,.135-j*.018,.041).rotation.y=s*1.57;
  piece(neck,fang,bone,s*.135,-.05,.284,.083,.145,.041).rotation.z=s*.14;
 }
 box(neck,ochre,0,-.046,.302,.126,.126,.046).rotation.z=Math.PI/4;
 box(neck,teal,0,-.046,.334,.075,.075,.026).rotation.z=Math.PI/4;
 const plume=group(neck,W/2+.04,.038,-.135);
 for(let i=0;i<(broad?2:3);i++){
  const m=piece(plume,feather,(patch?[clay,teal,ochre]:[teal,ochre,bone])[i],.028*i,0,.043*i,.119,.43-i*.065,.026);
  m.rotation.order='YXZ';m.rotation.set(-1.22+i*.29,-.34,-.31-i*.21);
 }
 const head=group(neck,0,.253,.155);head.rotation.x=-.26;
 const front=paint(256,192,baseColor,(c,poly)=>{
  if(patch)poly('#ae6338',[[0,0],[81,0],[103,46],[92,105],[67,140],[0,144]]);
  const pale=patch?'#fff5db':broad?'#f3d1a0':'#ffe3ae';
  poly(pale,[[110,0],[150,0],[140,64],[160,112],[222,142],[256,139],[256,192],[0,192],[0,144],[40,144],[98,110],[117,67]]);
  for(const side of [-1,1]){
   c.save();c.translate(128,0);c.scale(side,1);
   poly(patch?'#542e26':broad?'#d3894d':'#803417',[[31,59],[77,38],[99,42],[94,54],[44,71]]);
   c.fillStyle='#251922';c.fillRect(46,74,32,40);
   c.fillStyle='#fffdf3';c.fillRect(50,76,12,12);
   c.fillStyle='#ffb443';c.fillRect(53,105,19,5);
   for(let i=0;i<2;i++)poly('#fff4d2',[[84+i*19,114],[100+i*19,108],[88+i*19,129],[74+i*19,133]]);
   c.restore();
  }
 });
 box(head,[mat(fur),mat(fur),mat(fur),mat(fur),front,mat(fur)],0,0,0,headW,headH,.462);
 const ears=[];
 for(const s of [-1,1]){
  const pivot=group(head,s*headW*.384,headH*.46,-.086);ears.push(pivot);
  if(broad||(patch&&s<0)){
   pivot.rotation.z=-s*.29;
   box(pivot,dark,s*.103,-.105,0,.168,.326,.283);
   box(pivot,spot,s*.077,.03,0,.145,.067,.29);
  }else{
   piece(pivot,ear,patch?spot:dark,0,-.028,0,.2,.306,.128);
   piece(pivot,ear,0xec9766,0,.006,.067,.114,.181,.012);
  }
 }
 const muzzle=broad?.378:.294;
 box(head,cream,0,-.093,.277,muzzle,.175,broad?.184:.233);
 box(head,ink,0,-.018,broad?.376:.403,muzzle*.52,.095,.095);
 const jaw=group(head,0,broad?-.146:-.158,.211);
 // Flint's shorter muzzle needs clearance behind the fangs through the bite.
 box(jaw,dark,0,-.024,broad?.057:.074,muzzle*.86,.065,broad?.136:.17);
 if(!broad)box(jaw,0xe87971,0,-.032,.16,.096,.043,.083).rotation.x=.24;
 else for(const s of [-1,1])piece(head,fang,bone,s*.133,-.136,.37,.057,.111,.042);
 const tail=group(body,0,.088,-L*.47);
 const length=broad?.22:.292;
 box(tail,dark,0,0,-length*.46,.128,.133,length);
 const tip=group(tail,0,0,-length*.9);tip.rotation.x=broad?.88:.44;
 box(tip,fur,0,0,-.098,.113,.115,.235);
 box(tip,cream,0,0,-.269,.117,.119,.114);
 // Two links per limb. The paws follow diagonal pairs, the hind hocks bend opposite the elbows.
 for(const side of [-1,1])for(const front of [false,true]){
  const x=side*W*.344,z=front?.327:-.334,w=broad?.158:.122;
  const upper=box(rig,fur,x,0,z,w+.032,1,w+.052);
  const lower=box(rig,front?spot:dark,x,0,z,w,1,w);
  const foot=box(rig,cream,x,.062,z,w+.027,.124,w+.096);
  feet.push({side,front,x,z,upper,lower,foot});
 }
 function link(m,a,b){
  const dir=b.clone().sub(a);m.position.lerpVectors(a,b,.5);
  m.scale.y=dir.length()+.035;m.quaternion.setFromUnitVectors(v(0,1,0),dir.normalize());
 }
 let elapsed=1,queued=false;
 function attack(){
  if(!smoke.shown||elapsed<.7)return;
  if(smoke.busy)queued=true;
  else elapsed=0;
 }
 function summon(show,animate){
  queued=false;elapsed=1;
  smoke.set(show,animate);
 }
 function update(t,run,dt){
  smoke.tick(dt);
  if(queued&&!smoke.busy){queued=false;attack()}
  elapsed+=dt;
  const phase=(start,end)=>{
   const x=Math.max(0,Math.min(1,(elapsed-start)/(end-start)));
   return x*x*(3-2*x);
  };
  const crouch=phase(0,.14)-phase(.14,.24);
  const jump=phase(.14,.29)-phase(.29,.43);
  const snap=phase(.25,.33)-phase(.35,.51);
  const land=phase(.36,.44)-phase(.44,.57);
  const recoil=phase(.45,.55)-phase(.55,.69);
  rig.position.z=-.12*crouch+.69*(phase(.14,.34)-phase(.45,.69));
  rig.position.y=.185*jump+.095*recoil;
  const gait=run?1-phase(0,.11)+phase(.57,.7):0;
  const a=t*(patch?11.6:broad?10.7:12.4),breathe=Math.sin(t*2.45);
  body.position.y=hip+(run?.033*Math.cos(2*a):.009*breathe);
  body.rotation.x=run?.04*Math.sin(a):.008*breathe;
  head.rotation.x=-.26+(run?.065+.06*Math.sin(a):.036*Math.cos(t*2));
  head.rotation.y=run?0:.15*Math.sin(t*1.14);
  head.rotation.z=run?0:(patch?.13:.047)*Math.sin(t*1.64);
  jaw.rotation.x=.14+.09*Math.sin(t*5);
  body.position.y-=.124*crouch+.088*land;
  body.rotation.x+=.16*crouch-.18*jump+.22*snap;
  head.rotation.x+=.24*snap+.18*jump;
  jaw.rotation.x+=.65*(phase(.13,.26)-phase(.285,.34))-.12*snap;
  if(broad)jaw.rotation.x=Math.max(0,jaw.rotation.x);
  head.rotation.y*=phase(.48,.7);
  ears.forEach((e,i)=>e.rotation.x=.072*Math.sin((run?a:t*3)+i));
  tail.rotation.x=(broad?.89:.52)+.12*Math.cos(t*4);
  tail.rotation.y=(broad?.29:.46)*Math.sin(t*5.7);
  for(const f of feet){
   const stride=a+((f.side>0)===f.front?0:Math.PI);
   const lift=gait*.137*Math.max(0,Math.sin(stride));
   const step=-gait*.197*Math.cos(stride);
   const base=v(f.x,.04,f.z).applyQuaternion(body.quaternion).add(body.position);
   const ankle=v(f.x,.092+lift,f.z+step+(f.front?.028:-.014));
   ankle.z+=jump*(f.front?.24:-.18);
   ankle.y+=.075*(jump+recoil);
   const mid=base.clone().lerp(ankle,.49);
   const bend=Math.sqrt(Math.max(.003,((hip+.03)/2)**2-base.distanceToSquared(ankle)/4));
   mid.z+=bend*(f.front?-.64:.8);
   link(f.upper,base,mid);link(f.lower,mid,ankle);
   f.foot.position.copy(ankle).add(v(0,-.03,.039));
  }
 }
 function exportDog(name,piece,out){
  const nodes=[body,head,jaw,tail,...ears,...feet.flatMap(f=>[f.upper,f.lower,f.foot])];
  const parts=nodes.map((node,i)=>{
   const model=i<6?name+['Body','Head','Jaw','Tail','EarL','EarR'][i]:'';
   if(model)piece(model,node,nodes);
   return {model,color:model?'':'#'+node.material.color.getHexString(),idle:[],run:[],bite:[]};
  });
  const fps=30,period=2*Math.PI/(patch?11.6:broad?10.7:12.4);
  function sample(key,duration,frames){
   if(key==='bite')attack();
   for(let j=0;j<=frames;j++){
    update(j*duration/frames,key==='run',j?duration/frames:0);
    root.updateMatrixWorld(true);
    nodes.forEach((node,i)=>{
     const p=v(),q=new T.Quaternion(),s=v();
     node.matrixWorld.decompose(p,q,s);
     parts[i][key].push(...p.toArray(),...q.toArray(),...s.toArray());
    });
   }
  }
  sample('idle',3,3*fps);
  sample('run',period,Math.round(period*fps));
  sample('bite',.7,21);
  out[name+'.json']=btoa(JSON.stringify({parts,period},(_,x)=>typeof x==='number'?+x.toFixed(6):x));
 }
 return {root,update,attack,summon,exportDog};
}
const dogs=['ember','flint','patch'].map(hound);
function bindActions(bite,toggle,resume){
 let shown=true;
 function reset(appear=false){
  shown=true;
  dogs.forEach(d=>{
   if(appear&&d.root.visible)d.summon(false,false);
   d.summon(true,appear&&d.root.visible);
  });
  labels();
 }
 function labels(){
  toggle.textContent=shown?'Thu về':'Gọi ra';
  bite.disabled=!shown;
 }
 toggle.onclick=()=>{
  resume();shown=!shown;
  dogs.forEach(d=>d.summon(shown,d.root.visible));
  labels();
 };
 bite.onclick=()=>{resume();dogs.forEach(d=>{if(d.root.visible)d.attack()})};
 reset();
 return reset;
}
return {dogs,group,box,bindActions};
}
