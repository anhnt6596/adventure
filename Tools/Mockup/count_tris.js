// Counts the triangles a three.js mockup page builds, to measure what a cut saved.
// Usage: node count_tris.js <page.html> <out.html>, then load out.html headless and read <pre id="tris">:
//   chrome --headless=new --virtual-time-budget=15000 --dump-dom file:///<out.html> | grep -o '<pre id="tris">[^<]*'
// Copy the page's own .js imports (cloths.js, ship-model.js...) next to out.html first.
// The page must keep its scene in a top-level `scene` (all the mockups do). Counts every mesh in it: indexed
// geometry by its index, the rest by its vertices; reports the total, the mesh count, and the ten heaviest meshes by
// name (or by their parent's name, or their material's colour, when unnamed).
const fs = require('fs');
const [src, dst] = process.argv.slice(2);
if (!src || !dst) { console.error('usage: node count_tris.js <page.html> <out.html>'); process.exit(1); }
let s = fs.readFileSync(src, 'utf8');
const code = `
setTimeout(() => {
  const tri = g => g.index ? g.index.count / 3 : g.attributes.position.count / 3;
  const out = { total: 0, meshes: 0, heaviest: [] }, all = [];
  scene.traverse(o => {
    if (!o.isMesh || !o.geometry) return;
    const k = tri(o.geometry) * (o.isInstancedMesh ? o.count : 1);
    out.total += k; out.meshes++;
    all.push([o.name || (o.parent && o.parent.name) || ('#' + (o.material && o.material.color ? o.material.color.getHexString() : '?')), k]);
  });
  out.heaviest = all.sort((a, b) => b[1] - a[1]).slice(0, 10);
  const p = document.createElement('pre'); p.id = 'tris'; p.textContent = JSON.stringify(out); document.body.appendChild(p);
}, 3000);
`;
const i = s.lastIndexOf('</script>');
fs.writeFileSync(dst, s.slice(0, i) + code + s.slice(i));
