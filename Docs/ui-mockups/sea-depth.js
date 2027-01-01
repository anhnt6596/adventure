// The sea drawn from its depth picture alone: the water, the floor under it and the sun's rays. No mesh is built for either:
// both are one flat square that goes along with the camera (follow()), the same for every island. For the floor, each pixel of it follows its line of sight down through the depths to where it meets the floor,
// draws the sand and reef there, and writes that place's own depth, so posts, rocks and hulls stand in it.
// Places are in the island's own frame (z mirrored in the world).
function DepthSea(THREE, o) {
  // o: waterY, depth (picture, r = depth / 6), area (x0, z0, size, size), open (depth outside it),
  //    water [shallow, mid, deep], sand (linear rgb), time, light, glint, deepTint, foam, under, rays (uniforms the page drives), sun (direction, kept live)
  // For a sea that runs past a ship standing still (opening.html): run (uniform, how far the sea has gone by toward +z), land (uniform, 1 when the
  //    depths count, 0 for open sea all over), turn and shift (uniforms: the spot in the depths of a place on the running sea = turn (cos, sin) of it + shift; with blocks by quarter turns and whole squares, so that the sea and the land keep one grid),
  //    foam2 { uniforms, glsl }: more foam, float moreFoam(vec2 at, vec2 onSea, float lace). beams: where the sun's rays fall; falls, fallsFrom: how fast the floor sinks away, from how far off the depths' middle;
  //    rock: how far bare rock shows on the floor's steep faces, dark in its cracks and light along its edges, 0 none;
  //    blocks: the floor in squares this wide, each at one height, as the land is; 0 none. rise: the squares' heights are whole steps of this; left out: steps of 0.8. unit: the scene's units to one of the numbers here (all
  //    of them, waterY and area too), 1. earth: the colour of the island's own cliffs, for their sides. sides: the land's own walls stop at the water, and the floor draws them from there down (its edges must lie on the squares'). landAt(x, z): whether land stands there, for them; left out: where the depth is under .35. Their picture reaches only some
  //    way out from the land, and before its edge the floor is lost in the deep: beyond it none is drawn (not where the sea runs);
  //    murk: how fast the floor is lost in the water on the way down, 1 as round the cats' islands, less is clearer;
  //    plain: as in low graphics, plain blue water that nothing is seen through, and no floor;
  //    mounds: uniform, a list of (x, z, how wide): with blocks, the floor climbs in steps to just under the surface there, the foot of a rock that stands in the sea;
  //    relief: how much the open sea's floor rises and falls, units, 0 flat
  const mix = (a, b, k) => ({ value: new THREE.Color(a).lerp(new THREE.Color(b), k) });
  const unit = (o.unit ?? 1).toFixed(4), [shallow, mid, deep] = o.water, relief = o.relief || 0, murk = (o.murk ?? 1).toFixed(2), rock = o.rock || 0, blocks = o.blocks || 0, ends = blocks && !o.land, lowest = o.open + relief * 0.62;
  const rand = (() => {
    const n = 256, d = new Uint8Array(n * n * 4); let s = 7;
    for (let i = 0; i < d.length; i++) { s = (Math.imul(s, 1664525) + 1013904223) >>> 0; d[i] = s >>> 24; }
    const t = new THREE.DataTexture(d, n, n, THREE.RGBAFormat);
    t.wrapS = t.wrapT = THREE.RepeatWrapping; t.minFilter = t.magFilter = THREE.LinearFilter; t.needsUpdate = true;
    return t;
  })();
  // The lie of the open floor, worked out once: a texel a square, 256 by 256 and round again. r: bank or hollow (relief), g: how rough (mounds).
  const lies = blocks && (relief || o.mounds) ? (() => {
    const n = 256, d = new Float32Array(n * n * 2), px = rand.image.data;
    const rnd = (x, y, ch) => {   // as rnd() in the shader
      const i = Math.floor(x), j = Math.floor(y), u = x - i, v = y - j, a = u * u * (3 - 2 * u), b = v * v * (3 - 2 * v), at = (p, q) => px[((q & 255) * 256 + (p & 255)) * 4 + ch] / 255;
      return (at(i, j) * (1 - a) + at(i + 1, j) * a) * (1 - b) + (at(i, j + 1) * (1 - a) + at(i + 1, j + 1) * a) * b;
    };
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
      const x = ((i < n / 2 ? i : i - n) + .5) * blocks, y = ((j < n / 2 ? j : j - n) + .5) * blocks;
      const k = Math.min(1, Math.max(0, (rnd(x * .075 + 5.3, y * .075 + 5.3, 0) * .7 + rnd(x * .19 + 2.1, y * .19 + 2.1, 1) * .3 - .14) / .5));
      d.set([.22 + .78 * k * k * (3 - 2 * k), rnd(x * .45 + 7, y * .45 + 7, 0)], (j * n + i) * 2);
    }
    const t = new THREE.DataTexture(d, n, n, THREE.RGFormat, THREE.FloatType); t.needsUpdate = true;
    return t;
  })() : null;
  // How far out from the nearest land each spot of the picture lies, in units, up to Reach: beside the depth, in g. Land is where the
  // depth is 0, and o.inset texels round that: so far do the depths go in under the land's edge.
  let area = o.area, fades = 0;   // fades: over how wide a band before its picture's edge the floor is lost
  const Reach = 16, depths = blocks ? squares() : (() => {
    const { data, width: n } = o.depth.image, step = o.area.z / n, far = new Float32Array(n * n), both = new Uint8Array(n * n * 4), k = Math.SQRT2;
    far.fill(1e6);
    const inset = o.inset || 0;
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) if (!data[j * n + i])
      for (let v = Math.max(0, j - inset); v <= Math.min(n - 1, j + inset); v++) far.fill(0, v * n + Math.max(0, i - inset), v * n + Math.min(n, i + inset + 1));
    const near = (i, j, di, dj, by) => { const x = i + di, y = j + dj; if (x >= 0 && y >= 0 && x < n && y < n) far[j * n + i] = Math.min(far[j * n + i], far[y * n + x] + by); };
    for (let j = 0; j < n; j++) { for (let i = 0; i < n; i++) { near(i, j, -1, 0, 1); near(i, j, 0, -1, 1); near(i, j, -1, -1, k); near(i, j, 1, -1, k); } }
    for (let j = n - 1; j >= 0; j--) for (let i = n - 1; i >= 0; i--) { near(i, j, 1, 0, 1); near(i, j, 0, 1, 1); near(i, j, 1, 1, k); near(i, j, -1, 1, k); }
    for (let i = 0; i < n * n; i++) { both[i * 4] = data[i]; both[i * 4 + 1] = Math.min(255, Math.max(0, far[i] - 0.5) * step / Reach * 255); }
    // b: how steep the floor is there, 255 for 2.5 to 1; a: how much deeper it lies than what is round about, 128 for level, 1 unit for 100.
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
      const at = (u, v) => data[Math.min(n - 1, Math.max(0, j + v)) * n + Math.min(n - 1, Math.max(0, i + u))] * 6 / 255, k = (j * n + i) * 4;
      both[k + 2] = Math.min(255, Math.hypot(at(1, 0) - at(-1, 0), at(0, 1) - at(0, -1)) / (2 * step) / 2.5 * 255);
      both[k + 3] = Math.min(255, Math.max(0, 128 + 100 * (at(0, 0) - (at(2, 0) + at(-2, 0) + at(0, 2) + at(0, -2) + at(1, 1) + at(-1, 1) + at(1, -1) + at(-1, -1)) / 8)));
    }
    const t = new THREE.DataTexture(both, n, n, THREE.RGBAFormat);
    t.minFilter = t.magFilter = THREE.LinearFilter; t.needsUpdate = true;
    return t;
  })();
  // In squares: Fine by Fine points each. r: the square's depth; g: how far the point is from the land's edge and one more, less than nothing
  // on land, so that between two points the edge itself comes out right. Measured in squares too, straight or slantwise alike, and from the
  // land as it was drawn, whose edge may run through the middle of a square: a ledge under the water is no shore.
  function squares() {
    const { data, width: n } = o.depth.image, per = blocks * n / o.area.z, m = Math.round(n / per), both = new Uint8Array(m * m), ashore = [], Fine = 4;
    const middle = (i, j) => [o.area.x + (i + 0.5) * blocks, o.area.y + (j + 0.5) * blocks], isLand = new Uint8Array(m * m);
    const dug = (i, j) => { const u = Math.floor((i + 0.5) * per), v = Math.floor((j + 0.5) * per); return per < 2 ? data[v * n + u] : (data[v * n + u] + data[v * n + u - 1] + data[(v - 1) * n + u] + data[(v - 1) * n + u - 1]) / 4; };
    for (let j = 0; j < m; j++) for (let i = 0; i < m; i++) isLand[j * m + i] = (o.landAt ? o.landAt(...middle(i, j)) : dug(i, j) < 15) ? 1 : 0;
    for (let j = 0; j < m; j++) for (let i = 0; i < m; i++) if (isLand[j * m + i] && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => !isLand[(j + b) * m + i + a])) ashore.push([i, j]);
    for (let j = 0; j < m; j++) for (let i = 0; i < m; i++) {
      const k = j * m + i;
      both[k] = isLand[k] ? (o.sides ? 0 : 17) : Math.max(17, dug(i, j));
    }
    // Only what lies about the land.
    const round = Math.ceil(3 * (Reach + 2) / blocks), lie = ashore.map(a => a[0]), stand = ashore.map(a => a[1]), clip = v => Math.min(m, Math.max(0, v));
    const i0 = clip(Math.min(...lie) - round), i1 = clip(Math.max(...lie) + round + 1), j0 = clip(Math.min(...stand) - round), j1 = clip(Math.max(...stand) + round + 1), wide = i1 - i0, long = j1 - j0;
    fades = Math.max(8, Math.min(Math.min(...lie) - i0, i1 - 1 - Math.max(...lie), Math.min(...stand) - j0, j1 - 1 - Math.max(...stand)) * blocks - 12);
    const across = wide * Fine, down = long * Fine, cut = new Uint8Array(across * down * 2), steps = new Int32Array(across * down);   // steps: points to the nearest one on land
    const ground = (x, z) => o.landAt ? o.landAt(x, z) : data[Math.floor((z - o.area.y) / o.area.w * n) * n + Math.floor((x - o.area.x) / o.area.z * n)] < (o.inset ? 15 : 1);
    for (let y = 0; y < down; y++) for (let x = 0; x < across; x++)
      steps[y * across + x] = ground(o.area.x + (i0 + (x + .5) / Fine) * blocks, o.area.y + (j0 + (y + .5) / Fine) * blocks) ? 0 : across + down;
    const near = (x, y, u, v) => { if (u >= 0 && v >= 0 && u < across && v < down) steps[y * across + x] = Math.min(steps[y * across + x], steps[v * across + u] + 1); };
    for (let y = 0; y < down; y++) for (let x = 0; x < across; x++) { near(x, y, x - 1, y); for (let u = -1; u <= 1; u++) near(x, y, x + u, y - 1); }
    for (let y = down - 1; y >= 0; y--) for (let x = across - 1; x >= 0; x--) { near(x, y, x + 1, y); for (let u = -1; u <= 1; u++) near(x, y, x + u, y + 1); }
    for (let y = 0; y < down; y++) for (let x = 0; x < across; x++) {
      const k = y * across + x;
      cut[k * 2] = both[(j0 + Math.floor(y / Fine)) * m + i0 + Math.floor(x / Fine)];
      cut[k * 2 + 1] = Math.min(255, Math.max(0, Math.round(((steps[k] - .5) * blocks / Fine + 1) / Reach * 255)));
    }
    area = new THREE.Vector4(o.area.x + i0 * blocks, o.area.y + j0 * blocks, wide * blocks, long * blocks);
    const t = new THREE.DataTexture(cut, across, down, THREE.RGFormat);
    t.minFilter = t.magFilter = THREE.LinearFilter; t.unpackAlignment = 1; t.needsUpdate = true;
    return t;
  }
  const shared = {
    uTime: o.time, uLight: o.light, uGlint: o.glint, uDeepTint: o.deepTint, uFoam: o.foam, uUnder: o.under,
    uDepth: { value: depths }, uArea: { value: area }, uRand: { value: rand }, ...(lies ? { uLies: { value: lies } } : {}),
    // The water's colour by depth, from the island's own three.
    c0: mix(shallow, 0xffffff, .3), c1: mix(shallow, mid, 0), c2: mix(shallow, mid, .55), c3: mix(mid, deep, 0),
    c4: mix(mid, deep, .5), c5: mix(deep, 0, 0), c6: mix(deep, 0, .35),
    uSunSide: { value: new THREE.Vector2(o.sun.x, -o.sun.z).normalize() }, uRun: o.run || { value: 0 }, uLand: o.land || { value: 1 }, uTurn: o.turn || { value: new THREE.Vector2(1, 0) }, uShift: o.shift || { value: new THREE.Vector2() },
    ...(o.foam2 ? o.foam2.uniforms : {}), ...(o.mounds ? { uMounds: o.mounds } : {}),
    uSand: { value: new THREE.Color().fromArray(o.sand) }, uReef: { value: new THREE.Color(0x2c7f78) },
  };
  const common = `
    uniform float uTime, uGlint, uUnder; uniform vec3 uDeepTint, uFoam, uLight, uSand, uReef, c0, c1, c2, c3, c4, c5, c6;
    uniform sampler2D uDepth, uRand; uniform vec4 uArea; uniform float uRun, uLand; uniform vec2 uTurn, uShift, uSunSide;
    vec2 onSea(vec2 p) { return vec2(p.x, p.y - uRun); }
    vec2 laid_(vec2 s) { return vec2(s.x * uTurn.x - s.y * uTurn.y, s.x * uTurn.y + s.y * uTurn.x) + uShift; }   // a spot of the sea, in the depths
    vec2 field(vec2 p) { return laid_(onSea(p)); }
    vec4 rnd(vec2 p) { vec2 i = floor(p), f = p - i; return textureLod(uRand, (i + f * f * (3.0 - 2.0 * f) + 0.5) / 256.0, 0.0); }
    float fbm(vec2 p) { return rnd(p).r * 0.6 + rnd(mat2(0.8, 0.6, -0.6, 0.8) * p * 2.1 + 9.7).g * 0.28 + rnd(p * 4.3 + 3.1).b * 0.12; }
    // How deep the floor lies, in units.
    float bedAt(vec2 p) {
      vec2 uv = (field(p) - uArea.xy) / uArea.zw;
      float d = uLand > 0.5 && uv == clamp(uv, 0.0, 1.0) ? min(${o.open.toFixed(2)}, textureLod(uDepth, uv, 0.0).r * 6.0) : ${o.open.toFixed(2)};
      ${relief ? `vec2 s = onSea(p);   // mostly deep, with a bank here and there, never close under the surface
      float hill = 0.22 + 0.78 * smoothstep(0.14, 0.64, rnd(s * 0.075 + 5.3).r * 0.7 + rnd(s * 0.19 + 2.1).g * 0.3);
      d += ${relief.toFixed(2)} * smoothstep(${(o.open * 0.7).toFixed(2)}, ${o.open.toFixed(2)}, d) * (hill - 0.38);` : ''}
      return d;
    }
    ${blocks ? `    ${o.mounds ? `uniform vec3 uMounds[${o.mounds.value.length}];
    bool byMound;   // whether any is near enough to this line of sight to look at: seldom` : ''}
    ${lies ? 'uniform highp sampler2D uLies;' : ''}
    // The height of a whole square: that of its middle, in steps.
    float squareAt(vec2 c) {
      vec2 s = (c + 0.5) * ${blocks.toFixed(2)}, uv = (laid_(s) - uArea.xy) / uArea.zw;
      float d = uLand > 0.5 && uv == clamp(uv, 0.0, 1.0) ? min(${o.open.toFixed(2)}, textureLod(uDepth, uv, 0.0).r * 6.0) : ${o.open.toFixed(2)};
      ${lies ? 'vec2 lie = texelFetch(uLies, ivec2(c) & 255, 0).rg;' : ''}
      ${relief ? `d += ${relief.toFixed(2)} * smoothstep(${(o.open * 0.7).toFixed(2)}, ${o.open.toFixed(2)}, d) * (lie.r - 0.38);` : ''}
      ${o.mounds ? `if (byMound) for (int i = 0; i < ${o.mounds.value.length}; i++) if (uMounds[i].z > 0.0) d = min(d, 0.5 + max(0.0, length(s - onSea(uMounds[i].xy)) - uMounds[i].z) * (0.35 + 0.75 * lie.g));` : ''}
      return ${o.sides ? 'd < 0.2 ? 0.0 : ' : ''}${o.rise ? `max(1.0, floor(d / ${o.rise.toFixed(2)} + 0.5)) * ${o.rise.toFixed(2)}` : 'floor(d / 0.8) * 0.8 + 0.4'};
    }` : ''}
    // How far out from the nearest land, in units.
    float outAt(vec2 p) {
      vec2 uv = (field(p) - uArea.xy) / uArea.zw;
      return uLand > 0.5 && uv == clamp(uv, 0.0, 1.0) ? ${blocks ? 'max(0.0, ' : '('}textureLod(uDepth, uv, 0.0).g * ${Reach.toFixed(1)}${blocks ? ' - 1.0' : ''}) : ${Reach.toFixed(1)};
    }
    // How deep it looks: true in the shallows, then falling away faster than it is built, with banks and holes far out.
    float looks(vec2 p, float d) {
      float off = smoothstep(${Math.min(2.6, o.open * 0.6).toFixed(2)}, ${o.open.toFixed(2)}, d), out_ = max(0.0, length(field(p) - uArea.xy - uArea.zw * 0.5) - ${(o.fallsFrom ?? 55).toFixed(1)});
      float k = max(0.0, d - 1.0);
      return (d + 0.8 * k * k) ${relief ? '' : '* mix(1.0, 0.45 + 1.3 * fbm(onSea(p) * 0.05 + 5.3), off)'} + ${(o.falls ?? 0.12).toFixed(3)} * min(out_, 60.0);
    }
    vec3 waterColour(float d) {
      vec3 col = mix(c0, c1, smoothstep(0.1, 1.5, d));
      col = mix(col, c2, smoothstep(1.2, 5.0, d)); col = mix(col, c3, smoothstep(4.0, 12.0, d));
      col = mix(col, c4, smoothstep(10.0, 25.0, d)); col = mix(col, c5, smoothstep(22.0, 48.0, d));
      return mix(col, c6, smoothstep(45.0, 90.0, d)) * mix(vec3(1.0), uDeepTint, smoothstep(2.0, 14.0, d));
    }`;
  const floorGlsl = `${common}
    // The floor at q, D deep as it looks, through that much murk, before the light falls on it.
    vec3 floorAt(vec2 q, float D) {
      vec3 sand = uSand * vec3(0.87, 0.895, 0.9);
      // Weed and reef: ragged patches, sparse by the shore, more of them further down.
      ${blocks ? '' : `float grown = fbm(q * 0.22 + 20.0);
      float reef = smoothstep(0.0, 0.07, grown - mix(0.62, 0.53, smoothstep(0.5, 3.0, D))) * smoothstep(0.35, 0.8, D);
      sand = mix(sand, uReef * (0.7 + 0.6 * rnd(q * 1.3).a), reef * 0.85);`}
      return sand * mix(1.0, 1.3, smoothstep(0.0, 0.5, D)) * exp(-D * vec3(0.42, 0.08, 0.05));   // light is lost on the way down and back, red first
    }
    // How much of the floor is still seen; the rest is the water's own colour.
    float seen(float D) { return (1.0 - smoothstep(14.0, 20.0, D)) * exp(-0.12 * max(0.0, D - 3.0)); }`;

  // The same floor in squares: from one to the next along the line of sight, to the top or the side that it meets.
  const earth = new THREE.Color(o.earth ?? 0xa8683c), tinted = k => `vec3(${[earth.r, earth.g, earth.b].map(v => (v * k).toFixed(3)).join(', ')})`;
  const B = blocks.toFixed(2), blockMarch = `
          vec2 go = slide, from = onSea(vAt.xz);
          ${o.mounds ? `byMound = false;
          for (int i = 0; i < ${o.mounds.value.length}; i++) { vec2 to = uMounds[i].xy - vAt.xz; to -= slide * clamp(dot(to, slide) / max(0.01, dot(slide, slide)), 0.0, 7.0); if (uMounds[i].z > 0.0 && dot(to, to) < 400.0) byMound = true; }` : ''}
          go = vec2(abs(go.x) < 0.0001 ? 0.0001 : go.x, abs(go.y) < 0.0001 ? 0.0001 : go.y);
          vec2 cell = floor(from / ${B}), way = sign(go);
          vec2 next = ((cell + max(way, 0.0)) * ${B} - from) / go, each = ${B} / abs(go), wall = vec2(0.0);
          ${ends ? `vec2 toEnd = min(from - uArea.xy, uArea.xy + uArea.zw - from);
          float kept = smoothstep(0.0, ${fades.toFixed(1)}, min(toEnd.x, toEnd.y));   // 0 where the picture ends: the deep, with no floor to look for` : 'const float kept = 1.0;'}
          float d = kept > 0.0 ? squareAt(cell) : ${lowest.toFixed(2)};
          for (int i = 0; i < 24 && kept > 0.0; i++) {
            float h = min(next.x, next.y);
            if (d <= h) break;
            vec2 over = next.x < next.y ? vec2(1.0, 0.0) : vec2(0.0, 1.0);
            cell += over * way; next += over * each;
            float there = squareAt(cell);
            if (there < h) { d = h; wall = over * way; break; }
            d = there;
          }
          vec2 q = vAt.xz + slide * d;`,
  blockShade = `
          vec2 in_ = onSea(q) / ${B} - cell - 0.5, to = sign(in_), edge = 0.5 - abs(in_);
          float vein = fbm(onSea(q) * 0.9 + 4.0);
          if (wall.x + wall.y != 0.0) {   // a side: rock in layers, the island's own earth in it near the top, light towards the sun and dark away from it
            float layer = 0.86 + 0.28 * rnd(vec2(floor(d / 0.5) * 3.7, 1.3) + cell * 0.31).r, sunny = dot(-wall, uSunSide);
            vec3 stone = mix(vec3(0.12, 0.08, 0.068), vec3(0.25, 0.175, 0.145), vein);
            stone = mix(stone, ${tinted(0.6)}, 0.5 * (1.0 - smoothstep(0.4, 2.0, d)));
            ${o.sides ? `if (squareAt(cell) < 0.1) stone = mix(${tinted(0.9)}, stone, smoothstep(0.3, 3.0, d));   // the island's own wall, going on down` : ''}
            stone *= layer * exp(-D * ${murk} * vec3(0.42, 0.08, 0.05));
            diffuseColor.rgb = mix(diffuseColor.rgb, stone, 0.95) * (0.72 + 0.28 * sunny);
          } else {                        // a top: each a shade of its own, dark at the foot of a higher one, a light rim over a lower one
            // Rock, warm and greyish as the game's own boulders; sand only on some squares close under the surface.
            float sandy = 0.5 * (1.0 - smoothstep(0.6, 1.3, d)) * smoothstep(0.42, 0.5, rnd(cell * 0.43 + 5.0).a);
            diffuseColor.rgb *= mix(vec3(0.56, 0.4, 0.48) * (0.7 + 0.6 * vein), vec3(1.12, 0.94, 0.72), sandy);
            float ax = squareAt(cell + vec2(to.x, 0.0)) - d, az = squareAt(cell + vec2(0.0, to.y)) - d;
            float foot = max(step(ax, -0.1) * (1.0 - smoothstep(0.0, 0.3, edge.x)), step(az, -0.1) * (1.0 - smoothstep(0.0, 0.3, edge.y)));
            float lip = max(step(0.1, ax) * step(edge.x, 0.05), step(0.1, az) * step(edge.y, 0.05));
            diffuseColor.rgb *= (0.92 + 0.16 * rnd(cell * 0.37 + 2.0).b) * (1.0 - 0.42 * foot) * (1.0 + 0.16 * lip);
          }`;

  // The floor, lit and shaded as every other thing is.
  const floorMaterial = (() => {
    const m = new THREE.MeshLambertMaterial({ side: THREE.DoubleSide });
    m.onBeforeCompile = sh => {
      THREE.Material.prototype.onBeforeCompile.call(m, sh);   // what the page gives every material
      Object.assign(sh.uniforms, shared);
      sh.vertexShader = 'varying vec3 vAt;\n' + sh.vertexShader.replace('#include <begin_vertex>', '#include <begin_vertex>\nvAt = (modelMatrix * vec4(position, 1.0)).xyz * vec3(1.0, 1.0, -1.0) / ' + unit + ';');
      sh.fragmentShader = `varying vec3 vAt;\nuniform mat4 projectionMatrix;\n${floorGlsl}\n` + sh.fragmentShader
        .replace('#include <color_fragment>', `
          // Down the line of sight in four steps, then to the crossing between the last two.
          vec3 ray = normalize(vAt - cameraPosition / ${unit} * vec3(1.0, 1.0, -1.0));
          vec2 slide = ray.xz / max(0.2, -ray.y);
          ${blocks ? blockMarch : `          float h0 = 0.0, d0 = bedAt(vAt.xz), h1 = h0, d1 = d0;
          if (d0 <= 0.0) discard;   // land stands here
          for (int i = 1; i <= 5; i++) {
            h1 = ${lowest.toFixed(2)} * float(i) / 5.0; h1 *= h1 / ${lowest.toFixed(2)} * 0.5 + 0.5;
            d1 = bedAt(vAt.xz + slide * h1);
            if (h1 >= d1) break;
            h0 = h1; d0 = d1;
          }
          ${rock ? `for (int i = 0; i < 3; i++) {   // broken ground: closer still, or its edges smear
            float hm = (h0 + h1) * 0.5, dm = bedAt(vAt.xz + slide * hm);
            if (hm >= dm) { h1 = hm; d1 = dm; } else { h0 = hm; d0 = dm; }
          }` : ''}
          float over = max(0.0, d0 - h0), below = max(0.0, h1 - d1);
          float d = mix(h0, h1, over / max(0.0001, over + below));
          vec2 q = vAt.xz + slide * d;
`}          float D = looks(q, d), shows = seen(D * ${murk});
          ${ends ? 'shows *= kept; D = mix(36.0, D, kept);' : ''}
          diffuseColor.rgb = floorAt(onSea(q), D * ${murk});
          ${blocks ? blockShade : `          ${relief ? 'diffuseColor.rgb *= clamp(1.0 + 0.55 * (bedAt(q + uSunSide * 1.1) - d), 0.55, 1.3);   // the side of a bank turned from the sun is darker' : ''}
          ${rock ? `vec4 laid = textureLod(uDepth, (field(q) - uArea.xy) / uArea.zw, 0.0);
          float vein = fbm(onSea(q) * 0.9 + 4.0), bare = smoothstep(0.2, 0.42, laid.b + (vein - 0.5) * 0.24) * ${rock.toFixed(2)};
          vec3 stone = mix(vec3(0.13, 0.11, 0.09), vec3(0.33, 0.27, 0.2), vein) * exp(-D * ${murk} * vec3(0.42, 0.08, 0.05));
          diffuseColor.rgb = mix(diffuseColor.rgb, stone, bare * 0.95) * clamp(1.0 - ${(rock * 2.8).toFixed(2)} * (laid.a - 0.502), 0.25, 1.45);` : ''}
`}          vec4 clip = projectionMatrix * viewMatrix * vec4(vec3(q.x, vAt.y - d, -q.y) * ${unit}, 1.0);
          gl_FragDepth = clip.z / clip.w * 0.5 + 0.5;`)
        .replace('#include <opaque_fragment>', `outgoingLight = mix(waterColour(D) * 1.1 * uLight, outgoingLight, shows);\n#include <opaque_fragment>`);
    };
    m.customProgramCacheKey = () => 'depth-sea';
    return m;
  })();

  const waterMaterial = new THREE.ShaderMaterial({
    transparent: true, depthWrite: false, side: THREE.DoubleSide, fog: true,
    uniforms: { ...THREE.UniformsUtils.clone(THREE.UniformsLib.fog), ...shared },
    vertexShader: `
      varying vec3 vAt; varying float vFar;
      #include <fog_pars_vertex>
      void main() {
        vec3 transformed = position;
        vAt = (modelMatrix * vec4(transformed, 1.0)).xyz * vec3(1.0, 1.0, -1.0) / ${unit};
        vec4 mvPosition = modelViewMatrix * vec4(transformed, 1.0);
        vFar = length(mvPosition.xyz) / ${unit};
        gl_Position = projectionMatrix * mvPosition;
        #include <fog_vertex>
      }`,
    fragmentShader: `
      varying vec3 vAt; varying float vFar;
      #include <fog_pars_fragment>
      ${common}
      ${o.foam2 ? o.foam2.glsl : ''}
      void main() {
        vec2 p = onSea(vAt.xz); float t = uTime, e = outAt(vAt.xz);
        // Over squares the water takes its colour from how far out it is: from the depth right under it, a second picture of the floor
        // would lie on the surface, beside the one seen through it.
        float bed = ${blocks ? `mix(0.4, ${o.open.toFixed(2)}, 1.0 - exp(-e / 11.0))` : 'bedAt(vAt.xz)'}, d = looks(vAt.xz, bed);
        vec3 col = waterColour(d);
        float open = smoothstep(3.0, 14.0, e);
        // One swell, all of it going the same way: long soft bands, their crests bent by noise.
        vec2 dir = normalize(vec2(0.45, 1.0));
        float swell = 0.5 + 0.5 * sin(dot(p, dir) * 0.55 + fbm(p * 0.03) * 5.0 - t * 0.7), crest = smoothstep(0.72, 1.0, swell);
        col *= 1.0 + 0.07 * (swell - 0.5) * open;
        // Glitter: on the crests only, in groups, near enough to be more than a pixel.
        float glitter = 0.0;
        if (crest * open * uGlint > 0.0 && vFar < 70.0) {
          float group = smoothstep(0.56, 0.72, rnd(p * 0.13 + vec2(t * 0.05, 7.0)).g);
          float g = rnd(p * vec2(2.3, 3.6) + vec2(t * 0.6, -t * 0.4)).r * rnd(p * vec2(2.9, 4.1) - vec2(t * 0.45, t * 0.3)).g;
          glitter = min(1.0, smoothstep(0.62, 0.7, g) * crest * group * open * uGlint * (1.0 - smoothstep(45.0, 70.0, vFar)));
          col = mix(col, vec3(1.1, 1.07, 0.98), glitter * 0.9);
        }
        // Surf: a wave runs up the beach, stops, breaks up and slides back; no two stretches of shore at the same moment.
        float foam = 0.0;
        vec2 bit = ${blocks ? `(floor(p / ${B} * 4.0) + 0.5) * ${B} * 0.25` : 'p'};
        if (e < 7.0) {
          ${blocks ? '// As the land is: a straight piece of wave to each of its squares, broken up in squares a quarter as wide.' : ''}
          vec2 stretch = ${blocks ? `(floor(p / ${B}) + 0.5) * ${B}` : 'p'};
          float where = rnd(stretch * 0.09 + 30.0).r, bits = fbm(bit * 1.1 + vec2(t * 0.12, -t * 0.09));
          float beat = fract(t * 0.13 + where * 1.6);
          float front = mix(4.2, 0.3, smoothstep(0.0, 0.62, beat)) + smoothstep(0.62, 1.0, beat) * 0.9${blocks ? '' : ' + (bits - 0.5) * 0.9'};
          float strength = smoothstep(0.0, 0.25, beat) * (1.0 - smoothstep(0.68, 1.0, beat));
          float line = smoothstep(front - 0.1, front, e) * (1.0 - smoothstep(front + 0.12, front + 0.4, e));
          float lace = smoothstep(0.0, 0.2, e - front) * (1.0 - smoothstep(0.2, 1.7, e - front)) * smoothstep(0.5, 0.6, bits);
          float rim = 1.0 - smoothstep(-0.1, 0.95, e - (bits - 0.5) * 0.84);
          foam = clamp(max(rim * 0.9, max(line * smoothstep(0.36, 0.48, bits) * 0.9, lace * 0.55) * strength), 0.0, 1.0);
        }
        ${o.foam2 ? 'foam = clamp(max(foam, moreFoam(vAt.xz, p, rnd(bit * 2.2 + t * 0.3).r * 0.6 + rnd(bit * 5.0).g * 0.4)), 0.0, 1.0);' : ''}
        col = mix(col, uFoam, foam);
        float alpha = mix(0.24, 0.68, smoothstep(0.1, 5.5, d * ${murk}));
        alpha = mix(alpha, 0.94, (1.0 - uUnder) * 0.7 * smoothstep(0.3, 3.0, d));   // by night the floor sinks into the dark
        alpha = max(alpha, max(foam, glitter));
        ${o.plain ? `float off = max(0.0, length(field(vAt.xz) - uArea.xy - uArea.zw * 0.5) - ${(o.fallsFrom ?? 55).toFixed(1)});
        col = waterColour(${(o.open + .8 * Math.max(0, o.open - 1) ** 2).toFixed(2)} + ${(o.falls ?? 0.12).toFixed(3)} * min(off, 60.0)); alpha = 1.0;` : ''}
        gl_FragColor = vec4(col * uLight, alpha);
        #include <colorspace_fragment>
        #include <fog_fragment>
      }`,
  });

  // The sun's rays: soft shafts, each falling on its own spot of the world and reaching up out of the picture toward the
  // sun. They breathe slowly, never all at once, and fade when the eye is far off. One draw.
  const Rays = o.beams || [[34.2, 40.5, 1.1, .4], [35.6, 39.2, .65, 2.9], [47.2, 41.5, .7, 1.7], [48.6, 43, 1.2, 5.5], [31, 47, .9, 4.1]];   // x, z, width, rhythm
  const rays = (() => {
    const pos = [], uv = [], beam = [], index = [];
    Rays.forEach((b, i) => {
      for (const c of [[0, 0], [1, 0], [0, 1], [1, 1]]) { pos.push(0, 0, 0); uv.push(...c); beam.push(...b); }
      index.push(...[0, 1, 2, 2, 1, 3].map(k => i * 4 + k));
    });
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
    g.setAttribute('beam', new THREE.Float32BufferAttribute(beam, 4)); g.setIndex(index);
    const m = new THREE.ShaderMaterial({
      transparent: true, depthTest: false, depthWrite: false, fog: false, side: THREE.DoubleSide,
      // Lightens what is under it without ever burning out to white.
      blending: THREE.CustomBlending, blendSrc: THREE.OneMinusDstColorFactor, blendDst: THREE.OneFactor, blendSrcAlpha: THREE.ZeroFactor, blendDstAlpha: THREE.OneFactor,
      uniforms: { uTime: o.time, uSun: { value: o.sun }, uMap: { value: new THREE.TextureLoader().load(DepthSea.Shaft) }, uStrength: o.rays, uTone: o.rayTone },
      vertexShader: `
        uniform float uTime; uniform vec3 uSun; attribute vec4 beam; varying vec2 vUv; varying float vA;
        void main() {
          vUv = uv; float t = uTime + beam.w * 10.0;
          vec4 foot = projectionMatrix * viewMatrix * vec4(vec3(beam.x, 0.0, -beam.y) * ${unit}, 1.0); float away = foot.w / ${unit};
          vec2 at = foot.xy / foot.w;
          float side = clamp((viewMatrix * vec4(uSun, 0.0)).x * 1.6, -1.0, 1.0);
          float y = mix(-1.25, 1.15, uv.y);   // from over the top edge to under the bottom one: its end is never seen
          float wide = 1.7 * beam.z * projectionMatrix[0][0] / away * mix(1.15, 0.6, uv.y);
          gl_Position = vec4(at.x + side * 0.38 * (y - clamp(at.y, -0.8, 0.8)) + (uv.x - 0.5) * 2.0 * wide, y, 0.0, 1.0);
          float breath = smoothstep(-0.35, 0.9, sin(t * 0.23) + 0.25 * sin(t * 0.61));
          vA = breath * (1.0 - smoothstep(34.0, 52.0, away)) * step(1.0, away) * (1.0 - smoothstep(1.1, 1.6, abs(at.x)));
          if (vA < 0.01) gl_Position = vec4(2.0, 2.0, 2.0, 1.0);
        }`,
      fragmentShader: `
        uniform sampler2D uMap; uniform float uStrength; uniform vec3 uTone; varying vec2 vUv; varying float vA;
        void main() {
          float mid = 1.0 - abs(vUv.x * 2.0 - 1.0);
          float a = texture2D(uMap, vUv).a * smoothstep(0.02, 1.0, vUv.y) * smoothstep(0.0, 0.9, mid);
          gl_FragColor = vec4(uTone * uTone * vec3(1.0, 0.9, 0.62) * a * vA * uStrength, 1.0);
          #include <colorspace_fragment>
        }`,
    });
    const mesh = new THREE.Mesh(g, m); mesh.frustumCulled = false; mesh.renderOrder = 890;
    return mesh;
  })();

  Object.assign(DepthSea.sunk, { uSunk: { value: +murk }, uSunkLight: o.light, uSunkNear: shared.c1, uSunkFar: mix(mid, deep, 1 - murk) });
  const Half = 500;   // past the camera's far end
  const root = new THREE.Group(), square = new THREE.PlaneGeometry(2 * Half, 2 * Half).rotateX(-Math.PI / 2);
  const floor = new THREE.Mesh(square, floorMaterial), water = new THREE.Mesh(square, waterMaterial);
  floor.receiveShadow = false; floor.frustumCulled = water.frustumCulled = false; root.add(floor, water, rays); if (o.plain) floor.visible = rays.visible = false;
  const follow = camera => { for (const m of [floor, water]) m.position.set(camera.position.x, o.waterY * (o.unit ?? 1), camera.position.z); };
  return { root, water, floor, rays, follow, grain: rand };
}
DepthSea.Shaft = 'data:image/png;base64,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';

// Whatever stands in the sea takes on the water's colour the deeper it goes, until nothing of it is left. For every
// material of the page; call before any is made.
DepthSea.sunk = {};
// clear: what stands in the water keeps its own colour, as the squares of the floor do, and only goes dim with depth.
DepthSea.sink = function (THREE, waterY, clear, unit = 1) {
  const C = THREE.ShaderChunk;
  // Where a point lies, in the sea's own measure (unit), for this and for whatever else asks (BattleShade).
  C.fog_pars_vertex += '\n#ifdef USE_FOG\nvarying vec3 vFogWorld;\n#endif\n';
  C.fog_vertex += '\n#ifdef USE_FOG\nvFogWorld = (modelMatrix * vec4(transformed, 1.0)).xyz / ' + unit.toFixed(4) + ';\n#endif\n';
  C.fog_pars_fragment += '\n#ifdef USE_FOG\nvarying vec3 vFogWorld;\nuniform float uSunk; uniform vec3 uSunkLight, uSunkNear, uSunkFar;\n#endif\n';
  C.fog_fragment = `
#ifdef USE_FOG
  if (uSunk > 0.0) {
    float under = (${waterY.toFixed(3)} - vFogWorld.y) * uSunk;   // as deep as it looks, by how murky the sea is
    vec3 into = mix(uSunkNear, uSunkFar, smoothstep(0.3, 3.0, under)) * uSunkLight * 1.1;
    ${clear ? `if (under > 0.0) gl_FragColor.rgb = mix(gl_FragColor.rgb * exp(-under * vec3(0.42, 0.08, 0.05)), linearToOutputTexel(vec4(into, 1.0)).rgb, 0.8 * smoothstep(0.6, 3.4, under));` : `if (under > 0.0) gl_FragColor.rgb = mix(gl_FragColor.rgb, linearToOutputTexel(vec4(into, 1.0)).rgb, 0.25 * smoothstep(0.0, 0.05, under) + 0.75 * smoothstep(0.2, 2.8, under));`}
  }
#endif
` + C.fog_fragment;
  THREE.Material.prototype.onBeforeCompile = function (sh) { Object.assign(sh.uniforms, DepthSea.sunk); };
};
