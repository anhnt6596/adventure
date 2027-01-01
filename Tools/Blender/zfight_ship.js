// Finds z-fighting in the dogs' ship as the mockup builds it: two faces in one plane, overlapping, of different looks (the
// rule in Docs/art/MODELS.md). Reads the triangles ship_dump.html writes (dog_ship.py's dump).
//   node zfight_ship.js <dumped page.html>
// Two parts that only meet back to back (a yard against its clevis) are listed too: the game hides both faces. Faces of one plain colour are skipped: they show no fight. The moving parts stand as the dump left them (at sea).
const fs = require('fs');

const page = fs.readFileSync(process.argv[2], 'utf8');
const pre = /<pre id="out">([\s\S]*?)<\/pre>/.exec(page);
if (!pre) throw new Error('no #out in the dumped page');
const { parts } = JSON.parse(pre[1].replace(/&quot;/g, '"').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&amp;/g, '&'));

const PlaneTol = 1e-4;     // hold widths: faces closer than this share a plane
const MinOverlap = 1e-6;   // an overlap below this is an edge or a corner touching
const at = name => { const p = parts.find(p => p.name === name); return p.parent ? p.at.map((v, i) => v + at(p.parent)[i]) : p.at; };
const sub = (a, b) => a.map((v, i) => v - b[i]), dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];

const faces = [];
for (const part of parts) {
  const origin = at(part.name);
  for (let t = 0; t < part.ix.length; t += 3) {
    const ids = part.ix.slice(t, t + 3), p = ids.map(i => part.p.slice(i * 3, i * 3 + 3).map((v, k) => v + origin[k])), uv = ids.map(i => part.uv.slice(i * 2, i * 2 + 2).join());
    let n = cross(sub(p[1], p[0]), sub(p[2], p[0]));
    const size = Math.hypot(...n);
    if (size < 1e-9) continue;
    n = n.map(v => v / size);
    if (n.find(v => Math.abs(v) > 1e-3) < 0) n = n.map(v => -v);
    faces.push({ part: part.name, p, n, d: dot(n, p[0]), look: uv.every(u => u === uv[0]) ? uv[0] : null });
  }
}
// The part of one triangle inside another, both on the plane's two widest axes.
function overlap(a, b) {
  const drop = a.n.map(Math.abs).indexOf(Math.max(...a.n.map(Math.abs))), flat = f => f.p.map(p => p.filter((_, i) => i !== drop));
  const area = p => p.reduce((s, [x, y], i) => { const [u, v] = p[(i + 1) % p.length]; return s + x * v - u * y; }, 0) / 2;
  let cut = flat(a), by = flat(b);
  if (area(by) < 0) by = by.reverse();
  for (let i = 0; i < 3 && cut.length; i++) {
    const [p, q] = [by[i], by[(i + 1) % 3]], side = ([x, y]) => (q[0] - p[0]) * (y - p[1]) - (q[1] - p[1]) * (x - p[0]), next = [];
    cut.forEach((c, j) => {
      const e = cut[(j + 1) % cut.length], s = side(c), t = side(e);
      if (s >= 0) next.push(c);
      if (s * t < 0) next.push(c.map((v, k) => v + (e[k] - v) * s / (s - t)));
    });
    cut = next;
  }
  return cut.length > 2 ? Math.abs(area(cut)) : 0;
}
faces.sort((a, b) => a.d - b.d);
const found = new Map();
for (let i = 0; i < faces.length; i++) for (let j = i + 1; j < faces.length && faces[j].d - faces[i].d < PlaneTol; j++) {
  const a = faces[i], b = faces[j];
  if (dot(a.n, b.n) < .9999 || a.look && a.look === b.look) continue;
  const area = overlap(a, b);
  if (area < MinOverlap) continue;
  const key = [a.part, b.part, a.n.map(v => v.toFixed(2)), a.d.toFixed(3)].join(' ');
  found.set(key, (found.get(key) || 0) + area);
}
for (const [key, area] of [...found].sort((a, b) => b[1] - a[1])) console.log(key, area.toExponential(1));
console.log(`${faces.length} faces, ${found.size} planes where two looks overlap`);
