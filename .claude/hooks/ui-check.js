// Stop hook (.claude/settings.json): the UI system's rules (skill work-at-system-level, "Before opening, closing or stacking")
// checked in the code itself, so that a page or popup built round UISystem does not get through because nobody read them.
// By hand: node .claude/hooks/ui-check.js --all
const fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..'), game = path.join(root, 'Assets', '_Project');

// UI_DESIGN "Corners": four sizes. Free of it: what is round (half its own height), what lies inside a border (its corner is the
// outer one less the border), the card's face, and the wheel until its new design (lw-).
const CORNERS = [8, 14, 20, 28], INNER = /strip|veil|mask|selection|card__|-plus|-block|\.lw-/;
function corners(file, text, bad) {
  const css = text.replace(/\/\*[\s\S]*?\*\//g, c => c.replace(/[^\n]/g, ' '));
  for (const m of css.matchAll(/([^{}]+)\{([^{}]*)\}/g)) {
    const r = m[2].match(/border-radius:\s*(\d+)px\s*;/), sel = m[1].trim().split('\n').pop();
    if (!r || CORNERS.includes(+r[1]) || +r[1] >= 100 || INNER.test(sel)) continue;
    const sides = ['width', 'height'].map(k => m[2].match(new RegExp('(?:^|[;\\s])' + k + ':\\s*(\\d+)px'))).filter(Boolean).map(x => +x[1]);
    if (sides.length && 2 * r[1] >= Math.min(...sides) - 2) continue;   // round
    bad.push(file + ' ' + sel + ' corner ' + r[1] + 'px: one of ' + CORNERS.join(', ') + ' (UI_DESIGN, Corners)');
  }
}

function check() {
  const files = [];
  (function walk(dir) {
    for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
      const p = path.join(dir, e.name);
      if (e.isDirectory()) walk(p);
      else if (/\.(cs|uxml|uss)$/.test(e.name)) files.push([path.relative(root, p).replace(/\\/g, '/'), fs.readFileSync(p, 'utf8')]);
    }
  })(game);
  const cs = files.filter(([f]) => f.endsWith('.cs'));

  // What the code itself says is a view, a full page, a window built in code.
  const base = {}, open = new Set(), windows = new Set();
  for (const [, text] of cs) {
    for (const m of text.matchAll(/^[^\/\n]*?\b((?:\w+ )*)class (\w+)\s*:\s*(\w+)/gm)) {
      base[m[2]] = m[3];
      if (/abstract/.test(m[1])) open.add(m[2]);
      if (m[3] === 'VisualElement' && /Kit\.Popup\(|"kit-dimmer"/.test(text)) windows.add(m[2]);
    }
  }
  const is = (name, what) => { for (let n = name, i = 0; n && i < 9; n = base[n], i++) if (n === what) return true; return false; };
  const registry = fs.readFileSync(path.join(game, 'Settings', 'UI Registry.asset'), 'utf8');
  const bad = [];

  for (const name of Object.keys(base)) {
    if (!is(name, 'FullPage') || open.has(name)) continue;
    if (!files.some(([f]) => f.endsWith('/' + name + '.uxml'))) bad.push(name + ': a full page needs its own ' + name + '.uxml');
    if (!registry.includes('viewTypeName: ' + name + ',')) bad.push(name + ': no line in Settings/UI Registry.asset, UISystem.Show would throw');
  }
  for (const [file, text] of files) {
    const at = i => file + ':' + text.slice(0, i).split('\n').length + ' ';
    if (file.endsWith('/HomeView.uxml') && /class="[^"]*\bfull-page\b/.test(text)) bad.push(file + ' a page inside the lobby: make it a FullPage of its own');
    if (file.endsWith('.uss')) { corners(file, text, bad); continue; }
    if (!file.endsWith('.cs')) continue;
    for (const m of text.matchAll(/\bnew (\w+)\(/g)) {
      const line = text.slice(text.lastIndexOf('\n', m.index) + 1, m.index);
      if (line.includes('//')) continue;
      if (m[1] === 'PageHeader' && !/\/(HomeView|CardPopup)\.cs$/.test(file))   // CardPopup: opened after a battle, where there is no lobby
        bad.push(at(m.index) + 'a second header: the lobby\'s one is handed to the page in front (FullPage.Title, Shown)');
      if (is(m[1], 'BasePopup') || is(m[1], 'UIView')) bad.push(at(m.index) + 'new ' + m[1] + ': open it with UISystem.Show<' + m[1] + '>()');
      if (windows.has(m[1]) && /\b(Add|Insert)\((\w+, *)?(\w+ *= *)?$/.test(line)) bad.push(at(m.index) + m[1] + ' added by hand: UISystem.ShowIn(view, popup)');
    }
    if (/"kit-dimmer"/.test(text) && !/\/(Kit|LevelUpPopup)\.cs$/.test(file))   // LevelUpPopup: a full-screen moment, no window
      bad.push(file + ' a window with a frame of its own: Kit.Popup(title, body, close)');
    for (const m of text.matchAll(/Kit\.CornerBack\((?!Close\))/g)) bad.push(at(m.index) + 'a back button only closes its page: Kit.CornerBack(Close)');
  }
  return bad;
}

if (process.argv.includes('--all')) {
  const bad = check();
  console.log(bad.length ? bad.join('\n') : 'UI system: nothing goes round it');
  process.exit(bad.length ? 1 : 0);
}
let input = '';
process.stdin.on('data', d => input += d);
process.stdin.on('end', () => {
  try {
    if (JSON.parse(input).stop_hook_active) return;   // said once; never a loop
    const bad = check();
    if (bad.length) process.stdout.write(JSON.stringify({ decision: 'block',
      reason: 'The UI goes round UISystem here. If it is your change, put it right (skill work-at-system-level, "Before opening, closing or stacking"); if not, tell the user:\n- ' + bad.join('\n- ') }));
  } catch { }
});
