// The stage map: the chapters stamped on a sheet, and the ship's wheel of the one picked; a tap on a handle opens its stage.
// ?over=lobby is the lobby's Battle: the furthest stage's popup with the lobby behind it, no map.
// ?stage=2-6&item=bone opens that stage, sent from an item. ?new=stage | chapter plays what a first win opened.
(() => {
  const {chapters,stars,items,wallet} = stageData
  const query = new URLSearchParams(location.search)
  const root = document.querySelector('main')
  const nav = document.querySelector('nav')
  let english = query.get('lang')==='en'
  let chapter = stars.length-1
  let wanted = null     // the item the player came here for
  const overLobby = query.get('over')==='lobby'
  const text = (vi,en) => english ? en : vi
  const icon = id => `<img src="icons/${id}.svg" alt="">`
  const wait = ms => new Promise(done => setTimeout(done,ms))
  const starRow = count => `<span class="star-row">${[1,2,3].map(n =>
    `<img src="icons/star.svg" alt="" class="${n>count?'none':''}">`).join('')}</span>`
  const total = c => (stars[c] || []).reduce((sum,n) => sum+n,0)
  const last = () => stars.length-1

  const toast = message => showToast(root,message)
  function refill() {
    openEnergyPopup(root,{...wallet,english},(energy,gems) => {
      wallet.energy = energy
      if (gems !== undefined) wallet.gems = gems
      showWallet()
    })
  }
  function showWallet() {
    const purse = root.querySelector('.map-wallet')
    if (purse) purse.innerHTML = `
      <button data-refill>${icon('energy')}${wallet.energy}/${wallet.maximum}<b>+</b></button>`
  }

  // The screen's menu button: made once, kept with its ring (ui-v2.js) while the map under it is drawn again.
  const menu = document.createElement('button')
  menu.className = 'b blue menu'
  menu.ariaLabel = 'Menu'
  menu.innerHTML = '<i></i><i></i><i></i>'

  // How each stage of a chapter stands. opened: whether the furthest one already shows as open.
  function looksOf(c,opened=true) {
    const now = stars[c].findIndex(n => !n)
    return stars[c].map((n,s) => n ? 'won' : s===now && opened ? 'now' : 'shut')
  }
  // The chapters open and one "?" for the next; those after it are not shown. shown: how many are open to the eye.
  function draw(c,{opened=true,shown=stars.length}={}) {
    chapter = c
    const looks = looksOf(c,opened)
    const now = stars[c].findIndex(n => !n)
    const stamps = Array.from({length:Math.min(chapters.length,shown+1)},(_,i) =>
      stageWheel.chapterStamp(i,{hidden:i>=shown,picked:i===c,sum:total(i)})).join('')
    const scrolled = root.querySelector('.chapters')?.scrollTop
    const tall = stageWheel.tall(Math.min(chapters.length,Math.max(shown,stars.length)+1))
    const before = root.querySelector('.map > .board')
    root.className = 'stage map'
    const screen = [menu,...root.querySelectorAll('.quick-nav')]
    root.innerHTML = `<svg class="board" viewBox="0 0 960 481">${stageWheel.ground()}${stageWheel.wheel(c,looks,stars[c])}</svg>
      <div class="chapters"><svg class="board" viewBox="0 0 364 ${tall}" style="height:${tall}px"><g class="sheet-ink">${stageWheel.sheet(Math.min(chapters.length,shown+1),shown)}</g>${stamps}</svg></div>
      <button class="cornerback" aria-label="${text('Quay lại','Back')}">${icon('back')}</button>
      <header><h1>${text(...chapters[c])}</h1><div class="map-count">${icon('star')}${total(c)}/${stageData.Boss*3}</div><div class="map-wallet"></div></header>`
    root.append(...screen)
    showWallet()
    const board = root.querySelector('.board')
    const list = root.querySelector('.chapters')
    enableDragScroll(list)
    // Where it was, but never with the picked chapter out of sight.
    list.scrollTop = Math.min(stageWheel.Step*c,Math.max(stageWheel.Step*(c-2),scrolled ?? stageWheel.Step*(c-1)))
    const top = Math.max(0,opened ? now : now-1)
    stageWheel.follow(board,before,top)
    stageWheel.light(board,c)
    stageWheel.turn(board,top)
    stageWheel.sail(board)
    return board
  }
  let spin = 0   // the turn under way; a newer one takes over
  // Turns the wheel to a stage the short way round, a little past it and back. False when something else took over.
  async function turnTo(board,to,time,back,during) {
    const mine = ++spin, from = board.top, start = performance.now()
    for (let k=0; k<1;) {
      await new Promise(requestAnimationFrame)
      if (mine!==spin || !board.isConnected) return false
      k = Math.min(1,(performance.now()-start)/time)
      const p = k-1
      stageWheel.turn(board,from+(to-from)*(1+(back+1)*p*p*p+back*p*p))
      during?.(k)
    }
    return true
  }
  // A stage tapped comes up to the top, then its popup opens. The boss is in the middle: nothing to turn.
  async function pickStage(s,id) {
    const board = root.querySelector('.board'), ring = stageWheel.Ring
    board.querySelector('.bob')?.remove()
    const way = s===ring ? 0 : (((s-board.top)%ring)+ring*1.5)%ring-ring/2
    if (Math.abs(way)<.01) spin++
    else if (!await turnTo(board,board.top+way,260+45*Math.abs(way),1.1)) return
    openStage(id)
  }
  // The arrow over the stage the player was led to: one just opened, or one that gives what they came for. Gone with the first tap.
  function point(board,s) {
    board.insertAdjacentHTML('beforeend',stageWheel.stageArrow(s))
    stageWheel.turn(board,board.top)
  }
  // A stage just opened: the wheel turns a notch, bringing it to the top.
  async function revealStage() {
    const c = last(), now = stars[c].findIndex(n => !n)
    const board = draw(c,{opened:false})
    await wait(600)
    const handle = board.querySelector(`[data-stage="${now}"]`)
    // Its open look comes up over the shut one, the side turning with it.
    const light = async () => {
      const look = now===stageWheel.Ring ? stageWheel.hub(c,'now',0) : stageWheel.knob(c,now,'now',0)
      handle.insertAdjacentHTML('beforeend',`<g class="lighting">${look}</g>`)
      board.querySelectorAll('.edge').forEach((edge,k) => { if (k%stageWheel.Ring===now) { edge.setAttribute('fill',stageWheel.side('now')); edge.setAttribute('r',stageWheel.Knob*stageWheel.Large) } })
      await wait(550)
      handle.innerHTML = look
    }
    let lit
    await turnTo(board,now,900,1.4,k => { if (k>.6) lit ??= light() })
    await (lit ?? light())
    if (board.isConnected) point(board,now)
  }
  // A chapter just opened: its stamp lands where the "?" was, the arrow points at it.
  async function revealChapter() {
    const c = last()
    const board = draw(c-1,{shown:c})
    await wait(700)
    if (!board.isConnected) return
    const list = root.querySelector('.chapters'), column = list.querySelector('.board')
    list.scrollTop = stageWheel.Step*(c-1)
    column.querySelector('.sheet-ink').innerHTML = stageWheel.sheet(Math.min(chapters.length,c+2),c+1)
    const slot = column.querySelector(`[data-chapter="${c}"]`)
    slot.outerHTML = stageWheel.chapterStamp(c,{sum:0})+(c+1<chapters.length ? stageWheel.chapterStamp(c+1,{hidden:true}) : '')
    column.querySelector(`[data-chapter="${c}"] .stamped`).classList.add('landing')
    column.insertAdjacentHTML('beforeend',stageWheel.chapterArrow(c))
  }

  // One stage: its cats, what a win gives, and fight or skip. Skips are shut until it has three stars.
  // The admirals taken along, one to three: a tap on one at home seats it, a tap on one seated sends it home.
  const admirals = {bang:['Bang Chủ','Guild Master'],chief:['Tù Trưởng','Chieftain'],frost:['Bà Sương','Lady Frost']}
  const seats = [null,'bang',null]
  function chooseAdmirals() {
    const {layer} = openSheet(root,{name:'admiral-sheet',title:text('Chọn đô đốc','Choose admirals'),body:'<div class="sheet-body"></div>'})
    const face = (id,where) => `<button class="admiral" data-${where}="${id}"><img src="img/admiral_${id}.png" alt=""><b>${text(...admirals[id])}</b></button>`
    const show = () => {
      const home = Object.keys(admirals).filter(id => !seats.includes(id))
      layer.querySelector('.sheet-body').innerHTML = `<div class="seats">${seats.map(id => id ? face(id,'seated') : '<i class="admiral"><img src="icons/plus.svg" alt=""></i>').join('')}</div>
        <small>${text('Đang ở nhà','At home')}</small>
        <div class="home">${home.map(id => face(id,'home')).join('') || text('Đô đốc nào cũng lên tàu rồi','Every admiral you have is on board')}</div>`
    }
    show()
    layer.addEventListener('click',event => {
      const {seated,home} = event.target.closest('.admiral')?.dataset || {}
      if (home) seats[seats.indexOf(null)] = home
      else if (!seated) return
      else if (seats.filter(Boolean).length===1) return toast(text('Phải có ít nhất một đô đốc','At least one admiral must stay'))
      else {
        seats[seats.indexOf(seated)] = null
        // the middle seat is never empty
        const side = seats[0] ? 0 : 2
        if (!seats[1]) [seats[1],seats[side]] = [seats[side],null]
      }
      show()
    })
  }
  function openStage(id) {
    const at = stageData.stage(id)
    const won = stageData.starsOf(id)
    const canSkip = won===3
    const loot = won
      ? `<div class="prize coin">${icon('coin')}<span>100</span></div><div class="prize xp"><strong>XP</strong><span>20</span></div>`
      : `<div class="prize coin">${icon('coin')}<span>500</span></div><div class="prize gem">${icon('gem')}<span>30</span></div>
         <div class="prize xp"><strong>XP</strong><span>100</span></div>`
    const drops = (won ? at.drops : at.drops.slice(0,1)).map(item => itemTile(item,item===wanted?text('Có ','Have ')+items[item].have:'',item===wanted?'wanted':'')).join('')
    const shard = at.shard ? `<button class="prize shard" data-shard><img src="img/${at.shard}.png" alt=""></button>` : ''
    const many = Math.max(2,Math.min(10,Math.floor(wallet.energy/at.cost)))
    const times = wallet.energy<at.cost*2 ? 10 : many
    const price = n => `<span class="${wallet.energy<at.cost*n?'lack':''}">${icon('energy')}${at.cost*n}</span>`
    const skip = n => `<button class="b ${canSkip?'blue':'dull'}" data-skip="${n}"><span style="text-align:center">Bỏ qua<br>x${n}</span>${price(n)}</button>`
    const {layer,close} = openSheet(root,{
      name:'stage-sheet',back:overLobby && (() => leave('lobby')),
      title:text('Thông tin trận','Stage info'),
      body:`<div class="sheet-body"><div class="stage-pic"><strong>${text(...chapters[at.chapter])}</strong>${at.boss?stageWheel.bossIcon():stageWheel.stampIcon(at.chapter)}<b>${text('Màn','Stage')} ${id.split('-')[1]}</b>${starRow(won)}<button class="b blue team">${text('Đô đốc','Admirals')}</button></div>
        <div class="stage-info">
        <div><div class="sheet-label">${text('Địch','Enemies')}${at.rounds>1?`<small>${at.rounds} ${text('hiệp','rounds')}</small>`:''}</div>
        <div class="stage-cats">${at.cats.map(cat =>
          `<i style="background-image:url(../../Assets/_Project/Resources/FigurePortraits/${cat}.png)"></i>`).join('')}</div></div>
        <div><div class="sheet-label">${won?text('Phần thưởng','Rewards'):text('Thưởng thắng lần đầu','First win rewards')}</div>
        <div class="stage-loot">${loot}${drops}${shard}</div></div>
        <div class="stage-actions">${skip(1)}${skip(times)}
          <button class="b fight">${text('Đánh','Battle')}${price(1)}</button></div></div></div>`
    })
    layer.addEventListener('click',event => {
      const tile = event.target.closest('[data-item],[data-shard]')
      const told = layer.querySelector('.drop-tip')
      const shown = told?.parentElement
      told?.remove()
      const skipped = event.target.closest('[data-skip]')
      if (tile) {
        if (shown!==tile) showChance(tile,at,won)
        return
      }
      if (skipped && !canSkip) return toast(text('Cần 3 sao để skip','3 stars needed to skip'))
      if (event.target.closest('.team')) return chooseAdmirals()
      const n = skipped ? +skipped.dataset.skip : event.target.closest('.fight') ? 1 : 0
      if (!n) return
      if (wallet.energy<at.cost*n) return refill()
      if (!skipped) return leave('combat')
      close()
      skipStage(at,n)
    })
  }
  // Over a prize that may drop: its name and its chance. A first win's are certain, so they show the name alone.
  function showChance(tile,at,won) {
    const id = tile.dataset.item
    const name = id ? text(...items[id].name) : text('Mảnh Cún Liệng Xương','Bone Slinger shard')
    const chance = Math.round((id ? at.chance : at.shardChance)*100)
    tile.insertAdjacentHTML('beforeend',`<div class="drop-tip" role="tooltip">${name}${won||!id?`<b>${chance}%</b>`:''}</div>`)
  }
  // Every run's prizes in one popup; closing it leaves the stage open, to skip again.
  function skipStage(at,n) {
    wallet.energy -= at.cost*n
    wallet.coins += 100*n
    const got = {}
    let shards = 0
    for (let i=0; i<n; i++) {
      for (const id of at.drops) if (Math.random()<at.chance) got[id] = (got[id]||0)+1
      if (at.shard && Math.random()<at.shardChance) shards++
    }
    for (const [id,count] of Object.entries(got)) items[id].have += count
    showWallet()
    const {layer,close} = openSheet(root,{
      name:'loot-sheet',title:'Skip x'+n,closed:() => openStage(at.id),
      body:`<div class="sheet-body"><div class="prizes">
        <div class="prize coin">${icon('coin')}<span>${100*n}</span></div><div class="prize xp"><strong>XP</strong><span>${20*n}</span></div>
        ${Object.entries(got).map(([id,count]) => itemTile(id,count)).join('')}
        ${shards?`<div class="prize shard"><img src="img/${at.shard}.png" alt=""><span>${shards}</span></div>`:''}</div>
        <button class="b">OK</button></div>`
    })
    layer.querySelector('.b').onclick = event => { event.stopPropagation(); close() }
  }
  const showItem = id => openItemPopup(root,{id,english,go:goTo,changed:showWallet})
  function goTo(place,item) {
    wanted = item
    const [c,s] = place.split('-').map(Number), board = draw(c-1)
    if (s<stageData.Boss) stageWheel.turn(board,s-1)
    point(board,s-1)
  }
  function leave(page) {
    if (parent!==window) parent.postMessage({page},'*')
    else if (page==='back' && history.length>1) history.back()
    else location.href = (page==='back'?'lobby':page)+'.html?skin='+(document.documentElement.dataset.skin||'c')
  }

  // The wheel turned by hand: it follows the pointer round, and let go, the nearest stage comes to the top. A tap is still a tap.
  let hold = null, steered = false
  root.addEventListener('pointerdown',event => {
    const board = event.target.closest('.board')
    if (hold || event.button || !board || board!==root.querySelector('.board')) return
    steered = false
    const {at,held} = stageWheel.grip(board,event)
    if (held) hold = {board,id:event.pointerId,x:event.clientX,y:event.clientY,at}
  })
  root.addEventListener('pointermove',event => {
    if (hold?.id!==event.pointerId) {
      const board = event.target.closest?.('.board')
      if (!hold && board && board===root.querySelector('.board')) board.classList.toggle('grip',stageWheel.grip(board,event).held)
      return
    }
    const {board} = hold
    if (!steered) {
      if (Math.hypot(event.clientX-hold.x,event.clientY-hold.y)<6) return
      steered = true
      spin++   // the hand takes over from any turn under way
      board.setPointerCapture(event.pointerId)
      board.classList.add('held')
    }
    const {at} = stageWheel.grip(board,event), ring = stageWheel.Ring
    const step = (((at-hold.at)%ring)+ring*1.5)%ring-ring/2   // over the seam at half a turn
    hold.at = at
    stageWheel.turn(board,board.top-step)
  })
  for (const over of ['pointerup','pointercancel']) window.addEventListener(over,event => {
    if (hold?.id!==event.pointerId) return
    const {board} = hold
    hold = null
    board.classList.remove('held')
    if (steered) turnTo(board,Math.round(board.top),260,1.1)
  })
  root.addEventListener('dragstart',event => event.preventDefault())

  root.addEventListener('click',event => {
    if (steered) { steered = false; return }   // the end of a turn by hand, not a tap
    if (event.target.closest('[data-refill]')) return refill()
    if (event.target.closest('.cornerback')) return leave(wanted?'back':'lobby')
    const stamp = event.target.closest('[data-chapter]')
    const handle = event.target.closest('[data-stage]')
    if (stamp) {
      const c = +stamp.dataset.chapter
      if (c>last()) toast(text('Thắng trùm để mở','Beat the boss to open'))
      else draw(c)
    } else if (handle) {
      const id = (chapter+1)+'-'+(+handle.dataset.stage+1)
      if (stageData.open(id)) pickStage(+handle.dataset.stage,id)
      else toast(text('Thắng màn trước để mở','Win the stage before it'))
    }
  })

  const fewStars = [...stars]   // each demo starts from these
  const demos = [
    [['Bản đồ','Map'],() => { stars.splice(1,0,...Array.from({length:9},() => Array(stageData.Boss).fill(3))); draw(last()); openPage(root) }],
    [['Mới có 2 chapter','2 chapters'],() => draw(last())],
    [['Vừa mở màn mới','New stage'],revealStage],
    [['Vừa mở chapter mới','New chapter'],revealChapter],
    [['Màn 3 sao','3-star stage'],() => { draw(1); openStage('2-6') }],
    [['Màn chưa thắng','Unwon stage'],() => { draw(1); openStage('2-7') }],
    [['Popup item','Item popup'],() => { draw(1); showItem('boots') }]
  ]
  let demo = {stage:2,chapter:3}[query.get('new')] ?? 0
  function show() {
    nav.replaceChildren(...demos.map(([label,run],i) => {
      const button = document.createElement('button')
      button.textContent = text(...label)
      button.setAttribute('aria-pressed',String(i===demo))
      button.onclick = () => { wanted = null; demo = i; show() }
      return button
    }))
    const language = document.createElement('button')
    language.textContent = english ? 'Tiếng Việt' : 'English'
    language.style.marginLeft = 'auto'
    language.onclick = () => { english = !english; show() }
    nav.append(language)
    stars.splice(0,stars.length,...fewStars)
    demos[demo][1]()
  }
  if (overLobby) {
    nav.hidden = true
    root.className = 'stage'
    root.style.background = 'url(img/lobby-island.png) center/cover'
    openStage(stars.length+'-'+(stars[last()].findIndex(n => !n)+1))
    return
  }
  show()
  if (query.has('stage')) goTo(query.get('stage'),query.get('item'))
})()
