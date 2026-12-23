// Faces of two boxes lying in nearly one plane and overlapping, in what build.mjs recorded: they flicker (z-fighting).
// Overlaps buried inside another box are left out. The recording mirrors z: "z-" is a figure's front.
// node Tools/Mockup/troops/zfight.mjs HeraldDog Navigator1 ...
import {readFileSync} from 'node:fs';
const Near=.003,Least=.00004;   // how close two planes may lie, and the overlap worth telling, at a body height of 1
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
for(const id of process.argv.slice(2)){
 let t;new Function('TROOP',readFileSync(new URL(`../../../Docs/ui-mockups/troops/${id}.js`,import.meta.url),'utf8'))(x=>t=x);
 const bin=new Int16Array(Uint8Array.from(Buffer.from(t.data,'base64')).buffer),found=new Map();
 for(const c of t.clips)for(let f=0;f<c.n;f+=Math.max(1,Math.floor(c.n/12))){
  const at=[];
  t.nodes.forEach((n,i)=>{
   const m=c.m[i],get=(j,w,u)=>{const o=m[j]+Math.min(f,m[j+1]-1)*w;return [...bin.subarray(o,o+w)].map(v=>v/u)};
   let p=get(0,3,t.unit),q=get(2,4,32767),s=get(4,3,t.unit);const l=Math.hypot(...q);q=q.map(v=>v/l);
   if(n.p>=0){const o=at[n.p];p=add(o.p,turn(o.q,p.map((v,k)=>v*o.s[k])));q=mul(o.q,q);s=s.map((v,k)=>v*o.s[k])}
   at.push({p,q,s});
  });
  const faces=[];
  t.nodes.forEach((n,i)=>{
   if(n.k!=='cube')return;
   const {p,q,s}=at[i],ax=[[1,0,0],[0,1,0],[0,0,1]].map(v=>turn(q,v));
   for(let a=0;a<3;a++)for(const e of [-1,1]){
    const u=(a+1)%3,v=(a+2)%3,mid=add(p,ax[a],e*s[a]/2);
    faces.push({i,name:'xyz'[a]+(e>0?'+':'-'),n:ax[a].map(x=>x*e),mid,c:[[1,1],[-1,1],[-1,-1],[1,-1]].map(([x,y])=>add(add(mid,ax[u],x*s[u]/2),ax[v],y*s[v]/2))});
   }
  });
  for(let x=0;x<faces.length;x++)for(let y=x+1;y<faces.length;y++){
   const a=faces[x],b=faces[y];
   if(a.i===b.i||dot(a.n,b.n)<.9995||Math.abs(dot(a.n,add(b.mid,a.mid,-1)))>Near)continue;
   if(t.nodes[a.i].c===t.nodes[b.i].c)continue;   // one colour through another does not show
   const u=add(a.c[0],a.c[1],-1),lu=Math.hypot(...u),U=u.map(k=>k/lu),V=[a.n[1]*U[2]-a.n[2]*U[1],a.n[2]*U[0]-a.n[0]*U[2],a.n[0]*U[1]-a.n[1]*U[0]];
   const flat=g=>{const r=g.c.map(k=>[dot(k,U),dot(k,V)]);return area(r)<0?r.reverse():r};
   const both=clip(flat(a),flat(b)),share=Math.abs(area(both));
   if(share<=Least)continue;
   const mid=both.reduce((m,v)=>[m[0]+v[0]/both.length,m[1]+v[1]/both.length],[0,0]),up=Math.max(dot(a.n,a.mid),dot(a.n,b.mid))+.001;
   const seen=[mid,...both.map(v=>[mid[0]+(v[0]-mid[0])*.95,mid[1]+(v[1]-mid[1])*.95])].some(v=>{
    const w=[0,1,2].map(k=>U[k]*v[0]+V[k]*v[1]+a.n[k]*up);
    return !t.nodes.some((n,i)=>n.k==='cube'&&i!==a.i&&i!==b.i&&turn([-at[i].q[0],-at[i].q[1],-at[i].q[2],at[i].q[3]],add(w,at[i].p,-1)).every((x,k)=>Math.abs(x)<at[i].s[k]/2));
   });
   if(!seen)continue;
   const key=`${a.i}${a.name}/${b.i}${b.name}`;
   if(!(found.get(key)?.share>share))found.set(key,{share,text:`${a.i} ${a.name} #${t.nodes[a.i].c.toString(16)} - ${b.i} ${b.name} #${t.nodes[b.i].c.toString(16)}  gap ${Math.abs(dot(a.n,add(b.mid,a.mid,-1))).toFixed(4)} area ${share.toFixed(5)}  size ${at[a.i].s.map(v=>v.toFixed(3))} | ${at[b.i].s.map(v=>v.toFixed(3))}  ${c.name}`});
  }
 }
 console.log(`== ${id}: ${found.size}`);for(const v of [...found.values()].sort((a,b)=>b.share-a.share))console.log('  '+v.text);
}
