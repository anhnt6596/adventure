// Sample chapters, stages and items for the map, stage popup, item popup and results.
const stageData = (() => {
  const chapters = [
    ['Bến Cá','Fish Pier'],['Vịnh Trăng','Moon Cove'],['Sống Núi','Ridgeback'],['Quần Đảo','Archipelago'],
    ['Đảo Đá Vôi','Limestone Isle'],['Đảo Nấm','Mushroom Isle'],['Đảo Mây','Cloud Isle'],['Đảo Sen','Lotus Isle'],
    ['Đảo Khối','Cube Isle'],['Đảo Pha Lê','Crystal Isle'],['Đảo Lửa','Fire Isle'],['Thành Miêu Vương','Cat King\'s Keep']
  ]
  const Boss = 9   // a chapter's last stage: eight round the wheel, then the boss at its hub
  // Stars won, chapter by chapter; the first stage without any is the furthest one open.
  const stars = [[3,3,3,3,2,3,3,3,3],[3,3,2,3,3,3,0,0,0]]
  // Dropped by: "chapter-stage". Recipe: parts and how many of each.
  // As the game has them: gives, the first more than the second; art, whether its icon is drawn yet.
  const list = [   // id, names, tier, held, gives, made of (two of the first, one of the second), dropped by
    ['bone','Xương Gặm','Chew Bone',1,2,'D','','1-8 2-1 2-6'],['ball','Bóng Tennis','Tennis Ball',1,4,'S','','1-9 2-2 2-7'],
    ['slipper','Dép Bị Gặm','Chewed Slipper',1,2,'A','','1-7 2-3 2-6'],['bowl','Bát Ăn','Food Bowl',1,0,'H','','1-6 2-4 2-5'],
    ['biscuit','Bánh Xương','Bone Biscuit',1,6,'H D','','1-5 2-3'],['bell','Chuông Nhỏ','Little Bell',1,3,'M','','1-4 2-2'],
    ['leash','Dây Dắt','Leash',1,2,'H A','','1-3 2-5'],['stick','Cành Cây','Stick',1,9,'D S','','1-2 2-1'],
    ['frisbee','Đĩa Bay','Frisbee',2,1,'S','ball stick',''],['boots','Ủng Đi Mưa','Rain Boots',2,1,'A','slipper leash','2-4'],
    ['goggles','Kính Bơi','Swim Goggles',2,1,'H D','biscuit bowl','2-5'],['whistle','Còi','Whistle',2,2,'M','bell bowl','2-3'],
    ['torch','Đèn Pin','Flashlight',2,1,'D','bone stick','2-6'],['compass','La Bàn','Compass',2,3,'D S','stick bone',''],
    ['sausage','Xúc Xích','Sausage',2,1,'H','bowl biscuit',''],['cap','Mũ Lưỡi Trai','Baseball Cap',2,2,'H A','leash slipper',''],
    ['shield','Khiên Gỗ','Wooden Shield',3,1,'A','boots cap',''],['helmet','Mũ Sắt','Iron Helmet',3,1,'H A','cap boots',''],
    ['gloves','Găng Da','Leather Gloves',3,1,'S','frisbee compass',''],['potion','Bình Thuốc','Potion',3,1,'H','sausage goggles',''],
    ['map','Bản Đồ Kho Báu','Treasure Map',3,1,'D S','compass torch',''],['horn','Tù Và','Horn',3,0,'H D','goggles sausage',''],
    ['goldbone','Xương Vàng','Golden Bone',4,1,'H D','horn potion',''],['crown','Vương Miện','Crown',4,1,'H A','helmet shield','']]
  const items = {}
  for (const [id,vi,en,tier,have,gives,made,drops] of list) {
    const [two,one] = made.split(' '), stats = gives.split(' ')
    const n = stats.length===1 ? [[1.5,2,2.5,3][tier-1]] : [[1,1,1.5,1.5][tier-1],[.5,1,1,1.5][tier-1]]
    items[id] = {name:[vi,en],tier,have,drops:drops ? drops.split(' ') : [],art:['bone','ball','slipper','bowl','frisbee','boots'].includes(id),
      gives:stats.map((stat,i) => [stat,stat==='M' ? n[i]*2 : n[i]]),...(made && {recipe:{[two]:2,[one]:1},coins:[0,0,100,300,800][tier]})}
  }
  const cats = ['StickCat','FatCat','ArmoredCat','NinjaCat','BombCat','SamuraiCat','WizardCat']
  const wallet = {energy:48,maximum:71,coins:1250,gems:185}
  const open = id => {
    const [c,s] = id.split('-').map(Number)
    return !!stars[c-1] && (s===1 || stars[c-1][s-2]>0)
  }
  const starsOf = id => {
    const [c,s] = id.split('-').map(Number)
    return stars[c-1]?.[s-1] || 0
  }
  function stage(id) {
    const [c,s] = id.split('-').map(Number)
    const boss = s===Boss
    const drops = Object.keys(items).filter(key => items[key].drops.includes(id))
    return {
      id,boss,cost:boss?10:6,
      chapter:c-1,
      rounds:boss?3:s>3?2:1,
      cats:Array.from({length:boss?5:3+s%2},(_,i) => cats[(s+i)%cats.length]),
      drops,chance:drops.length?(boss?1:.5)/drops.length:0,
      shard:s%2===0?'bone_slinger':null,shardChance:.3
    }
  }
  return {Boss,chapters,stars,items,wallet,open,starsOf,stage}
})()
