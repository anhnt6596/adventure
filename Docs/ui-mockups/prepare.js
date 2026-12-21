(() => {
  const find = selector => document.querySelector(selector)
  const text = (vi,en) => english ? en : vi
  const icon = id => `<img src="icons/${id}.svg" alt="">`
  const params = new URLSearchParams(location.search)
  const quick = params.has('quick')
  const { face } = battleFaces
  // Only playable actions have a positive meat cost in this preview's roster.
  const available = battleFaces.available.filter(entry => !quick || entry.cost > 0)
  if (quick) available.sort(byDefault)
  const byId = new Map(available.map(entry => [entry.id,entry]))
  const seatOrder = [1,0,2]
  const leaders = admirals.filter(entry => !entry.locked || entry.portrait==='admiral_chief')
  const samples = [
    ['ArmoredBoneDog','Bắp'],['WizardDog','Mực'],['CrossbowDog','Đốm'],
    ['GuardDog','Gấu'],['BombDog','Bơ'],['PeaDog','Đậu'],
    ['AnnouncerDog','Milo'],['ThrowingDog','Lucky'],['ArmoredGuardDog','Vàng']
  ].map(([model,title])=>({
    portrait:'sample_'+model,title,english:title,
    image:'../../Assets/_Project/Resources/CardPortraits/figure_'+model+'.png'
  }))
  const leaderById = new Map([...leaders,...samples].map(entry=>[entry.portrait,entry]))
  const tenAdmirals = new URLSearchParams(location.search).get('admirals')==='10'
  const previewCount = 10
  const capacity = quick && params.get('quick')==='5' ? 5 : 6
  const price = 6
  const storageKey = quick ? 'adventure.quick.v1.'+capacity : tenAdmirals ? 'adventure.prepare.ten.v1' : 'adventure.prepare.v1'
  const seed = () => ({active:0,decks:[
    {leaders:['admiral_bang','admiral_frost','admiral_chief'],ids:quick
      ? ['bone_basher','bone_slinger','ground_slam','barrier','artillery','bomber'].slice(0,capacity)
      : ['bone_basher','bone_slinger','ground_slam','reel_pup','barrier','artillery']},
    {leaders:['admiral_frost',null,null],ids:['wizard','mob','bomber','arrow','bone_basher']},
    {leaders:['admiral_bang',null,null],ids:[]}
  ]})
  let state = seed()
  let english = false
  let pending = null
  let editing = !quick && tenAdmirals
  let manyLeaders = tenAdmirals
  const previewLeaders = button(find('nav'),' ',()=>{
    manyLeaders = !manyLeaders
    render()
    changeLeader(deck().leaders[0])
  })
  find('nav').insertBefore(previewLeaders,find('#low'))
  const reserve = document.createElement('div')
  reserve.className = 'reserve'
  enableDragScroll(reserve,'horizontal')
  let firstWin = true
  const previewDrops = [
    ['bone','Xương','Bone',.5],
    ['slipper','Dép','Slipper',.5],
    ['ball','Bóng tennis','Tennis Ball',.3]
  ]
  const previewMode = button(find('nav'),' ',()=>{
    firstWin = !firstWin
    hideModal()
    renderRewards()
  })
  find('nav').insertBefore(previewMode,find('#low'))
  let extraRewards = false
  const previewOverflow = button(find('nav'),' ',()=>{
    extraRewards = !extraRewards
    hideModal()
    renderRewards()
  })
  find('nav').insertBefore(previewOverflow,find('#low'))
  const dropTip = find('#drop-tip')
  function hideTip() {
    dropTip.hidden = true
    find('.prize[aria-describedby]')?.removeAttribute('aria-describedby')
  }
  find('#rewards').addEventListener('scroll',hideTip)
  document.addEventListener('pointerdown',event=>{
    if (!event.target.closest('.prize')) hideTip()
  })
  function renderRewards() {
    previewMode.textContent = firstWin ? text('Xem đánh lại','Preview replay') : text('Xem lần đầu','Preview first win')
    previewMode.hidden = editing
    previewOverflow.hidden = editing
    previewOverflow.textContent = extraRewards ? text('Ít quà','Fewer rewards') : text('Nhiều quà','More rewards')
    hideTip()
    const rewards = find('#rewards')
    rewards.replaceChildren()
    const rolls = firstWin ? 2 : 1
    const items = [
      ['coin',text('Xu','Dog Coins'),firstWin?500:100],
      ['xp',text('Kinh nghiệm','Experience'),firstWin?100:20]
    ]
    if (firstWin) items.push(['gem',text('Kim cương','Gems'),30])
    for (const [id,vi,en,chance] of previewDrops) items.push([id,text(vi,en),1,chance])
    if (extraRewards) items.push(['menu-chest',text('Rương','Chest'),1],['energy',text('Năng lượng','Energy'),5])
    function reward(parent,id,label,amount,chance=1) {
      const fragment = chance<1
      const art = id==='xp' ? '<b>XP</b>' : icon(id)
      const slot = button(parent,label,()=>{
        const opened = slot.hasAttribute('aria-describedby')
        hideTip()
        if (opened) return
        const rate = Math.round(100*(1-(1-chance)**rolls))
        dropTip.innerHTML = '<b>'+label+'</b>'+(rate<100 ? `<strong>${rate}%</strong>` : '')
        dropTip.hidden = false
        slot.setAttribute('aria-describedby','drop-tip')
        const stage = find('.stage')
        const bounds = stage.getBoundingClientRect()
        const scale = bounds.width/stage.offsetWidth
        const rect = slot.getBoundingClientRect()
        const center = (rect.left+rect.width/2-bounds.left)/scale
        const left = Math.min(center-dropTip.offsetWidth/2,stage.offsetWidth-dropTip.offsetWidth-8)
        dropTip.style.bottom = ((bounds.bottom-rect.top)/scale+10)+'px'
        dropTip.style.left = left+'px'
        dropTip.style.setProperty('--arrow',center-left+'px')
      })
      slot.removeAttribute('title')
      slot.onblur = hideTip
      slot.className = 'prize '+id+(fragment?' fragment':'')
      slot.innerHTML = art+(fragment?'':'<span>'+amount+'</span>')
    }
    const limit = 6
    const overflow = items.length>limit
    for (const item of items.slice(0,overflow?limit-1:limit)) reward(rewards,...item)
    if (!overflow) return
    const more = button(rewards,text('Tất cả phần thưởng','All rewards'),()=>{
      const choices = modal(text('Phần thưởng','Rewards'),text('Đóng','Close'))
      const grid = document.createElement('div')
      grid.className = 'all-rewards'
      grid.onscroll = hideTip
      choices.append(grid)
      for (const item of items) reward(grid,...item)
      grid.firstElementChild.focus({preventScroll:true})
    })
    more.className = 'prize more'
    more.textContent = '•••'
    more.setAttribute('aria-haspopup','dialog')
  }
  let energy = 48
  let gems = 85
  const deck = () => state.decks[state.active]
  const name = entry => text(...entry.titles)
  const deckName = index => text('Bộ bài ','Deck ')+(index+1)
  const photo = leader => `<img src="${leader.image || 'img/'+leader.portrait+'.png'}" alt="">`
  const roleName = main => main ? text('Thủy sư','Commander') : text('Đô đốc phụ','Support')
  const seats = team => seatOrder.map(position=>team.leaders[position])
  function portraits(team,showEmpty=false) {
    return seats(team).map((id,index)=>{
      if (!id) return showEmpty ? '<i aria-hidden="true">+</i>' : '<span class="seat-gap" aria-hidden="true"></span>'
      const leader = leaderById.get(id)
      const main = index===1
      const caption = roleName(main)+' · '+text(leader.title,leader.english)
      return `<span class="seat${main?' commander':''}" title="${caption}">${photo(leader)}</span>`
    }).join('')
  }
  try {
    const saved = JSON.parse(localStorage.getItem(storageKey))
    if (saved?.decks[saved.active] && saved.decks.every(team =>
      team.ids.length<=capacity && new Set(team.ids).size===team.ids.length && team.ids.every(id=>byId.has(id)))) {
      for (const team of saved.decks) {
        const savedSeats = team.leaders ?? [team.leader]
        const commander = leaderById.has(savedSeats[0]) ? savedSeats[0] : leaders[0].portrait
        const restored = [commander]
        for (let position=1;position<seatOrder.length;position++) {
          const id = savedSeats[position]
          restored.push(leaderById.has(id) && !restored.includes(id) ? id : null)
        }
        team.leaders = restored
        delete team.leader
      }
      state = saved
    }
  } catch {}
  // Use the collection order in both groups, including previously saved decks and the Ready preview.
  function sortActions() {
    if (!quick) return
    for (const team of state.decks) {
      const picked = new Set(team.ids)
      team.ids = available.filter(entry=>picked.has(entry.id)).map(entry=>entry.id)
    }
  }
  sortActions()
  function save() {
    sortActions()
    try { localStorage.setItem(storageKey,JSON.stringify(state)) } catch {}
  }
  function button(parent,caption,action) {
    const element = document.createElement('button')
    element.ariaLabel = caption
    element.title = caption
    element.onclick = action
    parent.append(element)
    return element
  }
  function setDropdown(open) {
    find('#presets').hidden = !open
    find('#preset').setAttribute('aria-expanded',String(open))
  }
  function hideModal() {
    find('.briefing').inert = false
    hideTip()
    find('.shade').hidden = true
    find('.lineup').inert = find('.library').inert = find('header').inert = find('.cornerback').inert = false
  }
  function modal(title,caption) {
    find('.briefing').inert = true
    setDropdown(false)
    find('.shade').hidden = false
    find('.lineup').inert = find('.library').inert = find('header').inert = find('.cornerback').inert = true
    find('#modal-title').textContent = title
    find('#dismiss').textContent = caption
    const choices = find('#choices')
    choices.replaceChildren()
    return choices
  }
  function animatePromotion(previousSeat) {
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) return
    const grid = find('.officers')
    const center = grid.querySelector('.commander')
    const side = grid.children[previousSeat].querySelector('.officer')
    const distance = side.offsetLeft+side.offsetWidth/2-center.offsetLeft-center.offsetWidth/2
    const ratio = center.offsetWidth/side.offsetWidth
    grid.classList.add('promoting','moving-seats')
    const timing = {duration:440,easing:'cubic-bezier(.38,0,.22,1)'}
    side.animate([
      {transform:`translateX(${-distance}px) scale(${ratio})`},
      {transform:`translate(${-distance/2}px,22px) scale(.8)`},
      {transform:'none'}
    ],timing)
    const flight = center.animate([
      {transform:`translateX(${distance}px) scale(${1/ratio})`},
      {transform:`translate(${distance/2}px,-22px) scale(1.04)`},
      {transform:'translateY(3px) scale(1.04)',offset:.88},
      {transform:'none'}
    ],timing)
    flight.onfinish = () => grid.classList.remove('moving-seats')
    grid.addEventListener('animationend',event=>{
      if (event.animationName==='crown-land') grid.classList.remove('promoting')
    })
  }
  function changeLeader(focusId,incoming=null,offset=0,preferredSeat=null) {
    const selected = deck().leaders
    const choices = modal(text('Chọn đô đốc','Choose admirals'),text('Xong','Done'))
    const ordered = [...samples].sort((first,second)=>Number(selected.includes(second.portrait))-Number(selected.includes(first.portrait)))
    const pool = manyLeaders ? [...leaders,...ordered].slice(0,previewCount) : leaders
    const standby = pool.filter(leader=>!selected.includes(leader.portrait))
    const openSeats = seatOrder.filter(position=>!selected[position])
    const placing = !!incoming && openSeats.length===2
    const replacing = !!incoming && !placing
    const grid = document.createElement('div')
    grid.className = 'officers'
    grid.classList.toggle('replacing',replacing)
    grid.classList.toggle('placing',placing)
    choices.append(grid)
    if (incoming) {
      const replacement = leaderById.get(incoming)
      const title = text(replacement.title,replacement.english)
      const hint = document.createElement('span')
      hint.className = 'swap-hint'
      hint.setAttribute('role','status')
      hint.textContent = (placing?text('Chọn ghế cho ','Choose a seat for '):text('Đổi với ','Swap with '))+title
      grid.append(hint)
    }
    function commit(id) {
      save()
      render()
      changeLeader(id,null,standby.length?reserve.scrollLeft:0)
    }
    for (const position of seatOrder) {
      const id = selected[position]
      const leader = leaderById.get(id)
      const column = document.createElement('div')
      grid.append(column)
      if (!leader) {
        const label = position===1 ? text('Ghế trái','Left seat') : text('Ghế phải','Right seat')
        const empty = button(column,label,()=>{
          selected[position] = incoming
          commit(incoming)
        })
        empty.disabled = !placing
        empty.className = 'vacant'
        empty.classList.toggle('preferred',position===preferredSeat)
        empty.textContent = '+'
        continue
      }
      const title = text(leader.title,leader.english)
      const main = position===0
      const action = replacing ? text('Thay','Replace') : main ? roleName(true) : text('Bỏ khỏi đội','Remove')
      const item = button(column,action+' · '+title,() => {
        selected[position] = incoming
        commit(incoming || id)
      })
      item.className = 'officer'+(main?' commander':'')
      item.innerHTML = photo(leader)+'<span>'+title+'</span>'
      item.ariaLabel = action+' · '+title
      item.removeAttribute('title')
      if (!main) item.setAttribute('aria-pressed','true')
      item.disabled = main && !replacing
      if (main) {
        column.insertAdjacentHTML('beforeend','<div class="command-status">'+roleName(true)+'</div>')
      } else {
        const promote = button(column,text('Bổ nhiệm ','Appoint ')+title,()=>{
          const previousSeat = seatOrder.indexOf(position)
          selected[position] = selected[0]
          selected[0] = id
          commit(id)
          animatePromotion(previousSeat)
        })
        promote.className = 'b blue promote'
        promote.textContent = text('Làm Thủy sư','Make commander')
      }
      if (id===focusId) (main ? find('#dismiss') : item).focus({preventScroll:true})
    }
    if (!standby.length) return
    reserve.replaceChildren()
    choices.append(reserve)
    for (const leader of standby) {
      const id = leader.portrait
      const title = text(leader.title,leader.english)
      const item = button(reserve,title,()=>{
        if (preferredSeat!==null || openSeats.length===1) {
          selected[preferredSeat ?? openSeats[0]] = id
          commit(id)
        } else changeLeader(id,incoming===id?null:id,reserve.scrollLeft)
      })
      item.innerHTML = photo(leader)+title
      item.classList.toggle('incoming',id===incoming)
      item.setAttribute('aria-pressed',String(id===incoming))
      if (id===focusId) item.focus({preventScroll:true})
    }
    reserve.scrollLeft = offset
  }
  function choose(id) {
    const ids = deck().ids
    if (ids.includes(id)) ids.splice(ids.indexOf(id),1)
    else if (ids.length<capacity) ids.push(id)
    else {
      pending = pending===id ? null : id
      render()
      return
    }
    pending = null
    save()
    render()
  }
  function refreshEnergy() {
    find('button.balance span').textContent = energy+'/71'
    find('#gems').textContent = gems
    find('.stage').classList.toggle('short',energy<price)
  }
  function refill() {
    setDropdown(false)
    window.openEnergyPopup(find('.stage'),{energy,maximum:71,gems,english},(held,left) => {
      energy = held
      gems = left
      refreshEnergy()
    })
  }
  function fight() {
    if (!deck().ids.length) return
    if (energy<price) return refill()
    const lineup = modal(text('Sẵn sàng!','Ready!'),text('Quay lại','Back'))
    lineup.insertAdjacentHTML('beforeend','<div class="commanders">'+portraits(deck())+'</div>')
    for (const id of deck().ids) lineup.append(face(byId.get(id)))
  }
  function showEditor(open) {
    editing = open
    pending = null
    setDropdown(false)
    render()
  }
  function render() {
    const team = deck()
    const ids = team.ids
    document.documentElement.lang = english?'en':'vi'
    find('.stage').classList.toggle('editing',editing)
    find('.briefing').hidden = editing
    find('.library').hidden = !editing
    find('#captain').hidden = !editing
    const hasSample = state.decks.some(team=>team.leaders.some(id=>leaderById.get(id)?.image))
    if (hasSample) manyLeaders = true
    previewLeaders.hidden = (!editing && !quick) || hasSample
    previewLeaders.textContent = text('Thử ','Try ')+(manyLeaders?leaders.length:previewCount)+text(' đô đốc',' admirals')
    find('#edit').hidden = editing || quick
    find('#edit').textContent = text('Sửa','Edit')
    find('h1').textContent = editing ? text('Sửa bộ bài','Edit deck') : text('Giao tranh','Battle')
    find('nav h2').textContent = find('h1').textContent
    find('.briefing h2').textContent = text('Vịnh Móng Vuốt','Claw Bay')
    find('#objective').textContent = text('Phá hủy căn cứ mèo','Destroy the cat base')
    renderRewards()
    find('#formation').innerHTML = seats(team).map((id,index)=>{
      if (!id && quick) {
        const label = index===0 ? text('Thêm đô đốc bên trái','Add left admiral') : text('Thêm đô đốc bên phải','Add right admiral')
        return `<button class="seat-gap" data-seat="${seatOrder[index]}" aria-label="${label}" aria-haspopup="dialog">${icon('plus')}</button>`
      }
      if (!id) return '<span class="seat-gap" aria-hidden="true"></span>'
      const leader = leaderById.get(id)
      const main = id===team.leaders[0]
      const model = leader.image || 'img/stand-'+id.slice(8)+'.png'
      return `<figure class="${main?'flagship':'support'}" aria-label="${roleName(main)} · ${text(leader.title,leader.english)}"><img src="${model}" alt=""><figcaption>${text(leader.title,leader.english)}</figcaption></figure>`
    }).join('')
    find('#preset').innerHTML = icon('menu-cards')+deckName(state.active)+'<i></i>'
    const presets = find('#presets')
    presets.replaceChildren()
    state.decks.forEach((entry,index) => {
      const row = button(presets,deckName(index),()=>{
        state.active = index
        pending = null
        setDropdown(false)
        save()
        render()
      })
      row.innerHTML = '<span>'+deckName(index)+'</span>'+portraits(entry)
      row.setAttribute('aria-pressed',String(index===state.active))
    })
    find('#captain').innerHTML = portraits(team,true)
    find('#captain').ariaLabel = text('Chọn đô đốc','Choose admirals')+' · '+team.leaders.map((id,index)=>{
      const leader = leaderById.get(id)
      return leader ? roleName(index===0)+' '+text(leader.title,leader.english) : ''
    }).filter(Boolean).join(', ')
    if (quick) renderQuick()
    else renderEditor(ids)
    const go = find('#fight')
    go.hidden = editing
    find('#done').hidden = !editing
    find('#done').textContent = text('Xong','Done')
    find('header').hidden = editing
    find('.cornerback').hidden = editing
    go.disabled = !ids.length
    go.innerHTML = icon('battle')+text('Vào trận','Battle')+`<span>${icon('energy')}${price}</span>`
    find('#note').textContent = editing
      ? text('Chạm thẻ để thêm hoặc bỏ. Khi bộ đầy, chọn thẻ mới rồi chạm thẻ muốn thay. Mỗi bộ tự lưu riêng.',
        'Tap a card to add or remove it. When full, pick a new card and tap the one to replace. Each deck saves automatically.')
      : quick ? text('Vuốt ngang để xem thẻ hành động. Chạm để chọn hoặc bỏ. Chạm đô đốc để đổi đội hình. Mỗi bộ tự lưu riêng.',
        'Swipe to browse actions. Tap to select or remove. Tap the admirals to change the lineup. Each deck saves separately.')
      : text('Chạm vào quà để xem tỉ lệ rơi. Bấm Sửa để chọn thẻ và đô đốc.',
        'Switch decks from the dropdown or edit the deck to choose cards and admirals.')
    find('.cornerback').ariaLabel = text('Về đảo','Home')
    find('button.balance').ariaLabel = text('Năng lượng','Energy')
    refreshEnergy()
  }
  function renderEditor(ids) {
    const slots = find('#slots')
    slots.inert = !editing
    slots.replaceChildren()
    for (const id of ids) {
      const entry = byId.get(id)
      const slot = button(slots,(pending?text('Thay ','Replace '):text('Bỏ ','Remove '))+name(entry),()=>{
        if (!pending) return choose(id)
        ids[ids.indexOf(id)] = pending
        pending = null
        save()
        render()
      })
      slot.className = 'filled'
      slot.append(face(entry))
    }
    for (let index=ids.length;index<capacity;index++) {
      const empty = button(slots,text('Chọn thẻ','Choose card'),()=>find('#roster button:not([aria-pressed=true])')?.focus())
      empty.className = 'empty'
      empty.textContent = '+'
    }
    for (const level of [20,30]) slots.insertAdjacentHTML('beforeend',`<div class="future">${icon('lock')}${text('Cấp ','Lv ')}${level}</div>`)
    const roster = find('#roster')
    const offset = roster.scrollTop
    roster.replaceChildren()
    for (const entry of available) {
      const item = button(roster,name(entry),()=>choose(entry.id))
      item.append(face(entry))
      item.setAttribute('aria-pressed',String(ids.includes(entry.id)))
      item.classList.toggle('chosen',pending===entry.id)
      if (pending===entry.id) item.setAttribute('aria-current','true')
      const caption = document.createElement('span')
      caption.textContent = name(entry)
      item.append(caption)
    }
    roster.scrollTop = offset
    find('.stage').classList.toggle('swapping',!!pending)
    find('.collection-label h2').textContent = text('Thẻ đã có','Owned cards')
    find('.collection-label small').textContent = available.length
  }
  const strip = find('#slots')
  const picks = find('#picks')
  const browse = find('#browse')
  const feedback = find('#pick-feedback')
  const reduced = matchMedia('(prefers-reduced-motion: reduce)')
  let sizeSwitch, lastDeck, messageTimeout
  function scrollCards(left) {
    strip.scrollTo({left,behavior:reduced.matches?'instant':'smooth'})
  }
  function updateArrow() {
    const end = strip.scrollLeft + strip.clientWidth >= strip.scrollWidth - 2
    browse.classList.toggle('back',end)
    browse.ariaLabel = end ? text('Về đầu danh sách','Back to start') : text('Xem thêm thẻ','More cards')
  }
  function toggleAction(id) {
    const ids = deck().ids
    const index = ids.indexOf(id)
    if (index < 0 && ids.length===capacity) {
      scrollCards(0)
      feedback.textContent = text('Bộ đã đầy · Bỏ tích một thẻ','Deck full · Uncheck a card')
      clearTimeout(messageTimeout)
      messageTimeout = setTimeout(()=>feedback.textContent='',2200)
      if (!reduced.matches) picks.animate([{scale:1},{scale:1.15},{scale:1}],{duration:350})
      return
    }
    const before = new Map([...strip.children].map(b=>[b.dataset.id,b.getBoundingClientRect().left]))
    if (index>=0) ids.splice(index,1)
    else ids.push(id)
    save()
    renderQuick()
    find('#fight').disabled = !ids.length
    const changed = strip.querySelector('[data-id="'+id+'"]')
    if (!reduced.matches) for (const card of strip.children) {
      const dx = before.get(card.dataset.id)-card.getBoundingClientRect().left
      if (dx) card.animate([{translate:dx+'px 0'},{translate:'0 0'}],{duration:240,easing:'ease-out'})
    }
    if (index<0 && ids.length===capacity) scrollCards(0)
    if (changed.matches(':focus-visible')) changed.scrollIntoView({block:'nearest',inline:'nearest'})
  }
  function renderQuick() {
    const ids = deck().ids
    feedback.textContent = ''
    sizeSwitch.title = sizeSwitch.ariaLabel = sizeSwitch.textContent = text('Thử ','Try ')+(capacity===6?5:6)+text(' thẻ',' cards')
    find('nav h2').textContent = text('Chọn nhanh','Quick deck')
    find('#formation').ariaLabel = text('Chọn đô đốc','Choose admirals')
    const manage = button(find('#formation'),find('#formation').ariaLabel,null)
    manage.className = 'manage-crew'
    manage.setAttribute('aria-haspopup','dialog')
    picks.ariaLabel = text('Đã chọn ','Selected ')+ids.length+'/'+capacity+text(' · Về đầu',' · Back to start')
    picks.innerHTML = Array.from({length:capacity},(_,i)=>i<ids.length?'<i class="on"></i>':'<i></i>').join('')
    const ordered = [...ids.map(id=>byId.get(id)),...available.filter(e=>!ids.includes(e.id))]
    strip.classList.toggle('resizing',lastDeck===deck())
    if (lastDeck!==deck()) {
      lastDeck=deck()
      strip.scrollLeft=0
      strip.replaceChildren()
    }
    // Keep the same buttons while reordering so keyboard focus and swipe position survive.
    ordered.forEach((entry,i)=>{
      let item = strip.querySelector('[data-id="'+entry.id+'"]')
      if (!item) {
        item = button(strip,name(entry),()=>toggleAction(entry.id))
        item.dataset.id = entry.id
        item.append(face(entry))
      }
      item.style.order = i
      item.classList.toggle('party-end',i===ids.length-1)
      item.title = item.ariaLabel = name(entry)
      item.setAttribute('aria-pressed',String(i<ids.length))
    })
    sizeParty()
  }
  function sizeParty() {
    const end = strip.querySelector('.party-end')
    strip.style.setProperty('--party-width',end ? (end.offsetLeft+end.offsetWidth+8)+'px' : '0px')
    strip.style.setProperty('--party-visible',end ? 1 : 0)
    updateArrow()
  }
  if (quick) {
    document.body.classList.add('quick-deck')
    sizeSwitch = button(find('nav'),' ',()=>{
      const url = new URL(location.href)
      url.searchParams.set('quick',capacity===6?'5':'6')
      location.href = url
    })
    find('nav').insertBefore(sizeSwitch,previewLeaders)
    picks.hidden = browse.hidden = false
    enableDragScroll(strip,'horizontal')
    new ResizeObserver(sizeParty).observe(strip)
    strip.addEventListener('scroll',updateArrow,{passive:true})
    picks.onclick = ()=>scrollCards(0)
    browse.onclick = ()=>scrollCards(browse.classList.contains('back')?0:strip.scrollLeft+strip.clientWidth*.8)
    const formation = find('#formation')
    formation.setAttribute('role','group')
    formation.onclick = e=>{
      const gap = e.target.closest('[data-seat]')
      changeLeader(deck().leaders[0],null,0,gap ? Number(gap.dataset.seat) : null)
    }
  }
  find('#preset').onclick = () => setDropdown(find('#presets').hidden)
  enableDragScroll(find('#roster'))
  document.addEventListener('pointerdown',event => {
    if (!event.target.closest('#preset,#presets')) setDropdown(false)
  })
  document.addEventListener('keydown',event => {
    if (event.key!=='Escape' || find('.refill-overlay')) return
    if (!dropTip.hidden) hideTip()
    else if (!find('.shade').hidden) hideModal()
    else if (!find('#presets').hidden) setDropdown(false)
    else if (pending) { pending=null;render() }
    else if (editing) showEditor(false)
  })
  find('#edit').onclick = () => showEditor(true)
  find('#done').onclick = () => showEditor(false)
  find('#captain').onclick = () => changeLeader(deck().leaders[0])
  find('#fight').onclick = fight
  find('#dismiss').onclick = hideModal
  find('.shade').onclick = event => { if (event.target===find('.shade')) hideModal() }
  find('button.balance').onclick = refill
  find('#lang').onclick = event => {
    english = !english
    event.target.textContent = english?'Tiếng Việt':'English'
    find('#low').textContent = text('Thiếu năng lượng','Low energy')
    find('#reset').textContent = text('Đặt lại demo','Reset demo')
    hideModal()
    render()
  }
  find('#low').onclick = () => {energy=energy<price?48:3;refreshEnergy()}
  find('#reset').onclick = () => {
    state=seed()
    manyLeaders=tenAdmirals
    firstWin=true
    extraRewards=false
    pending=null
    energy=48
    gems=85
    hideModal()
    setDropdown(false)
    save()
    render()
  }
  render()
  if (tenAdmirals) changeLeader(deck().leaders[0])
})()
