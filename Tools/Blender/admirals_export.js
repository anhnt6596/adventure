// The admirals into the game, in one go: node Tools/Blender/admirals_export.js [--dragon|--hounds|--casts|--fight] [<Name> ...]
// (--dragon: Bang chủ's cast; --hounds: the chief's hounds; --casts: Tù trưởng's and Lady Frost's casts, from dragon-palm.html;
// --fight: Bang chủ on foot, from bang-fight.html)
// 1. Docs/ui-mockups/admirals.html?export in headless Chrome (--dump-dom) gives every piece as GLB and each admiral's
//    stand-up move as JSON (see the export block at the end of that page).
// 2. The GLBs go to Tools/Blender/admirals/, the moves to the game's folder for them (model_paths.js).
// 3. Blender (Tools/Blender/admirals.py) makes each GLB that changed (or each <Name> given) into
//    <Name>.fbx and <Name>Skin.png beside them.
// Chrome and Blender at their usual Windows places, or as CHROME and BLENDER say.
const fs = require('fs'), os = require('os'), path = require('path'), { execFileSync } = require('child_process');

const ROOT = path.resolve(__dirname, '..', '..');
const GLBS = path.join(__dirname, 'admirals'), { modelPath } = require('./model_paths');
const CHROME = process.env.CHROME || 'C:/Program Files/Google/Chrome/Application/chrome.exe';
const BLENDER = process.env.BLENDER || 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe';

const hounds = process.argv[2] === '--hounds', casts = process.argv[2] === '--casts';
const fight = process.argv[2] === '--fight';
const dragon = fight || hounds || casts || process.argv[2] === '--dragon';
const page = 'file:///' + path.join(ROOT, 'Docs', 'ui-mockups', fight ? 'bang-fight.html' : dragon ? 'dragon-palm.html' : 'admirals.html').replace(/\\/g, '/').replace(/ /g, '%20') + '?export';
const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'admirals-'));   // a fresh profile: never a cached page
const html = execFileSync(CHROME, ['--headless=new', '--use-angle=swiftshader', '--enable-unsafe-swiftshader',
  '--virtual-time-budget=20000', `--user-data-dir=${profile}`, '--dump-dom', page+(hounds?'&hounds':casts?'&casts':'')], { maxBuffer: 1 << 30, encoding: 'utf8' });
fs.rmSync(profile, { recursive: true, force: true });
const m = html.match(/<pre id="out">([^<]*)<\/pre>/);
if (!m) throw new Error(html.match(/<pre id="export-error">([^<]*)/)?.[1] || page+' wrote nothing: open the page and look at its console');
const out = JSON.parse(m[1].replace(/&quot;/g, '"').replace(/&amp;/g, '&'));

const changed = [];
for (const [file, b64] of Object.entries(out)) {
  const bytes = Buffer.from(b64, 'base64'), to = file.endsWith('.glb') ? path.join(GLBS, file) : modelPath(file);
  if (fs.existsSync(to) && fs.readFileSync(to).equals(bytes)) continue;
  fs.writeFileSync(to, bytes);
  if (file.endsWith('.glb')) changed.push(file.slice(0, -4));
}
const requested = process.argv.slice(dragon ? 3 : 2);
const names = requested.length ? requested : changed;
console.log('pieces:', Object.keys(out).length, ' to build:', names.join(' ') || 'none');
if (names.length)
  execFileSync(BLENDER, ['-b', '--python-exit-code', '1', '-P', path.join(__dirname, 'admirals.py'), '--', ...names], { stdio: 'inherit', cwd: ROOT });
