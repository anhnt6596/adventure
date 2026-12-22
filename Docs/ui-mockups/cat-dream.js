// A horseshoe of high ground wraps around an open lagoon west of the landing.
const CatDream = (() => {
  const rows = [
    [[17,22]], [[16,23]], [[2,3],[16,24]], [[1,4],[15,24]],
    [[1,4],[15,23]], [[0,4],[16,23]], [[0,5],[15,22]], [[0,5],[14,21]],
    [[1,6],[12,21]], [[1,7],[10,20]], [[2,19]], [[2,18]],
    [[3,17]], [[5,16]], [[6,14]], [[9,12]]
  ];
  function tier(x,y) {
    if (x>=14) return Math.min(4, Math.max(0, y-27));
    if (x>=8) return 4 + Math.max(0, Math.min(3,y-33)-Math.floor(Math.abs(x-10)/2));
    return Math.max(0, Math.min(4,y-25) - (x<3 ? 1 : 0));
  }
  function decorate({T,box,dressing,pivot,part,White,Gold,Lamp,rgb,used,key}) {
    // Flying objects show their undersides in the docking shot.
    const closed=box || new T.BoxGeometry();
    const sky=(p,at,size,color,angles)=>{
      const m=part(p,at,size,color,angles);
      m.geometry=closed;
      m.receiveShadow=false;
    };
    const cloud=rgb(0xc9ebff), blue=rgb(0x3976cb), fin=rgb(0x2153a1);
    const mist=rgb(0x88deff), ink=rgb(0x131e45), rose=rgb(0xff8caa);
    // Taper the moon at both tips. Slightly different depths keep adjoining
    // segments off one another's face planes.
    const moon=pivot(dressing,[14,10.6,57.8],[0,12,-21]);
    const amber=Gold.map(v=>v*1.35),sun=Lamp.map(v=>v*1.5);
    for(let i=-6;i<=6;i++){
      const a=i*18, t=a*Math.PI/180, f=1-Math.abs(i)/7;
      sky(moon,[-7.7*Math.cos(t),7.7*Math.sin(t),0],
        [.2+1.88*f,2.59,.4+.87*f],i%2 ? amber : sun,[0,0,-a]);
    }
    for(const [x,y,z,s] of [[21.8,18.4,56,1.3],[23,14.7,57,.68],[11,14.8,55,.45],
        [26,11,57,.83],[5,16,54,.71],[8,6,51,.55]]){
      sky(dressing,[x,y,z],[s*.78,s*.78,s*.75],sun,[0,0,45]);
      sky(dressing,[x,y,z],[s*.23,s*1.92,s*.27],amber);
    }
    for(const [x,y,z,s] of [[8,6,56,1.25],[20,5,53,.89]]){
      const p=pivot(dressing,[x,y,z]);
      p.scale.setScalar(s);
      sky(p,[0,0,0],[5.7,.82,2.1],cloud);
      sky(p,[-.6,.6,.12],[2.23,1.26,1.88],White);
      sky(p,[1.34,.4,-.21],[1.72,.76,1.47],White);
    }
    // Leave the crescent visible from the back of the headland.
    for(let y=26;y<=31;y++) for(let x=2;x<=5;x++) used.add(key(x,y));
    const whale=pivot(dressing,[16,10,54],[0,29,5]);
    whale.name='CloudWhale';
    const piece=(at,size,color,rotation)=>sky(whale,at,size,color,rotation);
    piece([.88,.2,0],[5.14,2.91,3.8],blue);
    piece([1,-1.26,0],[4.93,1.05,3.49],White);
    piece([.87,1.64,0],[4.2,.75,3.15],mist);
    piece([-2.51,.11,0],[1.97,2.26,2.88],blue,[0,0,-8]);
    piece([-2.39,-.94,0],[1.98,.81,2.45],cloud,[0,0,-11]);
    piece([-4.05,.58,0],[2.08,1.32,1.42],blue,[0,0,-22]);
    piece([-5.1,1.4,0],[1.46,.94,.91],fin,[0,0,-55]);
    for(const s of [-1,1]){
      piece([-5.66,2.08,s*.97],[1.72,.53,2.24],blue,[s*-22,s*24,0]);
      piece([-.12,-.76,s*2.39],[1.39,.52,2.27],fin,[s*29,-s*24,0]);
      piece([2.23,2.02,s*1.27],[.95,1.3,1.09],blue,[-s*12,0,-6]);
      piece([2.73,2.15,s*1.24],[.16,.65,.64],rose,[-s*12,0,-6]);
      piece([3.45,.12,s*1.02],[.15,.61,.44],ink);
      piece([3.46,-.33,s*1.4],[.12,.24,.57],rose);
      piece([.78,.73,s*1.91],[.58,.58,.11],Lamp,[0,0,45]);
      piece([-.05,.44,s*1.92],[.29,.29,.13],mist,[0,0,45]);
      piece([3.46,-.72,s*.27],[.14,.13,.65],ink,[s*15,0,0]);
    }
    piece([3.49,-.45,0],[.18,.23,.34],rose);
    return {whale};
  }
  return {
    label:'Vịnh Cá Mây',
    land:(x,y)=>!!rows[y-22]?.some(([l,r])=>x>=l && x<=r),
    tier, decorate,
    trails:[[[16,24],[16,31],[13,31],[13,33],[3,33],[3,25]]]
  };
})();
