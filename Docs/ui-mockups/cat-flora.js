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
    }
  };
})();
