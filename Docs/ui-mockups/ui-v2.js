(() => {
  // every page's popups have the one close button, whatever the page's look
  const cross = document.createElement('link')
  cross.rel = 'stylesheet'
  cross.href = 'popup-close.css'
  document.head.append(cross)
  const initial = new URLSearchParams(location.search).get('skin') ||
    (/\/(quests|achievements|celebrations|results|stage-map|endless|energy|combat|bag|wheel)\.html$/.test(location.pathname) ? 'c' : null)
  const skins = ['a','b','c']
  if (!skins.includes(initial)) return
  const root = document.documentElement
  root.dataset.page = location.pathname.split('/').pop().split('.')[0]
  const sheet = document.createElement('link')
  sheet.rel = 'stylesheet'
  sheet.href = 'ui-v2.css'
  document.head.append(sheet)
  function apply(skin) {
    if (!skins.includes(skin)) return
    root.dataset.skin = skin
    for (const icon of document.querySelectorAll('img[src="icons/map.svg"],img[src="icons/sea-chart.svg"]')) {
      icon.src = skin === 'a' ? 'icons/map.svg' : 'icons/sea-chart.svg'
    }
  }
  apply(initial)
  window.goPage = navigate
  function navigate(page,query='') {
    if (parent !== window) parent.postMessage({page,query},'*')
    else if (page === 'back' && history.length > 1) history.back()
    else location.href = (page === 'back' ? 'menu' : page)+'.html?skin='+root.dataset.skin+query
  }
  function refreshNotices(state) {
    for (const value of document.querySelectorAll('.cur .pill .v')) {
      const icon = value.parentElement.querySelector('img')?.getAttribute('src')
      if (icon === 'icons/coin.svg') value.textContent = state.coins.toLocaleString('vi-VN')
      if (icon === 'icons/gem.svg') value.textContent = state.gems.toLocaleString('vi-VN')
    }
    for (const badge of document.querySelectorAll('.quick-ring b')) {
      badge.hidden = !state[badge.dataset.page]
    }
  }
  document.addEventListener('goals-updated',event => {
    refreshNotices(event.detail)
    if (parent !== window) parent.postMessage({goalState:event.detail},'*')
  })
  document.addEventListener('DOMContentLoaded', () => {
    document.querySelector('.goals .cornerback')?.addEventListener('click',() => navigate('back'))
    if (root.dataset.page === 'lobby') {
      const wheel = document.querySelector('[data-lucky-wheel]')
      if (wheel) {
        wheel.style.cursor = 'pointer'
        wheel.addEventListener('click',()=>navigate('wheel'))
        wheel.addEventListener('keydown',e=>{
          if (e.key==='Enter' || e.key===' ') { e.preventDefault(); wheel.click() }
        })
      }
      for (const play of document.querySelectorAll('.bt .go')) {
        play.style.cursor = 'pointer'
        play.addEventListener('click',() => navigate('stage-map','&over=lobby'))
      }
      for (const map of document.querySelectorAll('.bt .map')) {
        map.style.cursor = 'pointer'
        map.addEventListener('click',() => navigate('stage-map'))
      }
    }
    const features = [
      ['cards','Thẻ','deck'], null, ['quest','Nhiệm vụ','quests'], ['bag','Túi đồ','bag'], ['trophy','Thành tựu','achievements'], null
    ]
    for (const trigger of document.querySelectorAll('.stage .b.menu')) {
      const overlay = document.createElement('div')
      overlay.className = 'quick-nav'
      overlay.inert = true
      overlay.innerHTML = '<div class="quick-ring"><img src="icons/bone-plain.svg" alt=""></div>'
      const ring = overlay.firstElementChild
      features.forEach((feature,index) => {
        const angle = index * 2 * Math.PI / features.length
        const item = document.createElement(feature ? 'button' : 'div')
        item.style.setProperty('--dx',Math.sin(angle)*129+'px')
        item.style.setProperty('--dy',-Math.cos(angle)*129+'px')
        ring.append(item)
        if (!feature) {
          item.className = 'empty-slot'
          item.setAttribute('aria-hidden','true')
          return
        }
        const [icon,name,page] = feature
        item.type = 'button'
        if (page) item.addEventListener('click',() => navigate(page))
        item.innerHTML = `<span><img src="icons/menu-${icon}.svg" alt=""></span><small>${name}</small>`
        if (page && page !== 'deck' && page !== 'bag') {
          const badge = document.createElement('b')
          badge.dataset.page = page
          item.firstElementChild.append(badge)
        }
      })
      trigger.closest('.stage').append(overlay)
      // The button opens the ring in its own corner; the island's main house opens it in the middle.
      function toggle(open,middle=false) {
        if (open) overlay.classList.toggle('middle',middle)
        overlay.inert = !open
        overlay.classList.toggle('open',open)
        trigger.setAttribute('aria-expanded',String(open))
      }
      trigger.addEventListener('click',event => {
        if (root.dataset.skin === 'a' && !document.body.classList.contains('goals')) return
        event.stopImmediatePropagation()
        toggle(overlay.inert)
      },true)
      if (root.dataset.page === 'lobby') {
        const house = document.createElement('button')
        house.className = 'main-house'
        house.ariaLabel = 'Nhà chính'
        house.onclick = () => toggle(true,true)
        trigger.closest('.stage').prepend(house)
      }
      overlay.addEventListener('click',event => {
        if (!event.target.closest('.empty-slot')) toggle(false)
      })
      overlay.addEventListener('keydown',event => {
        if (event.key === 'Escape') toggle(false)
      })
    }
  })
  document.addEventListener('DOMContentLoaded', () => apply(root.dataset.skin))
  if (root.dataset.page === 'card-detail') {
    document.addEventListener('DOMContentLoaded', () => {
      const words = {
        'RANK UP':['NÂNG SAO','RANK UP'], 'LEVEL':['CẤP','LEVEL'], 'ĐỒ':['ĐỒ','GEAR'],
        'NÂNG LEVEL':['NÂNG CẤP','LEVEL UP'], 'THĂNG BẬC':['THĂNG BẬC','PROMOTE'],
        'CHÓ CẬN CHIẾN':['CÚN PHANG XƯƠNG','BONE BASHER'], 'MŨI TÊN ĐỘC':['MŨI TÊN ĐỘC','POISON ARROW'],
        'BỊ ĐỘNG':['BỊ ĐỘNG','PASSIVE'], 'LẮP':['LẮP','EQUIP'], 'TÌM':['TÌM','FIND'],
        'Máu':['Máu','Health'], 'Giáp':['Giáp','Armor'], 'Sát thương vật lý':['Sát thương vật lý','Physical damage'],
        'Tốc chạy':['Tốc chạy','Move speed'], 'Tốc đánh':['Tốc đánh','Attack speed'],
        'Tầm đánh':['Tầm đánh','Range'], 'Số lính':['Số lính','Troops'],
        'Thời gian độc':['Thời gian độc','Poison duration'], 'Độc mỗi giây':['Độc mỗi giây','Poison per second'],
        '↻ kéo để xoay':['↻ kéo để xoay','↻ drag to rotate'], 'Trang bị':['Trang bị','Equipment'],
        'Level thẻ không thể vượt level người chơi':['Cấp thẻ không thể cao hơn cấp người chơi',"Card level can't exceed player level"],
        'Lính cận chiến. Lao vào mục tiêu gần nhất và giữ chân địch, chịu đòn tốt.':
          ['Lao vào mục tiêu gần nhất, giữ chân địch và chịu đòn tốt.','Charges the nearest target and holds it off while soaking up damage.'],
        'Mũi tên của chó bắn xa tẩm độc, trừ máu địch mỗi giây trong một lúc.':
          ['Mũi tên tẩm độc khiến địch mất máu mỗi giây.','Poisoned arrows deal damage every second.']
      }
      const sources = new WeakMap()
      const language = document.createElement('button')
      language.className = 'detail-language'
      language.type = 'button'
      document.querySelector('h2').append(language)
      let english = false
      function translateDetail() {
        language.textContent = english ? 'Tiếng Việt' : 'English'
        for (const stage of document.querySelectorAll('.stage')) {
          stage.lang = english ? 'en' : 'vi'
          const walker = document.createTreeWalker(stage,NodeFilter.SHOW_TEXT)
          while (walker.nextNode()) {
            const node = walker.currentNode
            const key = sources.get(node) ?? node.data.trim()
            if (!Object.hasOwn(words,key)) continue
            sources.set(node,key)
            node.data = words[key][english ? 1 : 0]
          }
        }
      }
      for (const rank of document.querySelectorAll('.rankbox')) {
        const badge = document.createElement('img')
        badge.src = '../../Assets/_Project/UI/Icons/card-shards.svg'
        badge.alt = ''
        badge.className = 'mini-card'
        rank.append(badge)
      }
      for (const panel of document.querySelectorAll('.tp[data-t=gear]')) {
        const total = panel.querySelectorAll('.slot').length
        const heading = document.createElement('div')
        heading.className = 'gear-heading'
        heading.innerHTML = 'Trang bị <span></span>'
        const hint = document.createElement('div')
        hint.className = 'gear-hint'
        hint.setAttribute('aria-live','polite')
        panel.prepend(heading)
        panel.append(hint)
        function updateGear() {
          const equipped = panel.querySelectorAll('.slot.on').length
          const available = panel.querySelectorAll('.slot.have').length
          heading.querySelector('span').textContent = equipped+'/'+total
          hint.hidden = equipped === total
          const remaining = total-equipped
          hint.textContent = english
            ? (available ? available+' item'+(available === 1 ? '' : 's')+' ready to equip' : 'Find '+remaining+' more to promote')
            : (available ? 'Có '+available+' món sẵn sàng lắp' : 'Tìm thêm '+remaining+' món để thăng bậc')
        }
        panel.addEventListener('click',()=>{ updateGear(); translateDetail() })
        language.addEventListener('change',updateGear)
        updateGear()
      }
      language.onclick = () => {
        english = !english
        language.dispatchEvent(new Event('change'))
        translateDetail()
      }
      document.addEventListener('click',event=>{
        if (event.target.closest('.tp[data-t=lv] .wide')) translateDetail()
      })
      translateDetail()
    })
  }
  document.addEventListener('DOMContentLoaded', () => {
    const icons = {'🪙':'coin','💎':'gem','⚡':'energy','🔒':'lock','🦴':'bone'}
    for (const slot of document.querySelectorAll('.rs .pic,.pill span.ic,.goldpk,.tc div.lock')) {
      const label = slot.querySelector('.gem') ? '💎' : slot.textContent.trim()
      const icon = Object.keys(icons).find(symbol => label.startsWith(symbol))
      if (!icon) continue
      const image = new Image()
      image.src = 'icons/'+icons[icon]+'.svg'
      image.alt = icon
      image.className = 'ui-icon '+icons[icon]+'-icon'
      slot.replaceChildren(image,label.slice(icon.length).trim())
    }
  })
  if (['card','deck'].includes(root.dataset.page)) {
    document.addEventListener('DOMContentLoaded', () => {
      const portraits = {
        bone_basher:['Cún Phang Xương',10],
        bone_slinger:['Cún Liệng Xương',12],
        ground_slam:['Cún Nện Đất',20],
        reel_pup:['Cún Giật Cần'],
        wizard_pup:['Cún Phù Thủy',15],
        admiral_bang:['Bang chủ'],
        admiral_frost:['Bà Sương'],
        admiral_chief:['Tù trưởng']
      }
      const samples = {'🐱':'bone_slinger','🐶':'bone_basher','🧙':'wizard_pup','🦁':'bone_slinger',
        '🐯':'ground_slam','⛏️':'reel_pup','🏹':'bone_slinger','🛡️':'ground_slam'}
      const admirals = {'🐕':'admiral_bang','🦮':'admiral_frost','🐺':'admiral_chief'}
      for (const figure of document.querySelectorAll('.tc .fig')) {
        const card = figure.closest('.tc')
        const key = figure.textContent.trim()
        let id = figure.closest('.admrow') ? admirals[key] : samples[key]
        if (root.dataset.page === 'card' && card.classList.contains('g0')) id = 'ground_slam'
        if (!id) continue
        const [name,cost] = portraits[id]
        const price = card.querySelector('.meat span')
        if (price && cost) price.textContent = cost
        const portrait = new Image()
        portrait.className = 'card-portrait'
        portrait.src = 'img/'+id+'.png'
        portrait.alt = name
        portrait.draggable = false
        card.title = name
        card.querySelector('.ground')?.remove()
        figure.replaceWith(portrait)
      }
    })
  }
  window.addEventListener('message', event => {
    if (event.source !== parent) return
    apply(event.data?.skin)
    if (event.data?.goals) refreshNotices(event.data.goals)
  })
})()
