// Limestone towers rise straight out of deep water around a low green island: a pierced rock, the two
// fighting cocks, a floating village and junks with ribbed brown sails.
const CatHalong = (() => {
  const rows=[
    [16,23],[15,24],[14,25],[13,25],[13,25],[13,25],[14,24],[14,24],[14,23],[15,23],[16,22],[17,21]
  ];
  return {
    label:'Vịnh Hạ Long', view:[41,4,-56,1.3],
    land(x,y){const r=rows[y-22];return !!r && x>=r[0] && x<=r[1]},
    tier:(x,y)=>y>=29 ? 1 : 0,
    trails:[[[20,26],[20,30]]],
    decorate({pivot,part,box,dressing,used,key,rgb,tint,hash,Wood,WoodDark,White,Gold,Lamp,CatRed}) {
      const Sea=CatKit.sea, Foot=Sea-4.6;
      const wet=rgb(0x4b5a5c), grey=rgb(0x7f8d8c), mid=rgb(0x98a49d), pale=rgb(0xb3bbad), light=rgb(0xd2d3c1);
      const moss=rgb(0x1d6b46), leaf=rgb(0x3a9a4c), lime=rgb(0x86c948);
      // Four rocks make every tower in the bay: each is built once, then copied, turned and scaled as a whole.
      // One is a cluster of crags of unequal height on a foot worn narrow at the waterline. Each crag is a cliff
      // with a smaller, turned head, a rounded cap of trees and bushes clinging part way down.
      // Its origin is at the waterline, so a scaled copy keeps its worn foot there.
      // Faces buried in another block are not built: 0..5 are +x -x +y -y +z -z.
      const without=(...hidden)=>{
        const g=box.clone(), src=[...box.index.array];
        g.setIndex(src.filter((_,i)=>!hidden.includes(Math.floor(i/6))));
        g.clearGroups();
        return g;
      };
      const sides=without(2,3), streak=without(3,4);
      function carve(w,h,count,n) {
        const root=new dressing.constructor(), p=pivot(root,[0,-Sea,0]);
        let k=0;
        const r=(lo,hi)=>lo+(hi-lo)*hash(n*31+k++,71);
        const b=(q,at,size,c,angles,faces)=>{const m=part(q,at,size,c,angles);if(faces)m.geometry=faces};
        b(p,[0,(Foot+Sea-.3)/2,0],[w*.92,Sea-.3-Foot,w*.8],wet);
        b(p,[.03,Sea+.15,.02],[w*.79,1.1,w*.67],wet,[0,9,0]);
        const low=Sea+.45, turn=r(0,360);
        for(let i=0;i<count;i++) {
          const main=i===0, a=(turn+i*360/(count-1))*Math.PI/180;
          const cw=w*(main?.55:r(.36,.5)), top=h*(main?1:r(.38,.84)), reach=main?0:w*r(.25,.33);
          const crag=pivot(p,[Math.cos(a)*reach,0,Math.sin(a)*reach*.8],[r(-3,3),r(-38,38),r(-4,4)]);
          const neck=low+(top-low)*r(.56,.72), stone=[grey,pale,mid][(i+n)%3], head=[pale,mid,grey][(i+n)%3];
          const hx=r(-.09,.09)*cw, hz=r(-.09,.09)*cw, spin=r(10,28)*(i%2?1:-1), hw=cw*r(.74,.86);
          b(crag,[0,(low+neck)/2,0],[cw,neck-low,cw*r(.86,1.05)],stone);
          const crown=pivot(crag,[hx,0,hz],[0,spin,0]);
          b(crown,[0,(neck-.5+top)/2,0],[hw,top-neck+.5,hw*.92],head,[0,0,0],sides);
          // Rounded crown: three shrinking mounds, never square to one another. The lowest overhangs the cliff.
          const t=Math.min(.95,.22+cw*.13);
          b(crown,[0,top+t*.2,0],[hw*1.1,t*.85,hw*1.03],moss,[0,13,0],box);
          b(crown,[hx*.6,top+t*.82,-hz*.5],[hw*.84,t*.8,hw*.8],leaf,[0,-19,0]);
          b(crown,[-hx*.7,top+t*1.38,hz*.4],[hw*.5,t*.66,hw*.47],lime,[0,8,0]);
          // The shoulder left by the head, overgrown on one side; streaks and a hanging bush on the cliff.
          const side=i%2?1:-1;
          b(crag,[side*cw*.33,neck+.08,-cw*.2],[cw*.46,t*1.05,cw*.62],i%2?leaf:moss,[0,side*11,0]);
          b(crag,[-side*cw*.2,low+(neck-low)*r(.45,.6),-cw*.5],[cw*r(.13,.2),(neck-low)*r(.5,.72),cw*.12],light,[0,0,0],streak);
          if(i>1) continue;
          b(crag,[side*cw*.27,low+(neck-low)*r(.3,.5),-cw*.49],[cw*.11,(neck-low)*r(.3,.5),cw*.1],wet,[0,0,0],streak);
          if(cw>1.7) b(crag,[side*cw*.12,low+(neck-low)*r(.6,.85),-cw*.52],[cw*.27,cw*.2,cw*.24],leaf,[0,side*17,0],streak);
          b(crag,[side*cw*.5,low+(neck-low)*r(.35,.7),cw*.1],[cw*.13,(neck-low)*.42,cw*.2],i%2?wet:light);
        }
        return root;
      }
      const shapes={broad:carve(8.4,12.5,4,1), tall:carve(9,18.5,4,2), mid:carve(6.2,8.8,3,8), small:carve(4,5.6,2,31)};
      function rock(shape,x,z,yaw,scale=1) {
        const p=shapes[shape].clone();
        p.position.set(x,Sea,z);
        p.rotation.y=yaw*Math.PI/180;
        p.scale.setScalar(scale);
        dressing.add(p);
      }
      // The island's own cliffs: they grow out of its back and side shores.
      for(const [shape,x,z,yaw,scale] of [
        ['broad',27.5,64,14,.95],['tall',35,70.5,-18,.9],['tall',44.5,71,95,1.12],['broad',52,65.5,150,1],
        ['mid',25,54.5,33,.85],['small',30.5,60.5,-40,.8],['small',49,62,70,.9]]) {
        rock(shape,x,z,yaw,scale);
        const reach={broad:4.4,tall:4.6,mid:3.2,small:2}[shape]*scale;
        for(let i=-3;i<=3;i++) for(let j=-3;j<=3;j++) {
          const u=Math.floor(x/2)+i, v=Math.floor(z/2)+j;
          if(Math.hypot(u*2+1-x,v*2+1-z)<reach+.9) used.add(key(u,v));
        }
      }
      // The bay around it. The ship's way in and the battle camera's side stay open.
      for(const r of [
        ['tall',8,68,-60,1],['broad',21,83,28,1.1],['broad',58,82,-75,1.15],
        ['tall',70,74,-24,.95],['mid',78,59,12,1.1],['mid',2,50,33,1.05],['small',3,37,-20,1.1],]) rock(...r);

      // The pierced rock: two crags leaning together under a green saddle, wide enough for a junk.
      {
        const at=[59,58], yaw=-34*Math.PI/180;
        const spot=u=>[at[0]+u*Math.cos(yaw),at[1]-u*Math.sin(yaw)];
        rock('small',...spot(-4.4),-20,1.18);
        rock('mid',...spot(4.8),-48,.9);
        const p=pivot(dressing,[at[0],0,at[1]],[0,-34,0]);
        const b=(x,y,z,w,h,d,c,yaw,roll)=>{part(p,[x,y,z],[w,h,d],c,[0,yaw,roll]).geometry=box};
        b(-1.5,5.2,.1,4.4,1.7,2.7,pale,7,13);
        b(1.9,5.75,-.05,4.3,2.1,3,grey,-6,-5);
        b(-2.6,4.2,.05,1.5,1.7,2.3,wet,4,38);
        b(2.7,4.35,.02,1.7,1.7,2.4,wet,-5,-36);
        b(-1.4,6.2,.12,4.1,.5,2.9,moss,11,13);
        b(1.8,6.97,-.1,3.7,.55,3.1,leaf,-9,-5);
        b(.9,7.42,.2,2,.5,1.9,lime,14,-3);
        b(.2,4.62,-1.42,.5,1.3,.26,moss,0,4);
        b(-1.1,4.45,-1.3,.36,.9,.24,leaf,0,-5);
      }
      // The fighting cocks: two rocks on worn feet, chests out, beak to beak.
      for(const k of [-1,1]) {
        const p=pivot(dressing,[13.5+k*2.5,Sea,38+k*.8],[0,-17,0]); p.scale.setScalar(1.45);
        const b=(x,y,z,w,h,d,c,roll=0,yaw=0)=>{part(p,[x*-k,y,z],[w,h,d],c,[0,yaw,roll*-k]).geometry=box};
        b(-.1,-1.5,0,1.15,3.7,1,wet);
        b(-.16,.62,.05,1.5,.75,1.25,grey,5,14);
        b(-.1,1.5,0,1.95,1.35,1.5,pale,-13,-8);
        b(.32,2.45,.04,1.5,1.3,1.25,mid,-24,6);
        b(.72,3.4,0,1.02,1.25,.95,grey,-15,-5);
        b(1.3,3.62,-.02,.66,.38,.5,light,14);
        b(-1.12,2.2,.06,.75,1.6,.95,mid,33,9);
        b(-1.62,2.95,.03,.5,.95,.66,pale,22,-6);
        b(.62,4.12,.03,.98,.34,.92,leaf,-15,12);
        b(.42,4.36,-.03,.56,.3,.52,lime,-15,-14);
        b(-.42,2.72,.1,1.1,.32,1.25,moss,-20,8);
        b(-1.7,3.45,.03,.56,.26,.62,leaf,22,10);
      }

      // Floating village: huts on barrel rafts, joined by planks, lanterns out.
      {
        const p=pivot(dressing,[62,Sea,42],[0,-12,0]);
        const huts=[[0,0,CatRed],[4.3,1.5,rgb(0x1b8d9c)],[1.5,4.6,Gold]];
        for(const [x,z,roof] of huts) {
          const b=(cx,y,cz,w,h,d,c,roll=0)=>part(p,[x+cx,y,z+cz],[w,h,d],c,[0,0,roll]);
          for(const s of [-1,1]) b(0,.02,s*1.08,3.1,.34,.5,rgb(0x2f7fb0));
          b(0,.25,0,3.3,.16,2.9,Wood);
          b(.2,.98,.24,2,1.32,1.7,White);
          b(.2,.86,-.635,.56,1.04,.07,WoodDark);
          b(-.52,1.12,-.63,.42,.4,.06,Lamp);
          for(const s of [-1,1]) b(.2+s*.62,1.93,.24,1.42,.18,2.2,roof,-s*27);
          b(.2,2.25,.24,.3,.16,2.26,WoodDark);
          b(1.42,.95,-1.18,.09,1.26,.09,WoodDark);
          b(1.42,1.5,-1.34,.26,.32,.26,Lamp);
        }
        part(p,[2.2,.3,.66],[1.6,.09,.52],WoodDark,[0,-19,0]);
        part(p,[.76,.3,2.3],[.52,.09,2.05],WoodDark,[0,18,0]);
      }
      // Junks: a high stern and two battened sails.
      function junk(x,z,yaw,s) {
        const p=pivot(dressing,[x,Sea,z],[0,yaw,0]); p.scale.setScalar(s);
        const b=(cx,y,cz,w,h,d,c,angles)=>part(p,[cx,y,cz],[w,h,d],c,angles);
        const sail=rgb(0xdd7436), rib=rgb(0x7a3322);
        b(0,.22,0,1.34,.62,4.1,WoodDark);
        b(0,.56,-.1,1.5,.12,4.4,Wood);
        b(0,.5,-2.3,1.02,.5,.8,WoodDark,[24,0,0]);
        b(0,.96,1.72,1.42,.72,1.2,Wood);
        b(0,1.38,1.72,1.6,.13,1.42,rib);
        for(const [cz,h] of [[-1,3],[.65,3.8]]) {
          b(0,.6+h/2,cz,.12,h,.12,WoodDark);
          // Each panel is wider than the one under it, up to the peak.
          for(let i=0;i<4;i++) {
            const t=h*.2, y=1.05+t*(i+.5), w=[1.5,1.72,1.78,1.36][i];
            b(.1,y,cz+.12,.07,t-.05,w,sail);
            b(.1,y+t/2,cz+.12,.12,.06,w+.1,rib);
          }
        }
      }
      junk(71,48,62,1.05);
      junk(18,47,-52,1.15);
      junk(5,31,24,.9);
    }
  };
})();
