// One facade atlas per village. The front occupies the left half, the three
// other walls share the right. Doorways, shutters and beams cost no extra faces.
const CatHomes = (() => {
  const facades = new Map();
  function facade(ctx, style) {
    if (facades.has(style)) return facades.get(style);
    const {T,Wall,Wood,WoodDark,White,CatRed,CatDark,Lamp,Glass,Gold,tint,rgb}=ctx;
    const cv=document.createElement('canvas');
    cv.width=256; cv.height=128;
    const g=cv.getContext('2d', { willReadFrequently: true });
    const paint=(x,y,w,h,c)=>{
      g.fillStyle='#'+new T.Color(...c).getHexString();
      g.fillRect(x,y,w,h);
    };
    const dock=style==='harbor', sun=style==='dome';
    const wash={ochre:[0xf3bd4b,0x2b7f86],sky:[0x86bfca,0xf4ead2]}[style]?.map(c=>rgb(c));
    const frame=sun?rgb(0x214776):WoodDark, shutter=wash?wash[1]:sun?rgb(0x169fb0):dock?White:CatRed;
    paint(0,0,256,128,wash?wash[0]:dock?Wood:sun?White:Wall);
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
    const upper=geometry.clone();
    for (let i=0;i<uv.count;i++) if (normal.getZ(i)<0) upper.attributes.uv.setX(i,uv.getX(i)+.5);
    const entry={geometry,upper,material};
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
  // Every house stands on the same plot (within 1.96 x 1.92, door toward -z), so any one can take any place.
  function parts(ctx,p,index,style,skin) {
    const {part}=ctx, atlas=facade(ctx,style);
    const block=(x,y,z,w,h,d,color,angles)=>{
      const mesh=part(p,[x,y,z],[w,h,d],color,angles);
      mesh.receiveShadow=Math.min(w,d)>.9;
      return mesh;
    };
    // y: the wall's foot. An upper floor has windows all round and no door.
    const wall=(x,y,z,w,h,d,upper)=>{
      const mesh=block(x,y+h/2,z,w,h,d,ctx.Wall);
      mesh.geometry=upper?atlas.upper:atlas.geometry;
      mesh.material=atlas.material;
      mesh.receiveShadow=true;
    };
    // A stuffed or blown-up block: three crossed boxes soften its edges.
    const puff=(x,y,z,w,h,d,c)=>{
      block(x,y,z,w,h*.68,d*.74,c);
      block(x,y,z,w*.76,h,d*.72,c);
      block(x,y,z,w*.78,h*.7,d,c);
    };
    // x, y: the middle of its foot; z: the wall it stands on.
    const door=(x,y,z,w,h,c,frame)=>{
      block(x,y+h/2+.04,z-.02,w+.16,h+.08,.08,frame);
      block(x,y+h/2,z-.05,w,h,.08,c);
    };
    const pane=(x,y,z,w,h,c,frame)=>{
      block(x,y,z-.02,w+.12,h+.12,.06,frame);
      block(x,y,z-.05,w,h,.06,c);
    };
    const fur=[ctx.White,ctx.Gold,ctx.rgb(0x8c8492),ctx.rgb(0xd98a4c)][index%4];
    return {...ctx,...skin,block,wall,puff,door,pane,fur,Ink:ctx.rgb(0x332133),Pink:ctx.rgb(0xff8f8f)};
  }
  function tower({block,wall,eave,roof,ridge,trim}) {
    wall(0,0,0,1.58,1.16,1.38);
    block(0,1.23,0,1.94,.14,1.8,eave);
    block(0,1.36,0,1.7,.13,1.54,roof);
    wall(0,1.42,0,1.12,.96,1,true);
    block(0,2.44,0,1.5,.13,1.38,eave);
    block(0,2.6,0,1.28,.2,1.1,roof);
    block(0,2.79,0,.86,.19,.66,ridge);
    for(const s of [-1,1]) block(s*.34,2.88,0,.24,.34,.29,trim,[0,0,s*19]);
  }
  function catHead({block,fur,tint,trim,Lamp,Wood,WoodDark,Ink,Pink}) {
    const pale=tint(fur,1.12);
    block(0,.76,0,1.72,1.52,1.5,fur);
    block(0,1.58,0,1.46,.14,1.24,pale);
    block(0,.1,0,1.8,.2,1.58,trim);
    for(const s of [-1,1]) {
      block(s*.54,1.8,.05,.52,.62,.5,fur,[0,0,s*-14]);
      block(s*.54,1.78,-.21,.28,.36,.06,Pink,[0,0,s*-14]);
      block(s*.46,1.08,-.76,.36,.38,.06,Lamp);
      block(s*.46,1.08,-.795,.11,.38,.04,Ink);
      for(const j of [0,1]) block(s*.68,.72-j*.15,-.765,.3,.045,.04,WoodDark,[0,0,s*(j?8:-6)]);
    }
    block(0,.4,-.77,.56,.62,.08,WoodDark);
    block(0,.36,-.81,.42,.54,.06,Wood);
    block(0,.82,-.8,.24,.15,.12,Pink);
  }
  function shop({block,wall,eave,roof,Wood,WoodDark,White,Ink,rgb,tint}) {
    const fish=rgb(0x70cfe2);
    wall(0,0,.06,1.58,1.34,1.26);
    block(0,1.41,.06,1.82,.15,1.5,eave);
    block(0,1.53,.06,1.6,.1,1.28,roof);
    for(let i=-2;i<=2;i++) block(i*.36,1.1,-.75,.36,.07,.46,i%2?White:roof,[-24,0,0]);
    for(const s of [-1,1]) block(s*.84,.51,-.9,.07,1.02,.07,WoodDark);
    block(-.5,.24,-.79,.6,.48,.26,Wood);
    for(const s of [-1,1]) block(-.5+s*.14,.53,-.79,.2,.12,.22,s>0?fish:rgb(0xff9c73));
    // The sign: a fish on two posts.
    for(const s of [-1,1]) block(s*.3,1.72,-.2,.08,.34,.08,WoodDark);
    block(-.06,2.05,-.2,.98,.44,.22,fish);
    block(-.06,1.9,-.2,.7,.2,.24,tint(White,.96));
    for(const s of [-1,1]) block(.56,2.05+s*.13,-.2,.36,.17,.16,fish,[0,0,s*34]);
    block(-.38,2.12,-.32,.1,.12,.04,Ink);
  }
  function gable({block,wall,roof,ridge,Wall,WoodDark,Lamp,Stone,StoneDark}) {
    wall(0,0,0,1.58,1.12,1.38);
    block(0,1.24,0,1.28,.26,1.34,Wall);
    block(0,1.48,0,.7,.26,1.3,Wall);
    for(const s of [-1,1]) block(s*.48,1.43,0,1.16,.14,1.86,roof,[0,0,s*-38]);
    block(0,1.84,0,.28,.17,1.92,ridge);
    block(0,1.36,-.69,.36,.36,.05,WoodDark,[0,0,45]);
    block(0,1.36,-.72,.25,.25,.05,Lamp,[0,0,45]);
    block(.52,1.72,.4,.3,.86,.3,Stone);
    block(.52,2.19,.4,.4,.12,.4,StoneDark);
  }
  function cardboard({block,fur,tint,trim,White,Ink,Pink,rgb}) {
    const card=rgb(0xd09a5c), fold=tint(card,1.16), dark=rgb(0x5e3a24);
    block(0,.62,0,1.6,1.24,1.4,card);
    block(0,1.245,0,1.48,.02,1.28,dark);
    for(const s of [-1,1]) {
      block(s*.855,1.45,0,.06,.46,1.34,fold,[0,0,s*-15]);
      block(s*.807,.62,0,.02,1.24,.26,rgb(0xf2d9a4));
    }
    block(0,1.46,.77,1.5,.5,.06,fold,[18,0,0]);
    block(0,1.02,-.745,1.52,.46,.06,fold,[5,0,0]);
    block(0,.35,-.705,.54,.7,.03,dark);
    block(0,.98,-.785,.2,.17,.03,trim);
    for(const j of [-1,0,1]) block(j*.13,1.13-Math.abs(j)*.03,-.775,.085,.09,.03,trim);
    // The owner looks out over the edge.
    block(0,1.56,-.12,.78,.64,.62,fur);
    for(const s of [-1,1]) {
      block(s*.26,1.96,-.12,.22,.28,.26,fur,[0,0,s*-14]);
      block(s*.19,1.6,-.44,.1,.16,.04,Ink);
      block(s*.27,1.29,-.66,.2,.14,.3,White);
    }
    block(0,1.47,-.44,.12,.08,.05,Pink);
  }
  function yarn({block,wall,eave,roof,tint,Wood,Gold}) {
    const lit=tint(roof,1.28), deep=tint(roof,.74);
    wall(0,0,0,1.58,1.1,1.38);
    block(0,1.18,0,1.9,.16,1.76,eave);
    block(0,1.86,0,1.4,.76,1.4,roof);
    block(0,1.86,0,1.06,1.32,1.06,roof,[0,12,0]);
    block(0,1.86,0,1.2,1.06,1.2,roof,[0,-8,0]);
    for(const [w,c,a] of [[1.45,lit,[17,8,14]],[1.43,deep,[-22,30,-12]],[1.41,lit,[4,-20,-30]]])
      block(0,1.86,0,w,.1,w,c,a);
    for(const s of [-1,1]) {
      block(s*.3,2.58,.1,.07,1,.07,Wood,[0,0,s*-30]);
      block(s*.56,3.02,.1,.17,.17,.17,Gold,[0,0,s*-30]);
    }
  }
  function fish({block,wall,eave,roof,ridge,tint,White,Ink}) {
    wall(0,0,0,1.58,1.16,1.38);
    block(0,1.23,0,1.9,.14,1.72,eave);
    block(-.08,1.62,0,1.3,.64,1.08,roof);
    block(-.78,1.57,0,.24,.42,.86,tint(roof,1.2));
    block(-.08,1.36,0,1.12,.14,1.16,White);
    block(-.12,2,0,.86,.16,.76,tint(roof,1.14));
    block(-.05,2.18,0,.52,.3,.14,ridge,[0,0,-10]);
    for(const s of [-1,1]) {
      block(.76,1.64+s*.2,0,.42,.24,.5,ridge,[0,0,s*38]);
      block(-.5,1.72,s*.55,.24,.24,.05,White);
      block(-.53,1.72,s*.58,.12,.14,.05,Ink);
      block(.06,1.56,s*.6,.34,.2,.13,ridge,[0,0,-16]);
      for(const j of [0,1]) block(.3+j*.18,1.72-j*.06,s*.55,.05,.3,.04,tint(roof,.76));
    }
  }
  function catTree({block,wall,roof,fur,tint,trim,Wall,Wood,Pink,Ink,rgb}) {
    const rope=rgb(0xe2c48e), wound=tint(rope,.78);
    block(0,.09,0,1.8,.18,1.6,Wood);
    wall(.32,.18,0,1.1,.92,1.16);
    block(.3,1.16,0,1.3,.13,1.42,roof);
    block(-.58,1.06,.2,.34,1.78,.34,rope);
    for(let i=0;i<5;i++) block(-.58,.38+i*.35,.2,.38,.08,.38,wound);
    block(.5,1.56,.32,.26,.68,.26,rope);
    block(-.1,1.97,.1,1.6,.14,1.24,roof);
    block(-.1,2.1,.1,1.24,.14,.92,Wall);
    // Asleep on the top cushion.
    block(.06,2.31,.14,.68,.32,.5,fur);
    block(-.34,2.36,.02,.42,.36,.42,fur);
    for(const s of [-1,1]) block(-.34+s*.13,2.58,.04,.14,.16,.16,fur,[0,0,s*-14]);
    for(const s of [-1,1]) block(-.34+s*.1,2.37,-.2,.1,.035,.03,Ink);
    block(-.34,2.3,-.2,.07,.05,.04,Pink);
    block(.42,2.24,-.16,.42,.14,.14,tint(fur,.86),[0,22,0]);
    block(-.62,1.62,-.44,.03,.58,.03,Wall);
    block(-.62,1.27,-.44,.22,.22,.22,trim,[0,30,0]);
  }
  function porch({block,wall,eave,roof,ridge,trim,Wood,Lamp,Stone}) {
    block(0,.07,-.1,1.9,.14,1.7,Stone);
    wall(0,.14,.2,1.5,1.08,1.06);
    for(const s of [-1,1]) {
      block(s*.8,.68,-.76,.14,1.08,.14,trim);
      block(s*.52,1.02,-.8,.2,.26,.2,Lamp);
    }
    block(0,1.29,0,1.96,.15,1.86,eave);
    block(0,1.46,.05,1.72,.2,1.52,roof);
    block(0,1.7,.1,1.36,.3,1.02,roof);
    block(0,1.94,.1,1.56,.16,.4,ridge);
    // The moon over the door.
    for(const a of [0,45]) block(0,1.68,-.48,.44,.44,.12,Wood,[0,0,a]);
    for(const a of [0,45]) block(0,1.68,-.54,.31,.31,.08,Lamp,[0,0,a]);
    for(const s of [-1,1]) block(s*.64,2.08,.1,.22,.3,.28,trim,[0,0,s*19]);
  }
  function boat({block,wall,eave,roof,ridge,Wood,WoodDark,White,tint}) {
    wall(0,0,.04,1.56,1.12,1.3);
    // A hull turned over for a roof, its bow above the door.
    block(0,1.2,.06,1.94,.18,1.6,White);
    block(0,1.42,.06,1.8,.3,1.5,roof);
    block(0,1.69,.08,1.4,.26,1.36,roof);
    block(0,1.9,.1,.84,.2,1.18,tint(roof,1.14));
    block(0,2.05,.04,.16,.18,1.72,ridge);
    block(0,1.6,-.8,.2,.84,.18,ridge,[14,0,0]);
    // An oar by the door and a barrel.
    block(.66,.72,-.76,.08,1.42,.08,Wood,[-9,0,-6]);
    block(.72,1.3,-.67,.22,.42,.06,White,[-9,0,-6]);
    block(-.6,.25,-.76,.4,.5,.34,Wood);
    block(-.6,.25,-.76,.43,.1,.37,WoodDark);
  }
  function minaret({block,wall,roof,ridge,trim,White,tint}) {
    wall(-.18,0,.08,1.4,1.14,1.3);
    block(-.18,1.2,.08,1.56,.14,1.46,White);
    block(-.3,1.4,.08,.9,.28,.98,roof);
    block(-.3,1.6,.08,.58,.18,.64,tint(roof,1.15));
    // The tower at the corner.
    block(.56,1.12,-.3,.68,2.24,.68,White);
    block(.56,1.34,-.3,.72,.1,.72,roof);
    block(.56,1.82,-.65,.24,.42,.05,roof);
    block(.56,2.3,-.3,.86,.14,.86,trim);
    block(.56,2.5,-.3,.64,.28,.64,roof);
    block(.56,2.72,-.3,.38,.2,.38,tint(roof,1.15));
    for(const s of [-1,1]) block(.56+s*.23,2.78,-.3,.14,.28,.18,ridge,[0,0,s*-16]);
  }
  function terrace({block,wall,roof,ridge,White,Wood,Stone,CatRed,rgb,tint}) {
    wall(0,0,0,1.6,1.14,1.42);
    block(0,1.2,0,1.76,.13,1.58,White);
    for(const s of [-1,1]) block(s*.83,1.35,0,.1,.2,1.58,White);
    block(0,1.35,.74,1.6,.2,.1,White);
    // A sun roof on poles over cushions, and a potted palm.
    for(const x of [-.7,.3]) for(const z of [-.5,.5]) block(x,1.72,z,.07,.92,.07,Wood);
    for(let i=0;i<4;i++) block(-.62+i*.28,2.2,0,.28,.07,1.3,i%2?White:roof,[0,0,-5]);
    block(-.2,1.36,.3,.8,.18,.42,ridge);
    block(-.2,1.5,.44,.72,.2,.14,tint(roof,1.2));
    block(.6,1.4,-.5,.28,.28,.28,CatRed);
    for(const a of [0,60,120]) block(.6,1.72,-.5,.64,.08,.16,rgb(0x3fae5a),[0,a,16]);
    block(.6,1.6,-.5,.1,.3,.1,Wood);
  }
  function twin({block,wall,roof,ridge,trim,White,tint}) {
    wall(0,0,.06,1.62,.98,1.4);
    block(0,1.04,.06,1.84,.14,1.6,White);
    for(const s of [-1,1]) {
      const c=s>0?roof:tint(roof,1.18);
      block(s*.45,1.26,.1,.8,.32,1,c);
      block(s*.45,1.5,.1,.62,.22,.76,c);
      block(s*.45,1.68,.1,.36,.16,.44,c);
      block(s*.45,1.82,.1,.14,.16,.14,ridge);
    }
    // An arched porch with a gold ear at each side.
    for(const s of [-1,1]) block(s*.5,.5,-.76,.16,1,.18,White);
    block(0,1.06,-.76,1.24,.2,.22,White);
    block(0,1.22,-.76,.7,.16,.2,roof);
    for(const s of [-1,1]) block(s*.5,1.28,-.76,.17,.26,.18,trim,[0,0,s*-14]);
  }
  // ---- Egypt: sandstone, lapis and gold ----
  function pyramid({block,door,Sand,Dune,Lapis,Gold,Ink}) {
    for(let i=0;i<5;i++) block(0,.2+i*.4,.02,1.88-i*.34,.4,1.84-i*.34,i%2?Dune:Sand);
    block(0,2.14,.02,.34,.3,.34,Gold);
    door(0,0,-.92,.5,.72,Ink,Lapis);
    block(0,.88,-.88,.94,.14,.2,Gold);
    for(const s of [-1,1]) {
      block(s*.27,1.36,-.6,.26,.2,.06,Gold);
      block(s*.27,1.36,-.64,.08,.2,.04,Ink);
      block(s*.27,2.02,.02,.17,.3,.2,Lapis,[0,0,s*-12]);
    }
  }
  function temple({block,door,Sand,Dune,Lapis,Gold,Ink,trim}) {
    block(0,.62,.24,1.5,1.24,1.24,Dune);
    block(0,1.29,.24,1.62,.12,1.32,Lapis);
    for(const s of [-1,1]) {
      block(s*.62,.55,-.58,.68,1.1,.62,Sand);
      block(s*.62,1.42,-.56,.58,.66,.52,Sand);
      block(s*.62,1.8,-.56,.7,.12,.62,Gold);
      block(s*.62,1.1,-.9,.22,.8,.04,s>0?Lapis:trim);
    }
    block(0,1.08,-.62,.6,.26,.46,Lapis);
    door(0,0,-.62,.46,.88,Ink,Gold);
    // The cat goddess sits over the gate.
    block(0,1.42,-.5,.28,.42,.32,Ink);
    block(0,1.75,-.56,.3,.26,.28,Ink);
    for(const s of [-1,1]) block(s*.1,1.94,-.54,.09,.2,.12,Ink);
    block(0,1.58,-.6,.34,.08,.3,Gold);
  }
  function sphinx({block,door,Sand,Dune,Lapis,Gold,Ink}) {
    block(0,.09,0,1.86,.18,1.86,Dune);
    block(0,.68,.34,1.3,1,1.12,Sand);
    block(0,1.14,.5,1.04,.2,.76,Sand);
    for(const s of [-1,1]) {
      block(s*.6,.32,-.42,.34,.3,1,Sand);
      block(s*.7,.5,.5,.36,.66,.66,Dune);
    }
    door(0,.18,-.24,.44,.62,Ink,Gold);
    // Striped headcloth, then the face.
    block(0,1.58,-.02,1.16,.94,.56,Lapis);
    for(const j of [0,1,2]) block(0,1.3+j*.24,-.02,1.2,.09,.6,Gold);
    block(0,1.6,-.24,.74,.74,.36,Sand);
    for(const s of [-1,1]) {
      block(s*.3,2.16,-.06,.24,.34,.26,Sand,[0,0,s*-10]);
      block(s*.18,1.66,-.43,.17,.12,.04,Ink);
    }
    block(0,1.47,-.43,.12,.08,.05,Gold);
  }
  function obelisk({block,door,pane,Sand,Dune,Lapis,Gold,Ink,White,trim,Wood}) {
    block(-.2,.58,.1,1.46,1.16,1.5,Sand);
    block(-.2,1.2,.1,1.56,.12,1.6,Dune);
    block(-.42,1.52,.36,.9,.56,.9,Sand);
    block(-.42,1.84,.36,1,.1,1,Lapis);
    pane(-.42,1.54,-.1,.24,.26,Ink,Gold);
    door(-.32,0,-.66,.46,.76,Ink,Lapis);
    for(let i=0;i<4;i++) block(-.74+i*.28,.98,-.78,.28,.07,.36,i%2?White:trim,[-20,0,0]);
    for(const i of [0,1,2]) block(-.7+i*.4,1.17,.92,.09,.09,.08,Wood);
    block(.7,.13,-.54,.5,.26,.5,Dune);
    block(.7,1.24,-.54,.32,2,.32,Sand);
    for(const j of [0,1,2]) block(.7,.66+j*.5,-.71,.15,.24,.03,j%2?trim:Lapis);
    block(.7,2.36,-.54,.23,.28,.23,Gold,[0,45,0]);
  }

  // ---- Plush: stuffed cloth with felt patches, buttons and stitches ----
  function cushions({block,puff,door,fabric,Thread,White}) {
    puff(0,.42,0,1.9,.86,1.8,fabric(0));
    puff(0,1.12,.04,1.6,.66,1.5,fabric(1));
    puff(0,1.68,.06,1.24,.58,1.16,fabric(2));
    door(0,.04,-.88,.5,.62,Thread,White);
    for(const s of [-1,1]) {
      block(s*.62,.46,-.9,.2,.2,.05,White,[0,0,45]);
      block(s*.34,2.02,.06,.26,.34,.26,fabric(2),[0,0,s*-14]);
    }
    // A felt heart.
    block(0,1.12,-.73,.27,.27,.06,fabric(3),[0,0,45]);
    for(const s of [-1,1]) block(s*.1,1.23,-.735,.19,.19,.06,fabric(3),[0,0,45]);
  }
  function plushCat({block,puff,door,fabric,Thread,White}) {
    const c=fabric(0);
    puff(0,.6,.1,1.6,1.2,1.4,c);
    puff(0,1.62,0,1.44,1,1.2,c);
    puff(0,.5,-.5,1,.9,.5,White);
    door(0,.04,-.74,.42,.62,Thread,fabric(1));
    for(const s of [-1,1]) {
      puff(s*.72,.72,-.36,.4,.6,.5,c);
      puff(s*.64,.17,-.62,.46,.34,.52,fabric(1));
      block(s*.46,2.2,0,.4,.42,.3,c,[0,0,s*-12]);
      block(s*.46,2.18,-.15,.22,.24,.05,fabric(1),[0,0,s*-12]);
      block(s*.32,1.68,-.6,.17,.17,.06,Thread);
    }
    block(0,1.52,-.62,.16,.1,.07,fabric(1));
  }
  function mouse({block,puff,door,fabric,Thread,White}) {
    const c=fabric(0), felt=fabric(1);
    puff(0,.72,.1,1.66,1.44,1.5,c);
    puff(0,1.02,-.6,.8,.5,.4,White);
    block(0,1.16,-.83,.26,.2,.16,felt);
    door(0,.02,-.68,.44,.62,Thread,felt);
    for(const s of [-1,1]) {
      puff(s*.56,1.68,.02,.74,.74,.24,c);
      block(s*.56,1.68,-.12,.4,.4,.06,felt);
      block(s*.42,1.22,-.68,.17,.19,.08,Thread);
      block(s*.56,.98,-.76,.36,.04,.04,Thread,[0,0,s*10]);
    }
    // The tail curls up behind.
    block(.5,.16,.84,.7,.14,.14,felt);
    block(.84,.5,.84,.14,.76,.14,felt);
  }
  function pillow({block,puff,door,pane,fabric,Thread,White}) {
    block(0,.6,0,1.5,1.2,1.34,White);
    door(0,.04,-.7,.46,.7,Thread,fabric(1));
    for(const s of [-1,1]) pane(s*.52,.66,-.69,.24,.26,fabric(3),Thread);
    puff(0,1.42,0,1.84,.62,1.7,fabric(0));
    puff(0,1.74,0,1.2,.4,1.1,fabric(0));
    block(0,1.95,0,.3,.1,.3,fabric(2),[0,20,0]);
    // Stuffed corners stand up as ears; stitches run round the seam.
    for(const s of [-1,1]) block(s*.7,1.76,-.5,.3,.34,.24,fabric(0),[0,0,s*-24]);
    for(const i of [-1,0,1]) block(i*.4,1.4,-.86,.13,.05,.04,White);
    block(-.52,.3,-.7,.3,.28,.05,fabric(2),[0,0,8]);
  }

  // ---- Inflatables ----
  function castle({block,puff,door,hue,White,Ink,ridge}) {
    puff(0,.17,0,1.92,.34,1.84,hue(1));
    puff(0,.82,.2,1.3,1.06,1.1,hue(2));
    for(const sx of [-1,1]) for(const z of [-.62,.62]) {
      puff(sx*.68,.92,z,.44,1.24,.44,z<0?hue(0):hue(1));
      block(sx*.68,1.64,z,.5,.22,.5,White,[0,0,0]);
      block(sx*.68,1.86,z,.32,.26,.32,z<0?hue(1):hue(0),[0,45,0]);
    }
    puff(0,1.44,-.34,1,.28,.3,hue(1));
    door(0,.3,-.38,.52,.66,Ink,White);
    puff(0,1.5,.2,.9,.4,.8,White);
    for(const s of [-1,1]) block(s*.26,1.8,.2,.22,.32,.24,ridge,[0,0,s*-14]);
  }
  function duck({block,puff,door,hue,White,Ink,rgb}) {
    const body=rgb(0xffd23e), beak=rgb(0xff8a30);
    puff(0,.17,0,1.9,.34,1.84,hue(0));
    puff(0,.78,.1,1.5,.96,1.5,body);
    puff(0,1.7,-.18,1.06,.96,.98,body);
    block(0,1.3,.84,.5,.3,.2,body,[-28,0,0]);
    puff(0,1.56,-.72,.54,.2,.32,beak);
    for(const s of [-1,1]) {
      puff(s*.76,.84,.18,.24,.5,.86,White);
      block(s*.3,1.84,-.67,.16,.2,.06,Ink);
      block(s*.27,1.9,-.71,.06,.07,.03,White);
      block(s*.28,2.24,-.14,.22,.26,.24,hue(0),[0,0,s*-14]);
    }
    door(0,.3,-.66,.46,.6,Ink,White);
  }
  function whale({block,puff,door,hue,White,Ink,rgb}) {
    const sea=rgb(0x2ba6f2), deep=rgb(0x1a78c8), spray=rgb(0xc9f1ff);
    puff(0,.17,0,1.88,.34,1.82,hue(2));
    puff(0,.9,-.02,1.6,1.16,1.56,sea);
    puff(0,.52,-.12,1.44,.5,1.5,White);
    door(0,.3,-.84,.48,.58,Ink,hue(2));
    for(const s of [-1,1]) {
      block(s*.52,1.1,-.76,.17,.22,.12,Ink);
      block(s*.49,1.16,-.83,.06,.07,.03,White);
      block(s*.8,.66,.1,.3,.14,.56,deep,[0,0,s*-24]);
      block(s*.32,1.62,.72,.6,.16,.34,deep,[0,0,s*24]);
      block(s*.2,2.14,-.1,.36,.14,.18,spray,[0,0,s*-24]);
      block(s*.38,1.98,-.1,.13,.26,.16,spray);
    }
    block(0,1.36,.72,.3,.52,.3,sea);
    block(0,1.8,-.1,.18,.7,.18,spray);
  }
  function tubeTent({block,puff,door,hue,White,Ink}) {
    for(let i=0;i<4;i++) {
      const z=-.66+i*.44, c=i%2?White:hue(i/2);
      block(0,.42,z,1.84,.84,.44,c);
      block(0,1.02,z,1.56,.42,.43,c);
      block(0,1.36,z,1,.32,.42,c);
    }
    door(0,0,-.89,.62,.86,Ink,hue(1));
    puff(0,1.62,-.5,.5,.24,.4,hue(1));
    for(const s of [-1,1]) {
      block(s*.42,1.64,-.62,.26,.38,.26,hue(0),[0,0,s*-14]);
      block(s*.6,.98,-.89,.18,.18,.04,hue(1),[0,0,45]);
    }
  }

  // ---- Mushrooms ----
  // A cap: turned layers, so its rim is never square; spots sit on its front and sides.
  function cap({block,White,Gill,tint},x,y,z,w,h,c) {
    block(x,y+.05,z,w*.74,.12,w*.74,Gill,[0,20,0]);
    block(x,y+h*.26,z,w*.98,h*.4,w*.8,c);
    block(x,y+h*.24,z,w*.8,h*.38,w*.97,c);
    block(x,y+h*.6,z,w*.76,h*.36,w*.76,c,[0,12,0]);
    block(x,y+h*.88,z,w*.46,h*.26,w*.46,tint(c,1.12),[0,-10,0]);
    for(const [a,b,s] of [[-.24,.3,.17],[.2,.22,.13]]) block(x+a*w,y+h*b,z-w*.485,w*s,w*s,.05,White);
    block(x+w*.06,y+h*.62,z-w*.4,w*.16,w*.14,.12,White,[0,12,0]);
    for(const s of [-1,1]) block(x+s*w*.49,y+h*.28,z+w*.08,.05,w*.16,w*.18,White);
  }
  function toadstool(k) {
    const {block,door,pane,Stem,Wood,WoodDark,Lamp,hue}=k;
    block(0,.58,0,1.16,1.16,1.16,Stem);
    block(0,.2,0,.84,.4,.84,Stem,[0,45,0]);
    door(0,0,-.6,.44,.74,Wood,WoodDark);
    for(const s of [-1,1]) pane(s*.4,.72,-.59,.2,.22,Lamp,WoodDark);
    cap(k,0,1.08,0,1.94,1,hue(0));
    for(const s of [-1,1]) block(s*.44,2.02,0,.26,.36,.28,hue(0),[0,0,s*-18]);
  }
  function tiered(k) {
    const {block,door,pane,Stem,Wood,WoodDark,Lamp,Gold,hue}=k;
    block(0,.5,0,1.06,1,1.06,Stem);
    door(0,0,-.55,.42,.68,Wood,WoodDark);
    cap(k,0,.96,0,1.84,.66,hue(0));
    block(0,1.86,0,.68,.72,.68,Stem);
    pane(0,1.86,-.35,.24,.28,Lamp,WoodDark);
    cap(k,0,2.14,0,1.24,.7,hue(1));
    block(.66,.8,-.62,.05,.3,.05,WoodDark);
    block(.66,.58,-.62,.18,.22,.18,Lamp);
  }
  function siblings(k) {
    const {block,door,pane,Stem,Wood,WoodDark,Lamp,hue}=k;
    block(-.26,.68,.2,.92,1.36,.92,Stem);
    door(-.26,0,-.28,.42,.7,Wood,WoodDark);
    cap(k,-.26,1.3,.2,1.4,.84,hue(0));
    block(.56,.3,-.42,.42,.6,.42,Stem);
    pane(.56,.34,-.64,.16,.2,Lamp,WoodDark);
    cap(k,.56,.56,-.42,.8,.5,hue(1));
    block(.62,.13,.52,.2,.26,.2,Stem);
    block(.62,.34,.52,.42,.2,.42,hue(2),[0,20,0]);
  }
  function witchHat(k) {
    const {block,door,pane,Stem,Gill,Wood,WoodDark,Lamp,White,Gold,tint,hue}=k, c=hue(0);
    block(0,.52,0,1.14,1.04,1.14,Stem);
    door(0,0,-.59,.42,.7,Wood,WoodDark);
    for(const s of [-1,1]) pane(s*.4,.66,-.58,.2,.22,Lamp,WoodDark);
    block(0,1.06,0,1.6,.1,1.6,Gill);
    block(0,1.2,0,1.9,.22,1.84,c);
    for(let i=0;i<4;i++) block(i*i*.035,1.45+i*.34,0,1.4-i*.32,.36,1.38-i*.32,i%2?tint(c,1.14):c,[0,i*14,i*-4]);
    block(.42,2.66,0,.24,.24,.24,Gold,[0,30,20]);
    for(const [x,y,z] of [[-.4,1.5,-.71],[.3,1.42,-.71],[-.1,1.84,-.62]]) block(x,y,z,.2,.18,.1,White);
    for(const s of [-1,1]) block(s*.66,1.5,-.2,.26,.4,.3,c,[0,0,s*-20]);
  }

  // ---- Sweets ----
  function cupcake({block,door,pane,hue,Cream,Biscuit,Choco,White,CatRed}) {
    block(0,.5,0,1.24,1,1.24,Biscuit);
    block(0,.5,0,1.2,.98,1.2,hue(1),[0,45,0]);
    door(0,0,-.86,.44,.66,Choco,White);
    block(0,1.16,0,1.76,.36,1.7,hue(0));
    block(0,1.42,0,1.44,.34,1.4,hue(0),[0,24,0]);
    block(0,1.7,0,1.04,.32,1.02,Cream,[0,48,0]);
    block(0,1.94,0,.62,.28,.6,hue(0),[0,66,0]);
    block(0,2.18,0,.28,.28,.28,CatRed,[0,20,0]);
    for(const s of [-1,1]) block(s*.56,1.8,0,.3,.46,.12,Biscuit,[0,0,s*-18]);
    for(const [x,y,z,c] of [[-.55,1.22,-.87,1],[.1,1.14,-.87,2],[.6,1.24,-.87,1]]) block(x,y,z,.16,.07,.05,hue(c),[0,0,x*60]);
  }
  function gingerbread({block,door,pane,hue,Cream,Biscuit,Choco,White,CatRed}) {
    block(0,.56,0,1.5,1.12,1.36,Biscuit);
    block(0,1.24,0,1.2,.26,1.34,Biscuit);
    block(0,1.48,0,.66,.26,1.3,Biscuit);
    for(const s of [-1,1]) {
      block(s*.48,1.43,0,1.16,.15,1.78,Cream,[0,0,s*-38]);
      for(const j of [0,1]) block(s*(.32+j*.36),1.68-j*.28,-.4+j*.7,.2,.12,.2,hue(j),[0,0,s*-38]);
      pane(s*.5,.62,-.68,.24,.26,hue(1),White);
      block(s*.8,.5,-.76,.13,1,.13,s>0?CatRed:White);
    }
    for(const j of [0,1,2]) block(-.6+j*.6,1.06,-.7,.36,.12,.06,White);
    block(0,1.84,0,.24,.16,1.84,hue(0));
    door(0,0,-.68,.44,.74,Choco,White);
    block(0,1.36,-.69,.28,.28,.06,CatRed,[0,0,45]);
  }
  function layerCake({block,door,pane,hue,Cream,Biscuit,Choco,White,CatRed,Lamp}) {
    block(0,.06,0,1.92,.12,1.84,White);
    block(0,.42,0,1.64,.6,1.56,Biscuit);
    block(0,.78,0,1.7,.14,1.62,Cream);
    block(0,1.04,0,1.62,.4,1.54,hue(0));
    block(0,1.3,0,1.72,.16,1.64,White);
    for(const [x,h] of [[-.62,.3],[-.2,.18],[.22,.34],[.64,.2]]) block(x,1.24-h/2,-.81,.22,h,.07,White);
    door(0,.12,-.79,.44,.62,Choco,White);
    for(const s of [-1,1]) block(s*.55,.44,-.8,.2,.2,.05,hue(1),[0,0,45]);
    block(0,1.54,.1,.98,.36,.94,hue(1));
    block(0,1.75,.1,1.06,.1,1.02,White);
    for(const s of [-1,1]) {
      block(s*.34,1.92,.1,.24,.32,.24,CatRed,[0,0,s*-14]);
      block(s*.66,1.45,-.6,.22,.24,.22,CatRed,[0,30,0]);
    }
    block(0,2,.1,.1,.44,.1,hue(0));
    block(0,2.29,.1,.12,.16,.12,Lamp,[0,45,0]);
  }
  function macarons({block,puff,door,hue,Cream,Choco,White,Ink,Pink}) {
    puff(0,.34,0,1.86,.66,1.76,hue(0));
    block(0,.72,0,1.56,.18,1.46,Cream,[0,8,0]);
    puff(0,1.08,0,1.8,.6,1.7,hue(0));
    door(0,.02,-.86,.46,.7,Choco,White);
    puff(0,1.56,.04,1.3,.36,1.2,hue(1));
    block(0,1.78,.04,1.08,.12,1,Cream,[0,-10,0]);
    puff(0,2.02,.04,1.26,.4,1.16,hue(1));
    for(const s of [-1,1]) {
      block(s*.36,2.32,.04,.28,.34,.26,hue(1),[0,0,s*-14]);
      block(s*.26,2.04,-.55,.12,.14,.05,Ink);
      block(s*.42,1.94,-.54,.14,.07,.05,Pink);
    }
  }

  // ---- Weathered lime-washed houses of the windy coast ----
  function lantern({block,Gold},x,y,z,c) {
    block(x,y,z,.24,.26,.24,c);
    block(x,y-.19,z,.1,.12,.1,Gold);
  }
  function shophouse(k) {
    const {block,wall,eave,roof,ridge,Wood,CatRed,Gold}=k;
    wall(0,0,.1,1.6,1.2,1.4);
    block(0,1.27,.02,1.9,.14,1.72,eave);
    block(0,1.45,.12,1.7,.24,1.3,roof);
    block(0,1.68,.18,1.3,.24,.8,roof);
    block(0,1.86,.2,1.6,.13,.26,ridge);
    for(const s of [-1,1]) {
      block(s*.74,1.98,.2,.2,.3,.26,ridge,[0,0,s*-22]);
      block(s*.82,.6,-.76,.1,1.2,.1,Wood);
    }
    block(0,1.12,-.8,1.84,.08,.1,Wood);
    lantern(k,-.42,.96,-.8,CatRed); lantern(k,.42,.96,-.8,Gold);
  }
  function tube(k) {
    const {block,wall,eave,roof,Wood,White,Pink,rgb}=k, flower=rgb(0xe8488f), leaf=rgb(0x4c9d4a);
    wall(-.1,0,.06,1.4,1.1,1.4);
    block(-.1,1.16,-.06,1.6,.12,1.6,White);
    wall(-.1,1.22,.16,1.3,.98,1.14,true);
    for(const x of [-.72,-.1,.52]) block(x,1.4,-.8,.07,.38,.07,White);
    block(-.1,1.6,-.8,1.42,.07,.09,White);
    block(-.1,2.26,.16,1.6,.13,1.44,eave);
    block(-.1,2.42,.2,1.3,.22,1,roof);
    // Bougainvillea climbs the corner and spills over the balcony.
    block(.72,.66,-.62,.13,1.32,.13,Wood);
    block(.66,1.42,-.6,.5,.42,.5,leaf,[0,18,0]);
    block(.56,1.7,-.66,.58,.3,.52,flower,[0,-12,0]);
    block(.16,1.5,-.86,.5,.24,.18,flower);
    block(.78,1.1,-.74,.28,.26,.26,flower,[0,30,0]);
  }
  function netHouse(k) {
    const {block,wall,eave,roof,ridge,Wood,WoodDark,rgb,Gold}=k, net=rgb(0x58b7b5);
    wall(-.12,0,.1,1.5,1.02,1.4);
    for(const s of [-1,1]) block(-.1+s*.44,1.28,.06,.94,.14,1.74,roof,[0,0,s*-28]);
    block(-.12,1.52,.06,.26,.14,1.8,ridge);
    block(-.12,1.18,.1,.9,.3,1.3,eave);
    // A basket boat leans on the wall, a net dries on the other side.
    for(const a of [0,45]) block(.7,.46,-.46,.18,.7,.7,a?WoodDark:Gold,[a,0,-14]);
    block(.61,.48,-.46,.14,.5,.5,Wood,[22,0,-14]);
    for(const i of [0,1,2]) block(-.86,.72-i*.02,-.4+i*.36,.05,.86,.07,net);
    block(-.86,1.02,-.04,.06,.07,1.06,net);
  }
  function courtyard(k) {
    const {block,wall,eave,roof,ridge,White,Wood,CatRed,rgb}=k, leaf=rgb(0x4c9d4a);
    wall(0,0,.3,1.7,1.1,1.1);
    block(0,1.17,.28,1.92,.13,1.36,eave);
    for(const s of [-1,1]) block(0,1.38,.28+s*.32,1.8,.13,.86,roof,[s*30,0,0]);
    block(0,1.6,.28,1.86,.14,.2,ridge);
    // The yard wall, its gate and a jar with a kumquat.
    for(const s of [-1,1]) {
      block(s*.66,.3,-.84,.6,.6,.14,White);
      block(s*.34,.52,-.84,.16,1.04,.18,White);
      block(s*.9,.3,-.52,.1,.6,.6,White);
    }
    block(0,1.12,-.84,1.04,.14,.36,roof);
    block(0,1.24,-.84,.8,.1,.16,ridge);
    lantern(k,0,.9,-.84,CatRed);
    block(.62,.2,-.52,.3,.34,.3,Wood);
    block(.62,.56,-.52,.42,.42,.42,leaf,[0,20,0]);
  }

  // An island's village is built from one set, its houses in turn; the skin gives the set's roof colours.
  function village(atlas,skin,models) {
    return (ctx,p,index)=>models[index%models.length](parts(ctx,p,index,atlas instanceof Array?atlas[index%atlas.length]:atlas,skin(ctx,index)),p,index);
  }
  function tileCottage(ctx,p,index) {
    const {CatRed,CatDark,tint}=ctx;
    const {block,y}=cottage(ctx,p,index,'tile');
    const roof=tint(CatRed,[1,.85,1.12][index%3]);
    block(0,y+.075,0,1.96,.15,1.86,CatDark);
    block(0,y+.255,0,1.76,.21,1.53,roof);
    block(0,y+.475,0,1.42,.23,1.04,roof);
    block(0,y+.68,0,1.18,.18,.55,CatDark);
    ears(block,y+.77,.44,CatRed);
  }
  function harborCottage(ctx,p,index) {
    const {Gold,CatRed,rgb}=ctx;
    const {block,y}=cottage(ctx,p,index,'harbor');
    const sail=index%3===1?CatRed:rgb(0x008e9b), navy=rgb(0x113358);
    block(0,y+.105,0,1.94,.21,1.84,navy);
    block(0,y+.395,0,1.78,.37,1.19,sail);
    block(0,y+.665,0,1.8,.17,.43,Gold);
    ears(block,y+.75,.62,navy);
  }
  function domeCottage(ctx,p,index) {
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
  return {
    tile:{
      label:'Phố ngói',
      build:village('tile',({CatRed,CatDark,tint},i)=>({eave:CatDark,roof:tint(CatRed,[1,.85,1.12][i%3]),ridge:CatDark,trim:CatRed}),
        [tileCottage,tower,gable,porch])
    },
    harbor:{
      label:'Làng chài',
      build:village('harbor',({Gold,CatRed,rgb},i)=>({eave:rgb(0x113358),roof:i%3===1?CatRed:rgb(0x008e9b),ridge:Gold,trim:rgb(0x113358)}),
        [harborCottage,shop,fish,boat])
    },
    dome:{
      label:'Vòm nắng',
      build:village('dome',({White,Gold,rgb},i)=>({eave:White,roof:rgb([0x127ab2,0x119ead,0x31589d][i%3]),ridge:Gold,trim:Gold}),
        [domeCottage,minaret,terrace,twin])
    },
    coast:{
      label:'Xóm biển',
      build:village(['ochre','ochre','sky'],({WoodDark,rgb},i)=>({eave:WoodDark,roof:rgb([0xe07a4e,0xd0644a,0xea9358][i%3]),ridge:rgb(0x9a4636)}),
        [shophouse,netHouse,tube,courtyard])
    },
    toy:{
      label:'Đồ chơi mèo',
      build:village('tile',({WoodDark,Gold,rgb},i)=>({eave:WoodDark,roof:rgb([0xf0607a,0x2fb3b0,0x8d63d2,0xf2a33a][(i+(i>>2))%4]),ridge:Gold,trim:rgb(0xf0607a)}),
        [catHead,yarn,cardboard,catTree])
    },
    egypt:{
      label:'Ai Cập',
      build:village('tile',({Gold,rgb},i)=>({Sand:rgb([0xf0cf8c,0xe9bd78,0xf4dcae][i%3]),Dune:rgb(0xc9924f),Lapis:rgb(0x1f66b0),ridge:Gold,trim:rgb(0xd6453a)}),
        [pyramid,sphinx,temple,obelisk])
    },
    plush:{
      label:'Nhà bông',
      build:village('tile',({rgb},i)=>{
        const cloth=[0xf79db6,0x9adcc6,0xffd98a,0xb9a2ec,0x9ccbf4].map(c=>rgb(c));
        return {fabric:n=>cloth[(i+n)%5],Thread:rgb(0x6b4560)};
      },[plushCat,cushions,mouse,pillow])
    },
    float:{
      label:'Nhà phao',
      build:village('tile',({Gold,rgb},i)=>{
        const vinyl=[0xff5548,0x2ba6f2,0xffcf33].map(c=>rgb(c));
        return {hue:n=>vinyl[(i+n)%3],ridge:Gold};
      },[castle,duck,whale,tubeTent])
    },
    mushroom:{
      label:'Nhà nấm',
      build:village('tile',({rgb},i)=>{
        const caps=[0xe8433f,0x8c55d6,0x18a9b0,0xf08a35].map(c=>rgb(c));
        return {hue:n=>caps[(i+(i>>2)+n)%4],Stem:rgb(0xf6e4c4),Gill:rgb(0xcda67c)};
      },[toadstool,tiered,siblings,witchHat])
    },
    sweets:{
      label:'Bánh kẹo',
      build:village('tile',({rgb},i)=>{
        const icing=[0xff9fbd,0x8fdcc4,0xffd77a,0xb99cf0].map(c=>rgb(c));
        return {hue:n=>icing[(i+n)%4],Cream:rgb(0xfff3dc),Biscuit:rgb(0xcb8a4b),Choco:rgb(0x5b3324)};
      },[cupcake,gingerbread,layerCake,macarons])
    }
  };
})();
