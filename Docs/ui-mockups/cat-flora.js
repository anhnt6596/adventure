// The island supplies position, yaw, size and variation. Changing species consumes
// no random values, so the coastline, paths and distribution of trees stay fixed.
const CatFlora = (() => {
  function tree(part, p, s) {
    return (x,y,z,w,h,d,color,yaw=0) => {
      const block = part(p, [x*s,y*s,z*s], [w*s,h*s,d*s], color, [0,yaw,0]);
      block.receiveShadow = false;
    };
  }
  return {
    palm: {
      label:'Dừa biển',seed:7,coast:.34,density:.63,
      build({part,pivot,Leaf,LeafDark,Trunk,Gold},p,s,k) {
        const lean=9+k*13,dx=1.42*s*Math.sin(lean*Math.PI/180);
        part(p,[0,.75*s,0],[.29*s,1.5*s,.29*s],Trunk);
        part(p,[dx/2,2.13*s,0],[.24*s,1.48*s,.24*s],Trunk,[0,0,-lean]);
        const tuft=pivot(p,[dx,2.8*s,0]);
        for(let j=0;j<5;j++){
          const frond=pivot(tuft,[0,0,0],[0,j*72+7*k,0]);
          part(frond,[.69*s,-.1*s,0],[1.61*s,.18*s,.53*s],j%2?LeafDark:Leaf,[0,0,j%2?-27:6]);
        }
        part(tuft,[.15,-.22,-.19],[.38,.4,.4],Gold);
      }
    },
    citrus: {seed:37,coast:.27,density:1,
      label: 'Vườn quýt',
      build({part,Trunk,Leaf,LeafDark,tint,rgb}, p, s, variant) {
        const b = tree(part,p,s), k = variant < .5 ? -1 : 1;
        b(0,.59,0,.29,1.18,.29,Trunk);
        b(0,1.47,0,1.52,1.04,1.42,tint(LeafDark,1.12+.43*variant));
        b(.16*k,2.22,.04,1.17,.83+.28*variant,1.12,tint(Leaf,1.38-.45*variant),14*k);
        b(-.48*k,1.46+.36*variant,-.72,.42,.4,.37,rgb(variant < .4 ? 0xffb832 : 0xff8125));
      }
    },
    sakura: {seed:51,coast:.22,density:.93,
      label: 'Anh đào',
      build({part,Trunk,tint,rgb}, p, s, variant) {
        const b = tree(part,p,s), k = variant < .5 ? -1 : 1;
        const petal = rgb(variant < .34 ? 0xff9a9c : 0xff85af);
        b(0,.86,0,.27,1.72,.26,tint(Trunk,.68));
        b(.39*k,1.72,-.14,1.42,.76,1.42,tint(petal,.82),-11*k);
        b(-.48*k,2.04,.09,1.23,.88,1.49,petal,8*k);
        b((.34-variant*.62)*k,2.53,-.08,1.08+.31*variant,.64,1.09,rgb(0xffc4cb),14);
      }
    },
    pine: {seed:83,coast:.31,density:1.09,
      label: 'Thông biển',
      build({part,Trunk,tint,rgb}, p, s, variant) {
        const b = tree(part,p,s);
        const green = rgb(variant < .5 ? 0x128575 : 0x217269);
        b(0,.58,0,.31,1.16,.31,Trunk);
        const width = 1.62-.38*variant;
        b(0,1.28,0,width,.84,width,tint(green,.69));
        b(0,2.05,0,width*.68,.88,width*.68,green,11);
        b(0,2.82,0,width*.37,.89+.37*variant,width*.37,rgb(0x52b886),-6);
      }
    },
    maple: {seed:29,coast:.22,density:.95,
      label: 'Lá phong',
      build({part,Trunk,tint,rgb}, p, s, variant) {
        const b = tree(part,p,s), k = variant < .5 ? -1 : 1;
        const leaf = rgb([0xe8552d,0xf29a2e,0xf4c23c][Math.floor(variant*3)]);
        b(0,.75,0,.3,1.5,.3,tint(Trunk,.8));
        b(.1*k,1.68,0,1.62,.72,1.5,tint(leaf,.78),9*k);
        b(-.2*k,2.24,.06,1.24,.66,1.3,leaf,-13*k);
        b(.12*k,2.76,-.04,.74,.5+.3*variant,.78,tint(leaf,1.2),16*k);
        // Fallen leaves round the foot.
        b(.62*k,.03,-.5,.5,.06,.42,leaf,24);
      }
    },
    bamboo: {seed:13,coast:.2,density:1,
      label: 'Rừng tre',
      build({part,pivot,tint,rgb}, p, s, variant) {
        const stem = rgb(0x8dbb4f), leaf = rgb(variant < .5 ? 0x4fa548 : 0x6fbd4c);
        for (const [x,z,h,lean] of [[-.34,.1,3.5,5],[.12,-.26,4.1+.5*variant,-3],[.4,.24,2.9,-9]]) {
          const q = pivot(p,[x*s,0,z*s],[0,0,lean]), b = tree(part,q,s);
          b(0,h/2,0,.17,h,.17,stem);
          b(0,h*.42,0,.22,.07,.22,tint(stem,.7));
          b(x*.5,h*.74,0,.98,.3,.6,tint(leaf,.8),x*70);
          b(0,h*.97,0,.66,.42,.74,leaf,20+x*50);
        }
      }
    },
    oasis: {seed:97,coast:.24,density:.72,
      label: 'Ốc đảo sa mạc',
      build({part,pivot,Trunk,Gold,tint,rgb}, p, s, variant) {
        const b = tree(part,p,s), green = rgb(0x4f9e58), bloom = rgb(0xff6f91);
        if (variant < .4) {
          // Date palm.
          b(0,1.45,0,.3,2.9,.3,tint(Trunk,1.25));
          const tuft = pivot(p,[0,2.95*s,0]);
          for (let j=0;j<3;j++) {
            const f = tree(part,pivot(tuft,[0,0,0],[0,j*60,0]),s);
            f(0,.06-j*.05,0,2.3,.15,.42,j%2 ? green : tint(green,1.25));
          }
          b(.18,2.68,-.18,.34,.36,.34,rgb(0xc9632b));
        } else if (variant < .8) {
          // Saguaro with its arms up.
          const h = 2+variant*.7, k = variant < .6 ? 1 : -1;
          b(0,h/2,0,.56,h,.56,green);
          b(.48*k,h*.5,0,.5,.28,.32,green);
          b(.66*k,h*.68,0,.32,.8,.32,tint(green,1.15));
          b(-.42*k,h*.36,0,.4,.26,.3,green);
          b(-.56*k,h*.48,0,.28,.56,.28,tint(green,1.15));
          b(0,h+.08,0,.32,.18,.32,bloom,30);
        } else {
          // Round cactus and its pup.
          b(0,.5,0,1.02,.96,.76,green);
          b(0,.5,0,.76,.94,1.02,tint(green,.85));
          b(.72,.24,-.3,.5,.46,.5,tint(green,1.15),20);
          b(0,1.04,0,.4,.18,.4,bloom,20);
          b(.72,.51,-.3,.2,.1,.2,Gold,20);
        }
      }
    },
    candy: {seed:61,coast:.25,density:.85,
      label: 'Rừng kẹo',
      build({part,White,CatRed,tint,rgb}, p, s, variant) {
        const b = tree(part,p,s), c = rgb([0xff8fb4,0x7fd9c0,0xffd166,0xb596f2][Math.floor(variant*12)%4]);
        if (variant < .4) {
          // Lollipop, on two crossed sticks of sugar so it reads from every side.
          b(0,.85,0,.16,1.7,.16,White);
          b(0,2.2,0,1.36,1,.42,c);
          b(0,2.2,0,1,1.36,.4,c);
          b(0,2.2,0,.76,.76,.5,White);
          b(0,2.2,0,.4,.4,.58,c);
        } else if (variant < .68) {
          // Candy cane.
          for (let i=0;i<4;i++) b(0,.32+i*.6,0,.3,.6,.3,i%2 ? White : CatRed);
          b(.34,2.6,0,.98,.3,.32,White);
          b(.72,2.32,0,.3,.42,.3,CatRed);
        } else {
          // Cotton candy.
          b(0,.6,0,.22,1.2,.22,rgb(0xcb8a4b));
          b(0,1.52,0,1.44,.8,1.3,tint(c,.9),10);
          b(.12,2.12,0,1.12,.72,1.2,c,-14);
          b(-.06,2.64,0,.62,.48,.66,tint(c,1.15),20);
        }
      }
    },
    cotton: {seed:73,coast:.22,density:.85,
      label: 'Cây bông',
      build({part,White,tint,rgb}, p, s, variant) {
        const b = tree(part,p,s), n = Math.floor(variant*15)%5;
        const c = rgb([0xf7a3ba,0x9fdfca,0xffdd96,0xbfaaf0,0xa6d2f7][n]), felt = rgb([0xffdd96,0xf7a3ba,0xbfaaf0,0x9fdfca,0xf7a3ba][n]);
        b(0,.55,0,.34,1.1,.34,rgb(0xd9b48c));
        b(0,1.72,0,1.5,.98,1.1,c);
        b(0,1.72,0,1.1,1.42,1.08,c);
        b(0,1.72,0,1.12,1,1.5,c);
        b(.3,1.95,-.76,.32,.32,.05,felt,0);
        b(0,2.46,0,.3,.14,.3,White,20);
      }
    },
    snowpine: {seed:83,coast:.31,density:1,
      label: 'Thông tuyết',
      build({part,Trunk,tint,rgb}, p, s, variant) {
        const b = tree(part,p,s), green = rgb(variant < .5 ? 0x2f7f86 : 0x3a7a73), snow = rgb(0xf4fbff);
        const w = 1.62-.34*variant;
        b(0,.4,0,.31,.8,.31,Trunk);
        b(0,1.02,0,w,.6,w,tint(green,.8));
        b(0,1.41,0,w*.9,.2,w*.9,snow,5);
        b(0,1.78,0,w*.68,.56,w*.68,green,11);
        b(0,2.14,0,w*.6,.2,w*.6,snow,15);
        b(0,2.6,0,w*.36,.76+.3*variant,w*.36,snow,-6);
      }
    }
  };
})();
