// One facade atlas per village. The front occupies the left half, the three
// other walls share the right. Doorways, shutters and beams cost no extra faces.
const CatHomes = (() => {
  const facades = new Map();
  function facade(ctx, style) {
    if (facades.has(style)) return facades.get(style);
    const {T,Wall,Wood,WoodDark,White,CatRed,CatDark,Lamp,Glass,Gold,tint,rgb}=ctx;
    const cv=document.createElement('canvas');
    cv.width=256; cv.height=128;
    const g=cv.getContext('2d');
    const paint=(x,y,w,h,c)=>{
      g.fillStyle='#'+new T.Color(...c).getHexString();
      g.fillRect(x,y,w,h);
    };
    const dock=style==='harbor', sun=style==='dome';
    const frame=sun?rgb(0x214776):WoodDark, shutter=sun?rgb(0x169fb0):dock?White:CatRed;
    paint(0,0,256,128,dock?Wood:sun?White:Wall);
    if (dock) for (let y=0;y<128;y+=16) paint(0,y,256,3,tint(Wood,.54));
    for (const x of [0,128]) {
      if (!sun) for (const dx of [0,118]) paint(x+dx,0,10,128,frame);
      paint(x,0,128,14,frame);
      paint(x,110,128,18,sun?shutter:frame);
    }
    // Twin shutters on the back and a pair of small lantern windows by the door.
    for (const x of [26,102,172,212]) {
      const y=x<128?51:40;
      paint(x-13,y,26,39,frame);
      paint(x-9,y+4,18,30,x<128?Lamp:Glass);
      paint(x-9,y+16,18,4,frame);
      paint(x-14,y+37,28,5,shutter);
    }
    paint(41,43,46,70,frame);
    paint(46,49,36,61,sun?shutter:dock?CatDark:Wood);
    paint(62,49,4,61,frame);
    paint(68,86,6,8,Gold);
    if (dock) {
      // A striped valance on the shopfront and timber pilings against the dark base.
      for (let i=0;i<7;i++) {
        const x=8+i*16, fabric=i%2?White:rgb(0xe74129);
        paint(x,0,16,16,fabric);
        paint(x+2,16,12,4,fabric);
      }
      paint(0,114,256,14,rgb(0x302138));
      for (const x of [6,106,134,234]) paint(x,112,16,16,Wood);
    } else if (!sun) {
      for (const x of [22,106]) {
        paint(x-5,8,10,34,frame);
        paint(x-9,14,18,23,CatDark);
        paint(x-7,16,14,19,Lamp);
      }
    }
    paint(41,111,46,17,ctx.Stone);
    // Cat-head crest above the entrance.
    paint(52,23,24,15,shutter);
    for (const x of [52,69]) paint(x,17,7,7,shutter);
    const texture=new T.CanvasTexture(cv);
    texture.colorSpace=T.SRGBColorSpace;
    const material=new T.MeshLambertMaterial({map:texture,shadowSide:T.DoubleSide});
    const geometry=new T.BoxGeometry();
    const {uv,normal}=geometry.attributes;
    for (let i=0;i<uv.count;i++) {
      const front=normal.getZ(i)<0;
      uv.setX(i,((front?0:128)+1+(1-uv.getX(i))*126)/256);
    }
    // Both floor and ceiling are enclosed.
    const idx=geometry.index.array;
    geometry.setIndex([...idx.slice(0,12),...idx.slice(24)]);
    geometry.clearGroups();
    const entry={geometry,material};
    facades.set(style,entry);
    return entry;
  }

  function cottage(ctx,p,index,style) {
    const {part}=ctx;
    const h=(style==='harbor'?1.52:1.29)+[0,.18,.06,.26][index%4];
    function block(x,y,z,w,height,d,color,receive=true,angles) {
      const mesh=part(p,[x,y,z],[w,height,d],color,angles);
      mesh.receiveShadow=receive;
      return mesh;
    }
    const wall=block(0,h/2,0,1.58,h,1.38,ctx.Wall);
    const atlas=facade(ctx,style);
    wall.geometry=atlas.geometry;
    wall.material=atlas.material;
    return {block,y:h};
  }

  function ears(block,y,span,color) {
    for (const s of [-1,1])
      block(s*span,y+.085,0,.24,.31,.29,color,false,[0,0,s*19]);
  }
  return {
    tile:{
      label:'Ngói san hô',
      build(ctx,p,index) {
        const {CatRed,CatDark,tint}=ctx;
        const {block,y}=cottage(ctx,p,index,'tile');
        const roof=tint(CatRed,[1,.85,1.12][index%3]);
        block(0,y+.075,0,1.96,.15,1.86,CatDark);
        block(0,y+.255,0,1.76,.21,1.53,roof);
        block(0,y+.475,0,1.42,.23,1.04,roof);
        block(0,y+.68,0,1.18,.18,.55,CatDark);
        ears(block,y+.77,.44,CatRed);
      }
    },
    harbor:{
      label:'Nhà cảng cá',
      build(ctx,p,index) {
        const {Gold,CatRed,rgb}=ctx;
        const {block,y}=cottage(ctx,p,index,'harbor');
        const sail=index%3===1?CatRed:rgb(0x008e9b), navy=rgb(0x113358);
        block(0,y+.105,0,1.94,.21,1.84,navy);
        block(0,y+.395,0,1.78,.37,1.19,sail);
        block(0,y+.665,0,1.8,.17,.43,Gold);
        ears(block,y+.75,.62,navy);
      }
    },
    dome:{
      label:'Vòm nắng',
      build(ctx,p,index) {
        const {White,Gold,rgb}=ctx;
        const {block,y}=cottage(ctx,p,index,'dome');
        const blue=rgb([0x127ab2,0x119ead,0x31589d][index%3]);
        block(0,y+.095,0,1.81,.19,1.67,White);
        block(0,y+.31,0,1.35,.24,1.34,blue);
        block(0,y+.565,0,1.09,.27,1.08,blue);
        block(0,y+.81,0,.7,.22,.69,blue);
        block(0,y+1,0,.19,.16,.19,Gold,false);
        ears(block,y+.7,.45,Gold);
      }
    }
  };
})();
