// Finds z-fighting in the dogs' ship as the mockup builds it: two blocks with faces in one plane, facing the same
// way and overlapping (the rule in Docs/MODELS.md). Reads the block list ship_dump.html writes (dog_ship.py's dump).
//   node zfight_ship.js <dumped page.html>
// Blocks of the same colour are skipped: one plane of one colour shows no fight.
// Blocks are unit cubes under a 4x4 matrix (three.js column-major), in hold widths. Every block is compared with every
// other, the moving parts as the dump left them (hatches shut, ramp up).
const fs = require('fs');

const page = fs.readFileSync(process.argv[2], 'utf8');
const pre = /<pre id="out">([\s\S]*?)<\/pre>/.exec(page);
if (!pre) throw new Error('no #out in the dumped page');
const unescape = s => s.replace(/&quot;/g, '"').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&amp;/g, '&');
const { parts } = JSON.parse(unescape(pre[1]));

const PlaneTol = 1e-4;     // faces closer than this along their normal share a plane
const MinOverlap = 1e-7;   // overlap area below this is an edge or a corner touching, not a fight
const Parallel = 0.9999;

const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const len = a => Math.hypot(a[0], a[1], a[2]);
const scale = (a, k) => [a[0] * k, a[1] * k, a[2] * k];
const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];

// The six faces of a block: centre, outward normal, and its two in-plane axes with half lengths.
function faces(m) {
  const ax = [[m[0], m[1], m[2]], [m[4], m[5], m[6]], [m[8], m[9], m[10]]];
  const c = [m[12], m[13], m[14]];
  const half = ax.map(a => len(a) / 2), dir = ax.map(a => scale(a, 1 / len(a)));
  const out = [];
  for (let k = 0; k < 3; k++) for (const s of [-1, 1]) {
    const u = (k + 1) % 3, v = (k + 2) % 3;
    out.push({ c: add(c, scale(dir[k], s * half[k])), n: scale(dir[k], s), u: dir[u], v: dir[v], hu: half[u], hv: half[v] });
  }
  return out;
}

// The overlap of two coplanar rectangles, as area: clip a's polygon by b's four edges.
function overlap(a, b) {
  let poly = [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([i, j]) => add(a.c, add(scale(a.u, i * a.hu), scale(a.v, j * a.hv))));
  const toB = p => { const d = sub(p, b.c); return [dot(d, b.u), dot(d, b.v)]; };
  let q = poly.map(toB);
  const clip = (pts, f) => {
    const res = [];
    for (let i = 0; i < pts.length; i++) {
      const p = pts[i], n = pts[(i + 1) % pts.length], fp = f(p), fn = f(n);
      if (fp >= 0) res.push(p);
      if ((fp >= 0) !== (fn >= 0)) { const t = fp / (fp - fn); res.push([p[0] + (n[0] - p[0]) * t, p[1] + (n[1] - p[1]) * t]); }
    }
    return res;
  };
  q = clip(q, p => b.hu - p[0]); q = clip(q, p => b.hu + p[0]);
  q = clip(q, p => b.hv - p[1]); q = clip(q, p => b.hv + p[1]);
  let area = 0;
  for (let i = 0; i < q.length; i++) { const p = q[i], n = q[(i + 1) % q.length]; area += p[0] * n[1] - n[0] * p[1]; }
  return Math.abs(area) / 2;
}

const all = parts.map((p, i) => ({ i, p, f: faces(p.m) }));
const where = p => `${p.mover || 'Ship'} @ (${p.m.slice(12, 15).map(v => v.toFixed(3)).join(', ')})`;
let found = 0;
// Same colour in one plane looks like one face, so only blocks of different colours (or one picture) are checked.
const sameLook = (p, q) => !p.p && !q.p && JSON.stringify(p.c) === JSON.stringify(q.c);
for (let a = 0; a < all.length; a++) for (let b = a + 1; b < all.length; b++) {
  if (sameLook(all[a].p, all[b].p)) continue;
  for (const fa of all[a].f) for (const fb of all[b].f) {
    if (dot(fa.n, fb.n) < Parallel) continue;
    if (Math.abs(dot(sub(fb.c, fa.c), fa.n)) > PlaneTol) continue;
    const area = overlap(fa, fb);
    if (area < MinOverlap) continue;
    found++;
    console.log(`#${a} ${where(all[a].p)}  vs  #${b} ${where(all[b].p)}  facing (${fa.n.map(v => v.toFixed(2)).join(', ')})  overlap ${area.toExponential(2)}`);
  }
}
console.log(`${found} z-fight(s) in ${parts.length} blocks.`);
