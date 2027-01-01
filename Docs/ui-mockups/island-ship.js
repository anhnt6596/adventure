// The dogs' ship at the island's pier: the one and only ship (ship-tile.js), all sail set. In hold widths, bow toward -Z, the
// middle of her deck at the origin, the sea at -.2; the caller sets the scale and mirrors Z. The game puts its own model of
// her there (Tools/Blender/dog_island.py bakes the place, not the ship).
function LobbyDogShip(T,parent) {
  const Square=.2, Middle=-5.5, ship=new T.Group();
  ship.userData.flagship=true;
  parent.add(ship);
  if(typeof ShipTile==='function'){
    const berth=new T.Group();
    berth.scale.set(Square,Square,-Square);berth.position.z=Middle*Square;
    ship.add(berth);
    ShipTile(T,berth).update(0,true);
  }
  // Rates in whole multiples of .31: the bake loops the island's idle motion over 2 pi / .31 seconds.
  return {ship,update(dt,time,rocking){
    ship.rotation.z=rocking ? .014*Math.sin(time*.93) : 0;
    ship.position.y=rocking ? .038*Math.sin(time*1.24) : 0;
  }};
}
