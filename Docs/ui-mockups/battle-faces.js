const battleFaces = (() => {
  const art = {
    '💣':['bomber',4], '🐾':['mob',10], '🌰':['peadog',10], '🏰':['mobcamp',0],
    '🎯':['poisonarrow',0], '🗼':['arrow',20], '🧱':['barrier',5], '🦴':['giantbone',0],
    '🔥':['artillery',2], '🐕':['wizard',15]
  }
  const available = collection.filter(entry => !entry.locked).map(entry => {
    const [id,cost] = art[entry.f] || [entry.portrait,entry.cost]
    const portrait = id==='wizard' ? 'wizard_pup' : entry.portrait
    const image = portrait ? 'img/'+portrait+'.png' : '../../Assets/_Project/Resources/CardPortraits/'+id+'.png'
    const titles = id==='wizard' ? ['Pháp Sư Tím','Violet Mage'] : id==='artillery' ? ['Pháo Kích','Artillery'] : [entry.title,entry.english]
    return {...entry,portrait,id,cost,image,titles}
  })
  function face(entry) {
    const holder = document.createElement('div')
    holder.innerHTML = card(entry,available.indexOf(entry))
    const image = new Image()
    image.src = entry.image
    image.alt = ''
    image.draggable = false
    image.className = 'card-portrait'
    if (!entry.portrait) image.classList.add('model-art')
    holder.querySelector('.fig').replaceWith(image)
    return holder.firstElementChild
  }
  return { available, face }
})()
