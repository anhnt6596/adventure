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
    <img src="icons/${id}.svg" alt="">${count===''?'':`<span>${count}</span>`}</button>`
}

// One item: how many are held, where it drops, and what it is made of. A part opens in the same popup; the X leads back.
// go(stage, item): to that stage on the map.
window.openItemPopup = (stage,{id,english=false,go,changed}) => {
  const text = (vi,en) => english ? en : vi
  const trail = [id]
  let sheet
  function draw() {
    sheet?.layer.remove()
    const key = trail.at(-1)
    const item = stageData.items[key]
    const places = item.drops.filter(stageData.open).slice(-2).reverse().map(place => {
      const at = stageData.stage(place)
      return `<div class="item-place">${stageWheel.stampIcon(at.chapter)}
        <strong>${place}</strong>
        <button class="b blue" data-place="${place}">${text('Tới','Go')}</button></div>`
    }).join('')
    const parts = Object.entries(item.recipe || {})
    const enough = parts.every(([part,count]) => stageData.items[part].have>=count)
    const rich = stageData.wallet.coins>=item.coins
    const recipe = parts.length ? `<div class="sheet-label">${text('Ghép từ','Made from')}</div><div class="item-parts">
      ${parts.map(([part,count]) => {
        const have = stageData.items[part].have
        return itemTile(part,have+'/'+count,have<count?'lack':'')
      }).join('')}
      <button class="b ${enough?'':'dull'}" data-craft ${enough?'':'disabled'}>${text('Ghép','Craft')}
        <span class="${rich?'':'lack'}"><img src="icons/coin.svg" alt="">${item.coins}</span></button></div>` : ''
    const drops = places ? `<div class="sheet-label">${text('Rơi ở','Drops at')}</div>${places}` : ''
    sheet = openSheet(stage,{
      title:text(...item.name),name:'item-sheet',
      back:trail.length>1 && (() => { trail.pop(); draw() }),
      body:`<div class="sheet-body"><div class="item-main">
        <div class="prize item tier${item.tier}"><img src="icons/${key}.svg" alt=""></div>
        <p>${text('Đang có','Owned')}: <b>${item.have}</b></p>
        <p>${text('Máu và sát thương','Health and damage')} <b>+${item.tier*2}%</b></p></div>
        <div class="item-ways">${drops}${recipe}${drops||recipe?'':`<p class="item-none">${text('Chưa có màn nào rơi món này.','No open stage drops this yet.')}</p>`}</div></div>`
    })
    sheet.layer.addEventListener('click',event => {
      const place = event.target.closest('[data-place]')
      const part = event.target.closest('[data-item]')
      if (place) { sheet.close(); go(place.dataset.place,key) }
      else if (part) { trail.push(part.dataset.item); draw() }
      else if (event.target.closest('[data-craft]') && enough && rich) {
        for (const [part,count] of parts) stageData.items[part].have -= count
        stageData.wallet.coins -= item.coins
        item.have++
        changed?.()
        draw()
      }
    })
  }
  draw()
}
