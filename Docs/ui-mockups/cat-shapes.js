// Rows start at the landing (22). Spans may be disjoint, e.g. the fishing village
// across the strait in the cove. Keep the cat base and its road at sea level.
const CatShapes = (() => {
  const inside=(rows,x,y)=>{const r=rows[y-22];return !!r && x>=r[0] && x<=r[1]};
  const gulf=[
    [16,25],[16,26],[16,26],[16,25],[16,24],[16,24],[17,24],[18,26],[20,29],
    [22,32],[24,34],[25,35],[28,35],[30,34],[32,33]
  ];
  const village=[[7,9],[5,10],[4,11],[4,11],[3,10],[4,10],[4,11],[5,11],[6,10],[8,9]];
  const ridge=[
    [16,24],[15,25],[14,25],[13,24],[12,23],[11,23],[10,21],[10,21],
    [10,21],[11,22],[12,23],[15,24],[17,25],[19,26],[20,27],[22,28],
    [23,29],[24,29],[26,29],[27,28]
  ];
  const bastion=[
    [16,23],[14,25],[12,27],[11,27],[11,27],[12,26],
    [12,27],[10,29],[8,31],[6,33],[5,34],[4,35],
    [4,35],[5,34],[6,33],[7,32],[9,30],[12,27],[16,23]
  ];
  return {
    chain:{
      label:'Quần đảo',harbour:{length:8,roof:true,stalls:1},
      land(x,y){
        // Two straits running north-south, a cross-channel behind the keep.
        const central=inside([[17,22],[16,23],[16,23],[16,23],[16,23],[17,22]],x,y);
        const west=inside([[7,9],[6,10],[5,11],[4,11],[4,11],[5,11],[6,10],[7,9]],x,y);
        const port=inside([[30,32],[29,33],[28,34],[28,33],[28,33],[29,33],[29,32],[30,31]],x,y);
        const temple=inside([[18,22],[16,23],[15,24],[15,24],[15,24],[16,23],[17,22],[18,21]],x,y-11);
        const beacon=inside([[30,31],[29,32],[29,33],[29,33],[30,32],[31,32]],x,y-12);
        return central||west||port||temple||beacon;
      },
      tier(x,y){
        if(y>=33 && x<26) return Math.min(2,y-33,25-x);
        if(y>=34)return y>=36?1:0;
        if(x<=11)return y<=24?0:y>26&&x<10?2:1;
        return 0;
      }
    },
    cove:{
      label:'Vịnh Trăng',harbour:{length:5,stalls:0},
      land:(x,y)=>inside(gulf,x,y)||inside(village,x,y),
      tier(x,y){
        if(x<12) return y<=24 ? 0 : y>=28&&x<=8 ? 2 : 1;
        if(y<28)return 0;
        return x>=30?2:x>24||y>=30?1:0;
      }
    },
    ridge:{
      label:'Sống Núi',land:(x,y)=>inside(ridge,x,y),
      tier(x,y){
        if(x>=16&&y<=27)return 0;
        if(y<28)return Math.min(2,Math.max(0,16-x));
        // A saddle above the village, rising to a narrow summit in the east.
        const spine=Math.max(1,Math.min(7,Math.floor((y-26)*.69)));
        return x<16 ? Math.max(1,spine+Math.max(0,14-x)) : spine + (x>=24&&y>=36?1:0);
      }
    },
    boss:{
      label:'Thành Móng Vuốt',
      land(x,y){
        const wing=Math.min(x,39-x);
        return inside(bastion,x,y) || (y>=22&&y<=32&&wing>=3+Math.abs(y-25)*.4&&wing<=5+(y-22)*.8);
      },
      tier(x,y){
        const wing=Math.min(x,39-x);
        if(wing<10) return Math.max(1,Math.min(7,Math.floor(8-Math.abs(y-29)*1.1-Math.abs(wing-6)*.83)));
        if(y<=27)return 0;
        return Math.min(4,y-27);
      }
    }
  };
})();
