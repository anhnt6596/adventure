// The central 8 x 8 cells form one 16-unit cube. Adjacent cubes share walls.
const CatCube = (() => {
  const blocks=[
    [8,26,8,11],[4,26,4,5],[8,34,4,5],[12,34,4,8],
    [16,30,4,6],[16,26,4,0],[20,26,4,0],[20,30,4,3],
    [16,22,4,0],[20,22,4,0],[24,22,4,0],[24,26,4,4],
    [12,22,4,2],[8,22,4,0],[4,30,4,3],[16,34,4,4]
  ];
  const cell=(x,y)=>blocks.find(([a,b,n])=>x>=a&&x<a+n&&y>=b&&y<b+n);
  return {
    label:'Đảo Mèo Khối',
    land:(x,y)=>!!cell(x,y),tier:(x,y)=>cell(x,y)?.[3]||0,
    decorate({dressing,part,box,Grass,Gold,TierH,rgb,tint,used,key,pivot}){
      const h=11*TierH, teal=rgb(0x195066), jade=rgb(0x32bfa6), pink=rgb(0xff8776),
        dark=rgb(0x102942), ivory=rgb(0xffecb8);
      const stone=pivot(dressing,[24,0,52]);
      const b=(x,y,z,w,t,d,c)=>part(stone,[x,y,z],[w,t,d],c);
      // Crown, moss rim and stone ears, with the upper village between them.
      b(0,h-.42,8,16.28,.88,16.28,Grass);
      b(0,h-1.04,8,16.14,.4,16.14,teal);
      for(let x=8;x<16;x++)for(let y=26;y<=28;y++)used.add(key(x,y));
      for(const s of [-1,1]){
        b(s*5.85,h+1.42,1.79,3.97,2.85,3.92,teal);
        b(s*6.56,h+3.46,1.77,2.51,1.32,3.89,jade);
        b(s*5.94,h+1.42,-.21,2.23,1.94,.34,pink);
        b(s*3.7,10,-.23,2.25,3.16,.56,dark);
        b(s*3.5,10.83,-.54,.92,.96,.18,ivory);
        b(s*5.69,7.31,-.26,2.52,.83,.7,pink);
        b(s*1.31,7.1,-.41,2.64,2.27,1.06,ivory);
        b(s*1.09,6.36,-1.02,1.62,.34,.22,teal);
        for(const side of [-1,1])for(let j=0;j<3;j++){
          const drop=1+((j*5+s+side+4)%4)*.72;
          b(s*8.16,h-drop*.5-.21,8+side*(j*1.2+4.1),.51,drop,.94,j%2?jade:Grass);
        }
      }
      b(0,7.83,-1,1.46,.86,.58,dark);
      b(0,6.99,-1.04,.38,1.23,.27,teal);
      b(0,12.91,-.17,1.48,1.46,.45,Gold);
      // Three pieces have broken loose, exposing smaller bright cores.
      const shards=pivot(dressing,[9,10,48]);
      for(const [x,y,z,n] of [[0,0,0,3.3],[3,3,1,1.56],[-3,4,1,.97]]){
        part(shards,[x,y,z],[n,n,n],teal,[14,27,8]).geometry=box;
        part(shards,[x,y,z],[n*.58,n*1.06,n*.58],Gold,[14,27,8]).geometry=box;
      }
      return {shards};
    }
  };
})();
