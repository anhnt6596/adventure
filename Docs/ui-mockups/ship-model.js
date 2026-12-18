// The dogs' ship, shared by the mockups (ship.html, cat-island.html): a plain script, so it loads from file:// too.
// DogShipModel(THREE, parent) builds it under parent (Unity axes, the caller mirrors z) and answers its handles.
function DogShipModel(THREE, parent) {
// What the Blender model does not have (Unity adds it in code): the dogs, the rigging, the chains, the flag.
const extras = [];
// Hold widths (the hold = the base square, 1.8 tiles). Unity axes: bow toward -z; mirrored on z once at the root.
const Bow = -1.2, Stern = 1.3, Deck = 0.02, Draft = -0.62, WaterY = -0.2, Rail = 0.08;
const RampWidth = 1.12, RampLength = 0.6;
const BowStart = -0.4, SternStart = 0.7;      // where the hull starts narrowing toward each end
const BowHalf = 0.64, SternHalf = 0.5;        // half-beam at the very bow (just wider than the ramp) and stern
const Width = 3.6, AdmiralHeight = 0.95, HelmsmanHeight = 0.68;
const Wood=[0.45,0.27,0.14], WoodMid=[0.52,0.32,0.17], WoodDark=[0.3,0.18,0.1], Plank=[0.8,0.62,0.4], PlankLight=[0.88,0.73,0.5],
      Copper=[0.68,0.3,0.2], CopperDark=[0.52,0.22,0.15], Cream=[0.95,0.92,0.82], Iron=[0.24,0.25,0.28], Sail=[0.97,0.94,0.86],
      SailShade=[0.88,0.84,0.74], Glass=[1,0.82,0.38], Rope=[0.82,0.72,0.5], Gold=[1,0.8,0.2], GoldDark=[0.8,0.56,0.12],
      Side=[0.25,0.5,0.88], SideDark=[0.16,0.33,0.62], Red=[0.75,0.16,0.14], Fur=[0.86,0.66,0.42], Bone=[0.96,0.93,0.82], Ear=[0.48,0.3,0.16];


const box = new THREE.BoxGeometry(1, 1, 1);
const mats = new Map();
function mat(col, glow=false) {
  const k = col.join() + glow;
  if (!mats.has(k)) mats.set(k, new THREE.MeshLambertMaterial({ color:new THREE.Color(...col), side:THREE.DoubleSide, emissive: glow ? new THREE.Color(...col).multiplyScalar(0.6) : 0 }));
  return mats.get(k);
}
const D = Math.PI/180;
function pivot(parent, at=[0,0,0], euler=[0,0,0]) {
  const g = new THREE.Group(); g.position.set(...at); g.rotation.set(euler[0]*D, euler[1]*D, euler[2]*D, 'YXZ'); parent.add(g); return g;
}
function part(parent, center, size, col, euler=[0,0,0], glow=false) {
  const m = new THREE.Mesh(box, mat(col, glow)); m.position.set(...center); m.scale.set(...size); m.userData.col = col;
  m.rotation.set(euler[0]*D, euler[1]*D, euler[2]*D, 'YXZ'); m.castShadow = m.receiveShadow = true; parent.add(m); return m;
}
// A cloth of w by h showing a picture (cloths.js), seen from both sides: flags and sails, as Unity hangs them.
const clothMats = new Map();
function cloth(parent, center, w, h, picture, fallback) {
  if (!clothMats.has(picture)) {
    const url = window[picture], tex = url ? new THREE.TextureLoader().load(url) : null;
    if (tex) tex.colorSpace = THREE.SRGBColorSpace;
    clothMats.set(picture, new THREE.MeshLambertMaterial(tex ? { map: tex, alphaTest: 0.5, side: THREE.DoubleSide }
                                                             : { color: new THREE.Color(...fallback), side: THREE.DoubleSide }));
  }
  const m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), clothMats.get(picture));
  m.position.set(...center); m.castShadow = true; parent.add(m); extras.push(m);
  return m;
}
// Marks a part as one that takes shadows in Unity (its faces in the model's Takes material slot): only the three
// floors (the deck, the keep's roof, the sterncastle's roof), the hull's sides and the walls of the keep and the
// sterncastle, with what lies flat on those walls (doors, windows). Nothing else on the ship does.
function takes(m) { m.userData.takes = true; return m; }
// A bar from a to b (points in parent space), thickness t.
function bar(parent, a, b, t, col) {
  const g = new THREE.Group(); parent.add(g);
  part(g, [0, 0, 0], [t, 1, t], col);
  setBar(g, a, b);
  return g;
}
// Re-lays a bar from a to b; a bar drawn in to nothing is hidden.
function setBar(g, a, b) {
  const A = new THREE.Vector3(...a), B = new THREE.Vector3(...b), d = B.clone().sub(A), len = d.length();
  g.position.copy(A.clone().add(B).multiplyScalar(0.5));
  if (len > 1e-5) g.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), d.divideScalar(len));
  g.children[0].scale.y = len;
  g.visible = len > 0.003;
}
// A rounded disc in boxes: two crossed slabs and a square between, lying flat.
function disc(parent, at, size, thick, col) {
  return [part(parent, at, [size, thick, size*0.62], col), part(parent, at, [size*0.62, thick, size], col), part(parent, at, [size*0.88, thick, size*0.88], col)];
}
// A stand-in dog. admiral: big and stout, a navy coat with gold epaulettes, a black bicorne with gold trim, sprawled
// back in his chair, chin up, one leg crossed over the other, an elbow on the armrest and a spyglass in the other paw;
// his seat at the origin.
function dog(parent, at, height, yaw=180, fur=Fur, admiral=false) {
  const s = pivot(parent, at, [0, yaw, 0]); extras.push(s); const g = pivot(s); g.scale.setScalar(height / Width);
  const pants = [0.35,0.35,0.5];
  if (!admiral) {
    for (const x of [-1,1]) part(g, [x*0.1,0.12,0], [0.11,0.24,0.12], pants);
    part(g, [0,0.38,0], [0.34,0.3,0.24], fur);
    for (const x of [-1,1]) part(g, [x*0.22,0.38,0.02], [0.09,0.26,0.1], fur);
    head(g, [0,0.72,0.02], 0, fur);
    return s;
  }
  const Coat = [0.14,0.2,0.42], Boot = [0.1,0.08,0.08];
  // Legs: the left planted, the right crossed over it at the knee.
  part(g, [-0.1,0.06,0.14], [0.13,0.12,0.28], pants); part(g, [-0.1,-0.08,0.27], [0.13,0.22,0.12], pants); part(g, [-0.1,-0.18,0.31], [0.14,0.06,0.18], Boot);
  part(g, [0.02,0.16,0.16], [0.13,0.12,0.3], pants, [8, -25, 0]); part(g, [-0.08,0.14,0.32], [0.13,0.12,0.2], pants, [0, -70, -20]);
  part(g, [-0.19,0.1,0.36], [0.14,0.16,0.08], Boot, [0, -70, 0]);
  // Leaning back: torso, coat tails, belly, the gold buttons and belt.
  const body = pivot(g, [0,0.08,0], [-22, 0, 0]);
  part(body, [0,0.24,0], [0.44,0.36,0.32], Coat);
  part(body, [0,0.18,0.1], [0.36,0.26,0.2], [0.95,0.93,0.88]);
  part(body, [0,0.1,0.02], [0.46,0.05,0.34], [0.12,0.09,0.06]);
  part(body, [0,0.1,0.19], [0.07,0.05,0.02], Gold);
  for (let i=0;i<3;i++) for (const x of [-1,1]) part(body, [x*0.12,0.2+i*0.08,0.165], [0.03,0.03,0.01], Gold);
  for (const x of [-1,1]) { part(body, [x*0.24,0.42,0.0], [0.14,0.04,0.18], Gold); for (let i=0;i<4;i++) part(body, [x*(0.19+i*0.03),0.38,0.0], [0.015,0.05,0.16], Gold); }
  // Right arm out on the armrest; left arm holding the spyglass against his chest.
  part(body, [0.3,0.26,0.02], [0.1,0.28,0.12], Coat, [0, 0, 25]); part(body, [0.36,0.13,0.05], [0.1,0.08,0.1], fur);
  part(body, [-0.26,0.26,0.08], [0.1,0.24,0.12], Coat, [-50, 0, -10]); part(body, [-0.22,0.2,0.2], [0.09,0.08,0.09], fur);
  const glass = pivot(body, [-0.16,0.24,0.22], [0, 0, 60]);
  part(glass, [0,0,0], [0.05,0.3,0.05], Gold); part(glass, [0,0.12,0], [0.065,0.08,0.065], [0.4,0.25,0.12]);
  // Head thrown back, chin up, a smug half-closed look, the bicorne set at an angle.
  const h = head(pivot(body, [0,0.42,0.02]), [0,0.2,0], -14, fur, true);
  part(h, [0,0.24,0], [0.62,0.1,0.16], [0.08,0.07,0.08], [0, 0, -8]);
  part(h, [0,0.31,0], [0.44,0.08,0.13], [0.08,0.07,0.08], [0, 0, -8]);
  part(h, [0,0.2,0], [0.64,0.02,0.17], Gold, [0, 0, -8]);
  part(h, [0.12,0.29,0.07], [0.07,0.07,0.01], Gold);
  return s;
}
// The helmsman, as Dog.BuildHelmsman in Unity: the ordinary dog, tall (stature 1.25), in a striped sailor's shirt with
// a navy collar and a red neckerchief, navy trousers, boots, a white cap with a navy band and a red bobble. Built
// in body heights on BlockFigure's frame; returns the figure and its two arms (pivots at the shoulders).
function sailor(parent, at, height) {
  const s = pivot(parent, at, [0, 180, 0]); extras.push(s); const g = pivot(s); g.scale.setScalar(height / Width);
  const White = [0.95, 0.95, 0.92], Navy = [0.15, 0.2, 0.42], RedK = [0.85, 0.15, 0.12], Boot = [0.1, 0.08, 0.08];
  const Brown = [0.86, 0.66, 0.42], CreamF = [0.97, 0.94, 0.86];
  const st = 1.25, hip = 0.26 * st, shin = hip - 0.04, sleeve = 0.18 * st, neck = 0.34 * st;
  for (const x of [-1, 1]) {
    const leg = pivot(g, [x * 0.1, hip, 0]);
    part(leg, [0, -shin / 2, 0], [0.13, shin, 0.15], Navy); part(leg, [0, -hip + 0.025, 0.02], [0.14, 0.05, 0.18], Boot);
  }
  const torso = pivot(g, [0, hip, 0]);
  part(torso, [0, neck / 2, 0], [0.36, neck, 0.26], White);
  for (let i = 1; i <= 3; i++) part(torso, [0, neck * i * 0.25, 0], [0.365, 0.03, 0.265], Navy);
  part(torso, [0, neck - 0.07, -0.135], [0.28, 0.14, 0.01], Navy);
  part(torso, [0, neck - 0.06, 0.135], [0.08, 0.06, 0.02], RedK);
  const arms = [-1, 1].map(x => {
    const arm = pivot(torso, [x * 0.235, neck - 0.05, 0]);
    part(arm, [0, -sleeve / 2, 0], [0.11, sleeve, 0.13], White); part(arm, [0, -sleeve - 0.035, 0], [0.1, 0.08, 0.11], CreamF);
    return arm;
  });
  const h = pivot(torso, [0, neck, 0]);
  part(h, [0, 0.18, 0.01], [0.46, 0.36, 0.38], Brown);
  part(h, [0, 0.09, 0.26], [0.22, 0.13, 0.14], CreamF);
  part(h, [0, 0.135, 0.335], [0.08, 0.05, 0.03], [0.08, 0.07, 0.07]);
  for (const x of [-1, 1]) { part(h, [x * 0.11, 0.21, 0.205], [0.06, 0.07, 0.02], [0.08, 0.07, 0.07]); part(h, [x * 0.25, 0.2, 0], [0.06, 0.24, 0.16], Ear); }
  part(h, [0, 0.4, 0.01], [0.4, 0.08, 0.34], White); part(h, [0, 0.37, 0.01], [0.42, 0.03, 0.36], Navy); part(h, [0, 0.46, 0.01], [0.06, 0.04, 0.06], RedK);
  return { s, arms };
}
// A dog's head on parent at, pitched (negative = chin up); smug: eyelids half down over the eyes.
function head(parent, at, pitch, fur, smug=false) {
  const h = pivot(parent, at, [pitch, 0, 0]);
  part(h, [0,0,0], [0.46,0.36,0.38], fur);
  part(h, [0,-0.06,0.22], [0.2,0.12,0.12], Cream);
  part(h, [0,-0.02,0.285], [0.08,0.05,0.03], [0.08,0.07,0.07]);
  for (const x of [-1,1]) {
    part(h, [x*0.25,0.03,0], [0.06,0.24,0.16], Ear);
    part(h, [x*0.11,0.04,0.19], [0.06,0.07,0.02], [0.08,0.07,0.07]);
    if (smug) part(h, [x*0.11,0.065,0.198], [0.075,0.035,0.02], fur);
  }
  if (smug) part(h, [0.03,-0.11,0.215], [0.1,0.015,0.02], [0.3,0.1,0.1], [0, 0, 12]);
  return h;
}
// The fisher, as DogShip.Fisher in Unity: the ordinary dog sitting on a little crate, a straw hat, a green vest,
// holding his rod out ahead of him. Built in body heights; at is his crate's foot, yaw his facing. Returns the
// figure, its arms (pivots at the shoulders) and the rod (pivot at his paws, pitched up) with its tip.
function fisherDog(parent, at, height, yaw) {
  const s = pivot(parent, at, [0, yaw, 0]); extras.push(s); const g = pivot(s); g.scale.setScalar(height / Width);
  const Straw = [0.93, 0.8, 0.45], Vest = [0.36, 0.45, 0.25], Pants = [0.35, 0.35, 0.5], Boot = [0.1, 0.08, 0.08], Bamboo = [0.72, 0.58, 0.3];
  const seat = 0.2;
  part(g, [0, seat / 2, -0.03], [0.3, seat, 0.26], WoodMid);
  part(g, [0, seat - 0.01, -0.03], [0.32, 0.02, 0.28], WoodDark);
  for (const x of [-1, 1]) {
    part(g, [x * 0.1, seat + 0.06, 0.08], [0.12, 0.12, 0.3], Pants);
    part(g, [x * 0.1, (seat + 0.06) / 2, 0.21], [0.11, seat + 0.06, 0.11], Pants);
    part(g, [x * 0.1, 0.03, 0.24], [0.13, 0.06, 0.17], Boot);
  }
  part(g, [0, seat + 0.2, -0.04], [0.34, 0.3, 0.24], Fur);
  part(g, [0, seat + 0.19, -0.04], [0.36, 0.26, 0.26], Vest);
  const h = head(g, [0, seat + 0.53, 0], 0, Fur);
  part(h, [0, 0.2, 0], [0.66, 0.025, 0.6], Straw);
  part(h, [0, 0.27, 0], [0.38, 0.12, 0.34], Straw);
  part(h, [0, 0.225, 0], [0.39, 0.03, 0.35], Red);
  const arms = [-1, 1].map(x => {
    const arm = pivot(g, [x * 0.22, seat + 0.3, -0.02], [-65, -x * 35, 0]);
    part(arm, [0, -0.12, 0], [0.1, 0.24, 0.11], Fur); part(arm, [0, -0.26, 0], [0.1, 0.08, 0.1], Cream);
    return arm;
  });
  const rod = pivot(g, [0, seat + 0.18, 0.17], [-40, 0, 0]), Long = 2.4;
  part(rod, [0, 0, Long / 2 - 0.25], [0.035, 0.035, Long], Bamboo);
  part(rod, [0, 0, -0.2], [0.05, 0.05, 0.14], WoodDark);
  part(rod, [0.05, -0.02, 0.05], [0.06, 0.06, 0.04], Iron);
  const tip = pivot(rod, [0, 0, Long - 0.25]);
  return { s, arms, rod, tip };
}

// ---------- the hull's shape ----------
// Half-beam at deck level along z: full amidships, curving in round to the bow (still wider than the ramp) and stern.
function halfBeam(z) {
  if (z < BowStart) { const t = Math.min(1, (BowStart - z) / (BowStart - Bow)); return BowHalf + (1 - BowHalf) * Math.sqrt(1 - t*t); }
  if (z > SternStart) { const t = Math.min(1, (z - SternStart) / (Stern - SternStart)); return SternHalf + (1 - SternHalf) * Math.sqrt(1 - t*t); }
  return 1;
}
// Going down (d = 0 at deck, 1 at the keel): the sides round in like a bilge, the bow rakes back, the stern undercuts.
const sideAt = d => Math.max(0.1, Math.pow(Math.cos(d * Math.PI / 2), 0.55));
const bowAt = d => Bow + 0.45 * Math.pow(d, 1.3);
const sternAt = d => Stern - 0.12 * d - 0.3 * d * d;

const ship = pivot(parent); ship.scale.setScalar(Width);
const pennants = [], sails = [];
let rampPivot, ensignPivot, helmDoor, helmHole, helmsman, helmPath, helmArms;
const FlagThick = 0.008;   // the stern flag's sheet
// The admirals' chairs: each one's hatch in the keep's roof (x by z), the hatches' centres (the first admiral's at
// the back in the middle, the two more a player can have in front of it either side), and how far down a chair is
// stowed.
// A chair is built at the size of ChairHatch and shrunk to ThroneSize, the admiral in it with it.
const ThroneSize = 0.75, ChairHatch = [0.38, 0.3], ThroneHatch = ChairHatch.map(v => v * ThroneSize);
const Thrones = [[0, 0.215], [-0.25, -0.06], [0.25, -0.06]], ThroneDrop = 0.5;   // the back one's rim at the red carpet's edge
// Each admiral's little table beside his chair, on a lift of its own (the hatch square, its centre): the middle
// one's on his left, the front ones' at their front outer corners. Lemonade and a firecracker on it for now; each
// admiral will bring his own things.
// Built at TableLift's size and shrunk to TableSize.
const TableSize = 0.7, TableLift = 0.12, TableHatch = TableLift * TableSize, Tables = [[0.23, 0.215], [-0.34, -0.26], [0.34, -0.26]];   // all as far from their chairs
const thrones = [];

(function hull() {
  const Layers = 14, dz = 0.04, HullTop = Deck - 0.014, h = (HullTop - Draft) / Layers;
  for (let i = 0; i < Layers; i++) {
    const d = (i + 0.5) / Layers, y = HullTop - (i + 0.5) * h;
    const col = i === 0 ? Side : i === 1 ? GoldDark : y > WaterY + 0.03 ? (i % 2 ? Wood : WoodMid) : y > WaterY - 0.03 ? Cream : (i % 2 ? Copper : CopperDark);
    for (let z0 = bowAt(d); z0 < sternAt(d) - 1e-4; z0 += dz) {
      const z = Math.min(z0 + dz/2, sternAt(d) - dz/2);
      takes(part(ship, [0, y, z], [2 * halfBeam(z) * sideAt(d), h + 0.002, dz + 0.002], col));
    }
  }
  // Keel and rudder.
  const k0 = bowAt(1), k1 = sternAt(1);
  part(ship, [0, Draft - 0.03, (k0 + k1) / 2], [0.07, 0.06, k1 - k0], WoodDark);
  part(ship, [0, (WaterY + Draft) / 2 - 0.02, Stern - 0.12], [0.04, -WaterY + Draft - 0.05, 0.22].map(Math.abs), CopperDark);
  part(ship, [0, WaterY + 0.08, Stern - 0.04], [0.052, 0.2, 0.05], WoodDark);
  // Deck: planks following the outline, the road strip ahead of the hold paler.
  for (let z0 = Bow; z0 < Stern - 1e-4; z0 += 0.04) {
    const z = z0 + 0.02, hb = halfBeam(z);
    takes(part(ship, [0, Deck - 0.006, z], [2 * hb - 0.06, 0.02, 0.042], Plank));
  }
  for (let i = -4; i <= 4; i++) takes(part(ship, [i * 0.2, Deck + 0.007, 0.05], [0.006, 0.006, 2.1], WoodDark));
  takes(part(ship, [0, Deck + 0.013, (Bow - 0.5) / 2], [RampWidth, 0.006, -0.5 - Bow], PlankLight));
  // Bulwark following the curve, a gold cap on it, round shields in the side's colour along its outside.
  const rail = [];
  for (let z = Bow; z <= Stern + 1e-6; z += 0.05) rail.push([halfBeam(z) - 0.02, z]);
  for (const s of [-1, 1]) {
    for (let i = 0; i < rail.length - 1; i++) {
      const [x0, z0] = rail[i], [x1, z1] = rail[i + 1];
      if (z0 < Bow + 0.01 && Math.abs(x0) < RampWidth / 2 + 0.04) continue;
      const len = Math.hypot(x1 - x0, z1 - z0), yaw = Math.atan2(s * (x1 - x0), z1 - z0) / D;
      part(ship, [s * (x0 + x1) / 2, Deck + Rail / 2, (z0 + z1) / 2], [0.04, Rail, len + 0.01], WoodMid, [0, yaw, 0]);
      part(ship, [s * (x0 + x1) / 2, Deck + Rail + 0.008, (z0 + z1) / 2], [0.055, 0.016, len + 0.012], Gold, [0, yaw, 0]);
    }
    for (const z of [-0.3, -0.05, 0.2, 0.45]) {
      const x = s * (halfBeam(z) + 0.012), sh = pivot(ship, [x, Deck + 0.02, z], [0, 0, s * 90]);
      disc(sh, [0, 0, 0], 0.13, 0.015, Side); disc(sh, [0, 0.01, 0], 0.08, 0.015, SideDark); disc(sh, [0, 0.018, 0], 0.035, 0.015, Gold);
    }
    // Gun ports with their lids up and the cannon run out.
    for (const z of [-0.18, 0.33]) {
      const x = s * (halfBeam(z) + 0.004);
      part(ship, [x, Deck - 0.13, z], [0.012, 0.08, 0.09], WoodDark);
      part(ship, [x + s * 0.03, Deck - 0.075, z], [0.012, 0.08, 0.09], Red, [0, 0, -s * 50]);
      part(ship, [x + s * 0.05, Deck - 0.13, z], [0.1, 0.04, 0.04], Iron, [0, 0, 0]);
    }
  }
  // Two chasers in the bow's face, below the ramp's slot either side of it, run out straight ahead.
  for (const s of [-1, 1]) {
    const z = bowAt(0.24), x = s * 0.66;
    const port = pivot(ship, [x, Deck - 0.13, z]);
    part(port, [0, 0, -0.01], [0.09, 0.08, 0.014], WoodDark);
    part(port, [0, 0.055, -0.035], [0.09, 0.012, 0.08], Red, [-40, 0, 0]);
    part(port, [0, 0, -0.07], [0.045, 0.045, 0.13], Iron);
    part(port, [0, 0, -0.135], [0.055, 0.055, 0.02], Iron);
  }
})();

// Two anchors made of dog bones, one hung at each side of the bow: a bone for the shank, a bone across its head for
// the stock, one across its foot for the crown, a ring at the top. In battle they drop on their chains into the water; back to sea they come up again.
const anchors = [];
function boneBar(parent, at, len, t, euler, col) {
  const b = pivot(parent, at, euler);
  part(b, [0, 0, 0], [len, t, t], col);
  for (const e of [-1, 1]) for (const k of [-1, 1]) part(b, [e * len / 2, k * t * 0.55, 0], [t * 1.5, t * 1.5, t * 1.5], col);
  return b;
}
for (const s of [-1, 1]) {
  const z = -0.8, hawse = [s * (halfBeam(z) + 0.01), Deck - 0.02, z];
  part(ship, hawse, [0.03, 0.04, 0.05], Gold);
  // Stowed high against the hull, clear of the water.
  const a = pivot(ship, [hawse[0] + s * 0.02, Deck + 0.03, z]); a.scale.setScalar(0.8); a.name = 'Anchor' + anchors.length;
  part(a, [0, -0.005, 0], [0.012, 0.03, 0.03], Gold);
  boneBar(a, [0, -0.12, 0], 0.2, 0.026, [0, 0, 90], Bone);
  boneBar(a, [0, -0.04, 0], 0.12, 0.02, [0, 90, 0], Bone);
  boneBar(a, [0, -0.22, 0], 0.16, 0.024, [0, 90, 0], Bone);
  const chain = bar(ship, hawse, [hawse[0], hawse[1] - 0.04, z], 0.012, Iron); extras.push(chain);
  anchors.push({ a, chain, top: Deck + 0.03, x: hawse[0] + s * 0.02, z, hawse });
}


(function ramp() {
  // Stored under the front deck; it slides straight out through the bow, its top level with the deck.
  rampPivot = pivot(ship, [0, Deck - 0.012, Bow + RampLength]); rampPivot.name = 'Ramp';
  // Boards laid across it with a thin gap between, in three wood tones, on two dark runners underneath that show
  // through the gaps; all within the old slab's depth (0 down to -0.03) so it still stows in the bow.
  const Boards = 6, Pitch = RampLength / Boards, Tones = [Plank, PlankLight, [0.74, 0.57, 0.37]];
  for (let i = 0; i < Boards; i++)
    takes(part(rampPivot, [0, -0.009, -(i + 0.5) * Pitch], [RampWidth - 0.08, 0.018, Pitch - 0.012], Tones[(i * 2 + (i >> 1)) % 3]));
  for (const s of [-1, 1]) takes(part(rampPivot, [s * 0.3, -0.024, -RampLength / 2], [0.08, 0.012, RampLength - 0.02], WoodDark));
  for (const s of [-1, 1]) takes(part(rampPivot, [s * (RampWidth / 2 - 0.01), -0.019, -RampLength / 2], [0.03, 0.03, RampLength + 0.012], Gold));
  // Gold dog heads on the bow posts either side of the ramp, looking ahead.
  for (const s of [-1, 1]) {
    const post = pivot(ship, [s * (RampWidth / 2 + 0.045), Deck, Bow + 0.03]);
    part(post, [0, 0.07, 0], [0.07, 0.14, 0.07], WoodDark);
    const head = pivot(post, [0, 0.17, -0.005]);   // its back just behind the post's, not flush with it
    part(head, [0, 0, 0], [0.1, 0.08, 0.09], Gold); part(head, [0, -0.01, -0.06], [0.06, 0.045, 0.05], Gold);
    for (const e of [-1, 1]) part(head, [e * 0.055, -0.01, 0.01], [0.02, 0.08, 0.05], GoldDark);
    part(head, [0, 0, -0.088], [0.025, 0.02, 0.01], WoodDark);
  }
})();

// The keep amidships, where the base stood: a box one hold wide that hides where the troops appear, a big black
// doorway in its front (gold frame, banners either side) that they come out of; corner pillars, lit windows, a gilded
// rail round its roof terrace, and up there the admirals' chairs, which rise out of the roof for battle.
(function keep() {
  const H = 0.45, top = Deck + 0.4;
  // The keep is the base the cats attack: a part of its own (Keep), the only one that flashes when hit.
  const k = pivot(ship, [0, 0, 0]); k.name = 'Keep';
  takes(part(k, [0, Deck + 0.2, 0], [0.9, 0.4, 0.9], WoodMid));
  for (let y = 0.08; y < 0.4; y += 0.08) takes(part(k, [0, Deck + y, 0], [0.905, 0.006, 0.905], Wood));
  for (const x of [-1, 1]) for (const z of [-1, 1]) {
    part(k, [x * H, Deck + 0.21, z * H], [0.09, 0.42, 0.09], WoodDark);
    part(k, [x * H, Deck + 0.43, z * H], [0.11, 0.04, 0.11], Gold);
  }
  takes(part(k, [0, top, 0], [0.96, 0.04, 0.96], Side));
  takes(part(k, [0, top + 0.025, 0], [0.98, 0.012, 0.98], Gold));
  // The doorway the troops come out of, facing the ramp.
  // Flat on the wall, these take shadows with it (else a shadowed wall shows them as bright patches).
  takes(part(k, [0, Deck + 0.13, -H - 0.004], [0.32, 0.26, 0.01], [0.05, 0.04, 0.04]));
  takes(part(k, [0, Deck + 0.27, -H - 0.008], [0.4, 0.04, 0.015], Gold));
  for (const s of [-1, 1]) takes(part(k, [s * 0.18, Deck + 0.13, -H - 0.008], [0.04, 0.27, 0.015], Gold));
  takes(part(k, [0, Deck + 0.33, -H - 0.01], [0.09, 0.06, 0.01], Gold));
  for (const s of [-1, 1]) {
    takes(part(k, [s * 0.3, Deck + 0.24, -H - 0.006], [0.1, 0.24, 0.006], Side));
    takes(part(k, [s * 0.3, Deck + 0.13, -H - 0.006], [0.05, 0.03, 0.006], Side));
    for (const z of [-0.18, 0.18]) takes(part(k, [s * (H + 0.004), Deck + 0.24, z], [0.01, 0.09, 0.08], Glass, [0, 0, 0], true));
    takes(part(k, [s * 0.2, Deck + 0.24, H + 0.004], [0.08, 0.09, 0.01], Glass, [0, 0, 0], true));
  }
  // Roof terrace: gilded posts round it but for the gap where the stairs come up, the admirals' chairs.
  for (let i = -4; i <= 4; i++) for (const s of [-1, 1]) {
    part(k, [i * 0.1, top + 0.06, s * 0.44], [0.02, 0.07, 0.02], Gold);
    if (s < 0 || i * 0.1 < 0.22) part(k, [s * 0.44, top + 0.06, i * 0.1], [0.02, 0.07, 0.02], Gold);
  }
  for (const s of [-1, 1]) part(k, [0, top + 0.1, s * 0.44], [0.9, 0.015, 0.015], Gold);
  part(k, [-0.44, top + 0.1, 0], [0.015, 0.015, 0.9], Gold);
  part(k, [0.44, top + 0.1, -0.11], [0.015, 0.015, 0.68], Gold);
  takes(part(k, [0, top + 0.03, 0], [0.7, 0.01, 0.7], Red));
  // The chair comes up for battle only: a hatch in the roof, its doors hinged at the sides, and the chair on a lift
  // under it with the admiral already in it. The chair: a red seat on gold legs, a tall gold back, arms either side.
  // A hatch w by d in the roof at (x, z), its doors hinged at the sides, and the lift under it.
  const lift = (name, x, z, w, d) => {
    const hole = takes(part(k, [x, top + 0.037, z], [w, 0.004, d], [0.04, 0.03, 0.03]));
    hole.name = `${name}Hole`;
    const doors = [];
    for (const e of [-1, 1]) {
      takes(part(k, [x + e * (w / 2 + 0.01), top + 0.04, z], [0.02, 0.012, d + 0.04], Gold));
      takes(part(k, [x, top + 0.04, z + e * (d / 2 + 0.01)], [w + 0.04, 0.012, 0.02], Gold));
      const hinge = pivot(k, [x + e * w / 2, top + 0.046, z]); hinge.name = `${name}Door${e < 0 ? 'L' : 'R'}`;
      takes(part(hinge, [-e * w / 4, 0, 0], [w / 2 - 0.004, 0.012, d - 0.004], Red));
      takes(part(hinge, [-e * w / 4, 0.007, 0], [0.02, 0.004, d - 0.03], Gold));
      doors.push({ hinge, e });
    }
    const up = pivot(k, [x, top, z]); up.name = name;
    return { hole, doors, up };
  };
  Thrones.forEach(([x, z], i) => {
    const seat = lift(`Throne${i}`, x, z, ThroneHatch[0], ThroneHatch[1]);
    const chair = seat.up; chair.scale.setScalar(ThroneSize);
    part(chair, [0, 0.044, 0], [ChairHatch[0] - 0.02, 0.012, ChairHatch[1] - 0.02], Red);
    // The seat a little short at the front, so the admiral sits back against the back with his shins over its edge.
    // The front legs stand a hair back from its front, not flush: their faces in its plane would fight.
    for (const lx of [-1, 1]) for (const lz of [-0.04, 0.08]) part(chair, [lx * 0.12, 0.06, lz], [0.03, 0.08, 0.03], Gold);
    part(chair, [0, 0.11, 0.0225], [0.3, 0.035, 0.165], Red);
    // The back only up to the admiral's shoulders, so his head shows from behind.
    part(chair, [0, 0.19, 0.09], [0.296, 0.16, 0.03], Gold, [-10, 0, 0]);   // a hair narrower than the seat: no shared side
    part(chair, [0, 0.195, 0.073], [0.23, 0.11, 0.01], Red, [-10, 0, 0]);
    for (const lx of [-1, 1]) part(chair, [lx * 0.15, 0.18, 0.0225], [0.035, 0.03, 0.165], Gold);
    dog(chair, [0, 0.13, -0.015], AdmiralHeight, 180, Fur, true).name = `Admiral${i}`;
    // The table: a gold-rimmed top on one leg; a glass of lemonade (a lemon slice on the rim, a straw) and a red
    // firecracker standing on end, gold-banded, its fuse up.
    const t = lift(`Table${i}`, Tables[i][0], Tables[i][1], TableHatch, TableHatch), table = t.up, ty = 0.141;
    table.scale.setScalar(TableSize);
    part(table, [0, 0.044, 0], [TableLift - 0.015, 0.012, TableLift - 0.015], Red);
    part(table, [0, 0.09, 0], [0.02, 0.08, 0.02], Gold);
    part(table, [0, 0.128, 0], [0.104, 0.006, 0.104], Gold);
    part(table, [0, 0.135, 0], [0.1, 0.012, 0.1], WoodDark);
    part(table, [-0.02, ty + 0.018, 0.015], [0.024, 0.036, 0.024], [0.98, 0.88, 0.4]);
    part(table, [-0.034, ty + 0.034, 0.015], [0.006, 0.016, 0.016], [0.98, 0.85, 0.15]);
    part(table, [-0.014, ty + 0.045, 0.012], [0.004, 0.03, 0.004], [0.95, 0.2, 0.2], [0, 0, -15]);
    part(table, [0.022, ty + 0.025, -0.015], [0.016, 0.05, 0.016], [0.85, 0.12, 0.1]);
    part(table, [0.022, ty + 0.03, -0.015], [0.018, 0.008, 0.018], Gold);
    part(table, [0.022, ty + 0.058, -0.015], [0.004, 0.016, 0.004], [0.2, 0.15, 0.1]);
    thrones.push({ hole: seat.hole, doors: seat.doors, chair, table: t });
  });
  // Stairs up the keep's starboard side, rising toward the stern, a gilded handrail along their outer edge.
  const Steps = 8, rise = 0.4 / Steps, z0s = -0.36, z1s = 0.4, run = (z1s - z0s) / Steps;
  for (let i = 0; i < Steps; i++) {
    const hgt = (i + 1) * rise;
    takes(part(ship, [0.53, Deck + hgt / 2, z0s + (i + 0.5) * run], [0.15, hgt, run + 0.002], i % 2 ? WoodMid : Wood));
    takes(part(ship, [0.53, Deck + hgt + 0.003, z0s + (i + 0.5) * run], [0.15, 0.006, run - 0.01], PlankLight));
  }
  part(ship, [0.61, Deck + 0.03, z0s - 0.01], [0.025, 0.08, 0.025], Gold);
  bar(ship, [0.61, Deck + 0.08, z0s], [0.61, top + 0.1, z1s - 0.02], 0.015, Gold);
  for (let i = 1; i < Steps; i += 2) part(ship, [0.61, Deck + (i + 1) * rise + 0.04, z0s + (i + 0.5) * run], [0.015, 0.08, 0.015], Gold);
  // Barrels, crates and a coil of rope on deck beside it.
  // The port pair stand by the crate, out of the fisher's way.
  for (const [x, z] of [[-0.86, -0.36], [-0.86, -0.25], [0.74, 0.18]]) {
    part(ship, [x, Deck + 0.06, z], [0.1, 0.12, 0.1], WoodMid); part(ship, [x, Deck + 0.06, z], [0.11, 0.02, 0.11], Iron);
  }
  part(ship, [-0.66, Deck + 0.05, -0.36], [0.14, 0.1, 0.14], Plank); part(ship, [-0.66, Deck + 0.13, -0.35], [0.1, 0.07, 0.1], Plank, [0, 20, 0]);
  disc(ship, [-0.68, Deck + 0.02, -0.12], 0.14, 0.03, Rope); disc(ship, [-0.68, Deck + 0.03, -0.12], 0.06, 0.03, WoodDark);
})();

// The fisher on deck amidships, where the barrels stood, facing out (spot Fisher), his bucket beside him toward the bow,
// the line from his rod's tip down to the water, the fish he lands. Only with the Fishing Dog card.
const fisher = (() => {
  const FisherHeight = 0.6;
  const spot = pivot(ship, [-0.84, Deck, 0.2]); spot.name = 'Fisher';
  const bucketSpot = pivot(ship, [-0.78, Deck, 0.06]);
  const f = fisherDog(ship, [-0.84, Deck, 0.2], FisherHeight, -90);
  const bucket = pivot(bucketSpot); extras.push(bucket);   // the fisher's own (Dog.BuildFisher in Unity)
  // Open at the top: a bottom, four staves, water a little way down inside, the handle laid down to one side.
  const B = 0.07, wall = 0.008;
  part(bucket, [0, 0.004, 0], [B, 0.008, B], WoodDark);
  for (const e of [-1, 1]) {
    part(bucket, [e * (B - wall) / 2, B / 2, 0], [wall, B, B], WoodMid);
    part(bucket, [0, B / 2, e * (B - wall) / 2], [B - 2 * wall, B, wall], WoodMid);
  }
  for (const y of [0.015, 0.055]) {
    for (const e of [-1, 1]) {
      part(bucket, [e * (B / 2 + 0.001), y, 0], [0.004, 0.008, B + 0.006], Iron);
      part(bucket, [0, y, e * (B / 2 + 0.001)], [B + 0.006, 0.008, 0.004], Iron);
    }
  }
  part(bucket, [0, 0.04, 0], [B - 2 * wall, 0.004, B - 2 * wall], [0.3, 0.55, 0.8]);
  // The handle down against the bucket's front, from its lugs on the sides.
  const hz = B / 2 + 0.006;
  bar(bucket, [-0.038, 0.06, 0], [-0.038, 0.03, hz], 0.005, Iron); bar(bucket, [0.038, 0.06, 0], [0.038, 0.03, hz], 0.005, Iron);
  bar(bucket, [-0.038, 0.03, hz], [0.038, 0.03, hz], 0.005, Iron);
  // Its lid off, stood on edge leaning back against the bucket's front, over the handle; a grip on its face.
  part(bucket, [0, 0.038, 0.056], [0.078, 0.076, 0.008], WoodDark, [-15, 0, 0]);
  part(bucket, [0, 0.042, 0.062], [0.04, 0.01, 0.008], WoodMid, [-15, 0, 0]);
  const line = bar(ship, [0, 0, 0], [0, -0.1, 0], 0.003, [0.92, 0.92, 0.88]); extras.push(line);
  const fish = pivot(ship); extras.push(fish);
  part(fish, [0, 0, 0], [0.014, 0.022, 0.05], [0.45, 0.65, 0.82]);
  part(fish, [0, -0.006, 0], [0.012, 0.01, 0.042], [0.9, 0.92, 0.95]);
  part(fish, [0, 0, 0.032], [0.005, 0.026, 0.018], [0.35, 0.52, 0.7]);
  part(fish, [0, 0.004, -0.016], [0.016, 0.006, 0.006], [0.08, 0.07, 0.07]);
  fish.visible = false;
  return { ...f, bucketSpot, bucket, line, fish, on: true, t: -1, from: null };
})();

// A round turret at each bow corner, either side of the ramp like towers at a gate, a sentry on each throwing bones: a flared foot, a banded drum with a
// round shield on its outward face, a jutting gold-rimmed platform with merlons capped in the side's colour, and a
// ladder up its back.
for (const s of [-1, 1]) {
  const post = pivot(ship, [s * 0.745, Deck, -0.86]), h = 0.2;
  post.scale.set(0.9, 1, 0.9);
  disc(post, [0, 0.02, 0], 0.3, 0.04, WoodDark);
  disc(post, [0, 0.11, 0], 0.24, 0.16, WoodMid);
  disc(post, [0, h - 0.01, 0], 0.34, 0.03, WoodDark).forEach(takes);   // the platform the guard stands on
  disc(post, [0, h + 0.008, 0], 0.32, 0.01, Gold).forEach(takes);
  // A light gilded rail round the platform, the same as the ship's, open over the ladder.
  const ring = 0.15, railH = 0.07, open_ = a => a > 75 * D && a < 105 * D;
  for (let k = 0; k < 12; k++) {
    const a0 = k * 30 * D, a1 = (k + 1) * 30 * D;
    if (!open_(a0)) part(post, [Math.cos(a0) * ring, h + railH / 2, Math.sin(a0) * ring], [0.016, railH, 0.016], Gold);
    if (open_(a0) || open_(a1)) continue;
    const m = (a0 + a1) / 2, len = 2 * ring * Math.sin(15 * D);
    part(post, [Math.cos(m) * ring, h + railH, Math.sin(m) * ring], [0.022, 0.016, len + 0.01], Gold, [0, -m / D, 0]);
    part(post, [Math.cos(m) * ring, h + railH * 0.45, Math.sin(m) * ring], [0.012, 0.01, len], GoldDark, [0, -m / D, 0]);
  }
  const sh = pivot(post, [s * 0.125, 0.1, 0], [0, 0, s * 90]);
  disc(sh, [0, 0, 0], 0.1, 0.012, Side); disc(sh, [0, 0.008, 0], 0.06, 0.012, SideDark); disc(sh, [0, 0.014, 0], 0.025, 0.012, Gold);
  for (const e of [-1, 1]) part(post, [e * 0.035, h / 2, 0.13], [0.012, h, 0.012], WoodDark);
  for (let i = 1; i < 5; i++) part(post, [0, i * h / 5, 0.13], [0.08, 0.01, 0.01], WoodDark);
  // Its top is a slot to build a defender on later; empty for now.
  pivot(post, [0, h + 0.015, 0]).name = 'Guard' + (s < 0 ? 0 : 1);
}

// The sterncastle: raised above the keep's roof so the helmsman sees over the whole ship, its front wall facing the
// hold with a door and windows, a gilded rail round its roof, the stern gallery of lit windows and a gold paw on the
// transom, lanterns, the wheel. Its stairs climb out of a notch in each front corner to a landing, then turn inward,
// down along the castle's front to the deck.
(function sterncastle() {
  const z0 = 0.78, h = 0.48, xn = 0.68, zn = z0 + 0.16, rise = (h + 0.02) / 8, run_ = 0.04;
  // Two storeys of windows, front and back alike, over the wall that shows above the ship's rail.
  const WindowRows = [Rail + (h - Rail) / 4, Rail + (h - Rail) * 3 / 4];
  for (let z = z0; z < Stern - 0.02; z += 0.04) {
    const notch = z + 0.02 < zn;
    takes(part(ship, [0, Deck + h / 2, z + 0.02], [notch ? 2 * xn : 2 * halfBeam(z + 0.02) - 0.08, h, 0.042], WoodMid));
    takes(part(ship, [0, Deck + h + 0.01, z + 0.02], [notch ? 2 * xn + 0.02 : 2 * halfBeam(z + 0.02) - 0.04, 0.02, 0.042], Plank));
  }
  // The door the helmsman goes in and out by: hinged on its starboard side, away from him as he comes, it swings out;
  // dark inside.
  helmHole = takes(part(ship, [0, Deck + 0.12, z0 - 0.001], [0.12, 0.24, 0.004], [0.04, 0.03, 0.03])); helmHole.name = 'HelmDoorHole';
  helmDoor = pivot(ship, [0.06, Deck + 0.12, z0 - 0.003]); helmDoor.name = 'HelmDoor';
  takes(part(helmDoor, [-0.06, 0, 0], [0.12, 0.24, 0.01], WoodDark));
  takes(part(ship, [0, Deck + 0.25, z0 - 0.004], [0.14, 0.02, 0.01], Gold));
  // Windows on the front in the same rows and columns as the stern gallery's, but for the middle one, where the door is.
  for (const y of WindowRows) for (const s of [-1, 1]) for (const x of [0.18, 0.36]) {
    takes(part(ship, [s * x, Deck + y, z0 - 0.002], [0.1, 0.09, 0.004], Glass, [0, 0, 0], true));
  }
  // A gilded rail closed all the way round the roof but at the head of each stair.
  const roof = Deck + h + 0.02, railH = 0.08, zs = Stern - 0.05;
  const edge = [];
  for (let z = zn + 0.03; z < zs; z += 0.05) edge.push([halfBeam(z) - 0.06, z]);
  edge.push([halfBeam(zs) - 0.06, zs]);
  const run = (x0, z0_, x1, z1_) => {
    const len = Math.hypot(x1 - x0, z1_ - z0_), yaw = Math.atan2(x1 - x0, z1_ - z0_) / D;
    part(ship, [(x0 + x1) / 2, roof + railH, (z0_ + z1_) / 2], [0.025, 0.02, len + 0.02], Gold, [0, yaw, 0]);
    part(ship, [(x0 + x1) / 2, roof + railH * 0.45, (z0_ + z1_) / 2], [0.015, 0.012, len + 0.01], GoldDark, [0, yaw, 0]);
    const n = Math.max(1, Math.round(len / 0.07));
    for (let i = 0; i <= n; i++) part(ship, [x0 + (x1 - x0) * i / n, roof + railH / 2, z0_ + (z1_ - z0_) * i / n], [0.018, railH, 0.018], Gold);
  };
  for (const s of [-1, 1]) for (let i = 0; i < edge.length - 1; i++) run(s * edge[i][0], edge[i][1], s * edge[i + 1][0], edge[i + 1][1]);
  const xs = halfBeam(zs) - 0.06, xr = xn - 0.03, xo = xn + 0.18;
  run(-xs, zs, xs, zs);
  run(-xr, z0 + 0.03, xr, z0 + 0.03);
  for (const s of [-1, 1]) {
    run(s * xr, z0 + 0.03, s * xr, zn);
    // Lower flight up from the deck, outward along the castle's front; the landing in the corner; the upper flight
    // aft through the notch onto the roof.
    for (let i = 0; i < 4; i++) {
      const y = (i + 1) * rise, x = xn - 4 * run_ + (i + 0.5) * run_;
      takes(part(ship, [s * x, Deck + y / 2, z0 - 0.08], [run_ + 0.002, y, 0.16], i % 2 ? Plank : PlankLight));
    }
    takes(part(ship, [s * (xn + 0.09), Deck + 2 * rise, z0 - 0.08], [0.18, 4 * rise, 0.16], Plank));
    for (let i = 0; i < 4; i++) {
      const y = (i + 5) * rise;
      takes(part(ship, [s * (xn + 0.09), Deck + y / 2, z0 + (i + 0.5) * run_], [0.18, y, run_ + 0.002], i % 2 ? Plank : PlankLight));
    }
    // Handrails on the open sides: the front of the lower flight and the landing, the outside of the upper flight.
    const zf = z0 - 0.155, hr = 0.08;
    const path = [[xn - 4 * run_ + 0.01, Deck + rise + hr, zf], [xn, Deck + 4 * rise + hr, zf], [xo - 0.01, Deck + 4 * rise + hr, zf],
                  [xo - 0.01, Deck + 4 * rise + hr, z0], [xo - 0.01, roof + railH, zn]];
    for (let i = 0; i < path.length - 1; i++)
      bar(ship, [s * path[i][0], path[i][1], path[i][2]], [s * path[i + 1][0], path[i + 1][1], path[i + 1][2]], 0.018, Gold);
    for (const [x, y, z] of path) part(ship, [s * x, y - hr / 2, z], [0.022, hr, 0.022], GoldDark);
  }
  // Stern gallery: two rows of lit windows across the back, one for each deck of the castle, a gold
  // paw on the transom under them.
  const zb = Stern + 0.003;   // just proud of the castle's back wall
  for (const y of WindowRows) for (let i = -2; i <= 2; i++) {
    takes(part(ship, [i * 0.18, Deck + y, zb], [0.1, 0.09, 0.004], Glass, [0, 0, 0], true));
  }
  const paw = pivot(ship, [0, Deck - 0.12, sternAt(0.2) + 0.002]);
  takes(part(paw, [0, -0.02, 0], [0.12, 0.09, 0.012], Gold));
  for (let i = 0; i < 4; i++) takes(part(paw, [-0.075 + i * 0.05, 0.05 - (i === 0 || i === 3 ? 0.02 : 0), 0], [0.035, 0.04, 0.012], Gold));
  // Lanterns on posts standing on the roof, just inside the stern rail.
  // The nation's flag on a staff at the stern, always flying (the masts' pennants go down with them in battle).
  // The flag is one cloth showing a picture (cloths.js), seen from both sides, as in Unity; the player's own
  // design later is only another picture.
  part(ship, [0, roof + 0.03, Stern - 0.1], [0.07, 0.06, 0.07], WoodDark);
  part(ship, [0, roof + 0.24, Stern - 0.1], [0.03, 0.48, 0.03], WoodDark);
  part(ship, [0, roof + 0.49, Stern - 0.1], [0.05, 0.04, 0.05], Gold);
  const ensign = pivot(ship, [0, roof + 0.37, Stern - 0.1]); pennants.push(ensign); ensignPivot = ensign; ensign.name = 'Ensign';
  // Like a sail, and drawn as the course: one sheet with its thickness, the picture on both faces.
  const fh = 0.32 * 311 / 512;
  part(ensign, [0.17, 0, 0], [0.32, fh, FlagThick], Sail).userData.picture = true;
  for (const f of [-1, 1]) cloth(ensign, [0.17, 0, f * (FlagThick / 2 + 0.0015)], 0.32, fh, 'DefaultFlag', Side);
  for (const s of [-1, 1]) {
    const lx = s * 0.4, lz = Stern - 0.12;
    part(ship, [lx, roof + 0.02, lz], [0.06, 0.04, 0.06], WoodDark);
    part(ship, [lx, roof + 0.11, lz], [0.025, 0.16, 0.025], WoodDark);
    part(ship, [lx, roof + 0.23, lz], [0.07, 0.08, 0.07], Glass, [0, 0, 0], true);
    part(ship, [lx, roof + 0.28, lz], [0.09, 0.02, 0.09], Gold);
    part(ship, [lx, roof + 0.31, lz], [0.03, 0.03, 0.03], Gold);
  }
  const wheel = pivot(ship, [0, Deck + h + 0.12, z0 + 0.12]);
  for (let i = 0; i < 4; i++) part(wheel, [0, 0, 0], [0.2, 0.015, 0.015], WoodDark, [0, 0, i * 45]);
  part(wheel, [0, 0, 0], [0.05, 0.05, 0.03], Gold);
  part(ship, [0, Deck + h + 0.08, z0 + 0.08], [0.05, 0.14, 0.05], WoodDark);
  // The helmsman at the wheel. For battle he runs off across the roof, down the port stairs (the roomier side on screen), along the
  // castle's front and in at the door; back to sea, out and up again. His way: spots Helm0 (the wheel) to the last,
  // inside the door.
  const R = Deck + h + 0.02, landing = Deck + 4 * rise;
  // He stands far enough back that his nose clears the wheel, and crosses the roof behind the rail's end post.
  helmPath = [[0, R, 0.98], [-0.77, R, 1.0], [-0.77, R, 0.92], [-0.77, landing, 0.76], [-0.68, landing, 0.7],
              [-0.5, Deck, 0.7], [0, Deck, 0.7], [0, Deck, 0.84]];
  helmPath.forEach((p, i) => { pivot(ship, p).name = 'Helm' + i; });
  ({ s: helmsman, arms: helmArms } = sailor(ship, helmPath[0], HelmsmanHeight));
})();

// Four small masts near the rails, two beside the keep's front and two behind it, so none stands in front of the keep:
// each with a course and a little topsail, bellied, a pennant at its head, shrouds out to the rail. For battle the
// sails furl to their yards, a hatch round each mast's foot opens, the masts sink into the hull (telescoping, the hull
// being shallower than a mast is tall) and the hatches close over them.
const rigs = [], stays = [];
const SailFace = 0.0055;   // a sail's picture, just off each face of its sheet
function sail(parent, at, w, hgt) {
  const s = pivot(parent, at); sails.push(s);
  // One sheet with its thickness, its picture on both faces.
  part(s, [0, -hgt / 2, 0], [w, hgt, 0.01], Sail).userData.picture = true;
  for (const f of [-1, 1]) cloth(s, [0, -hgt / 2, f * SailFace], w, hgt, 'DefaultFlag', Sail);
}
(function masts() {
  const Hatch = 0.18;
  for (const [x, z, top] of [[-0.74, -0.58, 1.1], [0.74, -0.58, 1.1], [-0.74, 0.5, 1.25], [0.74, 0.5, 1.25]]) {
    const i = rigs.length, rig = pivot(ship, [x, Deck, z]); rig.name = 'Mast' + i;
    part(rig, [0, top / 2, 0], [0.04, top, 0.04], WoodMid);
    // Each yard in two halves hinged at the mast, so they fold down along it once the sail is in.
    const yards = [];
    for (const [y, w, t] of [[top * 0.66, 0.6, 0.025], [top * 0.93, 0.42, 0.02]])
      for (const e of [-1, 1]) {
        const hinge = pivot(rig, [0, y, 0]); hinge.name = `Mast${i}_Yard${yards.length >> 1}${e < 0 ? 'L' : 'R'}`;
        part(hinge, [e * w / 4, 0, 0], [w / 2, t, t], WoodDark);
        part(hinge, [e * (w / 2 - 0.01), 0, 0], [0.03, t + 0.01, t + 0.01], Gold);
        yards.push({ hinge, e });
      }
    const own = sails.length;
    sail(rig, [0, top * 0.66 - 0.02, -0.045], 0.56, 0.34);
    sail(rig, [0, top * 0.93 - 0.015, -0.04], 0.38, 0.2);
    disc(rig, [0, top * 0.7, 0], 0.12, 0.03, WoodDark);
    const pen = pivot(rig, [0, top - 0.03, 0]); pen.name = `Mast${i}_Pennant`;
    part(pen, [0.13, 0, 0], [0.26, 0.07, 0.005], Side); part(pen, [0.3, 0, 0], [0.08, 0.035, 0.005], Side); pennants.push(pen);
    part(rig, [0, top + 0.01, 0], [0.06, 0.03, 0.06], Gold);
    // Shrouds from the rail up to the mast; they draw back in to the rail as the sails roll up.
    const sx = Math.sign(x), head = [x, Deck + top * 0.7, z], ropes = [];
    for (const dz of [-0.1, 0.1]) {
      const anchor = [sx * (halfBeam(z + dz) - 0.03), Deck + Rail, z + dz];
      ropes.push({ g: bar(ship, anchor, head, 0.008, Rope), anchor }); extras.push(ropes[ropes.length - 1].g);
    }
    // The hatch: a dark hole, a gold rim, two doors hinged at its sides.
    sails.slice(own).forEach((s, k) => s.name = `Mast${i}_Sail${k}`);
    const hole = takes(part(ship, [x, Deck + 0.009, z], [Hatch, 0.004, Hatch], [0.04, 0.03, 0.03])); hole.name = `Mast${i}_Hole`;
    for (const e of [-1, 1]) {
      takes(part(ship, [x + e * (Hatch / 2 + 0.01), Deck + 0.01, z], [0.02, 0.012, Hatch + 0.04], Gold));
      takes(part(ship, [x, Deck + 0.01, z + e * (Hatch / 2 + 0.01)], [Hatch + 0.04, 0.012, 0.02], Gold));
    }
    const doors = [-1, 1].map(e => {
      const hinge = pivot(ship, [x + e * Hatch / 2, Deck + 0.014, z]); hinge.name = `Mast${i}_Door${e < 0 ? 'L' : 'R'}`;
      takes(part(hinge, [-e * Hatch / 4, 0, 0], [Hatch / 2 - 0.004, 0.012, Hatch - 0.004], WoodMid));
      takes(part(hinge, [-e * Hatch / 4, 0.007, 0], [0.02, 0.004, Hatch - 0.03], Gold));
      return { hinge, e };
    });
    rigs.push({ rig, top, x, z, headY: top * 0.7, ropes, hole, doors, yards, pen, sails: sails.slice(own) });
  }
  // Stays between the masts, high over the keep.
  for (const [i, j] of [[0, 2], [1, 3]]) { stays.push({ g: bar(ship, [0, 0, 0], [0, 0.01, 0], 0.008, Rope), a: rigs[i], b: rigs[j], ya: 0.98, yb: 0.94 }); extras.push(stays[stays.length - 1].g); }
})();

let rampTarget = 1, ready = 1, admirals = 3;
// The helmsman's run (as DogShip in Unity), hold widths and seconds.
const HelmRun = 0.8, HelmAccel = 1.2, HelmBrake = 1.8, HelmReact = 0.25, HelmLegPace = [1, 1, 0.55, 1, 0.55, 1, 0.6];
const CatchTime = 1.6;
const HelmDoorReach = 0.3, HelmDoorTime = 0.25, HelmLookAhead = 0.08;
const helm = { at: -1, speed: 0, wait: 0, door: 0, phase: 0, yaw: Math.PI };
return {
  ship, Bow, Stern, RampLength, Width, WaterY, Deck, box, mat, D, extras, get ensign() { return ensignPivot; },
  get ready() { return ready; },
  get admirals() { return admirals; },
  get helmDoor() { return helm.door * helm.door * (3 - 2 * helm.door); },
  set admirals(v) { admirals = v; },
  get fisher() { return fisher.on; },
  set fisher(v) { fisher.on = v; },
  // One catch: the rod snaps up, a fish comes out of the water on the line and flies into the bucket.
  catch() { if (fisher.on) { fisher.t = 0; fisher.from = null; } },
  get landed() { return rampTarget > 0.5; },
  set landed(v) { rampTarget = v ? 1 : 0; },
  snap() { ready = rampTarget; helm.at = -1; },
  update(dt, t, rocking) {
  // Into battle, one timeline played forward (back to sea, played backward): sails furl, hatches open, masts sink,
  // hatches close, and the ramp slides out of the bow.
  ready += Math.sign(rampTarget - ready) * Math.min(Math.abs(rampTarget - ready), dt / 2.3);
  const span = (a, b) => { const u = Math.min(1, Math.max(0, (ready - a) / (b - a))); return u * u * (3 - 2 * u); };
  // The ramp starts as the masts go down and is out a moment before they are.
  let f = span(0, 0.23), gather = span(0.23, 0.3), fold = span(0.29, 0.4), sink = span(0.46, 0.89), k = span(0.43, 0.83);
  let hatch = span(0.37, 0.46) * (1 - span(0.89, 1));
  if (rampTarget < 0.5) {
    // Back to sea: hatches open, then the ramp draws in while the masts rise, all at once; then the sails go up.
    hatch = span(1, 0.9) * span(0.37, 0.45);
    sink = span(0.45, 0.9); k = span(0.5, 0.9);
    fold = span(0.3, 0.4); gather = span(0.23, 0.3); f = span(0, 0.23);
  }
  rampPivot.position.z = Bow + RampLength * (1 - k);
  // The admiral comes up once the ship is in: the hatch opens and the chair rises through it (back to sea, down and shut).
  const roofOpen = span(0.5, 0.6), rise = span(0.58, 0.88);
  // The helmsman, as DogShip.Helmsman in Unity: off a moment after the order, speeding up and slowing down, slower
  // on the stairs and through the doorway; the door opens as he comes to it and shuts behind him.
  {
    const legs = []; let total = 0;
    for (let i = 0; i < helmPath.length - 1; i++) {
      const a = helmPath[i], b = helmPath[i + 1], len = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]);
      legs.push([a, b, len]); total += len;
    }
    const pointAt = d => { const [j, kk] = legAt(d), [p, q] = legs[j]; return [0, 1, 2].map(c => p[c] + (q[c] - p[c]) * kk); };
    const legAt = d => { for (let i = 0; i < legs.length; i++) { if (d <= legs[i][2] || i === legs.length - 1) return [i, Math.min(1, Math.max(0, d / legs[i][2]))]; d -= legs[i][2]; } };
    if (helm.at < 0) helm.at = ready * total;
    const goal = rampTarget > 0.5 ? total : 0, inside = helm.at >= total - 1e-4, doorAt = total - legs[legs.length - 1][2];
    const wanted = (helm.at > doorAt - HelmDoorReach && !(inside && goal >= total)) || (inside && goal <= 0);
    helm.door += Math.sign((wanted ? 1 : 0) - helm.door) * Math.min(Math.abs((wanted ? 1 : 0) - helm.door), dt / HelmDoorTime);
    const left = goal - helm.at;
    if (Math.abs(left) < 1e-5) { helm.speed = 0; helm.wait = 0; }
    else if ((helm.wait += dt) >= HelmReact && !(inside && helm.door < 0.9)) {
      const dir = Math.sign(left), [leg] = legAt(helm.at + dir * 1e-4);
      const top = Math.min(HelmRun * HelmLegPace[Math.min(leg, HelmLegPace.length - 1)], Math.sqrt(2 * HelmBrake * Math.abs(left)));
      helm.speed += Math.sign(top - helm.speed) * Math.min(Math.abs(top - helm.speed), (top > helm.speed ? HelmAccel : HelmBrake) * dt);
      helm.at = Math.min(total, Math.max(0, helm.at + dir * helm.speed * dt));
    }
    const [i, k] = legAt(helm.at), [a, b] = legs[i], moving = helm.speed > 1e-4 ? Math.sign(goal - helm.at) : 0;
    helm.phase += helm.speed * dt / (0.9 * HelmsmanHeight / Width) * Math.PI * 2;
    helmsman.position.set(a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k + (moving ? Math.abs(Math.cos(helm.phase)) * 0.006 : 0), a[2] + (b[2] - a[2]) * k);
    // He turns toward a point a little way ahead, so he starts round a corner before he reaches it, and turns no
    // faster than a figure does (BlockFigure, 720 degrees a second).
    let want = Math.PI;
    if (moving) {
      const p = pointAt(helm.at), q = pointAt(Math.min(total, Math.max(0, helm.at + moving * HelmLookAhead)));
      const dx = q[0] - p[0], dz = q[2] - p[2];
      want = dx * dx + dz * dz > 1e-8 ? Math.atan2(dx, dz) : Math.atan2((b[0] - a[0]) * moving, (b[2] - a[2]) * moving);
    }
    const turn = Math.atan2(Math.sin(want - helm.yaw), Math.cos(want - helm.yaw));
    helm.yaw += Math.sign(turn) * Math.min(Math.abs(turn), 720 * D * dt);
    helmsman.rotation.y = helm.yaw;
    helmArms.forEach((arm, j) => arm.rotation.x = helm.at < 1e-4 ? -90 * D : Math.sin(helm.phase) * (j ? -30 : 30) * D * (moving ? 1 : 0));
    helmsman.visible = helm.at < total - 1e-4;
    const door = helm.door * helm.door * (3 - 2 * helm.door);
    helmDoor.rotation.set(0, -door * 100 * D, 0);
    helmHole.visible = door > 0.01;
  }
  // Only a chair with an admiral comes up; the others stay down, their hatches shut.
  thrones.forEach((th, i) => {
    const up = i < admirals ? 1 : 0;
    for (const d of th.doors) d.hinge.rotation.set(0, 0, d.e * roofOpen * up * 110 * D, 'YXZ');
    th.hole.visible = roofOpen * up > 0.01;
    th.chair.position.y = Deck + 0.4 - ThroneDrop * (1 - rise * up);
    th.chair.visible = rise * up > 0.001;
    for (const d of th.table.doors) d.hinge.rotation.set(0, 0, d.e * roofOpen * up * 110 * D, 'YXZ');
    th.table.hole.visible = roofOpen * up > 0.01;
    th.table.up.position.y = Deck + 0.4 - ThroneDrop * (1 - rise * up);
    th.table.up.visible = rise * up > 0.001;
  });
  // The sails roll up to their yards, then the rolls draw in to the mast and are gone before the yards fold.
  sails.forEach((s,i) => { s.rotation.set((5 + Math.sin(t*1.7+i)*3)*(1-f)*D, 0, 0, 'YXZ'); s.scale.set(Math.max(0.001, (1 - 0.08*f) * (1 - gather)), 1 - 0.9*f, 1 + 1.5*f); s.visible = gather < 0.999; });
  for (const r of rigs) {
    r.rig.position.y = Deck - sink * 0.34;
    r.rig.scale.y = 1 - sink * (1 - 0.3 / r.top);
    r.rig.visible = sink < 0.999;
    for (const y of r.yards) y.hinge.rotation.set(0, 0, -y.e * fold * 88 * D, 'YXZ');
    r.pen.scale.x = 1 - 0.75 * f;
    const head = [r.x, r.rig.position.y + r.headY * r.rig.scale.y, r.z];
    for (const rope of r.ropes) setBar(rope.g, rope.anchor, rope.anchor.map((v, i) => v + (head[i] - v) * (1 - f)));
    r.hole.visible = hatch > 0.01;
    for (const d of r.doors) d.hinge.rotation.set(0, 0, d.e * hatch * 110 * D, 'YXZ');
  }
  // The anchors go down with the ramp, swaying a little as they hang.
  for (const an of anchors) {
    const y = an.top - k * (an.top - (WaterY - 0.45));
    an.a.position.y = y;
    an.a.rotation.set(0, 0, Math.sin(t * 1.4 + an.x) * 3 * D * (1 - k * 0.7), 'YXZ');
    setBar(an.chain, an.hawse, [an.x, y, an.z]);
  }
  // Stays from each forward mast's head to the one behind it. All the rigging draws in as the sails roll up, and runs
  // back out as they come down.
  for (const st of stays) {
    const at = (r, y) => [r.x, r.rig.position.y + r.top * y * r.rig.scale.y, r.z];
    const A = at(st.a, st.ya), B = at(st.b, st.yb);
    setBar(st.g, A, A.map((v, i) => v + (B[i] - v) * (1 - f)));
  }
  // The fisher: the rod bobbing a little while he waits; a catch (CatchTime seconds) snaps it up and lays it back.
  {
    const F = fisher, smooth = u => { u = Math.min(1, Math.max(0, u)); return u * u * (3 - 2 * u); };
    for (const o of [F.s, F.bucket, F.line, F.fish]) o.visible = F.on;
    if (F.t >= 0 && (F.t += dt / CatchTime) >= 1) F.t = -1;
    const c = F.t < 0 ? 0 : F.t;
    const snap = F.t < 0 ? 0 : smooth(c / 0.15) * (1 - smooth((c - 0.55) / 0.4));
    const pitch = 40 + Math.sin(t * 1.3) * 2 + 18 * snap;
    F.rod.rotation.x = -pitch * D;
    F.arms.forEach(a => a.rotation.x = (-65 - (pitch - 40) * 0.6) * D);
    ship.updateMatrixWorld(true);
    const tip = ship.worldToLocal(F.tip.getWorldPosition(new THREE.Vector3()));
    // The line swings out ahead of him and halfway up round the rod's tip, never back against the rail; there the
    // fish lets go and flies over the rail into the bucket while the line falls back down to the water.
    const sp = F.s.position, ox = tip.x - sp.x, oz = tip.z - sp.z, on = Math.hypot(ox, oz) || 1;
    const deep = tip.y - WaterY, Reeled = 0.2, Top = 100 * D, Let = 0.3;
    let swing = 0, len = deep;
    if (F.t >= 0 && c < Let) { const u = smooth(c / Let); swing = Top * u; len = deep + (Reeled - deep) * smooth(c / 0.15); }
    else if (F.t >= 0) { const u = smooth((c - Let) / 0.45); swing = Top * (1 - u); len = Reeled + (deep - Reeled) * u; }
    const hook = [tip.x + ox / on * Math.sin(swing) * len, tip.y - Math.cos(swing) * len, tip.z + oz / on * Math.sin(swing) * len];
    setBar(F.line, [tip.x, tip.y, tip.z], hook);
    const shown = F.on && F.t >= 0 && c > 0.02 && c < 0.78;
    if (shown && c < Let) { F.fish.position.set(...hook); F.fish.rotation.set(-90 * D, -swing, Math.sin(t * 30) * 0.4, 'YXZ'); F.from = null; }
    else if (shown) {
      if (!F.from) F.from = [...hook];
      const b = F.bucketSpot.position, u = Math.min(1, (c - Let) / (0.7 - Let)), to = [b.x, b.y + 0.09 - smooth((c - 0.7) / 0.08) * 0.06, b.z];
      F.fish.position.set(F.from[0] + (to[0] - F.from[0]) * u, F.from[1] + (to[1] - F.from[1]) * u + Math.sin(Math.PI * u) * 0.08, F.from[2] + (to[2] - F.from[2]) * u);
      F.fish.rotation.set(-90 * D + u * 5, 0, 0, 'YXZ');
    }
    F.fish.visible = shown;
  }
  ship.rotation.z = rocking ? Math.sin(t*0.9)*0.012 : 0;
  ship.position.y = rocking ? Math.sin(t*1.3)*0.03 : 0;
  },
};
}
