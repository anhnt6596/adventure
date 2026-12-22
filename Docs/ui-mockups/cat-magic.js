// A low western landing and a curling shelf climbing clockwise around the spore tower.
const CatMagic = (() => {
  const shore = [
    [17,22],[16,23],[16,25],[16,27],[17,30],[18,34],[21,35],[23,36],
    [24,37],[25,37],[25,36],[26,36],[27,35],[27,34],[29,33],[30,31]
  ];
  return {
    label:'Rừng Nấm Mơ',
    land(x,y) {
      const row = shore[y-22];
      return !!row && x>=row[0] && x<=row[1];
    },
    tier(x,y) {
      if (x<=24) return 0;
      if (x<29) return Math.min(2, x-24);
      if (y<=27) return 3;
      if (y<=29 || x>=36) return 4;
      if (x>=34 || y>=35) return 5;
      return 6;
    },
    trails:[[[24,24],[24,27],[34,27],[34,33],[31,33]]],
    decorate({part,pivot,box,dressing,cellAt,used,key,rgb,tint,White,Gold}) {
      const stem=rgb(0xffe1b9), gills=rgb(0xffb287), coral=rgb(0xf33468);
      const plum=rgb(0x8c52eb), aqua=rgb(0x13b6bd), ink=rgb(0x432548);
      function mushroom(x,y,s,cap,angle,queen=false) {
        const p=pivot(dressing,cellAt(x,y),[0,angle,0]);
        p.scale.setScalar(s);
        const clear=s>2?1:0;
        for(let a=-clear;a<=clear;a++) for(let b=-clear;b<=clear;b++)
          used.add(key(x+a,y+b));
        const block=(cx,h,z,w,t,d,c,roll=0)=>part(p,[cx,h,z],[w,t,d],c,[0,0,roll]);
        block(0,.68,0,.96,1.42,.89,stem);
        const underside=block(0,1.36,0,1.86,.24,1.64,gills);
        const brim=block(0,1.58,0,2.48,.33,2.21,cap);
        if (s>=1.8) underside.geometry=brim.geometry=box;
        block(0,1.89,0,1.92,.32,1.74,tint(cap,1.14));
        block(0,2.16,0,1.17,.25,1.04,tint(cap,1.4));
        // Ivory growths stand proud of the rim. The tallest cap sprouts ears.
        block(-.63,2.047,-.52,.32,.12,.3,White);
        block(.73,1.88,-.86,.21,.19,.11,White);
        if (!queen) return;
        block(.28,2.29,.19,.34,.085,.29,White);
        block(-.39,1.89,.864,.27,.21,.09,White);
        for(const side of [-1,1]){
          block(side*.69,2.22,0,.32,.58,.45,ink,-side*17);
          block(side*.71,2.29,-.226,.15,.27,.045,gills,-side*17);
          block(side*.245,.83,-.45,.09,.19,.044,ink);
          block(side*.333,.69,-.455,.132,.07,.04,coral);
          block(side*.444,.415,-.4,.22,.25,.28,White);
        }
        block(0,.734,-.463,.102,.076,.05,ink);
        block(0,.405,-.45,.68,.1,.12,coral);
        block(0,.34,-.53,.173,.18,.13,Gold);
      }
      mushroom(31,31,4.1,coral,10,true);
      mushroom(27,32,2.55,plum,-13);
      mushroom(36,30,1.8,aqua,23);
      mushroom(29,28,1.1,aqua,7);
      mushroom(26,26,.86,coral,-18);
      mushroom(25,26,.48,plum,21);
      mushroom(33,35,1.34,plum,-12);
      mushroom(22,28,1.05,aqua,19);
      mushroom(21,28,.54,coral,-7);
      // Scattered luminous spores trace the wind around the crown.
      const halo=pivot(dressing,cellAt(31,31));
      for (let i=0;i<13;i++) {
        const a=i*2.4, r=6.4+i%3, w=.19+.1*(i%4);
        part(halo,[Math.cos(a)*r,2.4+i*.63,Math.sin(a)*r],[w,w,w],i%2?Gold:White,[26,45,20]);
      }
      return {halo};
    }
  };
})();
