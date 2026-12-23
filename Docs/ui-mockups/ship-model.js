// The dogs' ship, shared by the mockups (ship.html, cat-island.html): a plain script, so it loads from file:// too.
// DogShipModel(THREE, parent, opts) builds it under parent (Unity axes, the caller mirrors z) and answers its handles.
// opts.keep: the keep to build, 'now' (the model's, the default) or a variant under review: 'wall' (the tall part set
// back, a low wall with a gate round a yard in front of its door), 'step' (a low porch in front) or 'hall' (an open
// pavilion).
function DogShipModel(THREE, parent, opts = {}) {
const KeepStyle = opts.keep || 'wall';   // the walled keep, chosen 2026-12-19 (Docs/DECISIONS.md)
// opts.hull: the hull's stepped blocks, 'now' (14 layers, slices 0.04 long) or a sparser one under review: 'A' (14
// layers, slices 0.08 long) or 'B' (7 layers, slices 0.08 long, the 14 colour bands painted on).
// opts.tower: the bow turrets, 'now' (round drums) or 'new' (square, in the keep's language) under review.
const TowerStyle = opts.tower === 'new' ? 'new' : 'now';
const HullStyle = opts.hull === 'now' || opts.hull === 'A' ? opts.hull : 'B';   // B chosen 2026-12-19
const YardStyle = opts.yard || 'deck';   // the walled keep's yard floor: 'deck' (planks) or 'crest' (the dog inlaid)
// What the Blender model does not have (Unity adds it in code): the dogs, the rigging, the chains, the flag.
const extras = [];
// Hold widths (the hold = the base square, 1.8 tiles). Unity axes: bow toward -z; mirrored on z once at the root.
const Bow = -1.2, Stern = 1.3, Deck = 0.02, Draft = -0.62, WaterY = -0.2, Rail = 0.08;
const RampWidth = 1.12, RampLength = 0.6;
const BowStart = -0.4, SternStart = 0.7;      // where the hull starts narrowing toward each end
const BowHalf = 0.64, SternHalf = 0.5;        // half-beam at the very bow (just wider than the ramp) and stern
const Width = 3.6, AdmiralHeight = 0.95, HelmsmanHeight = 0.68;
// The keep's height to its roof (it was 0.4: it hid the fighting), and the sterncastle's wall: one storey above the
// rail (it was two, raised to clear the keep's old roof).
const KeepHeight = 0.3, CastleHeight = 0.28;
const Wood=[0.45,0.27,0.14], WoodMid=[0.52,0.32,0.17], WoodDark=[0.3,0.18,0.1], Plank=[0.8,0.62,0.4], PlankLight=[0.88,0.73,0.5],
      Copper=[0.68,0.3,0.2], CopperDark=[0.52,0.22,0.15], Cream=[0.95,0.92,0.82], Iron=[0.24,0.25,0.28], Sail=[0.97,0.94,0.86],
      SailShade=[0.88,0.84,0.74], Glass=[1,0.82,0.38], Rope=[0.82,0.72,0.5], Gold=[1,0.8,0.2], GoldDark=[0.8,0.56,0.12],
      Side=[0.25,0.5,0.88], SideDark=[0.16,0.33,0.62], Red=[0.75,0.16,0.14], Fur=[0.86,0.66,0.42], Bone=[0.96,0.93,0.82], Ear=[0.48,0.3,0.16];


// The paint (fleet-paint.js) replaces the default swatches; the game's ship is built with it (ship_dump.html).
if (opts.paint) {
  const swatches={Wood,WoodMid,WoodDark,Plank,PlankLight,Copper,CopperDark,Cream,Iron,Sail,SailShade,Glass,Rope,Gold,GoldDark,Side,SideDark,Red};
  for (const [key,rgb] of Object.entries(swatches))
    if (opts.paint[key] !== undefined) new THREE.Color(opts.paint[key]).toArray(rgb);
}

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
const livery = opts.paint ? fleetSail(THREE) : null;
function cloth(parent, center, w, h, picture, fallback) {
  if (!clothMats.has(picture)) {
    const url = window[picture], tex = livery || (url ? new THREE.TextureLoader().load(url) : null);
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
// ---------- the small props' atlas ----------
// Details that only hug a surface (a bucket's staves and hoops, a crate's plank lines, a lid's grip) are
// painted here, not built from boxes (Docs/MODELS.md). One atlas for all small props: 128 x 128, a 4 x 4 grid of
// 32-pixel cells. From the battle camera (fov 20, 30 out) a unit is about 100 pixels on a 1080-line screen, so the
// bucket's side (0.25 units) is some 25 pixels: a 32-pixel cell is a little over one texel a pixel. A 64 atlas would
// give 16-pixel cells, blurred at that size. Saved as Docs/ui-mockups/img/props-atlas.png for Unity.
// Each cell by name: [column, row].
const AtlasCells = { bucketSide: [0, 0], bucketFront: [1, 0], bucketBack: [2, 0], bucketTop: [3, 0],
                     lidFace: [0, 1], lidEdge: [1, 1], crateSide: [2, 1], crateTop: [3, 1] };
const AtlasSize = 128, AtlasCell = 32;
const srgbHex = c => '#' + c.map(v => Math.round(255 * Math.min(1, v <= 0.0031308 ? v * 12.92 : 1.055 * Math.pow(v, 1 / 2.4) - 0.055))
  .toString(16).padStart(2, '0')).join('');
function paintPropsAtlas() {
  const cv = document.createElement('canvas'); cv.width = cv.height = AtlasSize;
  const g = cv.getContext('2d'), C = AtlasCell;
  const cell = (name, fn) => { const [cx, cy] = AtlasCells[name]; g.save(); g.translate(cx * C, cy * C); fn((col, x, y, w, h) => { g.fillStyle = srgbHex(col); g.fillRect(x, y, w, h); }); g.restore(); };
  const WoodLight = [0.6, 0.38, 0.2], Water = [0.3, 0.55, 0.8], WaterDeep = [0.2, 0.42, 0.68];
  // The bucket's sides, 32 pixels for its 0.07: five staves with dark seams, two iron hoops (as the boxes stood, at
  // 0.015 and 0.055 up). No handle: the user found it wrong and not needed.
  const staves = r => { r(WoodMid, 0, 0, C, C); for (let i = 0; i < 5; i++) { r(i % 2 ? WoodMid : WoodLight, i * 6.4, 0, 6.4, C); r(WoodDark, i * 6.4, 0, 1, C); } };
  const hoops = r => { for (const y of [0.015, 0.055]) r(Iron, 0, Math.round(C - (y + 0.004) / 0.07 * C), C, 4); };
  cell('bucketBack', r => { staves(r); hoops(r); });
  cell('bucketSide', r => { staves(r); hoops(r); });
  cell('bucketFront', r => { staves(r); hoops(r); });
  // Its top: the staves' rim round the water, a darker ring inside for its depth.
  cell('bucketTop', r => { r(WoodMid, 0, 0, C, C); r(WoodDark, 3, 3, C - 6, C - 6); r(WaterDeep, 4, 4, C - 8, C - 8); r(Water, 7, 7, C - 14, C - 14); });
  // The lid: dark boards, a lighter grip across.
  cell('lidFace', r => { r(WoodDark, 0, 0, C, C); for (let i = 1; i < 4; i++) r([0.22, 0.13, 0.07], i * 8, 0, 1, C); r(WoodMid, 8, 13, 16, 5); });
  cell('lidEdge', r => r(WoodDark, 0, 0, C, C));
  // The seat crate: planks across with dark lines, its rim dark at the top; its top dark boards.
  cell('crateSide', r => { r(WoodMid, 0, 0, C, C); for (const y of [10, 20]) r(WoodDark, 0, y, C, 1); r(WoodDark, 0, 0, C, 3); r(WoodDark, 0, 0, 2, C); r(WoodDark, C - 2, 0, 2, C); });
  cell('crateTop', r => { r(WoodDark, 0, 0, C, C); for (const x of [8, 16, 24]) r([0.22, 0.13, 0.07], x, 0, 1, C); });
  return cv;
}
let propsAtlas = null, propsMat = null, hullBands = null;
function atlasMaterial() {
  if (!propsMat) {
    propsAtlas = typeof document !== 'undefined' ? paintPropsAtlas() : null;
    const tex = propsAtlas ? new THREE.CanvasTexture(propsAtlas) : null;
    if (tex) { tex.colorSpace = THREE.SRGBColorSpace; tex.generateMipmaps = false; tex.minFilter = tex.magFilter = THREE.LinearFilter; }
    propsMat = new THREE.MeshLambertMaterial(tex ? { map: tex } : { color: new THREE.Color(...WoodMid) });
  }
  return propsMat;
}
// A box showing atlas cells: faces maps px, nx, py, ny, pz, nz to a cell name; a face left out is not built (the
// bottom, a face against the deck).
const atlasGeos = new Map();
function atlasPart(parent, center, size, faces, euler = [0, 0, 0]) {
  const key = JSON.stringify(faces);
  if (!atlasGeos.has(key)) {
    const src = new THREE.BoxGeometry(1, 1, 1), uv = src.attributes.uv, idx = [], inset = 0.5 / AtlasSize;
    ['px', 'nx', 'py', 'ny', 'pz', 'nz'].forEach((f, j) => {
      const name = faces[f];
      if (!name) return;
      const [cx, cy] = AtlasCells[name], u0 = cx * AtlasCell / AtlasSize, v1 = 1 - cy * AtlasCell / AtlasSize, s = AtlasCell / AtlasSize;
      for (let i = 4 * j; i < 4 * j + 4; i++) uv.setXY(i, u0 + inset + uv.getX(i) * (s - 2 * inset), v1 - s + inset + uv.getY(i) * (s - 2 * inset));
      const gr = src.groups[j];
      for (let i = gr.start; i < gr.start + gr.count; i++) idx.push(src.index.array[i]);
    });
    src.setIndex(idx); src.clearGroups();
    atlasGeos.set(key, src);
  }
  const m = new THREE.Mesh(atlasGeos.get(key), atlasMaterial());
  m.position.set(...center); m.scale.set(...size); m.rotation.set(euler[0] * D, euler[1] * D, euler[2] * D, 'YXZ');
  m.castShadow = m.receiveShadow = true; m.userData.atlas = true; parent.add(m);
  return m;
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
function head(parent, at, pitch, fur, smug=false, ears=Ear) {
  const h = pivot(parent, at, [pitch, 0, 0]);
  part(h, [0,0,0], [0.46,0.36,0.38], fur);
  part(h, [0,-0.06,0.22], [0.2,0.12,0.12], Cream);
  part(h, [0,-0.02,0.285], [0.08,0.05,0.03], [0.08,0.07,0.07]);
  for (const x of [-1,1]) {
    part(h, [x*0.25,0.03,0], [0.06,0.24,0.16], ears);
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
  const Straw = [0.95, 0.8, 0.45], Vest = [0.33, 0.43, 0.2], Pants = [0.35, 0.35, 0.5], Boot = [0.1, 0.08, 0.08], Bamboo = [0.8, 0.62, 0.3];
  const Gold = [0.96, 0.58, 0.18], DarkEar = [0.45, 0.24, 0.12];
  const seat = 0.2;
  // His seat: one crate, its plank lines and dark rim painted on (the props' atlas), no bottom.
  const Crate = { px: 'crateSide', nx: 'crateSide', py: 'crateTop', pz: 'crateSide', nz: 'crateSide' };
  atlasPart(g, [0, seat / 2, -0.03], [0.3, seat, 0.26], Crate);
  for (const x of [-1, 1]) {
    part(g, [x * 0.1, seat + 0.06, 0.08], [0.12, 0.12, 0.3], Pants);
    part(g, [x * 0.1, (seat + 0.06) / 2, 0.21], [0.11, seat + 0.06, 0.11], Pants);
    part(g, [x * 0.1, 0.03, 0.24], [0.13, 0.06, 0.17], Boot);
  }
  part(g, [0, seat + 0.2, -0.04], [0.34, 0.3, 0.24], Gold);
  part(g, [0, seat + 0.19, -0.04], [0.36, 0.26, 0.26], Vest);
  const h = head(g, [0, seat + 0.53, 0], 0, Gold, false, DarkEar);
  part(h, [0, 0.2, 0], [0.66, 0.025, 0.6], Straw);
  part(h, [0, 0.27, 0], [0.38, 0.12, 0.34], Straw);
  part(h, [0, 0.225, 0], [0.39, 0.03, 0.35], Red);
  const arms = [-1, 1].map(x => {
    const arm = pivot(g, [x * 0.22, seat + 0.3, -0.02], [-65, -x * 35, 0]);
    // The paw a little narrower than the sleeve it goes up into, as Unity's frame has it: no side in the sleeve's plane.
    part(arm, [0, -0.12, 0], [0.11, 0.24, 0.13], Gold); part(arm, [0, -0.26, 0], [0.1, 0.08, 0.11], Gold);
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
// one's on his left, the front ones' at their front outer corners. Bare: each admiral brings his own things
// (Docs/art/ADMIRALS.md).
// Built at TableLift's size and shrunk to TableSize.
const TableSize = 0.7, TableLift = 0.12, TableHatch = TableLift * TableSize, Tables = [[0.23, 0.215], [-0.34, -0.26], [0.34, -0.26]];   // all as far from their chairs
const thrones = [];
// Where the chairs and tables stand on each keep's roof: the stepped keep's roof is shallower, so its front chairs
// and the tables come back.
// The walled keep's roof is shallower still: all the chairs go back, and each table keeps its place beside its chair.
// The walled keep's terrace is shallower: its chairs (and admirals) a little smaller, SeatSize, so the three hatches
// fit apart (back one behind the front pair, their rims clear), each table as far from its chair as before, scaled.
const SeatSize = KeepStyle === 'wall' ? 0.65 : ThroneSize, SeatHatch = ChairHatch.map(v => v * SeatSize);
// The comparison and cast previews use movable mounts starting at the legacy positions.
// Bake the approved forward formation directly into the game ship, including hatch rims.
const forwardSeats = KeepStyle === 'wall' && !opts.seatMounts;
const ThronesAt = forwardSeats ? [[0,-.005],[-.27,.29],[.27,.29]]
  : KeepStyle === 'wall' ? [[0, 0.305], [-0.25, 0.058], [0.25, 0.058]]
  : KeepStyle === 'step' ? [[0, 0.215], [-0.25, -0.03], [0.25, -0.03]] : Thrones;
const TablesAt = KeepStyle === 'wall'
  ? ThronesAt.map((c, i) => [0, 1].map(a => c[a] + (Tables[i][a] - Thrones[i][a]) * SeatSize / ThroneSize
      - (forwardSeats && i && a===1 ? .02 : 0)))
  : KeepStyle === 'step' ? [[0.23, 0.215], [-0.36, 0.17], [0.36, 0.17]] : Tables;

(function hull() {
  const Bands = 14, HullTop = Deck - 0.014, hb = (HullTop - Draft) / Bands;
  const band = i => { const y = HullTop - (i + 0.5) * hb;
    return i === 0 ? GoldDark : i === 1 ? SideDark : y > WaterY + 0.03 ? (i % 2 ? Wood : WoodMid) : y > WaterY - 0.03 ? Cream : (i % 2 ? Copper : CopperDark); };
  const Layers = HullStyle === 'B' ? 7 : Bands, dz = HullStyle === 'now' ? 0.04 : 0.08, h = (HullTop - Draft) / Layers;
  // B: each layer two bands tall, the bands painted on a strip (one texel a band) that its sides map down.
  let bandMat = null; const bandGeo = [], bandV = [];
  if (Layers < Bands && typeof document !== 'undefined') {
    const cv = document.createElement('canvas'); cv.width = 1; cv.height = Bands; hullBands = cv;   // saved for Unity
    const g = cv.getContext('2d');
    for (let i = 0; i < Bands; i++) { g.fillStyle = srgbHex(band(i)); g.fillRect(0, i, 1, 1); }
    const tex = new THREE.CanvasTexture(cv);
    tex.colorSpace = THREE.SRGBColorSpace; tex.magFilter = tex.minFilter = THREE.NearestFilter; tex.generateMipmaps = false;
    bandMat = new THREE.MeshLambertMaterial({ map: tex });
    const per = Bands / Layers, inset = 0.5 / Bands;
    for (let j = 0; j < Layers; j++) {
      const g2 = box.clone(), p = g2.attributes.position, uv = g2.attributes.uv;
      const vTop = 1 - j * per / Bands - inset, vBot = 1 - (j + 1) * per / Bands + inset;
      for (let k = 0; k < p.count; k++) uv.setXY(k, 0.5, vBot + (p.getY(k) + 0.5) * (vTop - vBot));
      bandGeo.push(g2); bandV.push([vBot, vTop]);
    }
  }
  // The sparser hulls: each slice a quarter of the way in from the widest the outline gets along it toward the
  // narrowest (the widest stuck out of the rounding too far, halfway tucked it in too far).
  const beamAt = z => halfBeam(Math.min(Stern, Math.max(Bow, z)));
  const widest = (z, len) => {
    if (HullStyle === 'now') return halfBeam(z);
    const w = [-len / 2, 0, len / 2].map(o => beamAt(z + o));
    return Math.max(...w) - 0.25 * (Math.max(...w) - Math.min(...w));   // a quarter of each step in from its widest
  };
  // Every slice the same length, dz, bow and stern included: the steps only roughly follow the rounding.
  const sliceLength = () => dz;
  // The ramp's slot: a real opening in the bow, under the deck, the ramp's width and depth, that it slides into.
  // Slices of the hull it cuts are built round it (either side, and under it); a dark plate at its far end.
  const Slot = { x: RampWidth / 2 + 0.03, y0: Deck - 0.052, y1: Deck - 0.016, z1: Bow + RampLength };
  for (let i = 0; i < Layers; i++) {
    const d = (i + 0.5) / Layers, y = HullTop - (i + 0.5) * h;
    const col = bandMat ? band(i * Bands / Layers) : band(i);
    let slotEnd = null;
    for (let z0 = bowAt(d), len; z0 < sternAt(d) - 1e-4; z0 += len) {
      len = sliceLength(z0, d);
      const z = Math.min(z0 + len/2, sternAt(d) - len/2), W = widest(z, len) * sideAt(d), sy = h + 0.002, sz = len + 0.002;
      if (z - sz / 2 < Slot.z1 && y + sy / 2 > Slot.y0 && y - sy / 2 < Slot.y1 && W > Slot.x) {
        for (const e of [-1, 1]) {
          const m = takes(part(ship, [e * (Slot.x + W) / 2, y, z], [W - Slot.x, sy, sz], col));
          if (bandMat) { m.material = bandMat; m.geometry = bandGeo[i]; m.userData.bands = bandV[i]; }
        }
        // Under the slot (a hair narrower than the gap, so its ends meet the sides' faces edge to edge, not in them).
        const yb = y - sy / 2;
        if (Slot.y0 > yb) takes(part(ship, [0, (yb + Slot.y0) / 2, z], [2 * Slot.x - 0.002, Slot.y0 - yb, sz], col));
        slotEnd = z + sz / 2;
        continue;
      }
      const m = takes(part(ship, [0, y, z], [2 * W, sy, sz], col));
      if (bandMat) { m.material = bandMat; m.geometry = bandGeo[i]; m.userData.bands = bandV[i]; }
    }
    if (slotEnd !== null)
      takes(part(ship, [0, (Slot.y0 + Slot.y1) / 2, slotEnd - 0.002], [2 * Slot.x - 0.004, Slot.y1 - Slot.y0 - 0.002, 0.003], [0.06, 0.04, 0.03]));
  }
  // Keel and rudder.
  const k0 = bowAt(1), k1 = sternAt(1);
  part(ship, [0, Draft - 0.03, (k0 + k1) / 2], [0.07, 0.06, k1 - k0], WoodDark);
  part(ship, [0, (WaterY + Draft) / 2 - 0.02, Stern - 0.12], [0.04, -WaterY + Draft - 0.05, 0.22].map(Math.abs), CopperDark);
  part(ship, [0, WaterY + 0.08, Stern - 0.04], [0.052, 0.2, 0.05], WoodDark);
  const SillHalf = 0.644;
  // Deck: planks following the outline, the same over the stowed ramp as everywhere (no paler strip over it).
  for (let z0 = Bow; z0 < Stern - 1e-4; z0 += 0.04) {
    // As wide as the outline's narrowest along the plank, so no plank's end steps out from under the bulwark.
    const z = z0 + 0.02, hb = Math.min(halfBeam(z0), halfBeam(z), halfBeam(Math.min(Stern, z0 + 0.04)));
    // The first two planks (to z -1.119) give way to the bow sill between the posts: only their ends past it remain,
    // a hair clear of its ends, so the sill can lie flush with the deck.
    if (z0 < Bow + 0.07) {
      const w = hb - 0.03;
      if (w > SillHalf + 0.002)
        for (const e of [-1, 1]) takes(part(ship, [e * (SillHalf + 0.002 + w) / 2, Deck - 0.006, z], [w - SillHalf - 0.002, 0.02, 0.042], Plank));
      continue;
    }
    takes(part(ship, [0, Deck - 0.006, z], [2 * hb - 0.06, 0.02, 0.042], Plank));
  }
  for (let i = -4; i <= 4; i++) takes(part(ship, [i * 0.2, Deck + 0.004, 0.05], [0.006, 0.012, 2.1], WoodDark));
  // A low darker sill along the bow's edge over the ramp's slot, running on past the two dog-head posts.
  // Its outer edge at the bow's, a hair past the deck planks' fronts (-1.201) rather than in their plane.
  // A sturdier board where feet land most: it caps the deck's front edge too, down to the planks' underside (a hair
  // below it, -0.0165, so their bottoms sit inside it), the lintel over the ramp's slot.
  // Flush with the deck (top at Deck + 0.004, the planks' top): the planks under it are left out. To the dog-head
  // posts' outer faces (0.64), a hair past them; back to the first full plank's front face (-1.121).
  takes(part(ship, [0, (Deck + 0.004 + Deck - 0.0165) / 2, (-1.206 - 1.121) / 2], [2 * SillHalf, 0.0205, 1.206 - 1.121], Wood));
  // Bulwark following the curve, a gold cap on it, round shields in the side's colour along its outside.
  const rail = [];
  // The handrail rises with the two aft stairs. Nothing continues through the sterncastle.
  for (const z of [Bow,-1.16,-1.1,-1.02,-.92,-.8,-.66,-.53,-.4,.62])
    rail.push([halfBeam(z)-.02,z]);
  // At the bow it starts inside the dog-head post (x 0.57-0.64, z Bow+0.03 ± 0.035), so the rail and the deck's lip
  // under it end there instead of curling out past the bow.
  rail[0] = [RampWidth / 2 + 0.045, Bow + 0.025];
  for (const s of [-1, 1]) {
    for (let i = 0; i < rail.length - 1; i++) {
      const [x0, z0] = rail[i], [x1, z1] = rail[i + 1];
      if (z0 < Bow + 0.01 && Math.abs(x0) < RampWidth / 2 + 0.04) continue;
      const len = Math.hypot(x1 - x0, z1 - z0), yaw = Math.atan2(s * (x1 - x0), z1 - z0) / D;
      part(ship, [s * (x0 + x1) / 2, Deck + Rail / 2 - 0.0005, (z0 + z1) / 2], [0.04, Rail + 0.001, len + 0.01], SideDark, [0, yaw, 0]);
      // The deck's edge: a lip of plank standing out just past the bulwark, following the curve as the rail does
      // (not the planks' stepped ends). From the planks' underside to just under their top.
      // 0.006 past the bulwark's face; its top 0.005 under the planks' (Deck + 0.004) and the bow sill's (Deck + 0.009)
      // lower still, so at the bow it runs in under the sill's ends.
      part(ship, [s * ((x0 + x1) / 2 + 0.001), Deck - 0.0085, (z0 + z1) / 2], [0.05, 0.015, len + 0.01], Plank, [0, yaw, 0]);
      part(ship, [s * (x0 + x1) / 2, Deck + Rail + 0.008, (z0 + z1) / 2], [0.055, 0.016, len + 0.012], Gold, [0, yaw, 0]);
    }
    for (const z of [-0.3, -0.05, 0.2, 0.45]) {
      const x = s * (halfBeam(z) + 0.012), sh = pivot(ship, [x, Deck + 0.02, z], [0, 0, -s * 90]);
      // Inset enamel shield, gilt boss facing outboard.
      part(sh,[0,0,0],[.104,.014,.104],Gold,[0,45,0]);
      part(sh,[0,.011,0],[.082,.013,.082],Side,[0,45,0]);
      part(sh,[0,.021,0],[.034,.012,.034],Cream,[0,45,0]);
    }
    // Gun ports with their lids up and the cannon run out.
    for (const z of [-0.18, 0.33]) {
      const x = s * (halfBeam(z) + 0.004);
      part(ship, [x, Deck - 0.13, z], [0.012, 0.08, 0.09], WoodDark);
      part(ship, [x + s * 0.03, Deck - 0.075, z], [0.012, 0.08, 0.1], Red, [0, 0, -s * 50]);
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
  // Stored under the front deck in its slot; it slides straight out through the bow.
  // Its top just under the deck's planks (their underside at Deck - 0.016), so it runs in the slot, clear of them.
  rampPivot = pivot(ship, [0, Deck - 0.018, Bow + RampLength]); rampPivot.name = 'Ramp';
  // Boards laid across it with a thin gap between, in three wood tones, on two dark runners underneath that show
  // through the gaps; all within the old slab's depth (0 down to -0.03) so it still stows in the bow.
  const Boards = 6, Pitch = RampLength / Boards, Tones = [Plank, PlankLight, opts.paint ? Plank.map(c=>c*.87) : [0.74, 0.57, 0.37]];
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
// ---------- keep variants under review (opts.keep) ----------
// Both lower what stands in front of the keep, so the cats fighting at its door show from the battle camera, and
// break up its plain box: a plinth at the foot, a cornice under the roof's overhang, timber framing on the walls,
// stout corner posts with gold caps, framed windows. Every overlay stands 0.006 or more off what it lies on.
const StairX = 0.455;   // the stairs' inner face (they run up the keep's +x side): nothing there sticks out past it
// The roof terrace over x0..x1, z0..z1 (as the keep's own): the blue slab, its gold edge, the red carpet, a cornice under
// the overhang, and the gilded rail round it but for the gap at the +x back corner where the stairs come up.
function terrace(k, x0, x1, z0, z1, top) {
  const cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, w = x1 - x0, d = z1 - z0;
  takes(part(k, [cx, top, cz], [w + 0.06, 0.04, d + 0.06], Side));
  takes(part(k, [cx, top + 0.025, cz], [w + 0.08, 0.012, d + 0.08], Gold));
  takes(part(k, [cx, top + 0.03, cz], [w - 0.2, 0.01, d - 0.2], Red));
  part(k, [cx, top - 0.03, cz], [w + 0.04, 0.02, d + 0.04], WoodDark);
  const e = 0.01, xa = x0 + e, xb = x1 - e, za = z0 + e, zb = z1 - e, Gap = 0.22;
  const posts = (a, b) => { const n = Math.max(1, Math.round((b - a) / 0.1)); return [...Array(n + 1).keys()].map(i => a + (b - a) * i / n); };
  for (const x of posts(xa, xb)) for (const z of [za, zb]) part(k, [x, top + 0.06, z], [0.017, 0.07, 0.017], SideDark);
  for (const z of posts(za, zb)) {
    if (z > za + 1e-6 && z < zb - 1e-6) part(k, [xa, top + 0.06, z], [0.017, 0.07, 0.017], SideDark);
    if (z > za + 1e-6 && z < Gap) part(k, [xb, top + 0.06, z], [0.017, 0.07, 0.017], SideDark);
  }
  for (const z of [za, zb]) part(k, [cx, top + 0.1, z], [w, 0.015, 0.015], Gold);
  part(k, [xa, top + 0.1, cz], [0.015, 0.015, d], Gold);
  part(k, [xb, top + 0.1, (z0 + Gap) / 2], [0.015, 0.015, Gap - z0], Gold);
}
// A framed window on the wall facing n (unit x or z, ±1) at the point c on its face: a dark frame, the lit glass
// standing out of it.
function windowOn(k, c, n, w, h) {
  const [nx, nz] = n, sz = (a, b) => nx ? [a, h + b, w + b] : [w + b, h + b, a];
  part(k, [c[0] + nx * 0.003, c[1], c[2] + nz * 0.003], sz(0.012, 0.03), WoodDark);
  takes(part(k, [c[0] + nx * 0.009, c[1], c[2] + nz * 0.009], sz(0.012, 0), Glass, [0, 0, 0], true));
}
// A corner post standing proud of the corner, a gold cap on it.
function cornerPost(k, x, z, y0, y1, t = 0.08) {
  part(k, [x, (y0 + y1) / 2, z], [t, y1 - y0, t], WoodDark);
  part(k, [x, y1 + 0.01, z], [t + 0.02, 0.03, t + 0.02], Gold);
}
// Studs (and a rail across at y) on a wall from a to b along it, standing 0.009 out of the wall's face at f (x or z).
function framing(k, axis, f, out, a, b, y0, y1, studs, rail) {
  const at = (u, y) => axis === 'x' ? [f + out * 0.003, y, u] : [u, y, f + out * 0.003];
  const sz = (along, h) => axis === 'x' ? [0.012, h, along] : [along, h, 0.012];
  for (const u of studs) part(k, at(u, (y0 + y1) / 2), sz(0.022, y1 - y0), WoodDark);
  if (rail !== undefined) part(k, at((a + b) / 2, rail), sz(b - a, 0.02), WoodDark);
}
// Stepped: a low porch in front (0.43 units tall) with the doorway, the tall part with the roof terrace set back
// behind it, so from the battle camera it no longer stands over the door.
function stepKeep(k, H, top) {
  const Porch = 0.12, zb = -0.2, y0 = Deck + 0.03, pt = Deck + Porch;
  // Plinth round the foot (flush on the stairs' side).
  takes(part(k, [(-H - 0.015 + StairX) / 2, Deck + 0.014, 0], [StairX + H + 0.015, 0.032, 0.93], WoodDark));   // its foot sunk a hair in the deck
  // The tall part and the porch.
  takes(part(k, [0, Deck + KeepHeight / 2, (zb + H) / 2], [0.9, KeepHeight, H - zb], WoodMid));
  takes(part(k, [0, Deck + Porch / 2, (-H + zb) / 2 + 0.005], [0.9, Porch, zb + H + 0.01], WoodMid));
  // The porch's roof: a slab with an overhang, a gold edge round its front, a cornice under it.
  takes(part(k, [0, pt + 0.015, (-H - 0.03 + zb + 0.02) / 2], [0.96, 0.03, zb + 0.02 + H + 0.03], Side));
  part(k, [0, pt + 0.036, -H - 0.025], [0.98, 0.012, 0.03], Gold);
  for (const s of [-1, 1]) part(k, [s * 0.475, pt + 0.036, (-H - 0.04 + zb) / 2], [0.03, 0.012, zb + H + 0.04], Gold);
  part(k, [0, pt - 0.009, (-H - 0.02 + zb) / 2], [0.94, 0.014, zb + H + 0.02], WoodDark);
  // The doorway the troops come out of, across most of the porch's front, gold jambs and lintel.
  takes(part(k, [0, Deck + 0.03 + (Porch - 0.05) / 2, -H - 0.004], [0.46, Porch - 0.05, 0.01], [0.05, 0.04, 0.04]));
  for (const s of [-1, 1]) takes(part(k, [s * 0.25, Deck + 0.03 + (Porch - 0.05) / 2, -H - 0.008], [0.04, Porch - 0.05, 0.015], Gold));
  takes(part(k, [0, Deck + Porch - 0.02, -H - 0.008], [0.54, 0.02, 0.015], Gold));
  // Corner posts: the porch's front two, the tall part's four (not the one over the stairs).
  for (const s of [-1, 1]) cornerPost(k, s * H, -H, y0, pt + 0.05, 0.09);   // wider than the roof's gold edge
  for (const s of [-1, 1]) for (const z of [zb, H]) if (!(s > 0 && z === zb)) cornerPost(k, s * H, z, y0, top + 0.01, 0.09);
  // Framing and windows. The tall part: a rail round it at the porch roof's height, studs, windows above the rail.
  const ty = top - 0.042, wy = (pt + 0.03 + top - 0.04) / 2;
  framing(k, 'z', zb, -1, -0.4, 0.4, pt + 0.03, ty, [-0.1, 0.1]);
  framing(k, 'z', H, 1, -0.4, 0.4, y0, ty, [-0.3, -0.1, 0.1, 0.3], pt + 0.015);
  for (const s of [-1, 1]) {
    framing(k, 'x', s * H, s, zb + 0.05, H - 0.05, y0, ty, [0.02, 0.23], pt + 0.015);
    for (const z of s < 0 ? [-0.09, 0.125, 0.34] : [-0.09]) windowOn(k, [s * H, wy, z], [s, 0], 0.08, 0.07);   // +x: the stairs cover the rest
    windowOn(k, [s * 0.22, wy, zb], [0, -1], 0.1, 0.07);
    windowOn(k, [s * 0.2, wy, H], [0, 1], 0.08, 0.07);
    framing(k, 'x', s * H, s, -0.4, zb - 0.03, y0, pt - 0.018, [-0.3], (y0 + pt) / 2);
  }
  takes(part(k, [0, wy, zb - 0.006], [0.09, 0.06, 0.012], Gold));   // a gold plaque over the porch
  terrace(k, -H, H, zb, H, top);
}
// Pavilion: the roof terrace on posts and beams, open all round, so the camera sees through between the posts; the
// troops come up into it from a dark stairwell in its floor.
function hallKeep(k, H, top) {
  const y0 = Deck + 0.03, beam = top - 0.045;
  takes(part(k, [(-H - 0.015 + StairX) / 2, Deck + 0.014, 0], [StairX + H + 0.015, 0.032, 0.93], WoodDark));   // its foot sunk a hair in the deck
  takes(part(k, [0, y0, 0], [0.9, 0.012, 0.9], Plank));
  // The stairwell up from the hold: dark, gold-rimmed.
  takes(part(k, [0, y0 + 0.005, -0.24], [0.2, 0.014, 0.2], [0.05, 0.04, 0.04]));
  for (const e of [-1, 1]) {
    takes(part(k, [e * 0.11, y0 + 0.008, -0.24], [0.02, 0.014, 0.24], Gold));
    takes(part(k, [0, y0 + 0.008, -0.24 + e * 0.11], [0.2, 0.014, 0.02], Gold));
  }
  // Corner posts, middle posts along each side (set in from the stairs on +x), beams round the top.
  for (const x of [-H, H]) for (const z of [-H, H]) cornerPost(k, x, z, y0 + 0.006, top + 0.01, 0.08);
  for (const u of [-0.15, 0.15]) for (const s of [-1, 1]) {
    for (const [x, z] of [[u, s * 0.43], [s * 0.43, u]]) {
      part(k, [x, (y0 + beam) / 2, z], [0.05, beam - y0, 0.05], WoodDark);
      part(k, [x, beam - 0.03, z], [0.062, 0.016, 0.062], Gold);
      part(k, [x, y0 + 0.012, z], [0.07, 0.012, 0.07], WoodDark);
    }
  }
  for (const s of [-1, 1]) {
    part(k, [0, beam, s * 0.43], [0.82, 0.05, 0.05], WoodDark);
    part(k, [s * 0.43, beam, 0], [0.05, 0.05, 0.82], WoodDark);
  }
  terrace(k, -H, H, -H, H, top);
}
// Not built for now (the user keeps the yard the deck as it is); kept for later. The yard's floor: the deck's planks carried through it, painted on one quad (Docs/MODELS.md: flat detail is a
// texture), so it reads as deck and not as a slab; opts.yard 'crest' inlays the flag's dog in a gold frame in its
// middle. 256 by 96 over the yard's 0.82 by 0.3 (3 by 1.1 units, some 300 by 110 pixels from the battle camera).
function yardFloor(k, x0, x1, z0, z1) {
  const W = 256, Hh = 96, cv = document.createElement('canvas'); cv.width = W; cv.height = Hh;
  const g = cv.getContext('2d'), fill = (c, x, y, w, h) => { g.fillStyle = srgbHex(c); g.fillRect(x, y, w, h); };
  // Planks along the ship (down the picture), 0.04 wide as the deck's, in three tones, butt joints staggered.
  const px = W / (x1 - x0), pw = 0.04 * px, Tones = [Plank, [0.77, 0.59, 0.38], [0.83, 0.65, 0.43]];
  for (let i = 0; i * pw < W; i++) {
    fill(Tones[i % 3], i * pw, 0, pw, Hh);
    fill(WoodDark, i * pw, 0, 1, Hh);
    const j = (i * 37) % Hh; fill(WoodDark, i * pw, j, pw, 1);
  }
  const tex = new THREE.CanvasTexture(cv);
  tex.colorSpace = THREE.SRGBColorSpace; tex.anisotropy = 4;
  if (YardStyle === 'crest' && window.DefaultFlag) {
    const img = new Image();
    img.onload = () => {
      const h = Hh * 0.8, w = h * img.width / img.height, x = (W - w) / 2, y = (Hh - h) / 2;
      fill(Gold, x - 4, y - 4, w + 8, h + 8); fill(WoodDark, x - 1, y - 1, w + 2, h + 2);
      g.drawImage(img, x, y, w, h); tex.needsUpdate = true;
    };
    img.src = window.DefaultFlag;
  }
  const m = new THREE.Mesh(new THREE.PlaneGeometry(x1 - x0, z1 - z0), new THREE.MeshLambertMaterial({ map: tex }));
  m.rotation.x = -Math.PI / 2; m.rotation.z = Math.PI;   // the picture's top toward the keep, read from the bow
  m.position.set((x0 + x1) / 2, Deck + 0.015, (z0 + z1) / 2);
  m.receiveShadow = true; m.userData.picture = true; k.add(m);
  return m;
}
// Walled: the tall keep set back (as the stepped one) with a wide door in its front, and in front of it a low wall
// round a yard, a wide gate in it toward the bow in line with the door: only its two posts, nothing across the top,
// so big troops fit and several come out abreast without jamming. Our troops come out of the door, cross the
// yard and leave by the gate; the cats fight along the outside of the wall and never get in. The wall is just tall
// enough to read as one, so they show over it.
const WallZ = -0.5, WallH = 0.06, WallGap = 0.56, GateH = 0.16;   // the wall's centre line, its height to the coping,
// the gate's clear width (2 units) and its posts' height
function wallKeep(k, H, top) {
  const zb = -0.2, y0 = Deck + 0.03, Door = [0.34, 0.258];
  // Plinth round the tall part's foot, broken at the door (flush on the stairs' side).
  takes(part(k, [(-H - 0.015 + StairX) / 2, Deck + 0.014, (zb + 0.01 + H + 0.015) / 2], [StairX + H + 0.015, 0.032, H + 0.015 - zb - 0.01], WoodDark));
  for (const [a, b] of [[-H - 0.015, -Door[0] / 2 - 0.025], [Door[0] / 2 + 0.025, StairX]]) takes(part(k, [(a + b) / 2, Deck + 0.014, zb - 0.0025], [b - a, 0.032, 0.025], WoodDark));
  takes(part(k, [0, Deck + KeepHeight / 2, (zb + H) / 2], [0.9, KeepHeight, H - zb], WoodMid));
  // The door, 1.2 units wide and 0.93 tall (as much as the wall below the terrace allows), dark, in a gold frame.
  takes(part(k, [0, Deck + 0.001 + Door[1] / 2, zb - 0.004], [Door[0], Door[1], 0.01], [0.05, 0.04, 0.04]));
  for (const s of [-1, 1]) takes(part(k, [s * (Door[0] / 2 + 0.01), Deck + Door[1] / 2, zb - 0.008], [0.02, Door[1], 0.015], Gold));
  takes(part(k, [0, Deck + Door[1] - 0.008, zb - 0.008], [Door[0] + 0.04, 0.012, 0.015], Gold));
  if (opts.paint) {
    const colors={SideDark,Side,Glass,Gold,Cream,WoodDark};
    fleetCabin((x,y,z,w,h,d,c,yaw=0)=>takes(part(k,[x,y,z],[w,h,d],colors[c],[0,yaw,0],c==='Glass')));
  }
  // Corner posts (not the one over the stairs), framing, windows.
  for (const s of [-1, 1]) for (const z of [zb, H]) if (z !== zb || (!opts.paint && s < 0)) cornerPost(k, s * H, z, y0, top + 0.01, 0.09);
  const ty = top - 0.042, wy = 0.2, rail = 0.13;
  framing(k, 'z', zb, -1, -0.4, 0.4, y0, ty, []);
  framing(k, 'z', H, 1, -0.4, 0.4, y0, ty, [-0.3, -0.1, 0.1, 0.3], rail);
  for (const s of [-1, 1]) {
    framing(k, 'x', s * H, s, zb + 0.05, H - 0.05, y0, ty, [0.02, 0.23], rail);
    for (const z of s < 0 ? [-0.09, 0.125, 0.34] : [-0.09]) windowOn(k, [s * H, wy, z], [s, 0], opts.paint ? .145 : .08, opts.paint ? .092 : .07);   // +x: the stairs cover the rest
    if (!opts.paint) windowOn(k, [s * 0.32, wy, zb], [0, -1], 0.08, 0.07);   // either side of the wide door
    windowOn(k, [s * 0.2, wy, H], [0, 1], opts.paint ? .148 : .08, opts.paint ? .092 : .07);
  }
  terrace(k, -H, H, zb, H, top);
  // The yard's wall: planked, a dark coping along its top, posts with gold caps along it. The front runs either side
  // of the gate, its two posts taller; the sides come back to the keep's front corners.
  const T = 0.04, xs = 0.43, wall = (x0, x1, z0, z1) => {
    takes(part(k, [(x0 + x1) / 2, Deck + WallH / 2, (z0 + z1) / 2], [x1 - x0, WallH, z1 - z0], WoodMid));
    part(k, [(x0 + x1) / 2, Deck + WallH + 0.0075, (z0 + z1) / 2], [x1 - x0 + 0.014, 0.015, z1 - z0 + 0.014], WoodDark);
  };
  const post = (x, z, h, t) => { part(k, [x, Deck + (h - 0.003) / 2, z], [t, h + 0.003, t], WoodDark);   // its foot a hair in the deck
    part(k, [x, Deck + h + 0.0075, z], [t + 0.016, 0.015, t + 0.016], Gold); };
  for (const s of [-1, 1]) {
    wall(s < 0 ? -xs - T / 2 : WallGap / 2 + 0.02, s < 0 ? -WallGap / 2 - 0.02 : xs + T / 2, WallZ - T / 2, WallZ + T / 2);   // its end in the gatepost
    wall(s * xs - T / 2 - (s > 0 ? 0.012 : 0), s * xs + T / 2 - (s > 0 ? 0.012 : 0), WallZ + T / 2, zb);   // +x: its coping clear of the stairs
    post(s * (WallGap / 2 + 0.035), WallZ, GateH, 0.07);   // the gate's
    // The corner's: small and capless, just above the coping (its top Deck + WallH + 0.015). The side's middle post
    // is gone (the user found two inside the gate too many).
    part(k, [s * xs, Deck + (WallH + 0.02 - 0.003) / 2, WallZ], [0.05, WallH + 0.02 + 0.003, 0.05], WoodDark);
  }
}
(function keep() {
  const H = 0.45, top = Deck + KeepHeight, v = KeepHeight / 0.4;   // v: its details' heights, scaled with it
  // The keep is the base the cats attack: a part of its own (Keep), the only one that flashes when hit.
  const k = pivot(ship, [0, 0, 0]); k.name = 'Keep';
  if (KeepStyle === 'step') stepKeep(k, H, top);
  else if (KeepStyle === 'wall') wallKeep(k, H, top);
  else if (KeepStyle === 'hall') hallKeep(k, H, top);
  else {
  takes(part(k, [0, Deck + KeepHeight / 2, 0], [0.9, KeepHeight, 0.9], WoodMid));
  for (let y = 0.08 * v; y < KeepHeight - 0.01; y += 0.08 * v) takes(part(k, [0, Deck + y, 0], [0.905, 0.006, 0.905], Wood));
  for (const x of [-1, 1]) for (const z of [-1, 1]) {
    part(k, [x * H, Deck + (KeepHeight + 0.02) / 2, z * H], [0.09, KeepHeight + 0.02, 0.09], WoodDark);
    part(k, [x * H, Deck + KeepHeight + 0.03, z * H], [0.11, 0.04, 0.11], Gold);
  }
  takes(part(k, [0, top, 0], [0.96, 0.04, 0.96], Side));
  takes(part(k, [0, top + 0.025, 0], [0.98, 0.012, 0.98], Gold));
  // The doorway the troops come out of, facing the ramp.
  // Flat on the wall, these take shadows with it (else a shadowed wall shows them as bright patches).
  takes(part(k, [0, Deck + 0.13 * v, -H - 0.004], [0.32, 0.26 * v, 0.01], [0.05, 0.04, 0.04]));
  takes(part(k, [0, Deck + 0.27 * v, -H - 0.008], [0.4, 0.04 * v, 0.015], Gold));
  for (const s of [-1, 1]) takes(part(k, [s * 0.18, Deck + 0.13 * v, -H - 0.008], [0.04, 0.27 * v, 0.015], Gold));
  takes(part(k, [0, Deck + 0.33 * v, -H - 0.01], [0.09, 0.06 * v, 0.01], Gold));
  for (const s of [-1, 1]) {
    takes(part(k, [s * 0.3, Deck + 0.24 * v, -H - 0.006], [0.1, 0.24 * v, 0.006], Side));
    takes(part(k, [s * 0.3, Deck + 0.13 * v, -H - 0.006], [0.05, 0.03 * v, 0.006], Side));
    for (const z of [-0.18, 0.18]) takes(part(k, [s * (H + 0.004), Deck + 0.24 * v, z], [0.01, 0.09 * v, 0.08], Glass, [0, 0, 0], true));
    takes(part(k, [s * 0.2, Deck + 0.24 * v, H + 0.004], [0.08, 0.09 * v, 0.01], Glass, [0, 0, 0], true));
  }
  // Roof terrace: gilded posts round it but for the gap where the stairs come up, the admirals' chairs.
  for (let i = -4; i <= 4; i++) for (const s of [-1, 1]) {
    part(k, [i * 0.1, top + 0.06, s * 0.44], [0.017, 0.07, 0.017], SideDark);
    if (s < 0 || i * 0.1 < 0.22) part(k, [s * 0.44, top + 0.06, i * 0.1], [0.017, 0.07, 0.017], SideDark);
  }
  for (const s of [-1, 1]) part(k, [0, top + 0.1, s * 0.44], [0.9, 0.015, 0.015], Gold);
  part(k, [-0.44, top + 0.1, 0], [0.015, 0.015, 0.9], Gold);
  part(k, [0.44, top + 0.1, -0.11], [0.015, 0.015, 0.68], Gold);
  takes(part(k, [0, top + 0.03, 0], [0.7, 0.01, 0.7], Red));
  }
  // The chair comes up for battle only: a hatch in the roof, its doors hinged at the sides, and the chair on a lift
  // under it with the admiral already in it. The chair: a red seat on gold legs, a tall gold back, arms either side.
  // A hatch w by d in the roof at (x, z), its doors hinged at the sides, and the lift under it.
  // In the seating preview, each lift and its whole hatch travel together.
  const roof = k;
  const lift = (name, x, z, w, d) => {
    const k = opts.seatMounts ? pivot(roof) : roof;
    if (opts.seatMounts) opts.seatMounts.set(name, k);
    const hole = takes(part(k, [x, top + 0.036, z], [w, 0.004, d], [0.04, 0.03, 0.03]));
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
  ThronesAt.forEach(([x, z], i) => {
    const seat = lift(`Throne${i}`, x, z, SeatHatch[0], SeatHatch[1]);
    const chair = seat.up; chair.scale.setScalar(SeatSize);
    part(chair, [0, 0.044, 0], [ChairHatch[0] - 0.02, 0.012, ChairHatch[1] - 0.02], Red);
    // The seat a little short at the front, so the admiral sits back against the back with his shins over its edge.
    // The front legs stand a hair back from its front, not flush: their faces in its plane would fight.
    for (const lx of [-1, 1]) for (const lz of [-0.04, 0.08]) part(chair, [lx * 0.12, 0.06, lz], [0.03, 0.08, 0.03], Gold);
    part(chair, [0, 0.11, 0.0225], [0.3, 0.035, 0.165], Red);
    // The back only up to the admiral's shoulders, so his head shows from behind.
    part(chair, [0, 0.19, 0.09], [0.296, 0.16, 0.03], Gold, [-10, 0, 0]);   // a hair narrower than the seat: no shared side
    part(chair, [0, 0.195, 0.073], [0.23, 0.11, 0.01], Red, [-10, 0, 0]);
    for (const lx of [-1, 1]) part(chair, [lx * 0.15, 0.18, 0.0225], [0.035, 0.03, 0.165], Gold);
    if (forwardSeats && i===0) {
      const gilt = new THREE.Color(0xffc449).toArray(), velvet = new THREE.Color(0xba252a).toArray();
      part(chair,[0,.173,.114],[.31,.212,.032],gilt,[-10,0,0]);
      part(chair,[0,.176,.135],[.255,.158,.015],velvet,[-10,0,0]);
      for (const side of [-1,1]) {
        part(chair,[side*.148,.202,.10],[.032,.24,.035],gilt,[-10,0,0]);
        part(chair,[side*.148,.336,.079],[.043,.043,.043],gilt,[0,0,45]);
      }
    }
    dog(chair, [0, 0.13, -0.015], AdmiralHeight, 180, Fur, true).name = `Admiral${i}`;
    // The table: a gold-rimmed top on one leg, its top at 0.141.
    const t = lift(`Table${i}`, TablesAt[i][0], TablesAt[i][1], TableHatch, TableHatch), table = t.up;
    table.scale.setScalar(TableSize);
    part(table, [0, 0.044, 0], [TableLift - 0.015, 0.012, TableLift - 0.015], Red);
    part(table, [0, 0.09, 0], [0.02, 0.08, 0.02], Gold);
    part(table, [0, 0.128, 0], [0.104, 0.006, 0.104], Gold);
    part(table, [0, 0.135, 0], [0.1, 0.012, 0.1], WoodDark);
    thrones.push({ hole: seat.hole, doors: seat.doors, chair, table: t });
  });
  // Stairs up the keep's starboard side, rising toward the stern, a gilded handrail along their outer edge.
  // A part of their own: they come down with the keep when it falls, and do not flash with it.
  const stairs = pivot(ship, [0, 0, 0]); stairs.name = 'KeepStairs';
  const Steps = 8, rise = KeepHeight / Steps, z0s = -0.365, z1s = 0.395, run = (z1s - z0s) / Steps;
  for (let i = 0; i < Steps; i++) {
    const hgt = (i + 1) * rise;
    takes(part(stairs, [0.53, Deck + hgt / 2, z0s + (i + 0.5) * run], [0.15, hgt, run], i % 2 ? WoodMid : Wood));
    takes(part(stairs, [0.53, Deck + hgt + 0.003, z0s + (i + 0.5) * run], [0.14, 0.006, run - 0.01], PlankLight));
  }
  part(stairs, [0.61, Deck + 0.03, z0s - 0.01], [0.025, 0.08, 0.025], Gold);
  bar(stairs, [0.61, Deck + 0.08, z0s], [0.61, top + 0.1, z1s - 0.02], 0.015, Gold);
  for (let i = 1; i < Steps; i += 2) part(stairs, [0.61, Deck + (i + 1) * rise + 0.04, z0s + (i + 0.5) * run], [0.015, 0.08, 0.015], Gold);
  // A barrel on deck beside the stairs. The other side (-x) is the fishing row, cleared of its barrels, crates and
  // rope coil.
  for (const [x, z] of [[0.74, 0.18]]) {
    part(ship, [x, Deck + 0.06, z], [0.1, 0.12, 0.1], WoodMid); part(ship, [x, Deck + 0.06, z], [0.11, 0.02, 0.11], Iron);
  }
})();

// The fishing row: the deck along the ship's right side as the battle camera sees it (-x), cleared and left empty,
// four slots in a line along it, each facing out over the rail to the water (spots Fish0..Fish3, their origin on the
// deck where the seat goes). A slot is empty until a card is played into it: the fishing card brings its fisher's kit,
// his seat, his bucket, the fisher with his rod and line, the fish he lands (other cards may bring something else).
// While a fishing card is dragged the slots glow.
const FishSlotZ = [-0.345, -0.115, 0.115, 0.345], FishSlotX = -0.84, FisherHeight = 0.6;
const fishSlots = FishSlotZ.map((z, i) => {
  // Slot frame: +z out over the rail (-x on the ship), +x toward the stern, -z inboard.
  const slot = pivot(ship, [FishSlotX, Deck, z], [0, -90, 0]); slot.name = 'Fish' + i;
  const glow = pivot(slot); extras.push(glow);
  const pad = new THREE.Mesh(box, new THREE.MeshBasicMaterial({ color: new THREE.Color(1, 0.92, 0.45), transparent: true, opacity: 0.75, depthWrite: false }));
  pad.position.set(-0.035, 0.014, -0.035); pad.scale.set(0.16, 0.004, 0.19); glow.add(pad);
  glow.visible = false;
  // The fisher's kit, only with the card.
  const kit = pivot(slot); extras.push(kit);
  const f = fisherDog(kit, [0, 0, 0], FisherHeight, 0);
  const bucketSpot = pivot(kit, [-0.08, 0, -0.09]);   // inboard of him and a little toward the bow
  const bucket = pivot(bucketSpot);
  // One box, no bottom: its staves and iron hoops painted on the sides, the water and the rim on its top
  // (the props' atlas). The lid off, stood on edge leaning back against its front, its grip painted on.
  const B = 0.07;
  atlasPart(bucket, [0, B / 2, 0], [B, B, B], { px: 'bucketSide', nx: 'bucketSide', py: 'bucketTop', pz: 'bucketFront', nz: 'bucketBack' });
  atlasPart(bucket, [0, 0.038, 0.056], [0.078, 0.076, 0.008], { px: 'lidEdge', nx: 'lidEdge', py: 'lidEdge', pz: 'lidFace', nz: 'lidEdge' }, [-15, 0, 0]);
  const line = bar(ship, [0, 0, 0], [0, -0.1, 0], 0.003, [0.92, 0.92, 0.88]); extras.push(line);
  const fish = pivot(ship); extras.push(fish);
  part(fish, [0, 0, 0], [0.014, 0.022, 0.05], [0.45, 0.65, 0.82]);
  part(fish, [0, -0.0077, 0], [0.012, 0.01, 0.042], [0.9, 0.92, 0.95]);
  part(fish, [0, 0, 0.032], [0.005, 0.026, 0.018], [0.35, 0.52, 0.7]);
  part(fish, [0, 0.004, -0.016], [0.016, 0.006, 0.006], [0.08, 0.07, 0.07]);
  fish.visible = false;
  kit.visible = line.visible = false;
  return { ...f, slot, glow, pad, kit, bucketSpot, line, fish, on: false, t: -1, from: null };
});

// The new turret, square in the keep's language: a plinth at its foot, a planked body with a dark band round it,
// corner posts running up past the jutting platform (a gold band under its edge) to carry the rail, gold caps on
// them, a gold rail between them open over the ladder at its back, the shield on its outward face. The guard
// stands where he did.
function squareTower(post, s, h) {
  const B = 0.1, P = 0.11, top = h + 0.07;
  takes(part(post, [0, 0.012, 0], [0.26, 0.03, 0.26], WoodDark));
  takes(part(post, [0, (h - 0.036) / 2, 0], [2 * B, h - 0.024, 2 * B], WoodMid));   // its foot a hair in the deck
  for (const [axis, f, out] of [['x', -B, -1], ['x', B, 1], ['z', -B, -1], ['z', B, 1]]) framing(post, axis, f, out, -B + 0.03, B - 0.03, 0.03, h - 0.03, [], 0.1);
  for (const x of [-P, P]) for (const z of [-P, P]) cornerPost(post, x, z, 0.0, top - 0.01, 0.05);
  takes(part(post, [0, h - 0.015, 0], [0.26, 0.03, 0.26], WoodDark));   // the platform the guard stands on
  part(post, [0, h - 0.02, 0], [0.272, 0.012, 0.272], Gold);
  const bar = (x0, z0, x1, z1) => {
    const c = [(x0 + x1) / 2, 0, (z0 + z1) / 2], l = Math.hypot(x1 - x0, z1 - z0), sz = x0 === x1 ? [0.015, 0.015, l] : [l, 0.015, 0.015];
    part(post, [c[0], top - 0.012, c[2]], sz, Gold);
    part(post, [c[0], h + 0.03, c[2]], sz.map(v => v === 0.015 ? 0.01 : v), GoldDark);
  };
  const In = P - 0.025;
  bar(-In, -P, In, -P); bar(-P, -In, -P, In); bar(P, -In, P, In);
  bar(-In, P, -0.05, P); bar(0.05, P, In, P);   // open over the ladder
  const sh = pivot(post, [s * (B + 0.006), 0.1, 0], [0, 0, s * 90]);
  disc(sh, [0, 0, 0], 0.1, 0.012, Side); disc(sh, [0, 0.008, 0], 0.06, 0.012, SideDark); disc(sh, [0, 0.014, 0], 0.025, 0.012, Gold);
  for (const e of [-1, 1]) part(post, [e * 0.035, h / 2, B + 0.04], [0.012, h, 0.012], WoodDark);
  for (let i = 1; i < 5; i++) part(post, [0, i * h / 5, B + 0.04], [0.08, 0.01, 0.01], WoodDark);
  pivot(post, [0, h + 0.015, 0]).name = 'Guard' + (s < 0 ? 0 : 1);
}
// A round turret at each bow corner, either side of the ramp like towers at a gate, a sentry on each throwing bones: a flared foot, a banded drum with a
// round shield on its outward face, a jutting gold-rimmed platform with merlons capped in the side's colour, and a
// ladder up its back.
for (const s of [-1, 1]) {
  const post = pivot(ship, [s * 0.745, Deck, -0.86]), h = 0.2;
  if (TowerStyle === 'new') { squareTower(post, s, h); continue; }
  // Keep both defender sockets at their original coordinates. Low blue
  // parapets shield the front and sides while the aft ladder stays clear.
  post.scale.set(.84,1,.84);
  disc(post,[0,.025,0],.27,.05,WoodDark);
  disc(post,[0,.106,0],.24,.13,SideDark);
  disc(post,[0,.169,0],.29,.026,Gold);
  disc(post,[0,.194,0],.31,.026,Side).forEach(takes);
  disc(post,[0,.21,0],.249,.01,PlankLight).forEach(takes);
  for(const i of [-2,-1,0,1,2]){
    const a=i*45*D, x=.138*Math.sin(a), z=-.138*Math.cos(a);
    part(post,[x,.228,z],[.103,.048,.031],SideDark,[0,-i*45,0]);
    part(post,[x,.258,z],[.112,.012,.038],Gold,[0,-i*45,0]);
  }
  part(post,[0,.108,-.128],[.064,.064,.016],Gold,[0,0,45]);
  for(const e of [-1,1]) part(post,[e*.042,.109,.135],[.014,.198,.014],WoodDark);
  for(let i=1;i<=3;i++) part(post,[0,.052*i,.139],[.082,.012,.014],PlankLight);
  // Its top is a slot to build a defender on later; empty for now.
  pivot(post, [0, h + 0.015, 0]).name = 'Guard' + (s < 0 ? 0 : 1);
}

// The sterncastle: one storey, its roof level with the keep's so the helmsman sees over the whole ship, its front
// wall facing the hold with a door and windows, a gilded rail round its roof, the stern gallery of lit windows and a
// gold paw on the transom, lanterns, the wheel. A straight stair at each front corner climbs aft from the deck, up
// through a notch in the corner onto the roof.
(function sterncastle() {
  const z0 = 0.78, h = CastleHeight, xn = 0.68, zn = z0 + 0.16, Steps = 8, rise = (h + 0.02) / Steps, run_ = 0.04;
  // One storey of windows, front and back alike, over the wall that shows above the ship's rail.
  const WindowRows = [Rail + (h - Rail) / 2];
  for (let z = z0; z < Stern - 0.02; z += 0.04) {
    const notch = z + 0.02 < zn;
    takes(part(ship, [0, Deck + h / 2, z + 0.02], [notch ? 2 * xn : 2 * halfBeam(z + 0.02) - 0.08, h, 0.042], Wood));
    takes(part(ship, [0, Deck + h + 0.01, z + 0.02], [notch ? 2 * xn + 0.02 : 2 * halfBeam(z + 0.02) - 0.04, 0.02, 0.042], Plank));
  }
  // The door the helmsman goes in and out by: hinged on its starboard side, away from him as he comes, it swings out;
  // dark inside.
  helmHole = takes(part(ship, [0, Deck + 0.12, z0 - 0.001], [0.11, 0.22, 0.004], [0.04, 0.03, 0.03])); helmHole.name = 'HelmDoorHole';
  helmDoor = pivot(ship, [0.06, Deck + 0.12, z0 - 0.003]); helmDoor.name = 'HelmDoor';
  takes(part(helmDoor, [-0.06, 0, 0], [0.12, 0.23, 0.01], WoodDark));
  takes(part(ship, [0, Deck + 0.25, z0 - 0.004], [0.14, 0.02, 0.01], Gold));
  // Windows on the front in the same rows and columns as the stern gallery's, but for the middle one, where the door is.
  for (const y of WindowRows) for (const s of [-1, 1]) for (const x of [0.18, 0.36]) {
    takes(part(ship, [s * x, Deck + y, z0 - 0.002], [0.1, 0.09, 0.004], Glass, [0, 0, 0], true));
  }
  // One continuous cap. The bends terminate inside individual stanchions,
  // each inset from the narrowest edge of the roof slice beneath it.
  const roof=Deck+h+.02, railH=.08, aft=roof+railH;
  const railPath=[[.98,.62,Deck+Rail+.008],[.859,.955,aft],[.824,1.055,aft],
    [.768,1.14,aft],[.68,1.211,aft],[.55,1.255,aft]];
  function railRun(x,z,u,v){
    const yaw=Math.atan2(u-x,v-z)/D;
    part(ship,[(x+u)/2,aft,(z+v)/2],[.03,.023,Math.hypot(u-x,v-z)+.01],Gold,[0,yaw,0]);
  }
  function stanchion(x,z,base=roof){
    part(ship,[x,(base+aft)/2,z],[.022,aft-base,.022],SideDark);
  }
  railRun(-.55,1.255,.55,1.255);
  for(let i=-2;i<=2;i++) stanchion(i*.184,1.255);
  const xr=xn-.035;
  railRun(-xr,z0+.035,xr,z0+.035);
  for(let i=-3;i<=3;i++) stanchion(i*xr/4,z0+.035);
  for(const s of [-1,1]){
    railRun(s*xr,z0+.035,s*xr,zn-.015);
    stanchion(s*xr,z0+.035);
    stanchion(s*xr,zn-.015);
    for(let j=1;j<railPath.length;j++){
      const [x,z]=railPath[j];
      stanchion(s*x,z);
      if(j>1) railRun(s*railPath[j-1][0],railPath[j-1][1],s*x,z);
    }
    // One straight flight aft from the deck in front of the castle, up through the notch onto the roof.
    const zb0 = zn - Steps * run_;
    for (let i = 0; i < Steps; i++) {
      const y = (i + 1) * rise;
      takes(part(ship, [s * (xn + 0.09), Deck + (y + 0.005) / 2, zb0 + (i + 0.5) * run_], [0.18, y - 0.005, run_], i % 2 ? Plank : PlankLight));
    }
    const [ax,az,ay]=railPath[0], [bx,bz,by]=railPath[1];
    bar(ship,[s*ax,ay,az],[s*bx,by,bz],.025,Gold);
    for(const f of [0,.33,.66]){
      const x=s*(ax+(bx-ax)*f), z=az+(bz-az)*f, y=ay+(by-ay)*f;
      part(ship,[x,(Deck+y)/2,z],[.031,y-Deck,.031],SideDark);
    }
  }
  // Stern gallery: a row of lit windows across the back, a gold paw on the transom under them.
  // A dark gallery band frames the warm lights, with a thin brass sill.
  takes(part(ship,[0,Deck+WindowRows[0],Stern+.004],[.968,.135,.014],SideDark));
  part(ship,[0,Deck+WindowRows[0]-.076,Stern+.008],[.984,.017,.021],Gold);
  const zb = Stern + 0.016;   // just proud of the castle's back wall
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
  const R = Deck + h + 0.02, foot = zn - Steps * run_;
  // He stands far enough back that his nose clears the wheel, and crosses the roof behind the rail's end post; down
  // the straight stair, along the castle's front and in at the door.
  helmPath = [[0, R, 0.98], [-0.77, R, 1.0], [-0.77, R, 0.92], [-0.77, (R + Deck) / 2, (zn + foot) / 2], [-0.77, Deck, foot - 0.03],
              [-0.5, Deck, 0.7], [0, Deck, 0.7], [0, Deck, 0.84]];
  helmPath.forEach((p, i) => { pivot(ship, p).name = 'Helm' + i; });
  ({ s: helmsman, arms: helmArms } = sailor(ship, helmPath[0], HelmsmanHeight));
})();

// Four small masts near the rails, two beside the keep's front and two behind it, so none stands in front of the keep:
// each with a course and a little topsail, bellied, a pennant at its head, shrouds out to the rail. For battle the
// sails furl to their yards, a hatch round each mast's foot opens, the masts sink into the hull (telescoping, the hull
// being shallower than a mast is tall) and the hatches close over them.
const rigs = [], stays = [];
// A sail's front face: the flag's picture (window.DefaultFlag), lit as the ship.
let sailFace = null;
function sailFaceMat() {
  if (!sailFace) {
    const url = typeof window !== 'undefined' && window.DefaultFlag, tex = livery || (url ? new THREE.TextureLoader().load(url) : null);
    if (tex) tex.colorSpace = THREE.SRGBColorSpace;
    sailFace = new THREE.MeshLambertMaterial(tex ? { map: tex } : { color: new THREE.Color(...Sail) });
  }
  return sailFace;
}
function sail(parent, at, w, hgt) {
  const s = pivot(parent, at); sails.push(s);
  // The picture is on the front face only (-z, toward the bow), the back plain cloth.
  const m = part(s, [0, -hgt / 2, 0], [w, hgt, 0.01], Sail); m.userData.picture = 'front';
  m.material = livery ? [m.material,sailFaceMat()] : [0,1,2,3,4].map(()=>m.material).concat(sailFaceMat());
  if(livery){
    m.geometry=box.clone();
    m.geometry.clearGroups();
    m.geometry.addGroup(0,30,0);
    m.geometry.addGroup(30,6,1);
  }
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

// ---------- what no camera sees ----------
// Still blocks of one colour laid end to end with the same cross-section are one block: the hull's layers and the
// deck's planks amidships, the straight runs of the rail. The same look, fewer faces.
(function mergeRuns() {
  const r = v => Math.round(v * 1e6);
  for (const axis of [2, 0, 1]) {
    const runs = new Map();
    for (const m of ship.children) {
      if (!m.isMesh || m.name || m.userData.picture || m.rotation.x || m.rotation.y || m.rotation.z) continue;
      const k = [m.material.uuid, !!m.userData.takes];
      for (let j = 0; j < 3; j++) if (j !== axis) k.push(r(m.position.getComponent(j)), r(m.scale.getComponent(j)));
      const key = k.join();
      if (!runs.has(key)) runs.set(key, []);
      runs.get(key).push(m);
    }
    for (const list of runs.values()) {
      if (list.length < 2) continue;
      const lo = m => m.position.getComponent(axis) - m.scale.getComponent(axis) / 2;
      const hi = m => m.position.getComponent(axis) + m.scale.getComponent(axis) / 2;
      list.sort((a, b) => lo(a) - lo(b));
      let head = list[0], a = lo(head), b = hi(head);
      const close = () => { head.position.setComponent(axis, (a + b) / 2); head.scale.setComponent(axis, b - a); };
      for (const m of list.slice(1)) {
        if (lo(m) <= b + 1e-6) { b = Math.max(b, hi(m)); ship.remove(m); continue; }
        close(); head = m; a = lo(m); b = hi(m);
      }
      close();
    }
  }
})();
// Faces no camera ever sees are left out (the cut-unseen-geometry rules). The cameras: the battle camera, high up
// (it turns, so any side may show), and the docking shot, whose lowest eye is over the helmsman's shoulder (0.66 up).
// Nothing looks from below. So a block drops:
// - a face pointing down, below the helmsman's eye, on a part that never tilts (the ship's still blocks, the keep,
//   the ramp, the chairs and tables on their lifts, the masts, the door that swings on its hinge, the hatch holes);
// - a face buried in other blocks of the same part (they move as one, so it stays buried): inside the hull, under
//   the deck, against a neighbour.
// The faces dropped are in userData.hide (bits: -x, +x, -y, +y, -z, +z), which the dump hands to Blender.
const openBoxes = new Map();
function openBox(mask, src = box) {   // src: a box with its own UVs (the painted hull's bands)
  const key = src.uuid + ':' + mask;
  if (!openBoxes.has(key)) {
    const g = new THREE.BufferGeometry(), Bit = [1, 0, 3, 2, 5, 4], idx = [];   // three's faces: +x, -x, +y, -y, +z, -z
    for (const a of ['position', 'normal', 'uv']) g.setAttribute(a, src.attributes[a]);
    src.groups.forEach((gr, j) => { if (!(mask >> Bit[j] & 1)) for (let i = gr.start; i < gr.start + gr.count; i++) idx.push(src.index.array[i]); });
    g.setIndex(idx);
    openBoxes.set(key, g);
  }
  return openBoxes.get(key);
}
(function cullUnseen() {
  const EyeLow = 0.6, Down = -0.98, Lift = 1e-4, Tol = 1e-6, Sliver = 1e-7;
  ship.updateMatrixWorld(true);
  const inv = ship.matrixWorld.clone().invert(), extra = new Set();
  for (const e of extras) e.traverse(o => extra.add(o));
  const spot = /^(Admiral\d|Guard\d|Helm\d+|Fish\d)$/;
  const partOf = o => { for (let p = o; p && p !== ship; p = p.parent) if (p.name && !spot.test(p.name)) return p.name; return null; };
  // The fishers' kits are built in code in Unity (not in the model) but cut the same way here, each kit a part of its
  // own, each arm and the rod a part that turns. Their painted boxes are built cut already.
  const kitPart = new Map();
  fishSlots.forEach((F, i) => {
    F.kit.traverse(o => { if (o.isMesh) kitPart.set(o, [`kit${i}`, true]); });
    F.arms.forEach((a, j) => a.traverse(o => { if (o.isMesh) kitPart.set(o, [`kit${i}arm${j}`, false]); }));
    F.rod.traverse(o => { if (o.isMesh) kitPart.set(o, [`kit${i}rod`, false]); });
  });
  const blocks = [];
  ship.traverse(o => {
    if (!o.isMesh || o.userData.picture || o.userData.atlas) return;
    const kit = kitPart.get(o);
    if (!kit && extra.has(o)) return;
    const e = inv.clone().multiply(o.matrixWorld).elements;
    const ax = [0, 1, 2].map(i => new THREE.Vector3(e[i * 4], e[i * 4 + 1], e[i * 4 + 2]));
    const half = ax.map(a => a.length() / 2);
    if (half.some(h => h < 1e-7)) return;
    const dir = ax.map(a => a.clone().normalize()), c = new THREE.Vector3(e[12], e[13], e[14]);
    const ext = [0, 1, 2].map(k => dir.reduce((s, d, i) => s + half[i] * Math.abs(d.getComponent(k)), 0));
    const name = partOf(o), still = !kit && (name === null || name === 'Keep' || name === 'KeepStairs');
    blocks.push({ o, c, dir, half, part: kit ? kit[0] : still ? '' : name,
                  level: kit ? kit[1] : still || /^(Ramp|Throne\d|Table\d|Mast\d|HelmDoor|.*Hole)$/.test(name),
                  lo: [c.x - ext[0], c.y - ext[1], c.z - ext[2]], hi: [c.x + ext[0], c.y + ext[1], c.z + ext[2]] });
  });
  const clip = (poly, f) => {
    const out = [];
    for (let i = 0; i < poly.length; i++) {
      const p = poly[i], q = poly[(i + 1) % poly.length], fp = f(p), fq = f(q);
      if (fp >= 0) out.push(p);
      if ((fp >= 0) !== (fq >= 0)) out.push(p.clone().lerp(q, fp / (fp - fq)));
    }
    return out;
  };
  const area = poly => { const s = new THREE.Vector3(); for (let i = 1; i < poly.length - 1; i++) s.add(poly[i].clone().sub(poly[0]).cross(poly[i + 1].clone().sub(poly[0]))); return s.length() / 2; };
  // The pieces of poly outside block b.
  const outside = (poly, b) => {
    const planes = [];
    for (let j = 0; j < 3; j++) for (const s of [-1, 1]) planes.push(p => b.half[j] + Tol - s * p.clone().sub(b.c).dot(b.dir[j]));
    let rest = poly;
    for (const f of planes) { rest = clip(rest, f); if (rest.length < 3) return [poly]; }
    const out = [];
    rest = poly;
    for (const f of planes) {
      const o = clip(rest, p => -f(p));
      if (o.length >= 3 && area(o) > Sliver) out.push(o);
      rest = clip(rest, f);
    }
    return out;
  };
  const buried = (me, poly) => {
    const lo = [0, 1, 2].map(k => Math.min(...poly.map(p => p.getComponent(k)))), hi = [0, 1, 2].map(k => Math.max(...poly.map(p => p.getComponent(k))));
    let pieces = [poly];
    for (const b of blocks) {
      if (b === me || b.part !== me.part) continue;
      if (b.lo[0] > hi[0] || b.hi[0] < lo[0] || b.lo[1] > hi[1] || b.hi[1] < lo[1] || b.lo[2] > hi[2] || b.hi[2] < lo[2]) continue;
      pieces = pieces.flatMap(p => outside(p, b));
      if (!pieces.length) return true;
    }
    return false;
  };
  for (const b of blocks) {
    let mask = 0;
    for (let k = 0; k < 6; k++) {
      const i = k >> 1, n = b.dir[i].clone().multiplyScalar(k & 1 ? 1 : -1);
      const u = b.dir[(i + 1) % 3].clone().multiplyScalar(b.half[(i + 1) % 3]), v = b.dir[(i + 2) % 3].clone().multiplyScalar(b.half[(i + 2) % 3]);
      const fc = b.c.clone().addScaledVector(n, b.half[i]);
      const face = [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([p, q]) => fc.clone().addScaledVector(u, p).addScaledVector(v, q));
      if (b.level && n.y < Down && Math.max(...face.map(p => p.y)) < EyeLow) { mask |= 1 << k; continue; }
      if (buried(b, face.map(p => p.addScaledVector(n, Lift)))) mask |= 1 << k;
    }
    if (mask) { b.o.userData.hide = mask; b.o.geometry = openBox(mask, b.o.geometry); }
  }
})();

let rampTarget = 1, ready = 1, admirals = 3;
// The helmsman's run (as DogShip in Unity), hold widths and seconds.
const HelmRun = 0.8, HelmAccel = 1.2, HelmBrake = 1.8, HelmReact = 0.25, HelmLegPace = [1, 1, 0.55, 1, 0.55, 1, 0.6];
const CatchTime = 1.6;
const HelmDoorReach = 0.3, HelmDoorTime = 0.25, HelmLookAhead = 0.08;
const helm = { at: -1, speed: 0, wait: 0, door: 0, phase: 0, yaw: Math.PI };
return {
  get textures() { atlasMaterial(); return { hullBands, props: propsAtlas }; },
  ship, KeepStyle, HullStyle, TowerStyle, Bow, Stern, RampLength, Width, WaterY, Deck, box, mat, D, extras, sailor, get ensign() { return ensignPivot; },
  get ready() { return ready; },
  get admirals() { return admirals; },
  get helmDoor() { return helm.door * helm.door * (3 - 2 * helm.door); },
  set admirals(v) { admirals = v; },
  // How many fishing cards are played: the first that many slots have a fisher.
  get fishers() { return fishSlots.filter(F => F.on).length; },
  set fishers(n) { fishSlots.forEach((F, i) => { F.on = i < n; if (!F.on) F.t = -1; }); },
  // The slots glowing, as while a fishing card is dragged.
  get fishGlow() { return fishSlots[0].glow.visible; },
  set fishGlow(v) { for (const F of fishSlots) F.glow.visible = v; },
  // One catch for every fisher: the rod snaps up, a fish comes out of the water on the line and flies into his bucket.
  catch() { for (const F of fishSlots) if (F.on) { F.t = 0; F.from = null; } },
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
    th.chair.position.y = Deck + KeepHeight - ThroneDrop * (1 - rise * up);
    th.chair.visible = rise * up > 0.001;
    for (const d of th.table.doors) d.hinge.rotation.set(0, 0, d.e * roofOpen * up * 110 * D, 'YXZ');
    th.table.hole.visible = roofOpen * up > 0.01;
    th.table.up.position.y = Deck + KeepHeight - ThroneDrop * (1 - rise * up);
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
  // Each fisher: the rod bobbing a little while he waits; a catch (CatchTime seconds) snaps it up and lays it back.
  // An empty slot shows nothing but its glow.
  ship.updateMatrixWorld(true);
  fishSlots.forEach((F, i) => {
    const smooth = u => { u = Math.min(1, Math.max(0, u)); return u * u * (3 - 2 * u); };
    F.pad.material.opacity = 0.7 + 0.25 * Math.sin(t * 5);
    F.kit.visible = F.line.visible = F.on;
    if (!F.on) { F.fish.visible = false; return; }
    if (F.t >= 0 && (F.t += dt / CatchTime) >= 1) F.t = -1;
    const c = F.t < 0 ? 0 : F.t;
    const snap = F.t < 0 ? 0 : smooth(c / 0.15) * (1 - smooth((c - 0.55) / 0.4));
    const pitch = 40 + Math.sin(t * 1.3 + i * 1.7) * 2 + 18 * snap;
    F.rod.rotation.x = -pitch * D;
    F.arms.forEach(a => a.rotation.x = (-65 - (pitch - 40) * 0.6) * D);
    F.kit.updateMatrixWorld(true);
    const tip = ship.worldToLocal(F.tip.getWorldPosition(new THREE.Vector3()));
    // The line swings out ahead of him and halfway up round the rod's tip, never back against the rail; there the
    // fish lets go and flies over the rail into the bucket while the line falls back down to the water.
    const sp = ship.worldToLocal(F.s.getWorldPosition(new THREE.Vector3())), ox = tip.x - sp.x, oz = tip.z - sp.z, on = Math.hypot(ox, oz) || 1;
    const deep = tip.y - WaterY, Reeled = 0.2, Top = 100 * D, Let = 0.3;
    let swing = 0, len = deep;
    if (F.t >= 0 && c < Let) { const u = smooth(c / Let); swing = Top * u; len = deep + (Reeled - deep) * smooth(c / 0.15); }
    else if (F.t >= 0) { const u = smooth((c - Let) / 0.45); swing = Top * (1 - u); len = Reeled + (deep - Reeled) * u; }
    const hook = [tip.x + ox / on * Math.sin(swing) * len, tip.y - Math.cos(swing) * len, tip.z + oz / on * Math.sin(swing) * len];
    setBar(F.line, [tip.x, tip.y, tip.z], hook);
    const shown = F.t >= 0 && c > 0.02 && c < 0.78;
    if (shown && c < Let) { F.fish.position.set(...hook); F.fish.rotation.set(-90 * D, -swing, Math.sin(t * 30) * 0.4, 'YXZ'); F.from = null; }
    else if (shown) {
      if (!F.from) F.from = [...hook];
      const b = ship.worldToLocal(F.bucketSpot.getWorldPosition(new THREE.Vector3())), u = Math.min(1, (c - Let) / (0.7 - Let));
      const to = [b.x, b.y + 0.09 - smooth((c - 0.7) / 0.08) * 0.06, b.z];
      F.fish.position.set(F.from[0] + (to[0] - F.from[0]) * u, F.from[1] + (to[1] - F.from[1]) * u + Math.sin(Math.PI * u) * 0.08, F.from[2] + (to[2] - F.from[2]) * u);
      F.fish.rotation.set(-90 * D + u * 5, 0, 0, 'YXZ');
    }
    F.fish.visible = shown;
  });
  ship.rotation.z = rocking ? Math.sin(t*0.9)*0.012 : 0;
  ship.position.y = rocking ? Math.sin(t*1.3)*0.03 : 0;
  },
};
}
