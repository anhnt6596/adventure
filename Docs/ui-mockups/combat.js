(() => {
  const find = selector=>document.querySelector(selector)
  const stage = find('.stage')
  const hand = find('#hand')
  const skills = find('#skills')
  const cover = find('#cover')
  const ids = ['bone_basher','bone_slinger','ground_slam','bomber','artillery','barrier','wizard','mob','peadog','arrow']
  const commanders = [['bang','Chưởng Rồng','Dragon Palm'],['frost','Đóng băng','Freeze'],['chief','Gọi viện binh','Reinforcements']]
  const text = (vi,en)=>english ? en : vi
  let english = false
  let count = 8
  let device = 0
  let speed = 1
  let meat = 16
  let wave = 3
  let remaining = 12
  let messageTime = 0
  let status = 'playing'
  let introTime = 0
  const cooldowns = new Map()
  function message(content) {
    find('output').textContent = content
    find('output').hidden = false
    messageTime = 1.3
  }
  function refreshFood() {
    find('#food').classList.toggle('large',meat>=100)
    find('#food span').textContent = meat>=1000 ? Math.floor(meat/100)/10+'k' : meat
    for (const slot of hand.children) slot.classList.toggle('poor',Number(slot.dataset.cost)>meat)
  }
  function refreshWave() {
    find('#track div').style.right = (100-100*((wave-1)+(15-remaining)/15)/6)+'%'
  }
  function setStatus(next) {
    status = next
    cover.hidden = next==='playing' || next==='paused'
    if (next==='paused') {
      settings.english(english)
      settings.pause(stage,{resume:()=>setStatus('playing'),leave:()=>find('#reset').click()})
    } else stage.querySelector('.set-dim')?.remove()
    find('#layers').hidden = next==='arrival'
    find('#layers').inert = next!=='playing'
    cover.style.background = next==='arrival' ? 'transparent' : ''
    find('#cover button').textContent = {
      ready:text('Sẵn sàng','Ready'),go:text('Chiến!','Go!'),arrival:''
    }[next] || ''
  }
  function cool(slot,seconds) {
    const mask = document.createElement('div')
    mask.className = 'cooldown'
    mask.textContent = seconds
    mask.style.setProperty('--left','100%')
    slot.classList.add('waiting')
    slot.append(mask)
    cooldowns.set(slot,{mask,seconds,left:seconds})
  }
  function use(slot) {
    if (status!=='playing'||cooldowns.has(slot)) return
    const price = Number(slot.dataset.cost)
    if (price>meat) return message(text('Thiếu thịt','Not enough meat'))
    meat -= price
    refreshFood()
    message(slot.ariaLabel+(price?' −'+price:''))
    cool(slot,price?4:12)
  }
  function wire(slot) {
    let start = null
    slot.onpointerdown = event=>{
      if (event.button!==0 || cooldowns.has(slot) || status!=='playing') return
      start = [event.clientX,event.clientY]
      slot.setPointerCapture(event.pointerId)
      slot.classList.add('chosen')
    }
    slot.onpointermove = event=>{
      if (start && Math.hypot(event.clientX-start[0],event.clientY-start[1])>10) stage.classList.add('dragging')
    }
    function clear() {
      start = null
      slot.classList.remove('chosen')
      stage.classList.remove('dragging')
    }
    slot.onpointercancel = clear
    slot.onpointerup = event=>{
      if (!start) return
      const target = find('.target').getBoundingClientRect()
      const valid = !stage.classList.contains('dragging') ||
        (event.clientX>=target.left && event.clientX<=target.right && event.clientY>=target.top && event.clientY<=target.bottom)
      clear()
      if (valid) use(slot)
      else message(text('Thả trên boong tàu','Drop on the ship deck'))
    }
    slot.onclick = event=>{ if (!event.detail) use(slot) }
  }
  function labels() {
    document.documentElement.lang = english?'en':'vi'
    find('#lang').textContent = text('English','Tiếng Việt')
    find('#fish').textContent = text('Câu cá +10','Catch +10')
    find('#size').textContent = count+text(' thẻ',' cards')
    find('#mode').textContent = stage.classList.contains('defend') ? text('Phòng thủ','Defend') : text('Công thành','Siege')
    find('#reset').textContent = text('Xem mở trận','Replay intro')
    find('#pause').ariaLabel = text('Tạm dừng','Pause')
    find('#speed').ariaLabel = text('Tốc độ trận','Battle speed')
    find('#device').textContent = ['16:9',text('iPhone · Trái','iPhone · Left'),text('iPhone · Phải','iPhone · Right')][device]
    find('#hint').textContent = text('Bấm thẻ hoặc kéo lên boong tàu. Thử kỹ năng bên phải và nút Câu cá để thêm thịt.',
      'Tap a card or drag it onto the deck. Try the skills on the right and use Catch to add meat.')
    Array.from(hand.children).forEach((slot,index)=>{
      const entry = battleFaces.available.find(item=>item.id===ids[index])
      slot.ariaLabel = text(...entry.titles)
    })
    Array.from(skills.children).forEach((slot,index)=>{
      const [,vi,en] = commanders[index]
      slot.title = slot.ariaLabel = text(vi,en)
    })
    setStatus(status)
    refreshWave()
  }
  function fit() {
    const width = device ? 1170 : 960
    const viewport = find('#viewport')
    const scale = viewport.clientWidth/width
    stage.style.width = width+'px'
    stage.style.transform = 'scale('+scale+')'
    viewport.style.height = 540*scale+'px'
    stage.classList.toggle('phone',device!==0)
    stage.classList.toggle('right',device===2)
    find('#field').setAttribute('viewBox',[(960-width)/2,0,width,540].join(' '))
    const gap = count===10 ? 8 : 11
    hand.classList.toggle('compact',count===10)
    hand.style.setProperty('--gap',gap+'px')
    const handWidth = device ? 768 : 704
    hand.style.setProperty('--scale',Math.min(.81,(handWidth-gap*(count-1))/(112*count)))
  }
  function setup() {
    cooldowns.clear()
    hand.replaceChildren()
    skills.replaceChildren()
    fit()
    for (const id of ids.slice(0,count)) {
      const entry = battleFaces.available.find(item=>item.id===id)
      const slot = document.createElement('button')
      slot.dataset.cost = entry.cost
      slot.append(battleFaces.face(entry))
      wire(slot)
      hand.append(slot)
    }
    for (const [id] of commanders) {
      const slot = document.createElement('button')
      slot.innerHTML = '<img src="img/admiral_'+id+'.png" alt="">'
      slot.dataset.cost = 0
      slot.onclick = ()=>use(slot)
      skills.append(slot)
    }
    find('output').hidden = true
    labels()
    refreshFood()
  }
  find('#fish').onclick = ()=>{
    if (status!=='playing') return
    meat+=10
    refreshFood()
  }
  find('#mode').onclick = ()=>{stage.classList.toggle('defend');labels()}
  new ResizeObserver(fit).observe(find('#viewport'))
  find('#device').onclick = ()=>{
    device=(device+1)%3
    labels()
    fit()
  }
  function setSpeed(value) {
    speed=value
    find('#speed').textContent='×'+speed
    find('#speed').setAttribute('aria-pressed',String(speed===2))
  }
  find('#speed').onclick = ()=>setSpeed(speed===1?2:1)
  find('#lang').onclick = ()=>{english=!english;labels()}
  find('#size').onclick = ()=>{count=count===10?6:count+2;setup()}
  find('#pause').onclick = ()=>setStatus('paused')
  find('#reset').onclick = ()=>{
    setSpeed(1)
    progress=0
    meat=16
    wave=1
    remaining=15
    introTime=3
    setStatus('arrival')
    setup()
  }
  setup()
  if (new URLSearchParams(location.search).has('paused')) setStatus('paused')
  let last = performance.now()
  let progress = 0
  setInterval(()=>{
    const now = performance.now()
    const delta = Math.min(.3,(now-last)/1000)
    last=now
    if (status==='paused') return
    if (introTime>0) {
      introTime-=delta
      const next = introTime>2 ? 'arrival' : introTime>.8 ? 'ready' : introTime>0 ? 'go' : 'playing'
      if (next!==status) setStatus(next)
      return
    }
    const battleDelta = delta*speed
    progress+=battleDelta
    if (progress>=1) {
      progress-=1
      if (--remaining<=0) {wave=wave%6+1;remaining=15}
      refreshWave()
    }
    if (messageTime>0 && (messageTime-=delta)<=0) find('output').hidden=true
    for (const [slot,state] of cooldowns) {
      state.left-=battleDelta
      if (state.left<=0) {
        state.mask.remove()
        slot.classList.remove('waiting')
        cooldowns.delete(slot)
      } else {
        state.mask.textContent = Math.ceil(state.left)
        state.mask.style.setProperty('--left',100*state.left/state.seconds+'%')
      }
    }
  },80)
})()
