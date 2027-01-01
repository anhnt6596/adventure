// Barely more than the battlefield: a sandy green hump with one cottage and one old tree on its knoll.
const CatTiny = (() => {
  const rows=[[17,22],[16,23],[16,23],[16,23],[16,23],[17,22],[17,22],[18,22]];
  return {
    label:'Đảo Tí Hon', broken:true, noSeaRocks:true, view:[40,1.5,-48,.6],
    land(x,y){const r=rows[y-22];return !!r && x>=r[0] && x<=r[1]},
    tier:(x,y)=>y>=28 ? 1 : 0,
    trails:[[[20,27],[20,28]]],
    decorate({pivot,part,dressing,cellAt,used,key,house,rgb,Trunk,Leaf,LeafDark,tint,Rock,White}) {
      house(cellAt(18,28),0);
      // The old tree leans over the water, a swing on its long branch.
      const p=pivot(dressing,cellAt(21,29),[0,24,0]);
      const b=(x,y,z,w,h,d,c,r=0)=>part(p,[x,y,z],[w,h,d],c,[0,0,r]);
      b(0,1.3,0,.74,2.7,.7,Trunk);
      b(.06,.2,.04,1.16,.42,1.09,tint(Trunk,.82));
      b(.92,2.86,0,2.3,.36,.39,Trunk,18);
      b(-.1,3.42,.1,3.3,1.24,3.05,LeafDark);
      b(.34,4.33,-.12,2.52,.98,2.4,Leaf,3);
      b(-.42,5.02,.2,1.42,.62,1.5,tint(Leaf,1.22),-4);
      b(2.12,3.5,.05,1.38,.82,1.5,Leaf);
      for(const s of [-1,1]) b(2.05,2.2,s*.3,.05,1.9,.05,White);
      b(2.05,1.27,0,.36,.09,.86,rgb(0xb96636));
      part(dressing,[34.2,.21,53.3],[1.1,.62,.9],Rock,[0,28,0]);
      for(let x=17;x<=22;x++) for(let y=28;y<=29;y++) used.add(key(x,y));
    }
  };
})();
