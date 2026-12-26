// The river delta: flat green banks cut by canals, a floating market where they meet, houses on stilts, a bamboo
// pole bridge, lotus, rice, and a golden many-roofed temple behind.
const CatMekong = (() => {
  const main=[[15,23],[14,24],[13,24],[13,24],[13,24],[13,24],[14,24],[15,23]];             // rows 22..29
  const east=[[31,35],[30,36],[29,37],[29,37],[29,37],[29,36],[30,36],[30,35]];             // rows 23..30
  const back=[[14,31],[12,33],[11,34],[11,34],[12,33],[14,31]];                             // rows 33..38
  const inside=(rows,from,x,y)=>{const r=rows[y-from];return !!r && x>=r[0] && x<=r[1]};
  return {
    label:'Miền Tây', view:[47,2,-54,1.2],
    land:(x,y)=>inside(main,22,x,y)||inside(east,23,x,y)||inside(back,33,x,y),
    tier:()=>0,
    trails:[[[20,26],[20,29]],[[21,28],[24,28]],[[30,28],[33,28],[33,26]],[[20,33],[20,35],[23,35]]],
    decorate({pivot,part,dressing,cellAt,used,key,rgb,tint,house,footbridge,Wood,WoodDark,White,Gold,CatRed,CatDark,Lamp}) {
      const Sea=CatKit.sea;
      const bamboo=rgb(0xd2b65c), thatch=rgb(0xb98a4a), straw=rgb(0xe9cf86), leaf=rgb(0x3f9d4b), lime=rgb(0x86c948);
      const pink=rgb(0xff86ad), ink=rgb(0x332133);
      function reserve(x0,y0,x1=x0,y1=y0) {
        for(let x=x0;x<=x1;x++) for(let y=y0;y<=y1;y++) used.add(key(x,y));
      }
      const local=p=>(x,y,z,w,h,d,c,roll=0,yaw=0,tip=0)=>part(p,[x,y,z],[w,h,d],c,[tip,yaw,roll]);

      footbridge(50,57,60,57);
      // The bamboo bridge: one pole to walk on, one to hold, crossed legs down to the mud.
      {
        const b=local(pivot(dressing,[41,0,60])), rise=1.5;
        reserve(20,28,20,29); reserve(20,33,20,34);
        for(const k of [-1,1]) {
          const tip=k*Math.atan2(rise,3)*180/Math.PI, z=3+k*1.5;
          b(0,rise/2+.1,z,.3,.16,3.5,bamboo,0,0,tip);
          b(.5,rise/2+1.15,z,.1,.1,3.5,bamboo,0,0,tip);
        }
        for(const [z,y] of [[.3,.2],[1.7,.95],[4.3,.95],[5.7,.2]]) {
          for(const s of [-1,1]) b(s*.42,y-2,z,.14,4.6,.14,tint(bamboo,.8),s*13);
          b(.5,y+.5,z,.09,1.2,.09,bamboo);
        }
      }

      for(const [x,y] of [[15,27],[23,26],[32,29],[35,26],[13,35],[31,35],[27,36]]) {
        house(cellAt(x,y),0);
        reserve(x,y-1,x+1,y+1);
      }

      // Houses on stilts over the water, thatched, a jar for rain and a ladder down.
      function stilts(x,z,yaw,cloth) {
        const b=local(pivot(dressing,[x,Sea,z],[0,yaw,0]));
        for(const sx of [-1,1]) for(const sz of [-1,1]) b(sx*1.2,-.6,sz*1.1,.17,3.6,.17,WoodDark);
        b(0,1.22,-.2,3.1,.17,3.1,Wood);
        b(0,2.05,.3,2.3,1.5,1.7,tint(thatch,1.25));
        b(-.4,1.9,-.57,.6,1.2,.07,WoodDark);
        b(.55,2.15,-.57,.6,.56,.07,cloth);
        for(const s of [-1,1]) {
          b(s*.72,3.15,.2,1.95,.2,2.7,thatch,s*-34);
          b(s*1.42,1.75,-1.65,.09,.95,.09,WoodDark);
        }
        b(0,3.64,.2,.44,.2,2.8,tint(thatch,.72));
        b(1.12,1.58,-1.2,.46,.56,.46,rgb(0xa8553a));
        b(-.4,.55,-1.86,.62,1.5,.09,bamboo,0,0,14);
      }
      stilts(26.4,48.5,64,CatRed);
      stilts(56.4,51,-78,rgb(0x1b8d9c));
      stilts(32,64,8,Gold);
      stilts(59,64.5,-16,CatRed);

      // Market boats: eyes on the bow, a heap of one fruit, and the same fruit hung from a pole as the shop sign.
      function boat(x,z,yaw,fruit,roofed,scale=1) {
        const p=pivot(dressing,[x,Sea,z],[0,yaw,0]), b=local(p); p.scale.setScalar(scale);
        b(0,.12,0,1.4,.46,3.5,WoodDark);
        b(0,.36,0,1.56,.12,3.7,Wood);
        for(const s of [-1,1]) b(0,.36,s*2.05,1.12,.3,.9,s<0?CatRed:Wood,0,0,s*-20);
        for(const s of [-1,1]) b(s*.5,.44,-2.02,.16,.2,.4,White,0,0,20);
        b(0,.58,-.75,1.16,.42,1.2,fruit);
        b(.08,.88,-.75,.74,.28,.78,tint(fruit,1.2),0,18);
        b(.5,1.72,-1.48,.09,2.7,.09,bamboo);
        for(const [y,k] of [[2.9,1],[2.5,.85]]) b(.5,y,-1.48,.36*k,.3*k,.36*k,fruit,0,35);
        if(roofed) {
          for(const s of [-1,1]) b(s*.46,1.24,.75,.86,.12,1.6,thatch,s*-32);
          b(0,1.46,.75,.5,.12,1.66,tint(thatch,.8));
          for(const s of [-1,1]) b(s*.72,.72,.75,.08,.7,1.4,WoodDark);
        } else {
          // The boatwoman-cat under a straw hat.
          b(0,.76,.85,.56,.68,.46,[rgb(0x8c4fb0),rgb(0x2c8f8a),CatRed][Math.round(x+z)%3]);
          b(0,1.28,.83,.6,.48,.52,White);
          for(const s of [-1,1]) b(s*.15,1.3,.56,.07,.11,.04,ink);
          b(0,1.56,.83,1.06,.12,1.06,straw,0,22);
          b(0,1.68,.83,.62,.16,.62,straw,0,22);
          b(0,1.82,.83,.24,.16,.24,straw,0,22);
          b(.9,.62,1.1,1.9,.08,.09,Wood,-24);
        }
      }
      const melon=rgb(0x3e9b4f), mango=rgb(0xffc533), dragon=rgb(0xf0417c), orange=rgb(0xff8a2b), pine=rgb(0xd99a2e);
      boat(53,45,24,mango,false,1.15);
      boat(57,41.5,-38,dragon,true,1.2);
      boat(51.5,38.5,68,melon,false,1.1);
      boat(62,39,12,orange,false,1.15);
      boat(56.5,35.5,82,pine,true,1.15);
      boat(53.5,53,-8,dragon,false);
      boat(24,62.5,78,melon,false);
      boat(50,63,96,orange,true);

      // Rice in the back fields and on the east bank.
      function paddy(x0,y0,x1,y1) {
        reserve(x0,y0,x1,y1);
        const w=(x1-x0+1)*2, d=(y1-y0+1)*2, b=local(pivot(dressing,[x0*2+w/2,0,y0*2+d/2]));
        b(0,.05,0,w-.1,.1,d-.1,leaf);
        const n=Math.round(w/1.5);
        for(let i=0;i<n;i++) b((i+.5)*(w-.4)/n-(w-.4)/2,.15,0,(w-.4)/n-.16,.14,d-.5,i%3===1?rgb(0xdedc42):rgb(0xffcc33));
      }
      paddy(15,34,18,37); paddy(28,33,30,34); paddy(28,37,30,38); paddy(31,24,33,25); paddy(34,28,35,29); paddy(17,28,18,29);

      // Lotus pond by the base, and lotus along the back canal.
      function lotus(b,x,y,z,s) {
        b(x,y,z,s,.07,s*.9,leaf,0,x*50);
        b(x+s*.8,y,z+.35*s,s*.7,.07,s*.7,lime,0,z*40);
        b(x+.1,y+.3*s,z,.42*s,.36*s,.42*s,pink,0,45);
        b(x+.1,y+.42*s,z,.24*s,.34*s,.24*s,White,0,20);
      }
      {
        reserve(14,24,16,25);
        const b=local(pivot(dressing,[31,0,50]));
        b(0,.05,0,5.4,.1,3.5,rgb(0xcaa36a));
        b(0,.09,0,4.9,.1,3,rgb(0x2e9fa6));
        for(const [x,z,s] of [[-1.7,-.7,.95],[-.3,.6,1.1],[1.2,-.5,1]]) lotus(b,x,.18,z,s);
      }
      {
        const b=local(pivot(dressing,[0,Sea+.1,0]));
        for(const [x,z,s] of [[36,62,1.2],[45.5,61.8,1.1],[47.6,64.2,1],[37.6,64.4,1],[28.4,46,1.1]]) lotus(b,x,0,z,s);
      }

      // Water coconut: stiff fronds fanned straight out of the shallows.
      for(const [x,z] of [[25.2,55],[27.6,44],[50.4,50],[57.4,46],[58,59],[75.4,50],[26,66],[47.4,59.4],[69.5,66]]) {
        const p=pivot(dressing,[x,Sea-.3,z],[0,x*37,0]);
        for(const [yaw,lean,h] of [[0,17,3.1],[125,22,2.7],[240,27,2.9]]) {
          const q=pivot(pivot(p,[0,0,0],[0,yaw,0]),[0,0,0],[0,0,-lean]);
          part(q,[0,h/2,0],[.62,h,.1],yaw===125?lime:leaf);
        }
      }

      // The temple: three steep golden roofs one inside the other, curling horns, a spire, a stair with guardian cats.
      {
        reserve(22,33,25,37);
        const p=pivot(dressing,[48,0,72]), b=local(p), roof=rgb(0xe8662b), trim=rgb(0xffc93c), wall=rgb(0xfff0c9);
        b(0,.3,0,7.4,.6,6.2,rgb(0xd9b98a));
        b(0,.78,.1,6.4,.4,5.2,wall);
        b(0,2.1,.4,4.6,2.4,3.7,wall);
        for(const x of [-2.7,-1.35,1.35,2.7]) b(x,2.05,-2.15,.34,2.3,.34,trim);
        b(0,1.85,-1.5,1.1,1.9,.12,CatDark);
        b(0,2.95,-1.5,1.4,.3,.16,trim);
        b(0,3.35,-.1,6.4,.24,5.2,trim);
        for(const [w,y,d,h] of [[3.9,4.1,5,.26],[2.9,5.1,4,.26],[1.9,6,3,.24]]) {
          for(const s of [-1,1]) {
            b(s*w*.4,y,0,w*.98,h,d,roof,s*-42);
            b(s*w*.76,y-w*.3,-d/2,.2,.85,.2,trim,s*-28);
          }
          b(0,y+w*.31,0,.3,.24,d+.24,trim);
        }
        b(0,4.35,-1.9,2.2,1.5,.14,trim,45);
        b(0,4.3,-2,.8,.8,.12,CatRed,45);
        b(0,7,0,.9,.6,.9,trim);
        b(0,7.6,0,.56,.7,.56,trim,0,45);
        b(0,8.5,0,.24,1.3,.24,trim);
        for(const s of [-1,1]) b(s*.42,7.4,0,.24,.5,.26,CatRed,s*-16);
        for(let i=0;i<3;i++) b(0,.16+i*.22,-3.85+i*.36,1.9,.32+i*.02,.42,wall);
        for(const s of [-1,1]) {
          b(s*1.5,.86,-3.3,.6,.7,.7,trim);
          b(s*1.5,1.46,-3.42,.56,.52,.5,trim);
          for(const k of [-1,1]) b(s*1.5+k*.17,1.8,-3.4,.16,.24,.18,trim,k*-14);
        }
      }
    }
  };
})();
