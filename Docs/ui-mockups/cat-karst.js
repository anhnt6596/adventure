// Two low riverbanks frame an S bend. The fishing jetty occupies the wide mouth.
const CatKarst = (() => {
  const banks = [
    [16,23,34,34],[14,24,33,35],[13,25,33,36],[12,25,32,36],
    [11,25,31,36],[10,25,30,35],[10,23,29,35],[9,21,27,34],
    [9,19,25,34],[8,17,23,33],[8,16,21,33],[8,15,20,32],
    [9,15,20,31],[9,16,21,31],[10,17,23,31],[11,18,24,30],
    [12,19,25,29],[14,19,26,29],[15,18,27,28]
  ];
  return {
    label:'Tam Cốc',
    land(x,y) {
      const r=banks[y-22];
      return !!r && ((x>=r[0] && x<=r[1]) || (x>=r[2] && x<=r[3]));
    },
    tier(x,y) {
      if (x<=15 && y<=28) return 1;
      if (x>=32 && y>=28) return 1;
      if (x>=24 && y>=32) return 1;
      return 0;
    },
    trails:[[[25,24],[25,27]],[[30,27],[32,27],[32,30],[29,30],[29,32]]],
    decorate({pivot,part,box,dressing,cellAt,used,key,rgb,footbridge,Wood,WoodDark,White,Gold}) {
      footbridge(52,55,60,55);
      const dark=rgb(0x536371), grey=rgb(0x839498), pale=rgb(0xadb9ac);
      const leaf=rgb(0x3b964f), lime=rgb(0x89ca48), moss=rgb(0x196648);
      function reserve(x,y,w,h) {
        for(let i=x-w;i<=x+w;i++) for(let j=y-h;j<=y+h;j++) used.add(key(i,j));
      }
      // Undercut limestone, pale vertical ribs and uneven hanging vegetation.
      function peak(x,y,w,h,yaw) {
        reserve(x,y,Math.ceil(w*.34),Math.ceil(w*.27));
        const p=pivot(dressing,cellAt(x,y),[0,yaw,0]);
        const block=(a,b,c,u,v,t,col)=>part(p,[a*w,b*h,c*w],[u*w,v*h,t*w],col);
        block(0,.104,0,.74,.235,.59,dark);
        block(0,.472,0,.96,.59,.78,grey).geometry=box;
        block(-.11,.80,0,.67,.35,.635,pale);
        block(.325,.46,-.24,.29,.53,.48,dark).geometry=box;
        block(-.19,.585,-.35,.32,.64,.21,pale).geometry=box;
        block(-.11,.98,0,.72,.07,.68,leaf);
        block(-.24,1.03,.066,.39,.072,.47,lime);
        block(.292,.78,.045,.43,.071,.68,moss);
        block(-.206,.9,-.344,.36,.072,.26,leaf);
        block(-.301,.843,-.456,.131,.15,.083,moss);
        block(.42,.733,-.346,.173,.056,.29,lime);
      }
      peak(13,31,8.1,15.8,14);
      peak(11,35,5.3,10,-17);
      peak(16,38,5.1,8.6,32);
      peak(27,35,9.4,16.3,-19);
      peak(23,33,5.1,9.6,17);
      peak(34,25,5.7,10.9,22);
      peak(31,32,4.4,6.9,11);

      // Narrow paddies separated by grassy dykes.
      const grain=rgb(0xffcc33), shoots=rgb(0xdedc42);
      function paddy(x,y,n) {
        reserve(x,y,1,n);
        const p=pivot(dressing,cellAt(x,y));
        part(p,[0,.046,0],[5.91,.12,n*4+1.86],leaf);
        for (let i=0;i<4;i++)
          part(p,[i*1.42-2.13,.148,0],[1.29,.12,n*4+1.47],i===1?shoots:grain);
      }
      paddy(18,28,1);
      paddy(22,27,0);
      paddy(28,30,0);
      paddy(14,26,1);

      // A cat in a straw hat rowing a shallow sampan down the bend.
      function ferry(x,z,yaw) {
        reserve(Math.floor(x/2),Math.floor(z/2),1,1);
        const p=pivot(dressing,[x,-.72,z],[0,yaw,0]);
        const b=(x,y,z,w,h,d,c,r=0)=>part(p,[x,y,z],[w,h,d],c,[0,0,r]);
        b(0,.031,0,1.17,.28,3.95,WoodDark);
        b(0,.17,0,.94,.052,3.6,Wood);
        for(const s of [-1,1]) {
          b(s*.534,.221,0,.118,.202,3.96,WoodDark);
          part(p,[0,.146,s*2.12],[.93,.24,.65],Wood,[-s*21,0,0]);
          b(s*.199,.99,.715,.13,.18,.16,White);
        }
        b(0,.454,.72,.48,.55,.42,moss);
        b(0,.824,.729,.581,.48,.52,White);
        for(const s of [-1,1]) b(s*.145,.8,.464,.06,.103,.041,WoodDark);
        b(0,1.072,.69,.87,.11,.79,Gold);
        b(0,1.17,.69,.49,.132,.46,Gold);
        b(.824,.406,.41,2.37,.085,.082,Wood,-27);
      }
      ferry(37,66,-9);
      ferry(48,60,-58);
    }
  };
})();
