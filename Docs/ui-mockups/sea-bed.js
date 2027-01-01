// The floor of the sea round an island, broken rock going down from its shore: as steeply as the land climbs behind each stretch of
// it, laid in slabs with cracks between, deeper the further out. Gives the depths, n by n of them step apart from x0, z0; 0 on land.
//   land(x, z): how high the land stands over the sea there, null where there is none;
//   mounds: [x, z, how wide], rises of the floor out at sea, nearly up to the surface;
//   cleft: {way: [[x, z], ...], wide}, a deep cut in the floor along that way;
//   ledge: about how far the shore's foot juts out, shallow, before it goes down: under land of square cells, or their corners overhang;
//   scree: 0 to 1, how far fallen rock eases the drop under tall cliffs, in stretches along them;
//   drop(x, z, u, v): how steeply it goes down from the shore at x, z, the land lying toward u, v; null: as the land and the scree have it;
//   blocks: the floor in squares this wide, going down in flat shelves as the land goes up in terraces (shelves, below); 0: broken rock;
//   rough(x, z): with blocks, 0 to 1, how far the shelves are broken up into a reef there; under cliffs they are so in stretches anyway;
//   clear(x, z): with blocks, whether no spur of rock may run out there (a ship's berth). The spurs made: the result's spurs, {x, z, u, v, long, wide}.
function SeaBed({n,step,x0,z0,land,mounds=[],cleft,ledge=0,scree=0,drop,blocks=0,rough,clear}) {
  const {abs,sin,cos,floor,min,max,sqrt,exp,hypot,PI}=Math,shelf=[],spot=(i,j)=>[x0+(i+.5)*step,z0+(j+.5)*step];
  const slope=new Float32Array(n*n),off=new Float32Array(n*n),deep=new Float32Array(n*n);
  for(let j=0;j<n;j++) for(let i=0;i<n;i++){
    const [x,z]=spot(i,j);
    if(land(x,z)!==null && [[1,0],[-1,0],[0,1],[0,-1]].some(([u,v])=>land(...spot(i+u,j+v))===null)) shelf.push({x,z});
  }
  const chance=(i,j,k)=>{const n=sin(i*127.1+j*311.7+k*74.7)*43758.5453;return n-floor(n)};
  // How steeply the land climbs behind each spot of the shore: the sea's floor goes on down the same way.
  for(const s of shelf){
    let u=0,v=0;
    for(let k=0;k<24;k++){const a=k*PI/12;if(land(s.x+3*cos(a),s.z+3*sin(a))!==null){u+=cos(a);v+=sin(a)}}
    const l=hypot(u,v)||1;
    s.u=-u/l;s.v=-v/l;   // out to sea
    s.steep=0;
    for(let k=2;k<6;k++) s.steep=max(s.steep,(land(s.x+u/l*k,s.z+v/l*k)??-9)/k);
    s.steep=min(1.7,max(.22,s.steep));
    if(s.steep>1.1){const k=min(1,max(0,.55+.75*sin(s.x*.27+1.3*sin(s.z*.13))*cos(s.z*.21+.8)));s.steep+=(.32-s.steep)*k*scree}
    s.steep=drop?.(s.x,s.z,u/l,v/l)??s.steep;
  }
  const cleftAt=(x,z)=>{   // how far from the cleft's middle, 1 at its edge
    let q=1e9;
    for(let c=1;c<(cleft?.way?.length??0);c++){
      const [ax,az]=cleft.way[c-1],ex=cleft.way[c][0]-ax,ez=cleft.way[c][1]-az,t=min(1,max(0,((x-ax)*ex+(z-az)*ez)/(ex*ex+ez*ez)));
      q=min(q,hypot(x-ax-t*ex,z-az-t*ez)/cleft.wide);
    }
    return q;
  };
  if(blocks) return shelves();
  // Flat shelves, one below the other out to the deep: broad off a low shore, narrow and with a deeper drop under a cliff, their edges
  // wandering in and out with no regard to chance from square to square. Here and there a slab of
  // one lies a step higher or lower; only a reef (rough, the stretches under cliffs) is broken square by square.
  function shelves(){
    const m=Math.round(n*step/blocks),level=.8,Deep=7,at=new Int8Array(m*m),reef=new Float32Array(m*m);   // level: one step of the drawn floor (sea-depth.js)
    const middle=(i,o)=>o+(i+.5)*blocks,spurs=deep.spurs=[];
    // Spurs of rock run out from the shore, some long, some short, the sea cutting in deep between them.
    for(const s of shelf.map((s,i)=>({s,lot:chance(i,7,61)})).sort((a,b)=>a.lot-b.lot).map(o=>o.s)){
      if(spurs.some(o=>hypot(o.x-s.x,o.z-s.z)<21)) continue;
      const turn=1.1*(chance(floor(s.x),floor(s.z),67)-.5),u=s.u*cos(turn)-s.v*sin(turn),v=s.u*sin(turn)+s.v*cos(turn),
        long=9+12*chance(floor(s.x),floor(s.z),71),wide=3.2+2.6*chance(floor(s.x),floor(s.z),73);
      if([.35,.7,1].some(k=>land(s.x+u*long*k,s.z+v*long*k)!==null || clear?.(s.x+u*long*k,s.z+v*long*k))) continue;
      spurs.push({x:s.x,z:s.z,u,v,long,wide});
    }
    for(let j=0;j<m;j++) for(let i=0;i<m;i++){
      const x=middle(i,x0),z=middle(j,z0);
      let out=1e9,sum=0,all=0;
      for(const s of shelf) out=min(out,s.d=hypot(x-s.x,z-s.z));
      if(land(x,z)!==null) out=0;
      for(const s of shelf) if(s.d<out+12){const k=exp((out-s.d)/3);sum+=k*s.steep;all+=k}
      const steep=min(1,max(0,(sum/all-.25)/.9)),wander=sin(x*.23+1.7*sin(z*.11))+sin(z*.27+1.3*sin(x*.13)+2),
        wide=(5.6-2.4*steep)*(1+.3*wander),shelfNo=floor(max(0,out-ledge*.5)/wide+.12*wander*min(1,out/4)+.02);
      let d=shelfNo<1 ? (steep>.6?1:0) : steep>.5 ? 1+2*shelfNo : 1+shelfNo+(shelfNo>1?1:0);
      for(const o of spurs){
        const t=(x-o.x)*o.u+(z-o.z)*o.v,side=abs((z-o.z)*o.u-(x-o.x)*o.v-1.6*sin(t*.35+o.x)),k=t/o.long;
        if(k<-.1 || k>1.25) continue;
        const wide=o.wide*(1.15-.6*max(0,k));
        if(k<1 && side<wide) d=min(d,floor(max(0,k)*2.4));
        else if(side<wide+2.6) d=min(d,2+floor(max(0,k)*2.4));
      }
      const a=floor(x/(2*blocks)+.3*sin(z*.3)),b=floor(z/(2*blocks)+.3*sin(x*.3)),lot=chance(a,b,41);
      if(out>blocks) d+=lot<.15?-1:lot>.85?1:0;
      const rock=max(rough?.(x,z)??0,out<9 ? steep*min(.7,max(0,1.3*sin(x*.19+1.3)*cos(z*.16+.4)-.1)) : 0);
      if(chance(i,j,47)<rock) d+=[-2,-2,-1,1,2][floor(5*chance(i,j,53))];
      reef[j*m+i]=rock;
      for(const [mx,mz,r] of mounds){const q=hypot(x-mx,z-mz)/r;if(q<1.25) d=min(d,q<.8?0:2)}
      if(cleftAt(x,z)<1) d=Deep;
      at[j*m+i]=min(Deep,max(0,d));
    }
    // A square alone at its height joins the shelf most of its neighbours are on.
    for(let pass=0;pass<2;pass++){
      const was=at.slice();
      for(let j=1;j<m-1;j++) for(let i=1;i<m-1;i++){
        if(reef[j*m+i]>.25) continue;
        const near=[was[j*m+i-1],was[j*m+i+1],was[j*m-m+i],was[j*m+m+i]],of=v=>near.filter(w=>w===v).length;
        if(of(was[j*m+i])<2){const most=near.reduce((p,v)=>of(v)>of(p)?v:p);if(of(most)>1) at[j*m+i]=most}
      }
    }
    for(let j=0;j<n;j++) for(let i=0;i<n;i++) if(land(...spot(i,j))===null)
      deep[j*n+i]=min(5.6,(at[min(m-1,floor((j+.5)*step/blocks))*m+min(m-1,floor((i+.5)*step/blocks))]+.5)*level);
    return deep;
  }
  for(let j=0;j<n;j++) for(let i=0;i<n;i++){
    const [x,z]=spot(i,j);
    if(land(x,z)!==null) continue;
    let out=1e9,sum=0,all=0;
    for(const s of shelf) out=min(out,s.d=(x-s.x)*(x-s.x)+(z-s.z)*(z-s.z));
    out=sqrt(out);
    for(const s of shelf) if(s.d<(out+6)*(out+6)){const k=exp((out-sqrt(s.d))/1.2);sum+=k*s.steep;all+=k}
    out=max(0,out-ledge*(1+.4*sin(x*.9+z*.5)*sin(z*.7-x*.3)));
    off[j*n+i]=out;
    slope[j*n+i]=.45+5.1*(1-exp(-out*sum/all/5.1));
  }
  // The slabs: each lies at a level and a tilt of its own, broken off from the next, and here and there a crack gapes between two.
  function slabs(x,z,size,seed){
    const u=x/size,v=z/size,i=floor(u),j=floor(v);
    let a={d:9},b={d:9};
    for(let m=i-1;m<=i+1;m++) for(let n=j-1;n<=j+1;n++){
      const cx=m+.12+.76*chance(m,n,seed),cz=n+.12+.76*chance(m,n,seed+1),c={d:hypot(u-cx,v-cz),x:cx*size,z:cz*size,m,n};
      if(c.d<a.d){b=a;a=c} else if(c.d<b.d) b=c;
    }
    return {x:a.x,z:a.z,gap:(b.d-a.d)*size,split:chance(a.m+b.m,a.n+b.n,seed+2),level:chance(a.m,a.n,seed+3)-.5,
      tilt:(x-a.x)*(chance(a.m,a.n,seed+4)-.5)+(z-a.z)*(chance(a.m,a.n,seed+5)-.5)};
  }
  const cell=v=>min(n-1,max(0,floor(v/step))),under=(x,z)=>slope[cell(z-z0)*n+cell(x-x0)];
  for(let j=0;j<n;j++) for(let i=0;i<n;i++){
    const at=j*n+i,base=slope[at];
    if(!base) continue;
    const [x,z]=spot(i,j),bx=x+.35*sin(z*.9)+.12*sin(z*2.1+x),bz=z+.35*sin(x*.8+2)+.12*sin(x*1.9-z),   // no edge is quite straight
      big=slabs(bx,bz,6.5,3),small=slabs(bx,bz,2.9,11),own=under(big.x,big.z)||base,
      k=min(1,off[at]/1.6)*max(.25,1-max(0,off[at]-9)/14);
    let d=base+(own-base)*.85*k+(big.level*2.3+big.tilt*.3+small.level*.55+small.tilt*.12)*k;
    if(big.split<.55) d+=2.2*k*max(0,1-big.gap/1.1);
    if(small.split<.2) d+=.8*k*max(0,1-small.gap/.8);
    for(const [mx,mz,r] of mounds){const q=hypot(bx-mx,bz-mz)/r;d+=(.5+.5*(small.level+.5)-d)*exp(-q*q*q)}
    if(cleft) d=max(d,d+(5.6+.7*small.level-d)*exp(-(cleftAt(bx,bz)**4)));
    deep[at]=min(5.6,max(.4,d));
  }
  return deep;
}
