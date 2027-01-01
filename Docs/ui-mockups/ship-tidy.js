// Cleans a mesh of flat faces that was put together from many pieces, its look unchanged:
//   pieces of one plain colour lying side by side in one plane become one face, cut into as few triangles as it takes;
//   triangles of no size go; corners at one place with one colour are one vertex (the material is then flatShading: its normals come from the faces).
// The picture faces keep their triangles. Gives back the new geometry; the old one is not touched.
function ShipTidy(T,g) {
  const P=g.attributes.position,U=g.attributes.uv,S=g.attributes.deckShadow,I=g.index;
  const at=i=>[P.getX(i),P.getY(i),P.getZ(i)],put=[],kept=[],planes=new Map();
  const same=v=>Math.round(v*2e4),name=p=>p.map(same).join();
  const a=new T.Vector3(),b=new T.Vector3(),c=new T.Vector3(),n=new T.Vector3(),e=new T.Vector3();
  for(let i=0;i<I.count;i+=3){
    const t=[0,1,2].map(k=>I.getX(i+k));
    a.fromArray(at(t[0]));b.fromArray(at(t[1]));c.fromArray(at(t[2]));
    n.copy(b).sub(a).cross(e.copy(c).sub(a));
    if(n.length()<1e-8) continue;
    n.normalize();
    const look=[U.getX(t[0]),U.getY(t[0]),S?S.getX(t[0]):0];
    if(t.some(k=>U.getX(k)!==look[0]||U.getY(k)!==look[1])){kept.push(t);continue}
    const key=[...n.toArray().map(v=>Math.round(v*500)),Math.round(n.dot(a)*4000),...look].join();
    if(!planes.has(key)) planes.set(key,{n:n.clone(),look,tris:[]});
    planes.get(key).tris.push(t.map(at));
  }
  const area=p=>p.reduce((s,[x,y],i)=>{const [u,v]=p[(i+1)%p.length];return s+x*v-u*y},0)/2;
  const inside=([x,y],p)=>{let on=false;for(let i=0,j=p.length-1;i<p.length;j=i++){const [a,b]=p[i],[c,d]=p[j];if(b>y!==d>y&&x<(c-a)*(y-b)/(d-b)+a)on=!on}return on};
  for(const {n,look,tris} of planes.values()){
    const give=list=>{for(const t of list) put.push([t,look])};
    if(tris.length<2){give(tris);continue}
    const places=new Map();
    for(const t of tris) for(const p of t) if(!places.has(name(p))) places.set(name(p),p);
    const all=[...places].map(([key,p])=>({key,p}));
    // Every edge cut where another piece's corner lies on it, so that what two pieces share goes out between them.
    const edges=new Map();
    for(const t of tris) for(let i=0;i<3;i++){
      const p=t[i],q=t[(i+1)%3],d=q.map((v,k)=>v-p[k]),l=Math.hypot(...d),on=[];
      for(const o of all){
        const r=o.p.map((v,k)=>v-p[k]),k=(r[0]*d[0]+r[1]*d[1]+r[2]*d[2])/(l*l);
        if(k<-1e-6||k>1+1e-6) continue;
        if(Math.hypot(...r.map((v,m)=>v-d[m]*k))<5e-5) on.push([k,o.key]);
      }
      on.sort((x,y)=>x[0]-y[0]);
      for(let m=1;m<on.length;m++){
        const from=on[m-1][1],to=on[m][1];
        if(from===to) continue;
        const back=to+'|'+from,way=from+'|'+to;
        if(edges.get(back)>0) edges.set(back,edges.get(back)-1);else edges.set(way,(edges.get(way)||0)+1);
      }
    }
    const next=new Map();let left=0;
    for(const [key,count] of edges) for(let k=0;k<count;k++){const [from,to]=key.split('|');if(!next.has(from))next.set(from,[]);next.get(from).push(to);left++}
    // Flat on its own plane, seen from its front.
    const x=new T.Vector3(Math.abs(n.x)>.8?0:1,Math.abs(n.x)>.8?1:0,0).cross(n).normalize(),y=n.clone().cross(x);
    const flat=key=>{const p=places.get(key);return [p[0]*x.x+p[1]*x.y+p[2]*x.z,p[0]*y.x+p[1]*y.y+p[2]*y.z]};
    const rings=[];let broken=false;
    while(left>0&&!broken){
      const start=[...next].find(([,v])=>v.length)[0];
      let ring=[start],was=null,now=start;
      for(;;){
        const ways=next.get(now);
        if(!ways||!ways.length){broken=true;break}
        // Where rings touch at a corner, the sharpest turn right keeps them apart.
        let pick=0;
        if(ways.length>1&&was){
          const [px,py]=flat(was),[cx,cy]=flat(now),into=Math.atan2(cy-py,cx-px);let best=9;
          ways.forEach((w,i)=>{const [qx,qy]=flat(w),d=Math.atan2(qy-cy,qx-cx)-into,turn=Math.atan2(Math.sin(d),Math.cos(d));if(-turn<best){best=-turn;pick=i}});
        }
        const to=ways.splice(pick,1)[0];left--;
        was=now;now=to;
        if(now===start) break;
        ring.push(now);
      }
      // Corners in the middle of a straight edge go.
      for(let i=0;i<ring.length&&ring.length>3;){
        const [ax,ay]=flat(ring[(i+ring.length-1)%ring.length]),[bx,by]=flat(ring[i]),[cx,cy]=flat(ring[(i+1)%ring.length]);
        const long=Math.hypot(cx-ax,cy-ay);
        if(Math.abs((bx-ax)*(cy-ay)-(by-ay)*(cx-ax))<2e-5*long&&(bx-ax)*(cx-bx)+(by-ay)*(cy-by)>0){ring.splice(i,1);i=Math.max(0,i-1)} else i++;
      }
      rings.push({keys:ring,flat:ring.map(flat)});
    }
    const was=tris.reduce((s,t)=>s+area(t.map(p=>flat(name(p)))),0);
    const outer=rings.filter(r=>area(r.flat)>0),holes=rings.filter(r=>area(r.flat)<=0),now=[];
    if(!broken) for(const r of outer){
      const mine=holes.filter(h=>{const [x,y]=h.flat[0],[u,v]=h.flat[1];return inside([(x+u)/2+(v-y)*-1e-4,(y+v)/2+(u-x)*1e-4],r.flat)&&!outer.some(o=>o!==r&&Math.abs(area(o.flat))<Math.abs(area(r.flat))&&inside(h.flat[0],o.flat))});
      const keys=[...r.keys,...mine.flatMap(h=>h.keys)],V=p=>p.map(([x,y])=>new T.Vector2(x,y));
      for(const t of T.ShapeUtils.triangulateShape(V(r.flat),mine.map(h=>V(h.flat)))) now.push(t.map(i=>places.get(keys[i])));
    }
    const fits=!broken&&now.length<tris.length&&Math.abs(now.reduce((s,t)=>s+area(t.map(p=>flat(name(p)))),0)-was)<1e-4*Math.max(.01,was)
      &&now.every(t=>area(t.map(p=>flat(name(p))))>-1e-9);
    give(fits?now:tris);
  }
  const position=[],uv=[],shadow=[],index=[],known=new Map();
  const corner=(p,u,v,s)=>{
    const key=name(p)+'/'+u+','+v+','+s;
    if(!known.has(key)){known.set(key,position.length/3);position.push(...p);uv.push(u,v);shadow.push(s)}
    return known.get(key);
  };
  const triangle=t=>{if(t[0]!==t[1]&&t[1]!==t[2]&&t[0]!==t[2])index.push(...t)};
  for(const t of kept) triangle(t.map(i=>corner(at(i),U.getX(i),U.getY(i),S?S.getX(i):0)));
  for(const [t,[u,v,s]] of put) triangle(t.map(p=>corner(p,u,v,s)));
  const out=new T.BufferGeometry();
  out.setAttribute('position',new T.Float32BufferAttribute(position,3));
  out.setAttribute('uv',new T.Float32BufferAttribute(uv,2));
  if(S) out.setAttribute('deckShadow',new T.Float32BufferAttribute(shadow,1));
  out.setIndex(index);out.computeVertexNormals();
  return out;
}
