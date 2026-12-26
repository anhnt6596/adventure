// The frame shared by the map's popups. title and body are HTML; back, when given, is where the X leads instead of
// closing; closed runs after it is gone.
window.openSheet = (stage,{title,body,name='',back,closed}) => {
  const layer = document.createElement('div')
  layer.className = 'sheet-overlay '+name
  layer.innerHTML = `<section class="sheet" role="dialog" aria-modal="true">
    <h2>${title}</h2>${body}
    <button class="sheet-close" aria-label="Đóng"></button></section>`
  const close = () => { layer.remove(); closed?.() }
  layer.addEventListener('click',event => {
    event.stopPropagation()
    if (event.target===layer || event.target.closest('.sheet-close')) (back || close)()
  })
  stage.append(layer)
  return {layer,close}
}

window.itemTile = (id,count='',extra='') => {
  const item = stageData.items[id]
  return `<button class="prize item tier${item.tier} ${extra}" data-item="${id}" aria-label="${item.name[0]}">
    ${item.art ? `<img src="icons/${id}.svg" alt="">` : `<em>${item.name[0]}</em>`}${count===''?'':`<span>${count}</span>`}</button>`
}

// All about one item, drawn into box: how many are held, what it gives, where it drops, what it is made of. A tap on a part goes on to it here; the
// way to it stands on top, and a tap on one there goes back.
// go(stage, item): to that stage on the map. changed: something was crafted.
window.itemPanel = (box,{english=false,go,changed}) => {
  const text = (vi,en) => english ? en : vi, items = stageData.items
  const stats = {H:['Máu','Health'],D:['Sát thương','Damage'],A:['Giáp','Armor'],S:['Tốc đánh','Attack speed'],M:['Mana nhận','Mana gain']}
  let way = []
  box.classList.add('item-about')
  function draw() {
    const id = way.at(-1), item = items[id]
    const chain = `<div class="way">${way.map((at,i) => itemTile(at,'',i===way.length-1 ? 'here' : '')).join('<i>›</i>')}</div>`
    const gains = item.gives.map(([stat,n]) => `<p><b>${text(...stats[stat])} +${n.toLocaleString(text('vi-VN','en'))}${stat==='A' ? '' : '%'}</b></p>`).join('')
    const parts = Object.entries(item.recipe || {}), enough = parts.every(([part,n]) => items[part].have>=n), rich = stageData.wallet.coins>=item.coins
    const places = item.drops.filter(stageData.open).slice(parts.length ? -1 : -2).reverse().map(place => `<div class="item-place">${stageWheel.stampIcon(stageData.stage(place).chapter)}
      <strong>${place}</strong><button class="b blue" data-place="${place}">${text('Tới','Go')}</button></div>`).join('')
    const recipe = parts.length ? `<div class="sheet-label">${text('Ghép từ','Made from')}</div><div class="item-parts">${parts.map(([part,n]) => itemTile(part,items[part].have+'/'+n,items[part].have<n ? 'lack' : '')).join('')}
      <button class="b ${enough ? '' : 'dull'}" data-craft ${enough ? '' : 'disabled'}>${text('Ghép','Craft')}<span class="${rich ? '' : 'lack'}"><img src="icons/coin.svg" alt="">${item.coins}</span></button></div>` : ''
    box.innerHTML = `${chain}<div class="top">${itemTile(id)}<div><h1>${text(...item.name)}</h1><p>${text('Đang có','Owned')} <b>${item.have}</b></p>${gains}</div></div>
      ${places ? `<div class="sheet-label">${text('Rơi ở','Drops at')}</div>${places}` : ''}${recipe}
      ${places || recipe ? '' : `<p class="none">${text('Chưa có màn nào rơi món này.','No open stage drops this yet.')}</p>`}`
  }
  box.onclick = event => {
    const id = way.at(-1), item = items[id]
    const part = event.target.closest('.item-parts .prize'), place = event.target.closest('[data-place]')
    const back = [...box.querySelectorAll('.way .prize')].indexOf(event.target.closest('.way .prize'))
    if (place) return go(place.dataset.place,id)
    if (part) way.push(part.dataset.item)
    if (back>=0) way.length = back+1
    if (event.target.closest('[data-craft]') && stageData.wallet.coins>=item.coins) {
      for (const [part,n] of Object.entries(item.recipe)) items[part].have -= n
      stageData.wallet.coins -= item.coins
      item.have++
      if (way.length>1) way.pop()   // a part made leads back to what it is for
      changed?.(id)
    }
    draw()
  }
  return id => { way = [id]; draw() }
}

window.openItemPopup = (stage,{id,english=false,go,changed}) => {
  const sheet = openSheet(stage,{title:english ? 'Equipment' : 'Trang bị',name:'item-sheet',body:'<div class="sheet-body"></div>'})
  itemPanel(sheet.layer.querySelector('.sheet-body'),{english,changed,go:(place,item) => { sheet.close(); go(place,item) }})(id)
}
