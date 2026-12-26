(() => {
  if (!document.documentElement.dataset.skin) return
  const selected = Number(new URLSearchParams(location.search).get('card') ?? -1)
  const params = new URLSearchParams(location.search)
  const tip = params.get('tip')
  const baseIndex = entries.findIndex(entry => entry.portrait === 'bone_basher')
  const colors = ['#eee','#5fd35a','#4a9cff','#b36bff','#ff9a2e']
  document.addEventListener('DOMContentLoaded',() => {
    if (params.get('tab')==='gear') document.querySelector('.stage .tab[data-t=gear]').click()
    if (tip) {
      document.body.classList.add('tip-detail')
      const first = document.querySelector('.stage')
      first.classList.add('tip-card')
      if (params.has('energy') && params.has('maximum'))
        first.querySelector('.cur .pill .v').textContent = params.get('energy')+'/'+params.get('maximum')
      if (tip === 'gear' || tip === 'promote') first.querySelector('.tab[data-t=gear]').click()
      if (tip === 'promote') {
        for (const slot of first.querySelectorAll('.slot:not(.on)')) {
          slot.onclick = null
          slot.className = 'slot on'
          slot.querySelector('.act').remove()
        }
        const gear = first.querySelector('.tp[data-t=gear]')
        gear.insertAdjacentHTML('beforeend','<div class="b green wide hype">THĂNG BẬC</div>')
        document.querySelector('.detail-language').dispatchEvent(new Event('change'))
      }
      if (tip === 'rank') {
        first.querySelector('.bar i').style.width = '100%'
        first.querySelector('.bar span').textContent = '100/100'
        first.querySelector('.rankbox').insertAdjacentHTML('beforeend','<div class="b green hype">NÂNG SAO</div>')
      }
      if (params.get('lang') === 'en') document.querySelector('.detail-language').click()
    }
    document.querySelectorAll('.stage').forEach((stage,stageIndex) => {
      const find = selector => stage.querySelector(selector)
      const base = stageIndex === 2 ? entries.findIndex(entry => entry.f === '🎯') : baseIndex
      let index = !stageIndex && entries[selected] ? selected : base
      const title = find('.title')
      const unit = find('.unit')
      const stars = find('.bigstars')
      const bar = find('.rankbox .bar')
      const grade = find('.gradewm')
      const background = find('.modelbg')
      const original = [title,unit,stars,bar,grade].map(node => [node,[...node.childNodes]])
      const color = background.style.getPropertyValue('--fr')
      const stats = document.createElement('div')
      stats.className = 'nav-stats'
      find('.tp[data-t=lv]').prepend(stats)
      const previewUpgrade = document.createElement('button')
      previewUpgrade.className = 'b green wide preview-upgrade'
      find('.tp[data-t=lv]').append(previewUpgrade)
      const levels = entries.map(entry => entry.lv)
      previewUpgrade.onclick = () => {
        if (levels[index] < PLAYER_LV) levels[index]++
        render()
      }
      function arrow(step) {
        const button = document.createElement('button')
        button.className = 'b blue card-step '+(step < 0 ? 'previous' : 'next')
        button.innerHTML = '<svg viewBox="0 0 32 32" aria-hidden="true"><path d="M11 5l11 11-11 11" stroke="white" stroke-width="6" fill="none" stroke-linecap="round" stroke-linejoin="round"/></svg>'
        button.onclick = () => {
          if (!entries[index+step]) return
          cancelHold()
          index += step
          find('.scroll').scrollTop = 0
          find('.bubble')?.classList.remove('show')
          render()
        }
        stage.append(button)
        return button
      }
      const previous = arrow(-1)
      const next = arrow(1)
      function render() {
        const english = stage.lang === 'en'
        const label = (vi,en) => english ? en : vi
        previous.hidden = index === 0
        next.hidden = index === entries.length-1
        previous.ariaLabel = label('Thẻ trước','Previous card')
        next.ariaLabel = label('Thẻ tiếp theo','Next card')
        stage.classList.toggle('preview-card',index !== base)
        previewUpgrade.hidden = index === base || entries[index].locked || levels[index] >= PLAYER_LV
        if (index === base) {
          for (const [node,children] of original) node.replaceChildren(...children)
          title.firstChild.textContent = label(entries[base].title,entries[base].english).toUpperCase()
          if (find('.tcost b')) find('.tcost b').textContent = entries[base].cost
          background.style.setProperty('--fr',color)
          return
        }
        const entry = entries[index]
        previewUpgrade.innerHTML = label('NÂNG CẤP','LEVEL UP')+`<span class="price"><img src="icons/coin.svg">${levels[index]*50}</span>`
        const name = label(entry.title,entry.english)
        title.textContent = name.toUpperCase()
        if (entry.cost) title.insertAdjacentHTML('beforeend',`<span class="tcost"><img src="icons/meat.svg"><b>${entry.cost}</b></span>`)
        unit.classList.toggle('locked-preview',!!entry.locked)
        unit.innerHTML = entry.portrait ? `<img class="nav-portrait" src="img/${entry.portrait}.png" alt="${name}">` : entry.f
        background.style.setProperty('--fr',colors[entry.g] || '#a6a5ad')
        grade.textContent = entry.gr || ''
        stars.innerHTML = '<i class="on"></i>'.repeat(entry.rank)
        bar.innerHTML = `<i style="width:${Math.min(100,100*entry.count/entry.target)}%"></i><span>${entry.count}/${entry.target}</span>`
        const values = [
          [label('Cấp','Level'),entry.locked ? label('Chưa mở','Locked') : levels[index]],
          [label('Nhóm','Group'),admirals.includes(entry) ? label('Đô đốc','Admiral') : label('Thẻ bài','Card')],
          [label('Sao','Stars'),entry.rank],
          [label('Mảnh thẻ','Shards'),entry.count+' / '+entry.target]
        ]
        stats.innerHTML = values.map(([key,value]) => `<div class="stat"><span class="sn">${key}</span><span class="sv">${value}</span></div>`).join('')
      }
      let timer
      let pointer = null
      function cancelHold() {
        clearTimeout(timer)
        pointer = null
      }
      for (const upgrade of stage.querySelectorAll('.tp[data-t=lv] .wide')) {
        let suppressClick = false
        const repeat = () => {
          if (pointer === null || upgrade.hidden || !upgrade.classList.contains('green')) return cancelHold()
          upgrade.click()
          timer = setTimeout(repeat,160)
        }
        upgrade.addEventListener('pointerdown',event => {
          if (!event.isPrimary || event.button !== 0) return
          suppressClick = false
          if (!upgrade.classList.contains('green')) return
          upgrade.setPointerCapture(event.pointerId)
          pointer = event.pointerId
          suppressClick = true
          upgrade.click()
          timer = setTimeout(repeat,400)
        })
        upgrade.addEventListener('click',event => {
          if (suppressClick && event.detail) event.stopImmediatePropagation()
        },true)
        upgrade.addEventListener('pointermove',event => {
          const rect = upgrade.getBoundingClientRect()
          if (event.pointerId === pointer && (event.clientX < rect.left || event.clientX > rect.right ||
            event.clientY < rect.top || event.clientY > rect.bottom)) cancelHold()
        })
        for (const type of ['pointerup','pointercancel','lostpointercapture'])
          upgrade.addEventListener(type,event => { if (event.pointerId === pointer) cancelHold() })
        window.addEventListener('blur',cancelHold)
        document.addEventListener('visibilitychange',cancelHold)
        find('.tabs').addEventListener('click',cancelHold)
        find('.menu').addEventListener('pointerdown',cancelHold)
      }
      find('.cornerback').onclick = () => {
        cancelHold()
        if (tip) return parent.postMessage({closeTip:true},'*')
        if (parent !== window) parent.postMessage({page:'deck'},'*')
        else location.href = 'deck.html?skin='+document.documentElement.dataset.skin
      }
      document.querySelector('.detail-language').addEventListener('click',render)
      render()
    })
  })
})()
