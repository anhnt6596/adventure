// The bag: what is held, in the order chosen at the left, and all about the one picked at the right. It opens on the first of the list.
(() => {
  // What more is held than the map's sample items; one without a picture yet shows its name.
  const more = [['biscuit','Bánh Xương',1,6],['bell','Chuông Nhỏ',1,3],['leash','Dây Dắt',1,2],['stick','Cành Cây',1,9],['goggles','Kính Bơi',2,1],
    ['whistle','Còi',2,2],['torch','Đèn Pin',2,1],['compass','La Bàn',2,3],['sausage','Xúc Xích',2,1],['cap','Mũ Lưỡi Trai',2,2],['shield','Khiên Gỗ',3,1],
    ['helmet','Mũ Sắt',3,2],['gloves','Găng Da',3,1],['potion','Bình Thuốc',3,1],['map','Bản Đồ Kho Báu',3,1],['goldbone','Xương Vàng',4,1],['crown','Vương Miện',4,1]]
  const items = stageData.items
  for (const [id,name,tier,have] of more) items[id] = {name:[name],tier,have,drops:tier===1 ? ['2-3','2-5'] : [],plain:true}
  items.ball.have = 4; items.bone.have = 2; items.frisbee.have = 1
  // Which cards want it for their next color.
  const wanted = {bone:['bone_basher','bone_slinger'],ball:['bone_slinger'],boots:['reel_pup'],biscuit:['bone_basher','ground_slam','reel_pup'],compass:['ground_slam']}

  const page = document.querySelector('.bag'), list = page.querySelector('.held'), about = page.querySelector('.about')
  const sort = page.querySelector('select')
  let picked = null
  const tile = (id,count,extra='') => items[id].plain
    ? `<button class="prize item tier${items[id].tier} ${extra}" data-item="${id}"><em>${items[id].name[0]}</em>${count===''?'':`<span>${count}</span>`}</button>`
    : itemTile(id,count,extra)

  function held() {
    const orders = {tier:(a,b) => items[a].tier-items[b].tier,count:(a,b) => items[b].have-items[a].have}
    return Object.keys(items).filter(id => items[id].have>0).sort(orders[sort.value])
  }
  function draw() {
    list.innerHTML = held().map(id => tile(id,items[id].have,id===picked ? 'picked' : '')).join('')
  }
  function tell() {
    const item = items[picked]
    const who = (wanted[picked] || []).map(id => `<button data-card="${id}"><img src="img/${id}.png" alt=""></button>`).join('')
    const places = item.drops.filter(stageData.open).slice(-2).reverse().map(place => `<div class="item-place">${stageWheel.stampIcon(stageData.stage(place).chapter)}
      <strong>${place}</strong><button class="b blue" data-place="${place}">Tới</button></div>`)
    const parts = Object.entries(item.recipe || {}), enough = parts.every(([id,n]) => items[id].have>=n)
    const recipe = parts.length ? `<div class="sheet-label">Ghép từ</div><div class="item-parts">${parts.map(([id,n]) => tile(id,items[id].have+'/'+n,items[id].have<n ? 'lack' : '')).join('')}
      <button class="b ${enough ? '' : 'dull'}" data-craft ${enough ? '' : 'disabled'}>Ghép<span><img src="icons/coin.svg" alt="">${item.coins}</span></button></div>` : ''
    about.innerHTML = `<div class="top">${tile(picked,'')}<div><h1>${item.name[0]}</h1><p>Đang có <b>${item.have}</b></p><p>Máu và sát thương</p><p><b>+${item.tier*2}%</b></p></div></div>
      <div class="sheet-label">Quân đang cần</div>${who ? `<div class="who">${who}</div>` : '<p class="none">Chưa quân nào cần.</p>'}
      ${places.length ? '<div class="sheet-label">Rơi ở</div>'+places.slice(0,parts.length ? 1 : 2).join('') : ''}${recipe}
      ${places.length || recipe ? '' : '<div class="sheet-label">Rơi ở</div><p class="none">Chưa có màn nào rơi món này.</p>'}`
  }
  function pick(id) {
    picked = id
    list.querySelectorAll('.prize').forEach(t => t.classList.toggle('picked',t.dataset.item===id))
    tell()
  }
  // Another order starts at its top, with its first one picked.
  function redo() {
    picked = null
    draw()
    list.scrollTop = 0
    const first = list.querySelector('.prize')
    about.hidden = !first
    if (first) pick(first.dataset.item)
  }
  sort.onchange = redo
  list.onclick = e => { const at = e.target.closest('.prize'); if (at) pick(at.dataset.item) }
  about.onclick = e => {
    const card = e.target.closest('[data-card]')
    if (card) goPage('card-detail',`&card=${entries.findIndex(entry => entry.portrait===card.dataset.card)}&tab=gear`)   // where the item goes in
    const part = e.target.closest('.item-parts .prize'), place = e.target.closest('[data-place]')
    if (part) pick(part.dataset.item)
    if (place) goPage('stage-map',`&stage=${place.dataset.place}&item=${picked}`)
    if (!e.target.closest('[data-craft]')) return
    for (const [id,n] of Object.entries(items[picked].recipe)) items[id].have -= n
    items[picked].have++
    draw()
    tell()
  }
  page.querySelector('.cornerback').onclick = () => goPage('back')
  enableDragScroll(list)
  redo()
})()
