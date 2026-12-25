// PreToolUse hook (.claude/settings.json): before a file is changed (Edit, Write, or a Bash command naming it), name
// the project skill that governs it, once per session per skill. The table in CLAUDE.md ("Skill") says the same in
// words; a new skill gets a line in both.
const fs = require('fs'), os = require('os'), path = require('path');

// [what the path looks like, the skill, why]
const RULES = [
  [/\.cs(?![\w.])/i,
    'work-at-system-level', 'mandatory for all game code: use the game\'s own systems, no loose PlayerPrefs, statics or one-case patches'],
  [/Docs\/ui-mockups\/admirals\.html|Tools\/Blender\/admirals|Resources\/Models\/Admiral|AdmiralFigure\.cs/i,
    'build-admiral', 'an admiral (mockup, models, the move, the game)'],
  [/Tools\/Blender\/|Resources\/Models\/|Script\/CardBattle\/Figures\/|Tools\/Mockup\/troops\/|Docs\/ui-mockups\/[^\/]*(model|ship|figure|admiral|island|troops)[^\/]*\.(html|js)/i,
    'build-model', 'any model or the way a mockup reaches the game (paths, axes, units, colours; patterns are painted on a texture, never built from boxes)'],
  [/cat-island\.html|CatIsland\.cs|BattleIsland\.cs/i,
    'cut-unseen-geometry', 'the island scene (what is never seen, triangles, draw calls)'],
  [/\.claude\/skills\//i,
    'writing a skill', 'its description must say when to use it (the kind of work, the files, the user\'s words); add it to the table in CLAUDE.md and to .claude/hooks/skill-reminder.js'],
];

let input = '';
process.stdin.on('data', d => input += d);
process.stdin.on('end', () => {
  let e;
  try { e = JSON.parse(input); } catch { return; }
  const t = e.tool_input || {};
  const text = String(t.file_path || t.command || '').replace(/\\/g, '/');
  if (!text) return;
  const seenFile = path.join(os.tmpdir(), `claude-skill-reminder-${e.session_id || 'x'}.json`);
  let seen = [];
  try { seen = JSON.parse(fs.readFileSync(seenFile, 'utf8')); } catch {}
  const due = RULES.filter(([re, skill]) => re.test(text) && !seen.includes(skill));
  if (!due.length) return;
  fs.writeFileSync(seenFile, JSON.stringify(seen.concat(due.map(r => r[1]))));
  const lines = due.map(([, skill, why]) => skill === 'writing a skill'
    ? `- Writing or changing a skill: ${why}.`
    : `- Skill ${skill} (${why}): read .claude/skills/${skill}/SKILL.md before this change, if not read yet this session, and follow it.`);
  process.stdout.write(JSON.stringify({ hookSpecificOutput: { hookEventName: 'PreToolUse',
    additionalContext: 'This change falls under the project\'s skills (CLAUDE.md, Skill):\n' + lines.join('\n') } }));
});
