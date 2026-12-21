const adm = [
  {f:'🐕', g:1, lv:6, r:2, gr:'G'}, {f:'🦮', g:0, lv:3, r:1, gr:'W'},
  {locked:true, f:'🐩', st:1, sh:4}, {locked:true, f:'🐺', st:2, sh:13}, {locked:true, f:'🐕‍🦺', st:1, sh:0},
];
const cards = [
  {f:'🐶',cost:3,g:2,lv:7,r:3,gr:'B1'}, {f:'🏹',cost:4,g:1,lv:5,r:2,gr:'G'}, {f:'🛡️',cost:5,g:1,lv:5,r:2,gr:'G1'}, {f:'⛏️',g:1,lv:4,r:2,gr:'G'},
  {f:'💣',cost:6,g:3,lv:9,r:4,gr:'P'}, {f:'🗼',cost:4,g:0,lv:3,r:1,gr:'W'}, {f:'🧱',cost:2,g:0,lv:2,r:1,gr:'W'}, {f:'🐕',cost:2,g:2,lv:6,r:3,gr:'B'},
  {f:'🦴',cost:3,g:1,lv:4,r:2,gr:'G'}, {f:'🐾',cost:1,g:0,lv:2,r:1,gr:'W'}, {f:'🔥',cost:5,g:4,lv:11,r:5,gr:'O'}, {f:'🌰',cost:3,g:0,lv:1,r:1,gr:'W'},
  {f:'🏰',cost:7,g:2,lv:6,r:2,gr:'B'}, {f:'🎯',cost:4,g:1,lv:3,r:1,gr:'G'},
];
const locked = ['🐲','🦅','🐻','🦊','🐘','🦏','🐍','🦂','🐊','🦍'].map((f, i) => ({locked:true, f, cost:3 + i % 4, st:[1,2,1,3,1,1,2,3,1,2][i], sh:[7,12,0,30,2,9,0,41,0,6][i]}));
locked.push({locked:true, f:'🦄', cost:4, st:2, sh:20});
// a locked card unlocks straight at its start star, for that star's shards only (PROGRESSION.md)
const STAR_SHARDS = [10, 20, 50, 100, 150, 200];
const need = c => STAR_SHARDS[c.st - 1];
const shown = list => list.filter(c => !c.locked || c.sh > 0);
// default order: owned by rank, then color (with its sub-step), then level, highest first;
// locked after them, the ones closest to unlocking (fewest shards still needed) first
const colorRank = c => c.g * 10 + (+c.gr.slice(1) || 0);
const byDefault = (a, b) => a.locked !== b.locked ? (a.locked ? 1 : -1)
  : a.locked ? (need(a) - a.sh) - (need(b) - b.sh)
  : b.r - a.r || colorRank(b) - colorRank(a) || b.lv - a.lv;
const sorted = list => shown(list).sort(byDefault);
const admirals = sorted(adm);
const collection = sorted([...cards, ...locked]);
const names = {
  '🐩':'Đô đốc Bông','🐕':'Cún Trinh Sát','💣':'Cún Đầu Bom','🗼':'Tháp Tên','🧱':'Rào Chắn',
  '🦴':'Xương Khổng Lồ','🐾':'Biệt Đội Đốm','🔥':'Cầu Lửa','🌰':'Pháo Đậu','🏰':'Trại Cún Đốm',
  '🎯':'Mũi Tên Độc','🐲':'Rồng Con','🦅':'Đại Bàng','🦊':'Cáo Đỏ','🐘':'Voi Chiến',
  '🦏':'Tê Giác','🦂':'Bọ Cạp','🦍':'Khỉ Đột','🦄':'Kỳ Lân'
};
const entries = [...admirals,...collection];
const samplesByIcon = {
  '🐶':['bone_basher','Cún Phang Xương','Bone Basher',10],
  '🏹':['bone_slinger','Cún Liệng Xương','Bone Slinger',12],
  '🛡️':['ground_slam','Cún Nện Đất','Ground Pounder',20],
  '⛏️':['reel_pup','Cún Giật Cần','Reel Pup',5]
};
const admiralIcons = {
  '🐕':['admiral_bang','Bang Chủ','Guild Master'],
  '🦮':['admiral_frost','Bà Sương','Lady Frost'],
  '🐺':['admiral_chief','Tù Trưởng','Chieftain']
};
const englishNames = {
  '🐩':'Fluffy','🐕':'Scout Pup','💣':'Bomb Head','🗼':'Arrow Tower','🧱':'Barrier','🦴':'Giant Bone',
  '🐾':'Spot Squad','🔥':'Fireball','🌰':'Pea Cannon','🏰':'Spot Camp','🎯':'Poison Arrow','🐲':'Baby Dragon',
  '🦅':'Eagle','🦊':'Red Fox','🐘':'War Elephant','🦏':'Rhino','🦂':'Scorpion','🦍':'Gorilla','🦄':'Unicorn'
};
for (const entry of entries) {
  const portrait = (admirals.includes(entry) ? admiralIcons : samplesByIcon)[entry.f];
  entry.portrait = portrait?.[0];
  entry.title = portrait?.[1] ?? names[entry.f];
  entry.english = portrait?.[2] ?? englishNames[entry.f];
  entry.cost = portrait?.[3] ?? entry.cost;
  entry.rank = entry.r ?? entry.st;
  entry.target = entry.locked ? need(entry) : STAR_SHARDS[entry.r];
  entry.count = entry.sh ?? (entry.lv * 7 + entry.r * 3) % entry.target;
  if (entry.portrait === 'bone_basher') entry.count = 34;
}

const W = ['w-grass','w-sand','w-snow','w-night'];
function card(c, i, cls = '') {
  if (c.locked) return `<div class="cell locked ${cls}"><div class="tc">${c.cost ? `<div class="meat"><img class="outer" src="icons/meat-outer.svg"><img src="icons/meat.svg"><span>${c.cost}</span></div>` : ''}<div class="art ${W[i % 4]}"><div class="fig">${c.f}</div></div><div class="dots">${'<div class="dot"></div>'.repeat(c.st)}</div><img class="lock" src="icons/lock.svg">${c.sh >= need(c) ? '<div class="unlock">MỞ KHÓA</div>' : `<div class="shard"><i style="width:${c.sh / need(c) * 100}%"></i><span>${c.sh}/${need(c)}</span></div>`}</div></div>`;
  const dots = '<div class="dot"></div>'.repeat(c.r);
  return `<div class="cell ${cls}"><div class="tc g${c.g}">${c.cost ? `<div class="meat"><img class="outer" src="icons/meat-outer.svg"><img src="icons/meat.svg"><span>${c.cost}</span></div>` : ''}<div class="art ${W[i % 4]}"><div class="fig">${c.f}</div><div class="lv">${c.lv}</div></div><div class="dots">${dots}</div><div class="grade">${c.gr}</div></div></div>`;
}
