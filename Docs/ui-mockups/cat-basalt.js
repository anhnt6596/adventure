// A windy fishing coast: dark six-sided stone columns packed together step down into the surf; behind them salt
// pans, basket boats drawn up on the sand, lanterns over the lane and pale dunes.
const CatBasalt = (() => {
  const rows=[
    [15,24],[14,25],[13,27],[12,28],[12,29],[11,30],[11,31],[11,31],[12,31],[12,31],[13,30],[14,29],[15,27],[17,25]
  ];
  return {
    label:'Gành Đá', view:[44,2,-52,1.1],
    land(x,y){const r=rows[y-22];return !!r && x>=r[0] && x<=r[1]},
    tier:(x,y)=>y>=33 && x>=16 && x<=26 ? 2 : y>=30 ? 1 : 0,
    trails:[[[20,26],[20,31]],[[20,28],[28,28]]],
    decorate({T,pivot,part,dressing,cellAt,used,key,rgb,tint,hash,land,topY,Tile,Wood,WoodDark,White,Gold,CatRed,Lamp}) {
      const Sea=CatKit.sea;
      function reserve(x0,y0,x1,y1) {
        for(let x=x0;x<=x1;x++) for(let y=y0;y<=y1;y++) used.add(key(x,y));
      }
      const local=p=>(x,y,z,w,h,d,c,roll=0,yaw=0,tip=0)=>part(p,[x,y,z],[w,h,d],c,[tip,yaw,roll]);

      // One six-sided prism for every column and basket boat: a unit across its corners, open underneath.
      const prism=(()=>{
        const p=[],n=[],ix=[], at=i=>[Math.cos(i*Math.PI/3)*.5,Math.sin(i*Math.PI/3)*.5];
        for(let i=0;i<6;i++) {
          const [ax,az]=at(i),[bx,bz]=at(i+1),m=(i+.5)*Math.PI/3,k=p.length/3;
          p.push(ax,-.5,az, bx,-.5,bz, bx,.5,bz, ax,.5,az);
          for(let j=0;j<4;j++) n.push(Math.cos(m),0,Math.sin(m));
          ix.push(k,k+2,k+1,k,k+3,k+2);
        }
        const k=p.length/3;
        for(let i=0;i<6;i++) {const [x,z]=at(i);p.push(x,.5,z);n.push(0,1,0)}
        for(let i=1;i<5;i++) ix.push(k,k+i+1,k+i);
        const g=new T.BufferGeometry();
        g.setAttribute('position',new T.Float32BufferAttribute(p,3));
        g.setAttribute('normal',new T.Float32BufferAttribute(n,3));
        g.setAttribute('uv',new T.Float32BufferAttribute(new Array(p.length/3*2).fill(0),2));
        g.setIndex(ix);
        return g;
      })();
      const six=(p,at,size,c,angles)=>{const m=part(p,at,size,c,angles);m.geometry=prism;return m};

      // The columns: a honeycomb whose tops fall in steps from a ridge to the water.
      const stones=[0x5d636e,0x6f757e,0x4d535f,0x868a8f].map(rgb), wet=rgb(0x3a424e), foam=rgb(0xf3fcff), R=1.86;
      function causeway(ax,az,bx,bz,reach,high) {
        const len=(bx-ax)**2+(bz-az)**2;
        const x0=Math.min(ax,bx)-reach, x1=Math.max(ax,bx)+reach, z0=Math.min(az,bz)-reach, z1=Math.max(az,bz)+reach;
        const dx=R*.75, dz=R*Math.sqrt(3)/2;
        for(let i=Math.floor(x0/dx);i<=x1/dx;i++) for(let j=Math.floor(z0/dz);j<=z1/dz;j++) {
          const x=i*dx, z=(j+(i&1)*.5)*dz;
          const t=Math.max(0,Math.min(1,((x-ax)*(bx-ax)+(z-az)*(bz-az))/len));
          const d=Math.hypot(x-ax-t*(bx-ax),z-az-t*(bz-az))/reach, n=hash(i*13,j*7);
          const top=Sea+Math.round(((1-d)*high+(n-.5)*1.1)/.36)*.36;
          if(d>1.04 || top<Sea+.05) continue;
          const u=Math.floor(x/Tile), v=Math.floor(z/Tile);
          if(land(u,v) && top<topY(u,v)+.3) continue;
          used.add(key(u,v));
          const foot=land(u,v)?topY(u,v)-.2:Sea-4.5;
          six(dressing,[x,(top+foot)/2,z],[R*.985,top-foot,R*.985],top<Sea+.6?wet:stones[Math.floor(hash(i*5,j*11)*4)]);
          // Surf round the outermost columns.
          if(!land(u,v) && top<Sea+1) six(dressing,[x,Sea+.06,z],[R*1.34,.07,R*1.34],foam);
        }
      }
      causeway(64,61,57.5,48.5,7.4,7);
      causeway(22.5,56,24.5,51,3.8,3.8);
      causeway(69,43,70.5,42,3,2.8);

      // The old light on the headland, over the columns.
      {
        reserve(28,29,30,31);
        const b=local(pivot(dressing,cellAt(29,30))), stone=rgb(0xb9b2a4), ochre=rgb(0xf0c25a);
        b(0,.5,.2,4.2,1,3.4,ochre);
        b(0,1.08,.2,4.5,.18,3.7,White);
        b(0,3,.4,1.7,3.9,1.7,stone);
        for(const y of [2.2,3.7]) b(0,y,-.47,.4,.62,.06,WoodDark);
        b(0,5.05,.4,2.3,.24,2.3,White);
        b(0,5.65,.4,1.16,1,1.16,Lamp);
        b(0,6.28,.4,1.56,.26,1.56,CatRed);
        b(0,6.52,.4,1,.26,1,CatRed);
        for(const s of [-1,1]) b(s*.4,6.78,.4,.3,.46,.34,CatRed,s*-16);
        b(-.9,.5,-1.52,.66,.92,.08,WoodDark);
      }

      // Salt pans: shallow mirrors between low banks, the raked salt in heaps.
      {
        reserve(22,25,27,27);
        const p=pivot(dressing,[51,0,54]), b=local(p), bank=rgb(0xc9a878), brine=[0x9fdcec,0xc9eef5,0x86cde4].map(rgb);
        b(0,.05,0,9.8,.1,3.8,bank);
        for(let i=0;i<4;i++) for(let j=0;j<2;j++) {
          const x=-3.6+i*2.4, z=-.92+j*1.82;
          b(x,.09,z,2.1,.08,1.56,brine[(i+j*2)%3]);
          if((i+j)%2) continue;
          b(x+.3,.24,z+.1,.86,.26,.8,White);
          b(x+.3,.46,z+.1,.5,.26,.48,White,0,28);
        }
      }

      // Basket boats: a woven bowl, tarred outside. Turned over they dry on the sand.
      const weave=rgb(0xc89b57), tar=rgb(0x4a3327);
      function basket(x,z,s,color,cat) {
        const p=pivot(dressing,[x,Sea,z],[0,x*31,0]), b=local(p); p.scale.setScalar(s);
        six(p,[0,.16,0],[1.7,.62,1.7],tar);
        six(p,[0,.5,0],[1.96,.16,1.96],color);
        six(p,[0,.545,0],[1.6,.1,1.6],weave);
        if(cat) {
          b(0,.9,.1,.54,.66,.46,CatRed);
          b(0,1.4,.08,.6,.48,.52,White);
          for(const k of [-1,1]) b(k*.15,1.42,-.19,.07,.11,.04,rgb(0x332133));
          b(0,1.68,.08,1.06,.12,1.06,rgb(0xe9cf86),0,22);
          b(0,1.8,.08,.6,.16,.6,rgb(0xe9cf86),0,22);
          b(.78,.95,-.3,1.7,.09,.1,Wood,-34);
        } else b(0,.66,0,1.5,.07,.2,Wood,0,20);
      }
      basket(54,38,1.25,rgb(0x2f9fc0),true);
      basket(59.5,40.5,1.1,CatRed,false);
      basket(50.5,41.5,1.1,Gold,false);
      basket(20,47,1.15,rgb(0x2f9fc0),true);
      basket(16.5,51.5,1.05,CatRed,false);
      function drying(x,y,yaw,color) {
        const at=cellAt(x,y), p=pivot(dressing,at,[0,yaw,0]);
        reserve(x,y,x,y);
        six(p,[0,.2,0],[1.96,.18,1.96],color);
        six(p,[0,.46,0],[1.76,.42,1.76],tar);
        six(p,[0,.76,0],[1.16,.24,1.16],weave);
      }
      reserve(14,23,17,27);
      drying(15,24,10,Gold); drying(16,26,50,rgb(0x2f9fc0)); drying(14,26,24,CatRed);

      // Nets hung out between poles.
      {
        reserve(13,28,16,28);
        const b=local(pivot(dressing,[30,0,57.2],[0,-6,0])), net=rgb(0x58b7b5);
        for(const x of [-3,0,3]) b(x,1,0,.15,2,.15,WoodDark);
        for(const s of [-1,1]) {
          b(s*1.5,1.86,0,2.9,.08,.08,Wood);
          for(let i=0;i<5;i++) b(s*1.5-1.1+i*.55,1.25-(i%2)*.12,0,.09,1.2-(i%2)*.2,.05,net);
          for(const y of [1.5,1.1]) b(s*1.5,y,0,2.5,.07,.05,net);
        }
      }

      // Lanterns over the lane.
      {
        const lane=pivot(dressing,[0,0,58.4]), b=local(lane);
        const silk=[0xf0503c,0xffc338,0x35a7c4,0xf27fa6,0x7cc05a].map(rgb), posts=[43.4,48.4,53.4];
        for(const x of posts) {b(x,1.6,0,.17,3.2,.17,WoodDark);b(x,3.22,0,.3,.12,.3,Gold)}
        for(let i=0;i<2;i++) for(let j=0;j<4;j++) {
          const x=posts[i]+.75+j*1.17, sag=[.2,.42,.42,.2][j];
          b(x,3.1-sag,0,1.2,.05,.05,WoodDark,[-14,-3,3,14][j]);
          b(x,2.72-sag,0,.46,.42,.46,silk[(i*4+j)%5]);
          b(x,2.43-sag,0,.2,.18,.2,Gold);
        }
        reserve(21,29,26,29);
      }

      // Dunes on the back terraces: long pale waves, each crest off its base's centre.
      {
        const sand=rgb(0xf6dfa6), shade=rgb(0xe6c583);
        for(const [x,y,w,d,h,yaw] of [[20,34,11,3.8,1.5,4],[24,33,7,3,1.1,-9],[27,32,6,3.2,1.2,12]]) {
          const b=local(pivot(dressing,cellAt(x,y),[0,yaw,0]));
          reserve(x-Math.round(w/4),y-1,x+Math.round(w/4),y+1);
          b(0,h*.18,0,w,h*.4,d,shade);
          b(w*.05,h*.52,.12,w*.76,h*.4,d*.68,sand,0,3);
          b(w*.1,h*.86,.26,w*.48,h*.34,d*.38,tint(sand,1.06),0,-4);
        }
      }
    }
  };
})();
