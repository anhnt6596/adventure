// The dogs' ship, shared by the mockups (ship.html, cat-island.html): a plain script, so it loads from file:// too.
// DogShipModel(THREE, parent, opts) builds it under parent (Unity axes, the caller mirrors z) and answers its handles.
function DogShipModel(THREE, parent, opts = {}) {
// opts.hull: the hull's stepped blocks, 'now' (14 layers, slices 0.04 long) or a sparser one under review: 'A' (14
// layers, slices 0.08 long) or 'B' (7 layers, slices 0.08 long, the 14 colour bands painted on).
const HullStyle = opts.hull === 'now' || opts.hull === 'A' ? opts.hull : 'B';   // B chosen 2026-12-19
// What the Blender model does not have (Unity adds it in code): the dogs, the rigging, the chains, the flag.
const extras = [];
// Hold widths (the hold = the base square, 1.8 tiles). Unity axes: bow toward -z; mirrored on z once at the root.
const Bow = -1.2, Stern = 1.3, Deck = 0.02, Draft = -0.62, WaterY = -0.2, Rail = 0.08;
const RampWidth = 1.12;
const RampLength = 0.12;   // from the bow to the bridge's end, which the plank comes down on
const BowStart = -0.4, SternStart = 0.7;      // where the hull starts narrowing toward each end
const BowHalf = 0.64, SternHalf = 0.5;        // half-beam at the very bow (just wider than the ramp) and stern
const Width = 3.6, AdmiralHeight = 0.95, HelmsmanHeight = 0.68;
// The dais amidships (the keep: the base the cats attack), low so that the troops drawn up before it show over it, and
// the sterncastle's wall, one storey above the rail.
const KeepHeight = 0.16, CastleHeight = 0.28;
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
// floors (the deck and its raised bow corners, the dais, the sterncastle's roof), the hull's sides and the walls of the
// dais and the sterncastle, with what lies flat on those walls (doors, windows). Nothing else on the ship does.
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
// painted here, not built from boxes (Docs/MODELS.md). One atlas for all small props and for the prints on
// the troops' clothes: 256 x 256, an 8 x 8 grid of 32-pixel cells. From the battle camera (fov 20, 30 out) a unit is about 100 pixels on a 1080-line screen, so the
// bucket's side (0.25 units) is some 25 pixels: a 32-pixel cell is a little over one texel a pixel. Smaller
// cells would be blurred at that size. node Tools/Mockup/props_atlas.mjs writes it as Unity's Art/Textures/PropsAtlas.png.
// Each cell by name: [column, row], and how many across and down for a wide face; BlockFigure.AtlasCells has the same.
const AtlasCells = { bucketSide: [0, 0], bucketFront: [1, 0], bucketBack: [2, 0], bucketTop: [3, 0],
                     lidFace: [0, 1], lidEdge: [1, 1], crateSide: [2, 1], crateTop: [3, 1],
                     suitHips: [4, 0, 3, 1], suitPatch: [7, 0], suitChest: [4, 1, 2, 1], basketSide: [6, 1], basketTop: [7, 1],
                     auntFace: [0, 2], auntHair: [1, 2], auntFur: [2, 2], auntLips: [3, 2], auntPale: [4, 2], suitSide: [5, 2, 2, 1],
                     pupFace: [0, 3, 2, 2], pupSide: [2, 3, 2, 2], pupTop: [4, 3], pupBack: [5, 3], pupChest: [6, 3], pupFlank: [7, 3],
                     pupRump: [4, 4], pupFur: [5, 4],
                     munFace: [0, 5, 2, 2], munSide: [2, 5, 2, 2], munChest: [4, 5, 2, 2], munVest: [6, 5], munFur: [7, 5],
                     munSilk: [2, 7], munEar: [3, 7],
                     whalerKnit: [6, 6], whalerWool: [7, 6] };
const AtlasSize = 256, AtlasCell = 32;
const srgbHex = c => '#' + c.map(v => Math.round(255 * Math.min(1, v <= 0.0031308 ? v * 12.92 : 1.055 * Math.pow(v, 1 / 2.4) - 0.055))
  .toString(16).padStart(2, '0')).join('');
function paintPropsAtlas() {
  const cv = document.createElement('canvas'); cv.width = cv.height = AtlasSize;
  const g = cv.getContext('2d', { willReadFrequently: true }), C = AtlasCell;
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
  paintAunt(cell);
  paintPuppy(cell);
  paintMun(cell);
  paintWhaler(cell);
  return cv;
}
// The village puppy's (PuppyDog.cs): black with a cow's white patches, their edges in steps as everything here is blocks. On its
// face a blaze, a patch round one eye, and the amber round both.
function paintPuppy(cell) {
  const C = AtlasCell, Black = [0.05, 0.045, 0.06], White = [0.93, 0.9, 0.83], Amber = [0.6, 0.27, 0.04];
  const coat = (name, w, patches, eyes = []) => cell(name, r => {
    r(Black, 0, 0, w, w);
    for (const p of patches) r(White, ...p);
    for (const p of eyes) r(Amber, ...p);
  });
  coat('pupFace', C * 2, [[28, 0, 8, 34], [24, 24, 16, 16], [16, 36, 32, 28], [12, 44, 40, 20], [36, 16, 20, 24], [40, 12, 12, 32]], [[10, 25, 14, 20], [40, 25, 14, 20]]);
  coat('pupSide', C * 2, [[32, 20, 24, 24], [28, 28, 32, 12], [36, 44, 12, 8]]);
  coat('pupTop', C, [[14, 16, 4, 16], [3, 4, 12, 8], [6, 2, 6, 12]]);
  coat('pupBack', C, [[14, 6, 12, 14], [10, 10, 20, 6]]);
  coat('pupChest', C, [[8, 4, 16, 28], [6, 10, 20, 18]]);
  coat('pupFlank', C, [[8, 8, 14, 14], [12, 4, 12, 14]]);
  coat('pupRump', C, [[2, 14, 12, 12], [6, 10, 12, 10]]);
  coat('pupFur', C, []);
}
// Lord Mun's (MunCat.cs): one eye and a patch, its string aslant under his head cloth; his chest bare in an open vest.
function paintMun(cell) {
  const C = AtlasCell, W = C * 2, Fur = [0.03, 0.025, 0.045], Light = [0.1, 0.085, 0.13], Vest = [0.06, 0.035, 0.12], Edge = [0.2, 0.03, 0.5];
  const Amber = [1, 0.46, 0.009], Ink = [0.005, 0.003, 0.009], Leather = [0.125, 0.042, 0.028], Stitch = [0.37, 0.14, 0.05];
  const Silk = [0.34, 0.018, 0.54];
  // +Z is seen from the other side of the texture. The strap passes up across the band.
  cell('munFace', r => {
    r(Fur, 0, 0, W, W);
    for (let x = 28; x < W; x++) r(Leather, x, Math.round(x < 46 ? x - 17 : 29 + (x - 46) * 0.48) - 3, 1, 6);
    r(Ink, 35, 17, 23, 21); r(Ink, 38, 37, 17, 5);
    r(Leather, 36, 18, 21, 18); r(Leather, 39, 36, 15, 4);
    for (let x = 40; x < 54; x += 5) r(Stitch, x, 36, 3, 1);
    r(Stitch, 37, 22, 1, 9);
    // Amber eye, looking down from under a sloping lid.
    for (let x = 7; x < 29; x++) {
      const y = 20 + Math.floor((x - 7) * 0.37);
      r(Ink, x, y - 5, 1, 44 - y);
      r(Amber, x, y + 1, 1, 36 - y);
      if (x > 9 && x < 26) r([1, 0.76, 0.055], x, 33, 1, 4);
    }
    r(Ink, 18, 23, 5, 13); r([1, 1, 0.84], 17, 26, 3, 3);
  });
  cell('munSide', r => { r(Fur, 0, 0, W, W); for (let x = 0; x < W; x++) r(Leather, x, Math.round(38 - x * 0.45) - 3, 1, 6); });
  cell('munSilk', r => r(Silk, 0, 0, C, C));
  cell('munEar', r => { r(Fur, 0, 0, C, C); r([0.24, 0.055, 0.09], 7, 9, 18, 23); });
  cell('munChest', r => {
    r(Vest, 0, 0, W, W); r(Edge, 13, 0, 38, W); r(Fur, 17, 0, 30, W);
    r(Light, 24, 12, 16, 10); r(Light, 27, 22, 10, 8); r(Light, 30, 30, 4, 6);   // the tuft on it
  });
  cell('munVest', r => r(Vest, 0, 0, C, C));
  cell('munFur', r => r(Fur, 0, 0, C, C));
}
// The whale hunter's (WhaleCat.cs): his jersey, a band of waves knitted into it.
function paintWhaler(cell) {
  const C = AtlasCell, Wool = [0.02, 0.085, 0.27], Cream = [0.9, 0.83, 0.68];
  cell('whalerKnit', r => {
    r(Wool, 0, 0, C, C);
    r(Cream, 0, 8, C, 2); r(Cream, 0, 21, C, 2);
    for (let x = 0; x < C; x += 8) { r(Cream, x, 16, 2, 3); r(Cream, x + 2, 14, 2, 3); r(Cream, x + 4, 12, 2, 3); r(Cream, x + 6, 14, 2, 3); }
  });
  cell('whalerWool', r => r(Wool, 0, 0, C, C));
}
// The market auntie's (HagglerDog.cs): her suit of loud flowered linen, her basket and face. In the cloth a few blooms are big
// enough to be made out from the battle's camera; the rest crowd in between.
function paintAunt(cell) {
  const C = AtlasCell, Ground = [0.2, 0.03, 0.3], Hair = [0.5, 0.49, 0.5], Skin = [0.78, 0.47, 0.2], Pale = [0.95, 0.84, 0.66], Red = [0.85, 0.07, 0.05];
  const Leaf = [0.08, 0.5, 0.16], LeafLight = [0.3, 0.72, 0.15];
  // Petal, the petal's inside, heart.
  const Blooms = { pink: [[1, 0.1, 0.36], [1, 0.42, 0.62], [1, 0.85, 0.15]], orange: [[1, 0.26, 0.03], [1, 0.52, 0.08], [1, 0.9, 0.45]],
                   yellow: [[1, 0.7, 0.05], [1, 0.86, 0.3], [0.85, 0.16, 0.03]], white: [[0.95, 0.9, 0.86], [1, 0.72, 0.8], [1, 0.62, 0.05]],
                   blue: [[0.05, 0.5, 0.78], [0.3, 0.75, 0.9], [1, 0.88, 0.3]] };
  // leaves: x, y, length, turn in degrees. blooms: x, y, radius, turn, colour; the later over the earlier.
  // drawn: how wide the face is against its cells, so that the blooms stay round on it.
  const cloth = (name, w, leaves, blooms, drawn = 1) => cell(name, r => {
    const h = C;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      let col = Ground;
      for (const [cx, cy, long, turn] of leaves) {
        const a = turn * Math.PI / 180, dx = (x + 0.5 - cx) * drawn, dy = y + 0.5 - cy, u = dx * Math.cos(a) + dy * Math.sin(a), v = dy * Math.cos(a) - dx * Math.sin(a);
        const wide = 0.42 * long * (1 - (u / long) ** 2);
        if (Math.abs(u) < long && Math.abs(v) < wide) col = v < 0 ? LeafLight : Leaf;
      }
      for (const [cx, cy, R, turn, colour] of blooms) {
        const dx = (x + 0.5 - cx) * drawn, dy = y + 0.5 - cy, far = Math.hypot(dx, dy) / R;
        const edge = 0.8 + 0.2 * Math.cos(5 * (Math.atan2(dy, dx) - turn * Math.PI / 180));
        if (far < edge) col = Blooms[colour][far < 0.3 ? 2 : far < edge * 0.62 ? 1 : 0];
      }
      r(col, x, y, 1, 1);
    }
  });
  cloth('suitHips', C * 3, [[30, 14, 9, 30], [64, 22, 9, -40], [66, 7, 8, 20], [4, 25, 8, 60], [92, 24, 8, -30], [36, 28, 7, -10]],
    [[34, 5, 6, 20, 'yellow'], [66, 28, 6, 0, 'white'], [33, 24, 7, 50, 'blue'], [2, 4, 7, 10, 'orange'], [94, 5, 6, 0, 'pink'], [88, 29, 6, 30, 'blue'],
     [16, 16, 12, 15, 'pink'], [50, 14, 12, 40, 'orange'], [79, 14, 11, 0, 'yellow'], [4, 30, 6, 30, 'white']], 0.9);
  cloth('suitChest', C * 2, [[31, 8, 8, -30], [33, 25, 8, 35], [60, 26, 8, -50], [4, 26, 7, 40]],
    [[32, 5, 6, 0, 'white'], [5, 5, 7, 20, 'blue'], [60, 5, 7, 40, 'pink'], [32, 27, 6, 10, 'pink'], [61, 28, 6, 0, 'orange'], [3, 28, 6, 0, 'pink'],
     [18, 17, 11, 0, 'yellow'], [47, 17, 12, 30, 'pink']]);
  cloth('suitSide', C * 2, [[31, 14, 8, 60], [6, 26, 8, -20], [58, 7, 8, 30]],
    [[32, 5, 6, 10, 'blue'], [33, 26, 7, 0, 'white'], [61, 27, 6, 0, 'yellow'], [3, 5, 6, 30, 'yellow'], [16, 17, 12, 20, 'orange'], [47, 14, 12, 0, 'pink']]);
  cloth('suitPatch', C, [[6, 25, 9, -50], [26, 8, 8, 40]],
    [[27, 5, 6, 0, 'yellow'], [4, 28, 6, 20, 'blue'], [27, 27, 6, 0, 'white'], [13, 14, 11, 10, 'pink']]);
  cell('basketSide', r => { r(Red, 0, 0, C, C); r([1, 0.72, 0.15], 0, 11, C, 8); });
  cell('basketTop', r => { r(Red, 0, 0, C, C); r([0.3, 0.02, 0.02], 4, 3, C - 8, C - 6); });
  cell('auntFur', r => r(Skin, 0, 0, C, C));
  cell('auntHair', r => r(Hair, 0, 0, C, C));
  cell('auntPale', r => r(Pale, 0, 0, C, C));
  cell('auntFace', r => { r(Skin, 0, 0, C, C); r(Hair, 0, 0, C, 6); });
  cell('auntLips', r => { r(Pale, 0, 0, C, C); r([0.8, 0.05, 0.12], 4, 1, 24, 19); });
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
      const [cx, cy, across = 1, down = 1] = AtlasCells[name], one = AtlasCell / AtlasSize, u0 = cx * one, v1 = 1 - cy * one, w = across * one, h = down * one;
      for (let i = 4 * j; i < 4 * j + 4; i++) uv.setXY(i, u0 + inset + uv.getX(i) * (w - 2 * inset), v1 - h + inset + uv.getY(i) * (h - 2 * inset));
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
// The fisher, as Dog.Fisher in Unity: a dog with the island villagers' big head, on a little crate, a straw hat, a blue vest,
// holding his rod out ahead of him. Built in body heights; at is his crate's foot, yaw his facing. Returns the
// figure, its arms (pivots at the shoulders) and the rod (pivot at his paws, pitched up) with its tip.
function fisherDog(parent, at, height, yaw) {
  const s = pivot(parent, at, [0, yaw, 0]); extras.push(s); const g = pivot(s); g.scale.setScalar(height / Width);
  const Straw = [1, 0.503, 0.032], Crown = [0.815, 0.402, 0.042], Band = [0.905, 0.089, 0.034], Vest = [0.019, 0.202, 0.823], Pants = [0.014, 0.05, 0.175], Boot = [0.098, 0.028, 0.022], Bamboo = [0.604, 0.342, 0.072];
  const Fur = [1, 0.474, 0.08], Brown = [0.314, 0.08, 0.026], Pale = [1, 0.847, 0.527];
  const seat = 0.2;
  // His seat: one crate, its plank lines and dark rim painted on (the props' atlas), no bottom.
  const Crate = { px: 'crateSide', nx: 'crateSide', py: 'crateTop', pz: 'crateSide', nz: 'crateSide' };
  atlasPart(g, [0, seat / 2, -0.03], [0.3, seat, 0.26], Crate);
  for (const x of [-1, 1]) {
    part(g, [x * 0.1, seat + 0.06, 0.08], [0.12, 0.12, 0.3], Pants);
    part(g, [x * 0.1, (seat + 0.06) / 2, 0.21], [0.11, seat + 0.06, 0.11], Pants);
    part(g, [x * 0.1, 0.03, 0.24], [0.13, 0.06, 0.17], Boot);
  }
  part(g, [0, seat + 0.2, -0.04], [0.34, 0.3, 0.24], Fur);
  part(g, [0, seat + 0.19, -0.04], [0.36, 0.26, 0.26], Vest);
  const h = pivot(g, [0, seat + 0.35, 0]);
  part(h, [0, 0.223, 0], [0.535, 0.446, 0.398], Fur);
  for (const x of [-1, 1]) {
    part(h, [x * 0.274, 0.262, 0], [0.144, 0.316, 0.336], Brown);
    part(h, [x * 0.123, 0.25, 0.206], [0.058, 0.075, 0.041], Boot);
  }
  part(h, [0, 0.127, 0.219], [0.302, 0.158, 0.158], Pale);
  part(h, [0, 0.196, 0.309], [0.103, 0.075, 0.048], Boot);
  part(h, [0, 0.466, 0], [0.84, 0.05, 0.76], Straw);
  part(h, [0, 0.55, 0], [0.5, 0.13, 0.44], Crown);
  part(h, [0, 0.505, 0], [0.52, 0.04, 0.46], Band);
  const arms = [-1, 1].map(x => {
    const arm = pivot(g, [x * 0.22, seat + 0.3, -0.02], [-65, -x * 35, 0]);
    // The paw a little narrower than the sleeve it goes up into, as Unity's frame has it: no side in the sleeve's plane.
    part(arm, [0, -0.12, 0], [0.11, 0.24, 0.13], Fur); part(arm, [0, -0.26, 0], [0.1, 0.08, 0.11], Pale);
    return arm;
  });
  const rod = pivot(g, [0, seat + 0.18, 0.17], [-40, 0, 0]), Long = 2.4;
  part(rod, [0, 0, Long / 2 - 0.25], [0.035, 0.035, Long], Bamboo);
  part(rod, [0, 0, -0.2], [0.05, 0.05, 0.14], WoodDark);
  part(rod, [0.05, -0.02, 0.05], [0.06, 0.06, 0.04], Iron);
  const tip = pivot(rod, [0, 0, Long - 0.25]);
  return { s, arms, rod, tip };
}

// ---------- the ship's painted sheets ----------
// One picture for the hull's colour bands and the flat floors with a pattern on them:
// the bands down its left edge, eight pixels each; beside them the bow corners' planks, the dais's top, its steps'
// treads and risers, and its portholes. [x, y, width, height] in pixels.
const Bands = 14, HullTop = Deck - 0.014, hullBand = (HullTop - Draft) / Bands;
const bandColor = i => { const y = HullTop - (i + 0.5) * hullBand;
  return i === 0 ? GoldDark : i === 1 ? SideDark : y > WaterY + 0.03 ? (i % 2 ? Wood : WoodMid) : y > WaterY - 0.03 ? Cream : (i % 2 ? Copper : CopperDark); };
const SheetW = 128, SheetH = Bands * 8;
const SheetCells = { bands: [0, 0, 8, SheetH], planks: [8, 0, 24, SheetH], dais: [32, 0, 64, 48], tread: [32, 48, 64, 16], riser: [32, 64, 64, 8],
                     porthole: [32, 72, 16, 16], stepSide: [48, 72, 16, 16] };
let sheetMat = null;
if (typeof document !== 'undefined') {
  const cv = document.createElement('canvas'); cv.width = SheetW; cv.height = SheetH; hullBands = cv;
  const g = cv.getContext('2d', { willReadFrequently: true });
  const cell = (name, fn) => { const [x0, y0, w, h] = SheetCells[name];
    fn((col, x, y, a, b) => { g.fillStyle = srgbHex(col); g.fillRect(x0 + x, y0 + y, a, b); }, w, h); };
  cell('bands', (f, w) => { for (let i = 0; i < Bands; i++) f(bandColor(i), 0, i * 8, w, 8); });
  cell('planks', (f, w) => { for (let i = 0; i < 8; i++) { f(i % 2 ? Plank : PlankLight, 0, i * 14, w, 14); if (i) f(WoodDark, 0, i * 14, w, 1); } });
  // The carpet, in a gold floor, runs on over the front edge and down the middle of the steps.
  const Run = 13;   // half the runner's width in pixels, of the 64 across
  cell('dais', (f, w, h) => { f(Gold, 0, 0, w, h); f(GoldDark, 7, 5, w - 14, h - 10); f(Red, 8, 6, w - 16, h - 12);
    f(GoldDark, w / 2 - Run - 1, h - 6, 2 * Run + 2, 6); f(Red, w / 2 - Run, h - 7, 2 * Run, 7); });
  const runner = (f, w, h, wood, red) => { f(wood, 0, 0, w, h); f(Gold, w / 2 - Run - 3, 0, 2 * Run + 6, h); f(red, w / 2 - Run - 1, 0, 2 * Run + 2, h); };
  cell('tread', (f, w, h) => { runner(f, w, h, PlankLight, Red); f(Plank, 0, h - 2, w / 2 - Run - 3, 2); f(Plank, w / 2 + Run + 3, h - 2, w / 2 - Run - 3, 2); });
  cell('riser', (f, w, h) => runner(f, w, h, WoodMid, Red.map(v => v * 0.8)));
  cell('stepSide', (f, w, h) => f(WoodMid, 0, 0, w, h));
  cell('porthole', (f, w, h) => { f(SideDark, 0, 0, w, h); f(Gold, 3, 1, 10, 14); f(Gold, 1, 3, 14, 10); f(GoldDark, 4, 3, 8, 10); f(GoldDark, 3, 4, 10, 8); f(Glass, 5, 4, 6, 8); f(Glass, 4, 5, 8, 6); });
  const tex = new THREE.CanvasTexture(cv);
  tex.colorSpace = THREE.SRGBColorSpace; tex.magFilter = tex.minFilter = THREE.NearestFilter; tex.generateMipmaps = false;
  sheetMat = new THREE.MeshLambertMaterial({ map: tex, side: THREE.DoubleSide });
}
// A flat convex sheet through pts (its outline, in parent's space) seen from the side n points to, showing a cell of
// the picture: uv, each corner's place in it, across and up, 0 to 1.
function sheet(parent, pts, uv, name, n, shadowed = true) {
  const [cx, cy, cw, ch] = SheetCells[name], V = a => new THREE.Vector3(...a);
  if (V(pts[1]).sub(V(pts[0])).cross(V(pts[2]).sub(V(pts[0]))).dot(V(n)) < 0) { pts = [...pts].reverse(); uv = [...uv].reverse(); }
  const uvs = uv.map(([u, v]) => [(cx + 0.5 + u * (cw - 1)) / SheetW, 1 - (cy + 0.5 + (1 - v) * (ch - 1)) / SheetH]), geo = new THREE.BufferGeometry(), idx = [];
  for (let i = 1; i < pts.length - 1; i++) idx.push(0, i, i + 1);
  geo.setAttribute('position', new THREE.Float32BufferAttribute(pts.flat(), 3));
  geo.setAttribute('normal', new THREE.Float32BufferAttribute(pts.flatMap(() => n), 3));
  geo.setAttribute('uv', new THREE.Float32BufferAttribute(uvs.flat(), 2));
  geo.setIndex(idx);
  const m = new THREE.Mesh(geo, sheetMat || mat(Plank));
  m.castShadow = m.receiveShadow = true; m.userData.col = [1, 1, 1]; m.userData.sheet = { pts, uvs, n };
  parent.add(m);
  return m;
}
const Corners = [[0, 0], [1, 0], [1, 1], [0, 1]];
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
// The admirals' chairs: each one's hatch in the dais's floor (x by z), the hatches' centres (the first admiral's at
// the back in the middle, the two more a player can have in front of it either side), and how far down a chair is
// stowed.
// A chair is built at the size of ChairHatch and shrunk to ThroneSize, the admiral in it with it.
const ThroneSize = 0.75, ChairHatch = [0.38, 0.3];
const Thrones = [[0, 0.215], [-0.25, -0.06], [0.25, -0.06]], ThroneDrop = 0.5;   // the back one's rim at the red carpet's edge
// Each admiral's little table beside his chair, on a lift of its own (the hatch square, its centre): the middle
// one's on his left, the front ones' at their front outer corners. Bare: each admiral brings his own things
// (Docs/art/ADMIRALS.md).
// Built at TableLift's size and shrunk to TableSize.
const TableSize = 0.7, TableLift = 0.12, TableHatch = TableLift * TableSize, Tables = [[0.23, 0.215], [-0.34, -0.26], [0.34, -0.26]];   // all as far from their chairs
const thrones = [];
// The dais is shallow: its chairs (and admirals) a little smaller, SeatSize, so the three hatches fit apart, each table
// as far from its chair as before, scaled.
const SeatSize = 0.65, SeatHatch = ChairHatch.map(v => v * SeatSize);
// The comparison and cast previews use movable mounts starting at the legacy positions.
// Bake the approved forward formation directly into the game ship, including hatch rims.
const forwardSeats = !opts.seatMounts;
const ThronesAt = forwardSeats ? [[0,-.005],[-.27,.29],[.27,.29]]
  : [[0, 0.305], [-0.25, 0.058], [0.25, 0.058]];
const TablesAt = ThronesAt.map((c, i) => [0, 1].map(a => c[a] + (Tables[i][a] - Thrones[i][a]) * SeatSize / ThroneSize
      - (forwardSeats && i && a===1 ? .02 : 0)));

(function hull() {
  const band = bandColor, Layers = HullStyle === 'B' ? 7 : Bands, dz = HullStyle === 'now' ? 0.04 : 0.08, h = (HullTop - Draft) / Layers;
  // B: each layer two bands tall, the bands painted on a strip (one texel a band) that its sides map down.
  let bandMat = null; const bandGeo = [], bandV = [];
  if (Layers < Bands && sheetMat) {
    bandMat = sheetMat;
    const per = Bands / Layers, inset = 0.5 / SheetH;
    for (let j = 0; j < Layers; j++) {
      const g2 = box.clone(), p = g2.attributes.position, uv = g2.attributes.uv;
      const vTop = 1 - j * per / Bands - inset, vBot = 1 - (j + 1) * per / Bands + inset;
      for (let k = 0; k < p.count; k++) uv.setXY(k, 4 / SheetW, vBot + (p.getY(k) + 0.5) * (vTop - vBot));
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
  // The step cut in the bow for the plank: the slices of the hull it cuts are built round it, either side and under it.
  const Step = { x: RampWidth / 2 + 0.03, y0: Deck - 0.052, z1: Bow + 0.035 };
  for (let i = 0; i < Layers; i++) {
    const d = (i + 0.5) / Layers, y = HullTop - (i + 0.5) * h;
    const col = bandMat ? band(i * Bands / Layers) : band(i);
    for (let z0 = bowAt(d), len; z0 < sternAt(d) - 1e-4; z0 += len) {
      len = sliceLength(z0, d);
      const z = Math.min(z0 + len/2, sternAt(d) - len/2), W = widest(z, len) * sideAt(d), sy = h + 0.002, sz = len + 0.002;
      if (z - sz / 2 < Step.z1 && y + sy / 2 > Step.y0 && W > Step.x) {
        for (const e of [-1, 1]) {
          const m = takes(part(ship, [e * (Step.x + W) / 2, y, z], [W - Step.x, sy, sz], col));
          if (bandMat) { m.material = bandMat; m.geometry = bandGeo[i]; m.userData.bands = bandV[i]; }
        }
        // Under it a hair narrower than the gap, so its ends meet the sides' faces edge to edge, not in them.
        const yb = y - sy / 2;
        if (Step.y0 > yb) takes(part(ship, [0, (yb + Step.y0) / 2, z], [2 * Step.x - 0.002, Step.y0 - yb, sz], col));
        continue;
      }
      const m = takes(part(ship, [0, y, z], [2 * W, sy, sz], col));
      if (bandMat) { m.material = bandMat; m.geometry = bandGeo[i]; m.userData.bands = bandV[i]; }
    }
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
    takes(part(ship, [0, Deck - 0.0075, z], [2 * hb - 0.06, 0.02, 0.042], Plank.map(v => v * 0.72)));
  }
  const Cell = 0.2, Back = -1.121;   // a board to a square of the battle's board
  const wob = (a, b) => { const v = Math.sin(a * 127.1 + b * 311.7) * 43758.5453; return v - Math.floor(v) - 0.5; };
  const sh = (c, k) => c.map(v => v * k);
  // One floor of big boards all over the deck, a board to a square, each its own shade.
  const seam = sh(Plank, 0.72), Rows = 11;
  for (let r = 0; r < Rows; r++) {
    const za = Back + r * Cell, zb = za + Cell, half = Math.min(halfBeam(za), halfBeam(zb), halfBeam((za + zb) / 2)) - 0.035;
    for (let c = -5; c <= 5; c++) {
      const x0 = Math.max(-half, (c - 0.5) * Cell), x1 = Math.min(half, (c + 0.5) * Cell);
      if (x1 - x0 < 0.02) continue;
      const w0 = r ? wob(r * 7, c) * 0.008 : 0, w1 = wob(r * 7 + 7, c) * 0.008, tone = 0.985 + wob(r * 3 + 1, c * 5 + 2) * 0.07;
      takes(part(ship, [(x0 + x1) / 2, Deck, (za + w0 + zb + w1) / 2], [x1 - x0 - 0.006, 0.014, Cell + w1 - w0 - 0.005], sh(Plank, tone)));
    }
  }
  // A low darker sill along the bow's edge over the bow, running on past the two dog-head posts.
  // Its outer edge at the bow's, a hair past the deck planks' fronts (-1.201) rather than in their plane.
  // A sturdier board where feet land most: it caps the deck's front edge too, down to the planks' underside (a hair
  // below it, -0.0165, so their bottoms sit inside it).
  // Flush with the deck (top at Deck + 0.004, the planks' top): the planks under it are left out. To the dog-head
  // posts' outer faces (0.64), a hair past them; back to the first full plank's front face (-1.121).
  takes(part(ship, [0, (Deck + 0.004 + Deck - 0.0265) / 2, (-1.168 - 1.121) / 2], [2 * SillHalf, 0.0305, 1.168 - 1.121], Wood));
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
  // The bow's front rail, let into the sill and turning about the middle of its own thickness, in the middle of the
  // step cut for it: up or down its heel fills the step. Up it closes the bow, down it is the way onto the bridge.
  const T = 0.025, H = T / 2, Far = 0.135, W = RampWidth - 0.03;       // thickness, half of it, axis to far end, width
  const gate = rampPivot = pivot(ship, [0, Deck + 0.004 - H, Bow + 0.018]); gate.name = 'Ramp';
  takes(part(gate, [0, 0.0005, (H - Far + 0.004) / 2], [W, 0.01, Far - 0.004 + H], Plank));
  const Board = (Far - 0.014 + H - 0.001) / 2;
  for (const i of [0, 1]) takes(part(gate, [0, H - 0.0035, H - 0.001 - (i + 0.5) * Board], [W - 0.004, 0.007, Board - (i ? 0 : 0.004)], [Plank, PlankLight][i]));
  // Its outer face, seen while it is up: the bulwark's own colour, a shield in the middle.
  part(gate, [0, -H + 0.004, (H - 0.001 - Far + 0.014) / 2], [W - 0.004, 0.008, Far - 0.014 + H - 0.001], SideDark);
  part(gate, [0, -H - 0.003, -0.055], [0.054, 0.012, 0.054], Gold, [0, 45, 0]);
  part(gate, [0, -H - 0.009, -0.055], [0.04, 0.012, 0.04], Side, [0, 45, 0]);
  part(gate, [0, -H - 0.015, -0.055], [0.017, 0.012, 0.017], Cream, [0, 45, 0]);
  // The gold cap along its top, the rail's own; down, the lip that rests on the bridge.
  part(gate, [0, -0.0005, -Far + 0.007], [W + 0.006, 0.028, 0.014], Gold);
  // The step it stands in: its floor, and the sill whole again on either side, under the posts.
  part(ship, [0, Deck - 0.03875, Bow + 0.0155], [1.288, 0.0325, 0.035], Wood);
  for (const s of [-1, 1]) part(ship, [s * 0.5975, Deck - 0.01, Bow + 0.0155], [0.093, 0.028, 0.035], Wood);
  // Two strap hinges: three knuckles in a row on the axis, two of the ship's and one of the rail's between them, all but
  // flush with the rail up or down; a leaf on the sill, a strap on the rail.
  const Hinge = [0.13, 0.045, 0.024], Nail = [0.2, 0.075, 0.036];
  for (const x of [-0.47, 0.47]) {
    part(ship, [x, Deck + 0.0025, Bow + 0.0541], [0.078, 0.006, 0.0408], Hinge);
    for (const e of [-1, 1]) part(ship, [x + e * 0.0285, Deck + 0.004 - H, Bow + 0.018], [0.019, 0.0285, 0.0285], Hinge);
    part(gate, [x, 0, 0], [0.034, 0.0285, 0.0285], Nail);
    part(gate, [x, H, -0.0435], [0.036, 0.0065, 0.057], Hinge);
    part(gate, [x, H - 0.0002, -0.072], [0.036, 0.0065, 0.036], Hinge, [0, 45, 0]);
    part(gate, [x, H + 0.0035, -0.072], [0.013, 0.004, 0.013], Nail);
  }
  // Gold dog heads on the bow posts either side of the ramp, looking ahead.
  for (const s of [-1, 1]) {
    const post = pivot(ship, [s * (RampWidth / 2 + 0.045), Deck, Bow + 0.03]);
    part(post, [0, 0.09, 0], [0.07, 0.18, 0.07], WoodDark);
    const head = pivot(post, [0, 0.21, -0.005]);   // the ears hang clear over the plank's cap
    part(head, [0, 0, 0], [0.1, 0.08, 0.09], Gold); part(head, [0, -0.01, -0.06], [0.06, 0.045, 0.05], Gold);
    for (const e of [-1, 1]) part(head, [e * 0.055, -0.01, 0.01], [0.02, 0.08, 0.05], GoldDark);
    part(head, [0, 0, -0.088], [0.025, 0.02, 0.01], WoodDark);
  }
})();

// The dais amidships, the keep's place: where the admirals' chairs rise for battle, behind the troops drawn up on the
// fore deck. Low, a gilded rail round three sides, its front open: broad steps with a red runner go down to the deck.
(function keep() {
  const H = 0.45, zb = -0.2, h = KeepHeight, top = Deck + h, cz = (zb + H) / 2, d = H - zb;
  // The base the cats attack: a part of its own (Keep), the only one that flashes when hit.
  const k = pivot(ship, [0, 0, 0]); k.name = 'Keep';
  takes(part(k, [0, Deck + 0.014, cz], [0.97, 0.032, d + 0.07], WoodDark));   // its foot sunk a hair in the deck
  takes(part(k, [0, Deck + h / 2, cz], [0.9, h, d], SideDark));
  part(k, [0, Deck + h * 0.42 - 0.02, cz], [0.915, 0.012, d + 0.015], Gold);
  // Portholes, painted.
  const R = 0.04, py = Deck + h * 0.58, hole = (a, b, n) => sheet(k, [[...a, -1], [...b, -1], [...b, 1], [...a, 1]].map(([x, z, e]) => [x, py + e * R, z]), Corners, 'porthole', n);
  for (const e of [-1, 1]) {
    for (const z of [-0.06, 0.125, 0.31]) hole([e * (H + 0.004), z - R], [e * (H + 0.004), z + R], [e, 0, 0]);
    hole([e * 0.22 - R, H + 0.004], [e * 0.22 + R, H + 0.004], [0, 0, 1]);
  }
  // Its floor: a blue edge under a gold one, the carpet painted on top.
  part(k, [0, top - 0.03, cz], [0.94, 0.02, d + 0.04], WoodDark);
  takes(part(k, [0, top, cz], [0.96, 0.04, d + 0.06], Side));
  const fx = 0.49, z0 = zb - 0.04, z1 = H + 0.04, fy = top + 0.034;
  takes(part(k, [0, top + 0.026, cz], [2 * fx, 0.014, d + 0.08], Gold));
  sheet(k, [[-fx, fy, z0], [fx, fy, z0], [fx, fy, z1], [-fx, fy, z1]], Corners, 'dais', [0, 1, 0]);
  // The rail: posts and a gold bar round the sides and the back; the corners' posts a little over it, all of a height.
  const X = H - 0.01, A = zb + 0.01, B = H - 0.01;
  const run = (x0, za, x1, zc) => {
    const n = Math.round(Math.hypot(x1 - x0, zc - za) / 0.1);
    for (let i = 1; i < n; i++) part(k, [x0 + (x1 - x0) * i / n, top + 0.062, za + (zc - za) * i / n], [0.017, 0.06, 0.017], SideDark);
    part(k, [(x0 + x1) / 2, top + 0.1, (za + zc) / 2], [Math.abs(x1 - x0) + 0.016, 0.016, Math.abs(zc - za) + 0.016], Gold);
  };
  run(-X, B, X, B);
  for (const e of [-1, 1]) {
    run(e * X, A, e * X, B);
    for (const z of [zb + 0.005, H - 0.005]) {
      part(k, [e * (H - 0.005), Deck + (h + 0.1) / 2, z], [0.05, h + 0.1, 0.05], WoodDark);
      part(k, [e * (H - 0.005), top + 0.108, z], [0.075, 0.018, 0.075], Gold);
    }
  }
  // The chair comes up for battle only: a hatch in the floor, its doors hinged at the sides, and the chair on a lift
  // under it with the admiral already in it. The chair: a red seat on gold legs, a tall gold back, arms either side.
  // A hatch w by d in the floor at (x, z), its doors hinged at the sides, and the lift under it.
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
  // The steps down its front to the fore deck. A part of their own: they go down with it when it falls, and do not flash.
  const stairs = pivot(ship, [0, 0, 0]); stairs.name = 'KeepStairs';
  const Steps = 3, W = 0.37, back = zb - 0.035, depth = (0.5 + back) / Steps;
  for (let i = 0; i < Steps; i++) {
    const y = Deck + (h + 0.034) * (Steps - i) / (Steps + 1), y0 = Deck + (i < Steps - 1 ? (h + 0.034) * (Steps - i - 1) / (Steps + 1) : 0), za = back - i * depth, zc = za - depth;
    sheet(stairs, [[-W, y, zc], [W, y, zc], [W, y, za], [-W, y, za]], Corners, 'tread', [0, 1, 0]);
    sheet(stairs, [[-W, y0, zc], [W, y0, zc], [W, y, zc], [-W, y, zc]], Corners, 'riser', [0, 0, -1]);
    for (const e of [-1, 1]) sheet(stairs, [[e * W, Deck, zc], [e * W, Deck, za], [e * W, y, za], [e * W, y, zc]], Corners, 'stepSide', [e, 0, 0]);
  }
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

// A look-out in each bow corner, the navigator's on the port side: the deck raised a little there, one painted sheet
// running in under the bulwark. On the deck side a small rail level with the bulwark's cap, so that the two make one
// line; open at the back, where one steps up. Their tops (Guard0-1) are the slots ranged defenders are put on.
const PerchRise = 0.045;
{
  const F = Deck + PerchRise, x0 = 0.605, z0 = Bow + 0.02, z1 = -0.8, zf = Bow + 0.065, Cap = Deck + Rail + 0.008;
  const edge = [[x0, z0], ...[-1.16, -1.1, -1.02, -0.92, z1].map(z => [halfBeam(z) - 0.02, z]), [x0, z1]];
  for (const s of [-1, 1]) {
    sheet(ship, edge.map(([x, z]) => [s * x, F, z]), edge.map(([x, z]) => [(x - x0) / 0.4, (z - z1) / (z0 - z1)]), 'planks', [0, 1, 0]);
    const xe = halfBeam(z1) - 0.04, x = s * (x0 + 0.008), h = PerchRise - 0.006;
    takes(part(ship, [x, Deck + h / 2, (zf + z1) / 2], [0.016, h, z1 - zf], SideDark));
    takes(part(ship, [s * (x0 + xe) / 2, Deck + h / 2, z1 - 0.008], [xe - x0, h, 0.016], SideDark));
    part(ship, [s * (x0 + xe) / 2, F, z1 - 0.004], [xe - x0, 0.01, 0.02], Gold);
    part(ship, [x, Cap, (zf + z1) / 2], [0.026, 0.016, z1 - zf], Gold);
    for (let i = 1; i < 4; i++) part(ship, [x, (F + Deck + Rail) / 2, z1 - 0.012 - i * 0.1], [0.018, Rail - PerchRise, 0.018], SideDark);
    part(ship, [x, Deck + (Rail + 0.018) / 2, z1 - 0.006], [0.036, Rail + 0.018, 0.036], Gold);
    pivot(ship, [s * 0.74, F, -0.95]).name = 'Guard' + (s < 0 ? 0 : 1);
  }
}

// The sterncastle: one storey, its roof above the dais so the helmsman sees over the whole ship, its front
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
      if (!m.isMesh || m.name || m.userData.picture || m.userData.sheet || m.rotation.x || m.rotation.y || m.rotation.z) continue;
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
    if (!o.isMesh || o.userData.picture || o.userData.atlas || o.userData.sheet) return;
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
                  level: kit ? kit[1] : still || /^(Throne\d|Table\d|Mast\d|HelmDoor|.*Hole)$/.test(name),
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
  ship, anchors, HullStyle, Bow, Stern, RampLength, Width, WaterY, Deck, box, mat, D, extras, sailor, get ensign() { return ensignPivot; },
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
  // hatches close, and the plank comes down from the bow.
  ready += Math.sign(rampTarget - ready) * Math.min(Math.abs(rampTarget - ready), dt / 2.3);
  const span = (a, b) => { const u = Math.min(1, Math.max(0, (ready - a) / (b - a))); return u * u * (3 - 2 * u); };
  const drop = u => {
    u = Math.min(1, Math.max(0, u));
    const hop = (a, b, h) => u <= a || u >= b ? 0 : h * 4 * (u - a) * (b - u) / (b - a) ** 2;
    return u < 0.6 ? (u / 0.6) ** 2 : 1 - hop(0.6, 0.84, 0.07) - hop(0.84, 1, 0.015);
  };
  // The ramp starts as the masts go down and is out a moment before they are.
  let f = span(0, 0.23), gather = span(0.23, 0.3), fold = span(0.29, 0.4), sink = span(0.46, 0.89), k = span(0.43, 0.83);
  let hatch = span(0.37, 0.46) * (1 - span(0.89, 1));
  if (rampTarget < 0.5) {
    // Back to sea: hatches open, then the plank comes up while the masts rise, all at once; then the sails go up.
    hatch = span(1, 0.9) * span(0.37, 0.45);
    sink = span(0.45, 0.9); k = span(0.5, 0.9);
    fold = span(0.3, 0.4); gather = span(0.23, 0.3); f = span(0, 0.23);
  }
  // Let go, the plank falls faster and faster and hops twice; back up it is drawn, evenly.
  rampPivot.rotation.x = (1 - (rampTarget < 0.5 ? k : drop((ready - 0.43) / 0.4))) * Math.PI / 2;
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
    const y = an.top - k * (an.top - (an.bed ?? WaterY - 0.45));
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
