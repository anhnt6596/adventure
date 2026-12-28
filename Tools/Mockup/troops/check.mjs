// What must not be in a troop, looked for in what build.mjs recorded (it runs this itself, on every troop):
// - near: faces of two solids lying in nearly one plane and overlapping: they flicker, or show each other's edges as stripes.
//   Overlaps buried inside another box are left out. Two of one colour count too, unless their planes are the same to within
//   what the recording can tell (Same).
// - flat: a box adding next to nothing to the outline of the one it lies on (a patch, a stripe, a band): to be painted.
//   A part that moves against it is let be, and so are those in flat.json, each with its reason.
// - size: no line in ModelScales.asset.
// - colour: colours that do not go together (palette.mjs, which says how it measures them).
// The recording mirrors z: "z-" is a figure's front.
// node Tools/Mockup/troops/check.mjs HagglerDog ...
import {readFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {colourFaults} from './palette.mjs';
const Near=.003,Least=.00004,Same=.0009,Flat=.014;   // how close two planes may lie, the overlap worth telling, one plane, and how far out is flat, in units
const mul=(a,b)=>[a[3]*b[0]+a[0]*b[3]+a[1]*b[2]-a[2]*b[1],a[3]*b[1]-a[0]*b[2]+a[1]*b[3]+a[2]*b[0],a[3]*b[2]+a[0]*b[1]-a[1]*b[0]+a[2]*b[3],a[3]*b[3]-a[0]*b[0]-a[1]*b[1]-a[2]*b[2]];
const turn=(q,v)=>mul(mul(q,[...v,0]),[-q[0],-q[1],-q[2],q[3]]).slice(0,3);
const dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2],add=(a,b,k=1)=>a.map((x,i)=>x+b[i]*k);
// The part of a convex polygon inside another, both flat.
function clip(p,by){
 for(let i=0;i<by.length&&p.length;i++){
  const a=by[i],b=by[(i+1)%by.length],side=v=>(b[0]-a[0])*(v[1]-a[1])-(b[1]-a[1])*(v[0]-a[0]),out=[];
  p.forEach((v,j)=>{const w=p[(j+1)%p.length],s=side(v),t=side(w);if(s>=0)out.push(v);if(s>=0!==t>=0)out.push([v[0]+(w[0]-v[0])*s/(s-t),v[1]+(w[1]-v[1])*s/(s-t)])});
  p=out;
 }
 return p;
}
const area=p=>p.reduce((s,v,i)=>{const w=p[(i+1)%p.length];return s+v[0]*w[1]-v[1]*w[0]},0)/2;
const here=new URL('./',import.meta.url),recorded=new URL('../../../Docs/ui-mockups/troops/',here);
const allowed=JSON.parse(readFileSync(new URL('flat.json',here),'utf8'));
const sized=new Set([...readFileSync(new URL('../../../Assets/_Project/Resources/Models/ModelScales.asset',here),'utf8').matchAll(/model: (\S+)/g)].map(m=>m[1]));
const hex=n=>n.k==='atlas'?'painted':'#'+n.c.toString(16).padStart(6,'0');
const solid=n=>n.k==='cube'||n.k==='octagon'||n.k==='atlas';

export const load=(id,from=recorded)=>{let t;new Function('TROOP',readFileSync(new URL(id+'.js',from),'utf8'))(x=>t=x);return t};

// A part's value at frame f, from its clip's events: frame, value, frame, value... (as troops.html reads them).
const noted=(list,f,usual)=>{let v=usual;if(list)for(let j=0;j<list.length&&list[j]<=f;j+=2)v=list[j+1];return v};

// Every part's place, turn and size in the world, at a dozen moments of each clip; a part not shown then is left out (hid).
function* moments(t){
 const bin=new Int16Array(Uint8Array.from(Buffer.from(t.data,'base64')).buffer);
 for(const c of t.clips)for(let f=0;f<c.n;f+=Math.max(1,Math.floor(c.n/12))){
  const at=[];
  t.nodes.forEach((n,i)=>{
   const m=c.m[i],get=(j,w,u)=>{const o=m[j]+Math.min(f,m[j+1]-1)*w;return [...bin.subarray(o,o+w)].map(v=>v/u)};
   let p=get(0,3,t.unit),q=get(2,4,32767),s=get(4,3,t.unit);const l=Math.hypot(...q);q=q.map(v=>v/l);
   if(n.p>=0){const o=at[n.p];p=add(o.p,turn(o.q,p.map((v,k)=>v*o.s[k])));q=mul(o.q,q);s=s.map((v,k)=>v*o.s[k])}
   at.push({p,q,s,hid:!noted(c.v?.[i],f,1)});
  });
  yield {clip:c.name,at};
 }
}
const back=(o,w)=>turn([-o.q[0],-o.q[1],-o.q[2],o.q[3]],add(w,o.p,-1));
const buried=(t,at,w,...but)=>t.nodes.some((n,i)=>(n.k==='cube'||n.k==='atlas')&&!at[i].hid&&!but.includes(i)&&back(at[i],w).every((x,k)=>Math.abs(x)<at[i].s[k]/2));

function near(t,at,clip_,found){
 const faces=[];
 t.nodes.forEach((n,i)=>{
  if(!solid(n)||at[i].hid)return;
  const {p,q,s}=at[i];
  if(n.k==='octagon'){
   const corner=(j,y)=>{const a=(j+.5)*Math.PI/4,r=.5/Math.cos(Math.PI/8);return add(p,turn(q,[Math.sin(a)*r*s[0],y*s[1],Math.cos(a)*r*s[2]]))};
   const face=(name,to,c)=>faces.push({i,name,n:turn(q,to),mid:c.reduce((m,v)=>add(m,v,1/c.length),[0,0,0]),c});
   for(const e of [-1,1])face('y'+(e>0?'+':'-'),[0,e,0],[0,1,2,3,4,5,6,7].map(j=>corner(j,e/2)));
   for(let j=0;j<8;j++){const a=(j+1)*Math.PI/4;face('side'+j,[Math.sin(a),0,Math.cos(a)],[corner(j,.5),corner(j+1,.5),corner(j+1,-.5),corner(j,-.5)])}
   return;
  }
  const ax=[[1,0,0],[0,1,0],[0,0,1]].map(v=>turn(q,v));
  for(let a=0;a<3;a++)for(const e of [-1,1]){
   if(n.k==='atlas'&&!n.f.split('|')[a*2+(e*(a===2?-1:1)>0?0:1)])continue;   // not drawn; z is mirrored
   const u=(a+1)%3,v=(a+2)%3,mid=add(p,ax[a],e*s[a]/2);
   faces.push({i,name:'xyz'[a]+(e>0?'+':'-'),n:ax[a].map(x=>x*e),mid,c:[[1,1],[-1,1],[-1,-1],[1,-1]].map(([x,y])=>add(add(mid,ax[u],x*s[u]/2),ax[v],y*s[v]/2))});
  }
 });
 for(let x=0;x<faces.length;x++)for(let y=x+1;y<faces.length;y++){
  const a=faces[x],b=faces[y];
  if(a.i===b.i||dot(a.n,b.n)<.9995)continue;
  const gap=Math.abs(dot(a.n,add(b.mid,a.mid,-1)));
  if(gap>Near||gap<Same&&hex(t.nodes[a.i])===hex(t.nodes[b.i])&&t.nodes[a.i].k!=='atlas')continue;
  const u=add(a.c[0],a.c[1],-1),lu=Math.hypot(...u),U=u.map(k=>k/lu),V=[a.n[1]*U[2]-a.n[2]*U[1],a.n[2]*U[0]-a.n[0]*U[2],a.n[0]*U[1]-a.n[1]*U[0]];
  const flat=g=>{const r=g.c.map(k=>[dot(k,U),dot(k,V)]);return area(r)<0?r.reverse():r};
  const both=clip(flat(a),flat(b)),share=Math.abs(area(both));
  if(share<=Least)continue;
  const mid=both.reduce((m,v)=>[m[0]+v[0]/both.length,m[1]+v[1]/both.length],[0,0]),up=Math.max(dot(a.n,a.mid),dot(a.n,b.mid))+.001;
  const seen=[mid,...both.map(v=>[mid[0]+(v[0]-mid[0])*.95,mid[1]+(v[1]-mid[1])*.95])]
   .some(v=>!buried(t,at,[0,1,2].map(k=>U[k]*v[0]+V[k]*v[1]+a.n[k]*up),a.i,b.i));
  if(!seen)continue;
  const key=`${a.i}${a.name}/${b.i}${b.name}`;
  if(!(found.get(key)?.share>share))found.set(key,{share,text:`near  ${a.i} ${a.name} ${hex(t.nodes[a.i])} - ${b.i} ${b.name} ${hex(t.nodes[b.i])}  gap ${gap.toFixed(4)} area ${share.toFixed(5)}  size ${at[a.i].s.map(v=>v.toFixed(3))} | ${at[b.i].s.map(v=>v.toFixed(3))}  ${clip_}`});
 }
}

const pivot=(t,i)=>{let p=t.nodes[i].p;while(p>0&&t.nodes[p].k)p=t.nodes[p].p;return t.nodes[p]?.n??''};
// The pairs still lying flat at this moment; those that part or move are dropped from what is left of them.
function flat(t,at,left){
 const boxes=t.nodes.map((n,i)=>i).filter(i=>(t.nodes[i].k==='cube'||t.nodes[i].k==='atlas'));
 const first=!left.size&&!left.begun;left.begun=true;
 const look=(a,b)=>{
  const A=at[a],B=at[b],o=back(B,A.p),half=[0,0,0];
  for(let k=0;k<3;k++){const e=turn([-B.q[0],-B.q[1],-B.q[2],B.q[3]],turn(A.q,[0,1,2].map(j=>j===k?A.s[k]/2:0)));for(let j=0;j<3;j++)half[j]+=Math.abs(e[j])}
  const outs=[0,1,2].map(j=>Math.abs(o[j])+half[j]-B.s[j]/2),out=Math.max(...outs),j=outs.indexOf(out);
  return {out,o,face:add(B.p,turn(B.q,[0,1,2].map(k=>k===j?Math.sign(o[j]||1)*(Math.abs(o[j])+half[j]+.001):o[k])))};
 };
 if(first){
  for(const a of boxes)if(t.nodes[a].k==='cube'&&t.nodes[a].a>=1)for(const b of boxes){
   if(a===b||at[a].s[0]*at[a].s[1]*at[a].s[2]*1.5>at[b].s[0]*at[b].s[1]*at[b].s[2])continue;
   const l=look(a,b);
   if(l.out>Same&&l.out<=Flat&&!buried(t,at,l.face,a,b))left.set(a+'/'+b,{a,b,o:l.o,out:l.out});
  }
  return;
 }
 for(const [key,v] of left){const l=look(v.a,v.b);if(l.out>Flat||Math.hypot(...add(l.o,v.o,-1))>.004)left.delete(key)}
}

// Everything wrong with a recorded troop: [{kind, text}].
export function faults(id,t=load(id)){
 const pairs=new Map(),left=new Map(),free={...allowed['*'],...allowed[id]};
 for(const m of moments(t)){near(t,m.at,m.clip,pairs);flat(t,m.at,left)}
 const out=[...pairs.values()].sort((a,b)=>b.share-a.share).map(v=>({kind:'near',text:v.text})),told=new Set();
 for(const {a,b,out:by} of left.values()){
  const name=`${pivot(t,a)} ${hex(t.nodes[a])}`;
  if(told.has(a)||free[name])continue;
  told.add(a);
  out.push({kind:'flat',text:`flat  ${a} "${name}" stands only ${by.toFixed(4)} out of ${b} ${hex(t.nodes[b])}: paint it`});
 }
 if(!sized.has(id.split('.')[0]))out.push({kind:'size',text:'size  no line in ModelScales.asset'});
 out.push(...colourFaults(id.split('.')[0],t));
 return out;
}

if(process.argv[1]===fileURLToPath(import.meta.url))for(const id of process.argv.slice(2)){
 const all=faults(id);
 console.log(`== ${id}: ${all.length}`);for(const f of all)console.log('  '+f.text);
 if(all.length)process.exitCode=1;
}
