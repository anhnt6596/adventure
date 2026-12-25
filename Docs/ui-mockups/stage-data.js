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
  const items = {
    bone:{name:['Xương Gặm','Chew Bone'],tier:1,have:1,drops:['1-8','2-1','2-6']},
    ball:{name:['Bóng Tennis','Tennis Ball'],tier:1,have:4,drops:['1-9','2-2','2-7']},
    slipper:{name:['Dép Bị Gặm','Chewed Slipper'],tier:1,have:2,drops:['1-7','2-3','2-6']},
    bowl:{name:['Bát Ăn','Food Bowl'],tier:1,have:0,drops:['1-6','2-4','2-5']},
    frisbee:{name:['Đĩa Bay','Frisbee'],tier:2,have:0,drops:[],recipe:{bone:2,ball:1},coins:100},
    boots:{name:['Ủng Đi Mưa','Rain Boots'],tier:2,have:1,drops:['2-4'],recipe:{slipper:2,bowl:1},coins:100}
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
