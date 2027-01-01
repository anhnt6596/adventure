// Stop hook (.claude/settings.json): the UI system's rules (skill work-at-system-level, "Before opening, closing or stacking")
// checked in the code itself, so that a page or popup built round UISystem does not get through because nobody read them.
// By hand: node .claude/hooks/ui-check.js --all
const fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..'), game = path.join(root, 'Assets', '_Project');

// UI_DESIGN "Corners": four sizes. Free of it: what is round (half its own height), what lies inside a border (its corner is the
// outer one less the border), the card's face, and the wheel until its new design (lw-).
const CORNERS = [8, 14, 20, 28], INNER = /strip|veil|mask|selection|card__|-plus|item-about__way .*slot__window|-block|\.lw-/;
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

// A button's size is its Kit.Size (UI_DESIGN, Sizes). These screens set their own from before the rule: owed, to go one by one
// (ROADMAP, "Port lại UI từ mockup"). Never add to it.
const OWED = /^\.(card-menu|collection-modes|coin-popup|result-tip|gp-action|item-about__|lucky|stage-info__|detail__actions--two|lobby-actions|offer|result-unlock)/;
function sizes(file, text, bad) {
  for (const m of text.replace(/\/\*[\s\S]*?\*\//g, '').matchAll(/([^{}]+)\{([^{}]*)\}/g))
    for (const sel of m[1].split(',').map(s => s.trim()))
      if (/\.btn(--\w[\w-]*|__label)?(:[\w-]+)*$/.test(sel) && !OWED.test(sel) && /(?:^|[;\s])(min-)?(height|width|font-size):/.test(m[2]))
        bad.push(file + ' ' + sel + ' sets a button\'s own size: use a Kit.Size, or add one to the Kit');
}
// A point at a bubble's foot is the Kit's (UI_DESIGN, Bubble): a square turned 45 degrees with its lower and right edges drawn.
function tails(file, text, bad) {
  for (const m of text.replace(/\/\*[\s\S]*?\*\//g, '').matchAll(/([^{}]+)\{([^{}]*)\}/g))
    if (/rotate:\s*45deg/.test(m[2]) && (/border-bottom-width/.test(m[2]) && /border-right-width/.test(m[2]) || /border-width:\s*0 \d+px \d+px 0/.test(m[2])))
      bad.push(file + ' ' + m[1].trim().split('\n').pop() + ' draws a bubble\'s point of its own: Bubble.Say or Bubble.Frame');
}
// Text is one of the sizes of Kit.uss (--text-...; UI_DESIGN, Text sizes). How many sizes of its own each file still has from before the
// rule: to go down as its screen is gone over (ROADMAP), never up. A new size that is truly needed is added to the scale.
const OWN_SIZES = {"AdmiralPicker.uss":2,"BagPage.uss":2,"CardViews.uss":9,"CoinPopup.uss":2,"CombatHUD.uss":11,"DailyLogin.uss":5,"Dialogue.uss":11,"EnergyPopup.uss":4,"GoalsPopup.uss":7,"HuntPage.uss":7,"ItemAbout.uss":11,"ItemSources.uss":3,"LuckyWheel.uss":7,"StageMap.uss":18,"Toast.uss":1,"CardBattleHUD.cs":5,"CardPopup.uss":1,"ChestPopup.uss":6,"HomeView.uss":27,"Kit.uss":32};
function textSizes(file, text, bad) {
  const own = file.endsWith('.cs') ? text.match(/\.style\.fontSize\s*=/g) : text.replace(/\/\*[\s\S]*?\*\//g, '').match(/font-size:\s*\d/g);
  const n = own ? own.length : 0, most = OWN_SIZES[path.basename(file)] || 0;
  if (n > most) bad.push(file + ' has ' + n + ' text sizes of its own, ' + most + ' before: font-size: var(--text-small, medium, large, big or huge)');
}
// Taps that are no button's: the dimmer round a popup, the story's screen, a card with a menu or a drag of its own.
const TAPS = /\/(Kit|DialogueBox|BucketTag|CardFace|CardsPage|ChestPopup|DeckDrag|HomeView\.Lobby|ItemSources|ShipWheel|StageMap)\.cs$/;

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
    textSizes(file, text, bad);
    if (file.endsWith('.uss')) { corners(file, text, bad); if (!file.endsWith('/Kit.uss')) { sizes(file, text, bad); tails(file, text, bad); } continue; }
    if (!file.endsWith('.cs')) continue;
    if (!TAPS.test(file))
      for (const m of text.matchAll(/RegisterCallback<ClickEvent>\((.*)/g))
        if (!/target == overlay|StopPropagation\(\)\);/.test(m[1])) bad.push(at(m.index) + 'a tap with no feedback: Kit.Tap(element, action)');
    for (const m of text.matchAll(/\bnew (\w+)\(/g)) {
      const line = text.slice(text.lastIndexOf('\n', m.index) + 1, m.index);
      if (line.includes('//')) continue;
      if (m[1] === 'PageHeader' && !/\/Pages\.cs$/.test(file))
        bad.push(at(m.index) + 'a second header: the one of Pages is handed to the page in front, in the lobby and in a battle (FullPage.Title, Shown)');
      if (is(m[1], 'BasePopup') || is(m[1], 'UIView')) bad.push(at(m.index) + 'new ' + m[1] + ': open it with UISystem.Show<' + m[1] + '>()');
      if (windows.has(m[1]) && /\b(Add|Insert)\((\w+, *)?(\w+ *= *)?$/.test(line)) bad.push(at(m.index) + m[1] + ' added by hand: UISystem.ShowIn(view, popup)');
    }
    for (const m of text.matchAll(/\bactions\.Add\(Kit\.Button\(.*Kit\.Size\.(Large|Medium)/g))
      bad.push(at(m.index) + 'a small button at a popup\'s foot: Kit.Size.HalfAction');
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
