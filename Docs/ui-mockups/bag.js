// The bag: what is held, in the order chosen at the left. A tap on one opens the item popup.
(() => {
  const items = stageData.items
  const page = document.querySelector('.bag'), list = page.querySelector('.held'), sort = page.querySelector('select')
  function draw() {
    const orders = {tier:(a,b) => items[a].tier-items[b].tier,count:(a,b) => items[b].have-items[a].have}
    list.innerHTML = Object.keys(items).filter(id => items[id].have>0).sort(orders[sort.value]).map(id => itemTile(id,items[id].have)).join('')
  }
  sort.onchange = () => { draw(); list.scrollTop = 0 }
  list.onclick = e => {
    const at = e.target.closest('.prize')
    if (at) openItemPopup(page,{id:at.dataset.item,changed:draw,go:(place,item) => goPage('stage-map',`&stage=${place}&item=${item}`)})
  }
  page.querySelector('.cornerback').onclick = () => goPage('back')
  enableDragScroll(list)
  draw()
})()
