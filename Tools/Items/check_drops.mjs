// Checks the levels' item drops against Docs/design/ITEMS.md, "Xếp đồ rơi cho màn": node Tools/Items/check_drops.mjs
import fs from 'fs'
const text = fs.readFileSync(new URL('../../Assets/_Project/Configs/CardBattle/CardBattleConfig.asset', import.meta.url), 'utf8').replace(/\r/g, '')
const part = (from, to) => text.slice(text.indexOf(`\n  ${from}:`), text.indexOf(`\n  ${to}:`))
const tier = {}, start = [0, 1, 9, 21, 41], wrong = []
for (const [, id, t] of part('items', 'energyMax').matchAll(/\n  - id: (\w+)[^]*?\n    tier: (\d)/g)) tier[id] = +t
const levels = part('levels', 'intro').split(/\n    itemDrops:/).slice(1).map(l => ({
  items: [...l.split(/\n    itemChance/)[0].matchAll(/\n    - (\w+)/g)].map(m => m[1]),
  chance: +/itemChance: ([\d.]+)/.exec(l)[1],
  gives: +(/itemsPerWin: (\d+)/.exec(l)?.[1] || 1)
}))
const sure = {}
levels.forEach((l, i) => {
  const at = i + 1
  l.places = 1
  if (l.chance > .6) wrong.push(`${at}: drops ${l.chance * 100}% of the time, over 60%`)
  const odds = l.chance * l.places / l.items.length
  if (l.gives !== l.places) wrong.push(`${at}: itemsPerWin ${l.gives}, not ${l.places}`)
  if (new Set(l.items).size !== l.items.length) wrong.push(`${at}: the same item twice`)
  if (l.items.length !== l.places) wrong.push(`${at}: ${l.items.length} kinds, not ${l.places}`)
  if (i && l.items.some(id => levels[i - 1].items.includes(id))) wrong.push(`${at}: an item of the level before`)
  for (const id of l.items) {
    if (!tier[id]) wrong.push(`${at}: no item ${id}`)
    if (at < start[tier[id]]) wrong.push(`${at}: ${id} is tier ${tier[id]}, from level ${start[tier[id]]}`)
  }
  for (const id of l.items.slice(0, l.places)) sure[id] = (sure[id] || 0) + 1
  console.log(String(at).padStart(3), `${(odds * 100).toFixed(0)}% each`.padEnd(9), l.items.map(id => id + tier[id]).join(' '))
})
for (const id in tier) {
  if (tier[id] === 1 && !levels.slice(0, 8).some(l => l.items.includes(id))) wrong.push(`${id}: not in the first 8 levels`)
}
console.log('sure from first wins:', Object.entries(sure).map(([id, n]) => `${id} ${n}`).join(', '))
console.log(wrong.length ? 'WRONG\n' + wrong.join('\n') : 'all as the rules say')
process.exitCode = wrong.length ? 1 : 0
