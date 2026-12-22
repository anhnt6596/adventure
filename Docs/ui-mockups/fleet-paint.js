// Shared sRGB swatches for the two ship scales, independent of the Unity export.
const FleetPaint = Object.freeze({
  Wood:0xa55029, WoodMid:0xc46a32, WoodDark:0x602f26, Plank:0xe8a961, PlankLight:0xffcb82,
  Copper:0xb94134, CopperDark:0x832936, Cream:0xffebbb, Iron:0x344363, Sail:0xfff7da,
  SailShade:0xe8d5ba, Glass:0xffc553, Rope:0xe5b979, Gold:0xffc345, GoldDark:0xe18421,
  Side:0x1665bc, SideDark:0x163365, Red:0xd53434
});

// The same woven ensign at both scales. A stepped paw sits inside a sunburst
// with brass corner tabs, broad enough to read in the full-island view.
function fleetSail(T) {
  const cv=document.createElement('canvas');
  cv.width=128; cv.height=80;
  const g=cv.getContext('2d');
  const paint=(color,x,y,w,h)=>{
    g.fillStyle='#'+new T.Color(color).getHexString();
    g.fillRect(x,y,w,h);
  };
  const {Side,SideDark,Gold,Sail,Cream}=FleetPaint;
  paint(Sail,0,0,128,80);
  for(const x of [0,118]){
    paint(Side,x,0,10,80);
    paint(Gold,x===0?10:115,0,3,80);
  }
  for(const y of [0,74]){
    paint(SideDark,0,y,128,6);
    for(const x of [4,116])paint(Gold,x,y?68:4,8,8);
  }
  for(const i of [-1,1]){
    for(let j=0;j<3;j++)paint(Gold,60+i*(32+j*5),37+j,8,8-j*2);
    paint(Side,60+i*17,26,8,10);
    paint(Side,60+i*6,19,8,12);
  }
  paint(SideDark,48,45,32,13);
  paint(SideDark,53,37,22,21);
  paint(Side,48,44,32,10);
  paint(Side,53,36,22,16);
  paint(Cream,60,55,8,4);
  const tex=new T.CanvasTexture(cv);
  tex.colorSpace=T.SRGBColorSpace;
  return tex;
}

// Common silhouette for both ship scales. Coordinates are in hold widths.
// The wings turn outwards, leaving the troop doorway clear between them.
function fleetCabin(add,mini=false) {
  for (const s of [-1,1]) {
    const a=-s*17, r=a*Math.PI/180;
    const wing=(u,y,v,w,h,d,c)=>add(.318*s+u*Math.cos(r)+v*Math.sin(r),y,
      -.216-u*Math.sin(r)+v*Math.cos(r),w,h,d,c,a);
    wing(0,.175,0,.206,.221,.116,'SideDark');
    wing(0,.187,-.061,.161,.098,.014,'Glass');
    wing(0,.123,-.012,.217,.019,.145,'Gold');
    wing(0,.272,-.008,.222,.034,.154,'Side');
    if (!mini) {
      wing(0,.187,-.073,.014,.106,.014,'WoodDark');
      wing(0,.247,-.056,.193,.013,.038,'Cream');
    }
  }
  // Projecting visor with a bone badge above the open gangway.
  add(0,.315,-.252,.48,.056,.105,'SideDark');
  add(0,.346,-.257,.506,.014,.117,'Gold');
  add(0,.361,-.303,.183,.109,.026,'Side');
  add(0,.36,-.319,.102,.023,.012,'Cream');
  for(const s of [-1,1]) add(s*.054,.36,-.32,.026,.052,.014,'Cream');
}
