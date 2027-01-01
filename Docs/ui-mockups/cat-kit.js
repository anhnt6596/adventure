// A recipe contains only independent art choices. The cat base, its road and the ship never vary.
const CatKit = (() => {
  const shapes = {bay:{label:'Bến Cá',broken:true,noSeaRocks:true,harbour:{length:10,head:true,stalls:2}}, ...CatShapes,dream:CatDream,magic:CatMagic,cube:CatCube,karst:CatKarst,tiny:CatTiny,halong:CatHalong,mekong:CatMekong,basalt:CatBasalt};
  // grass, soil, cliff, sand, stone, paving, canopy, shade
  const soils = {
    lime: ['Đồi nắng',0x99d957,0xb86639,0xc88757,0xffdf94,0xffe2b7,0xe69264,0x50bd55,0x137b58],
    jade: ['Bờ ngọc',0x60ca93,0x955538,0x997666,0xffdc9c,0xe9e2ce,0xe58c78,0x26ac85,0x09607a],
    dune: ['Cát mật',0xe7be69,0xc47043,0xdf904d,0xffedb1,0xffdf9d,0xc9734b,0x76bf49,0x167361],
    dusk: ['Đá tím',0x789583,0x724451,0x695878,0xffc494,0xdfc4b2,0xb97567,0x279883,0x184363],
    snow: ['Tuyết trắng',0xeaf4fb,0x8aa4c2,0x7088ad,0xf6ecd8,0xdde7f0,0xa8b9d0,0x62b8a0,0x23707a],
    autumn: ['Thu vàng',0xdcb24c,0x984c2b,0xa9653e,0xffe0a2,0xf2dcb4,0xc8744a,0xe5822f,0xa4401f],
    candy: ['Kẹo hồng',0xffb5cd,0xa65f3e,0xd49862,0xfff0d2,0xfff1e8,0xf48bab,0x86dbbf,0x3a9d94],
    lavender: ['Oải hương',0xb49adf,0x65467f,0x826da3,0xffe2c9,0xe9def1,0xbf90c6,0x6fc59d,0x2b7b74],
    lava: ['Núi lửa',0x625e6b,0x8c3524,0x463b48,0xa6958f,0xb9a9a6,0xa34a34,0x5f8f55,0x2f5148],
    fresh: ['Cỏ non',0xb9ea78,0xcf8d58,0xdba675,0xffefbd,0xfff0d2,0xf2b78c,0x86d868,0x3fa866]
  };
  const paints = {
    coral:['Ngói son',0xf44936,0x982535,0xffebbe],
    berry:['Mâm xôi',0xee4254,0x822443,0xfff2d0],
    teal:['Lam ngọc',0x078f99,0x17436a,0xfff2cb],
    plum:['Đỏ rượu',0xb92247,0x452449,0xffdfac]
  };
  const waters = {
    lagoon:['Đầm xanh',0x49e7ce,0x0bace2,0x0864ae],
    reef:['Rạn ngọc',0x74ffd8,0x19c2ba,0x005683],
    ocean:['Biển sâu',0x85eafa,0x388fdc,0x233777]
  };
  // Last: the cat base, by its place in CatForts.names (none: the first).
  const presets = [
    ['01 · Bến Cá','bay','citrus','tile','lime','coral','lagoon'],
    ['02 · Vịnh Trăng','cove','sakura','harbor','jade','berry','reef'],
    ['03 · Sống Núi','ridge','oasis','egypt','dune','teal','lagoon'],
    ['04 · Quần đảo','chain','palm','harbor','jade','coral','lagoon'],
    ['Boss · Thành Móng Vuốt','boss','pine','tile','dusk','plum','ocean',3],
    ['05 · '+CatDream.label,'dream','cotton','plush','dusk','berry','lagoon'],
    ['06 · '+CatMagic.label,'magic','citrus','mushroom','jade','plum','reef'],
    ['07 · '+CatCube.label,'cube','citrus','toy','lime','teal','ocean'],
    ['08 · '+CatKarst.label,'karst','bamboo','tile','jade','coral','reef'],
    ['09 · '+CatTiny.label,'tiny','citrus','coast','fresh','coral','lagoon',8],
    ['10 · '+CatHalong.label,'halong','pine','harbor','jade','coral','reef'],
    ['11 · '+CatMekong.label,'mekong','palm','harbor','lime','coral','reef'],
    ['12 · '+CatBasalt.label,'basalt','pine','coast','lime','coral','lagoon']
  ];
  const fields = ['shape','tree','home','soil','paint','water'], sets = [shapes,CatFlora,CatHomes,soils,paints,waters];
  const url=new URL(location.href), get=id=>document.getElementById(id);
  const presetDefaults=presets.find(row=>row[1]===url.searchParams.get("preset"))||presets[0];
  const choice=fields.map((key,i)=>{
    const v=url.searchParams.get(key);
    return Object.hasOwn(sets[i],v)?v:presetDefaults[i+1];
  });
  const held = new Set((url.searchParams.get('lock')||'').split(',').filter(k=>fields.includes(k)));
  function go(values){
    url.searchParams.delete("preset");
    if(held.size) url.searchParams.set('lock',[...held].join(','));
    else url.searchParams.delete('lock');
    fields.forEach((key,i)=>url.searchParams.set(key,values[i]));
    location.assign(url.href);
  }
  const boss=choice[0]==='boss';
  const selected=()=>fields.map(k=>get(k).value);
  const preset=get('preset');
  presets.forEach(([name,...v],i)=>{
    preset.add(new Option(name,i));
    if(choice.every((x,j)=>v[j]===x)) preset.value=i;
  });
  preset.onchange=()=>{held.clear();go(presets[preset.value].slice(1,7))};
  const free=i=>!held.has(fields[i]) && (i!==0 || get('shape').value!=='boss');
  const updateMix=()=>{get('mix').disabled=get('roll').disabled=!sets.some((_,i)=>free(i));};
  get('roll').onclick=get('mix').onclick=()=>{
    const current=selected();
    let next;
    do {
      next=sets.map((set,i)=>{
        if(!free(i)) return current[i];
        // Rare landscapes share one fifth of unlocked shape rolls.
        const rare=i===0 && Math.random()<.2;
        const keys=Object.keys(set).filter(k=>i!==0 || (k!=='boss' && [CatDream,CatMagic,CatCube].includes(set[k])===rare));
        return keys[Math.floor(Math.random()*keys.length)];
      });
    } while(next.every((v,i)=>current[i]===v));
    go(next);
  };
  for(const [i,key] of fields.entries()){
    const select=get(key);
    for(const [k,item] of Object.entries(sets[i])) select.add(new Option(item.label||item[0],k));
    select.value=choice[i];
    select.onchange=updateMix;
    const lock=document.createElement('input');
    lock.type='checkbox';
    lock.checked=held.has(key);
    lock.title='Giữ '+select.parentElement.firstChild.textContent.toLowerCase()+' khi trộn';
    lock.setAttribute('aria-label',lock.title);
    lock.onchange=()=>{
      if(lock.checked) held.add(key); else held.delete(key);
      updateMix();
    };
    select.parentElement.append(lock);
  }
  updateMix();
  get('apply').onclick=()=>go(selected());
  // Each island's village starts at another house of its set.
  // The sea's level, the ground being 0: where the ship floats as big as the battle has her (ship-model.js: 0.22 of her hold's width, 6, under her deck).
  return {boss, sea:-.9, fort:presets.find(row=>row[1]===choice[0])[7]||0, village:Object.keys(shapes).indexOf(choice[0]), shape:shapes[choice[0]], flora:CatFlora[choice[1]], home:CatHomes[choice[2]], colors:[...soils[choice[3]].slice(1,7),...paints[choice[4]].slice(1),...soils[choice[3]].slice(7)], water:waters[choice[5]].slice(1)};
})();
